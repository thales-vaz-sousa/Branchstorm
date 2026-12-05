using BranchstormDomain.Security;
using BranchstormApi.Containers;
using OpenTelemetry.Metrics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.AddBranchstormSecurity();

// Login: repassa /api/user/auth/* para o serviço de Usuários (google, dev, me).
builder.Services.AddHttpClient("UserAuth", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["UserApi:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(30);
}).ForwardUserToken();
builder.Services.AddDependencyInjectionContainers(builder.Configuration);
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics.AddAspNetCoreInstrumentation();
        metrics.AddHttpClientInstrumentation();
        metrics.AddPrometheusExporter();
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

// O gateway local também confere o token (os serviços conferem de novo).
app.UseBranchstormSecurity();

app.MapControllers();
app.MapPrometheusScrapingEndpoint().AllowAnonymous();

app.Run();
