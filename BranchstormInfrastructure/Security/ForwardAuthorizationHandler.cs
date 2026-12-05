using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace BranchstormDomain.Security;

/// <summary>
/// Repassa o token de quem fez o pedido nas chamadas entre serviços.
/// Sem "porta dos fundos": o serviço chamado confere o mesmo token e as mesmas permissões.
/// </summary>
public sealed class ForwardAuthorizationHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string? authorization = accessor.HttpContext?.Request.Headers.Authorization.ToString();

        if (!string.IsNullOrWhiteSpace(authorization) && request.Headers.Authorization is null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

public static class ForwardAuthorizationHandlerExtensions
{
    public static IHttpClientBuilder ForwardUserToken(this IHttpClientBuilder builder)
    {
        return builder.AddHttpMessageHandler<ForwardAuthorizationHandler>();
    }
}
