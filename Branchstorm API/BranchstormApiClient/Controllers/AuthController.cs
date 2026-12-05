using BranchstormDomain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BranchstormApiClient.Controllers;

/// <summary>
/// Repassa o login para o serviço de Usuários, que é quem emite o token.
/// O gateway não guarda nem fabrica tokens.
/// </summary>
[ApiController]
[Route("api/user/auth")]
public class AuthController(IHttpClientFactory httpClientFactory) : ControllerBase
{
    [HttpPost("google")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityExtensions.AuthRateLimitPolicy)]
    public Task<IActionResult> Google() => ForwardAsync(HttpMethod.Post, "api/user/auth/google");

    [HttpPost("dev")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityExtensions.AuthRateLimitPolicy)]
    public Task<IActionResult> Dev() => ForwardAsync(HttpMethod.Post, "api/user/auth/dev");

    [HttpGet("me")]
    public Task<IActionResult> Me() => ForwardAsync(HttpMethod.Get, "api/user/auth/me");

    private async Task<IActionResult> ForwardAsync(HttpMethod method, string path)
    {
        HttpClient client = httpClientFactory.CreateClient("UserAuth");
        using HttpRequestMessage request = new(method, path);

        if (method == HttpMethod.Post)
        {
            using StreamReader reader = new(Request.Body);
            string body = await reader.ReadToEndAsync(HttpContext.RequestAborted);
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }

        using HttpResponseMessage response = await client.SendAsync(request, HttpContext.RequestAborted);
        string content = await response.Content.ReadAsStringAsync(HttpContext.RequestAborted);

        return new ContentResult
        {
            StatusCode = (int)response.StatusCode,
            Content = content,
            ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json",
        };
    }
}
