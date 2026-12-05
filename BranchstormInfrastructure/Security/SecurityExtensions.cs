using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BranchstormDomain.Security;

/// <summary>
/// Camada de segurança comum a todos os serviços ("não confie em ninguém"):
/// cada requisição traz um token e é conferida sozinha, inclusive as que vêm de outro serviço.
/// </summary>
public static class SecurityExtensions
{
    /// <summary>Política de limite para as rotas de login (contra força bruta).</summary>
    public const string AuthRateLimitPolicy = "auth";

    public static WebApplicationBuilder AddBranchstormSecurity(this WebApplicationBuilder builder)
    {
        JwtSettings settings = JwtSettings.Load(builder.Configuration, builder.Environment);
        IServiceCollection services = builder.Services;

        services.AddSingleton(settings);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IAccessTokenService, AccessTokenService>();
        services.AddHttpContextAccessor();
        services.AddTransient<ForwardAuthorizationHandler>();
        services.AddProblemDetails();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Mantém "sub", "name" e "email" com os nomes do JWT.
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = settings.SigningKey,
                    // Só HS256: recusa "alg": "none" e troca de algoritmo.
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                };
                options.Events = new JwtBearerEvents
                {
                    // Os filtros rodam antes do controller: escrevemos o erro aqui mesmo.
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.Headers.WWWAuthenticate = "Bearer";
                        await WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized,
                            "Token ausente, inválido ou expirado.");
                    },
                    OnForbidden = context => WriteProblemAsync(context.HttpContext, StatusCodes.Status403Forbidden,
                        "Você não tem permissão para esta ação."),
                };
            });

        // Negar por padrão: toda rota exige token válido com "sub". Rota criada amanhã já nasce
        // protegida. O que é público fica marcado com [AllowAnonymous], numa lista curta.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .RequireClaim(JwtRegisteredClaimNames.Sub)
                .Build());

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                }

                await WriteProblemAsync(context.HttpContext, StatusCodes.Status429TooManyRequests,
                    "Muitas requisições. Tente de novo em instantes.");
            };

            // Por usuário (quando há token) ou por IP: um usuário não derruba os outros.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 600,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));

            options.AddPolicy(AuthRateLimitPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter("ip:" + ClientIp(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
        });

        return builder;
    }

    public static WebApplication UseBranchstormSecurity(this WebApplication app)
    {
        // Erros sem detalhes internos: o detalhe vai para o log, a resposta leva mensagem fixa.
        app.UseExceptionHandler(errorApp => errorApp.Run(HandleExceptionAsync));

        bool isDevelopment = app.Environment.IsDevelopment();
        app.Use(async (context, next) =>
        {
            IHeaderDictionary headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers.CacheControl = "no-store";

            // Em Development a documentação (Scalar/OpenAPI) precisa carregar scripts.
            if (!isDevelopment)
            {
                headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            }

            await next();
        });

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        return app;
    }

    private static string PartitionKey(HttpContext context)
    {
        string? userCode = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return string.IsNullOrWhiteSpace(userCode) ? "ip:" + ClientIp(context) : "user:" + userCode;
    }

    /// <summary>
    /// Os serviços só escutam em 127.0.0.1 atrás do nginx, que manda o IP real em X-Real-IP
    /// (e apaga o que o cliente tentar mandar). Fora disso, usa o IP da conexão.
    /// </summary>
    private static string ClientIp(HttpContext context)
    {
        IPAddress? remote = context.Connection.RemoteIpAddress;
        string? forwarded = context.Request.Headers["X-Real-IP"].ToString();

        if (remote is not null && IPAddress.IsLoopback(remote) && !string.IsNullOrWhiteSpace(forwarded))
        {
            return forwarded;
        }

        return remote?.ToString() ?? "unknown";
    }

    private static async Task HandleExceptionAsync(HttpContext context)
    {
        Exception? exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        (int status, string message) = exception switch
        {
            UnauthenticatedException e => (StatusCodes.Status401Unauthorized, e.Message),
            ForbiddenAccessException e => (StatusCodes.Status403Forbidden, e.Message),
            ResourceNotFoundException e => (StatusCodes.Status404NotFound, e.Message),
            // Mensagens de validação são nossas (DataAnnotations / regras de domínio).
            ArgumentException e => (StatusCodes.Status400BadRequest, e.Message),
            // Chamada a outro serviço recusada: devolve o mesmo status, sem o corpo interno.
            HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } => (StatusCodes.Status401Unauthorized, "Token ausente, inválido ou expirado."),
            HttpRequestException { StatusCode: HttpStatusCode.Forbidden } => (StatusCodes.Status403Forbidden, "Você não tem permissão para esta ação."),
            HttpRequestException { StatusCode: HttpStatusCode.NotFound } => (StatusCodes.Status404NotFound, "Recurso não encontrado."),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno. Tente novamente mais tarde."),
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            ILogger logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Branchstorm.Errors");
            logger.LogError(exception, "Erro não tratado em {Method} {Path}", context.Request.Method, context.Request.Path.Value);
        }

        context.Response.StatusCode = status;
        if (status == StatusCodes.Status401Unauthorized)
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
        }

        await WriteProblemAsync(context, status, message);
    }

    private static Task WriteProblemAsync(HttpContext context, int status, string detail)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        context.Response.StatusCode = status;
        return Results.Problem(detail: detail, statusCode: status).ExecuteAsync(context);
    }
}
