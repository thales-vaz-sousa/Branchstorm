using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BranchstormDomain.Security;

/// <summary>O que o usuário do token pode fazer num nó (link) da árvore.</summary>
public sealed record LinkAccess(string Code, bool CanRead, bool CanWrite);

/// <summary>
/// Pergunta ao serviço de Ideias o que o usuário pode fazer num nó, repassando o token dele.
/// Hipóteses e Feedback não decidem sozinhos: quem sabe de quem é a árvore é o serviço de Ideias.
/// </summary>
public interface ILinkAccessClient
{
    Task<LinkAccess?> GetAsync(string linkCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LinkAccess>> GetManyAsync(IEnumerable<string> linkCodes, CancellationToken cancellationToken = default);
}

public sealed class LinkAccessClient(HttpClient httpClient) : ILinkAccessClient
{
    public const int MaxCodesPerRequest = 100;

    public async Task<LinkAccess?> GetAsync(string linkCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(linkCode))
        {
            return null;
        }

        IReadOnlyList<LinkAccess> result = await GetManyAsync([linkCode], cancellationToken);
        return result.FirstOrDefault(a => a.Code == linkCode);
    }

    public async Task<IReadOnlyList<LinkAccess>> GetManyAsync(IEnumerable<string> linkCodes, CancellationToken cancellationToken = default)
    {
        List<string> codes = linkCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct()
            .ToList();

        if (codes.Count == 0)
        {
            return [];
        }

        if (codes.Count > MaxCodesPerRequest)
        {
            throw new ArgumentException($"Maximum {MaxCodesPerRequest} link codes allowed at once.", nameof(linkCodes));
        }

        string query = string.Join("&", codes.Select(c => "codes=" + Uri.EscapeDataString(c)));
        using HttpResponseMessage response = await httpClient.GetAsync($"api/idea/access?{query}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return [];
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<LinkAccess>>(cancellationToken) ?? [];
    }
}

public static class LinkAccessClientExtensions
{
    /// <summary>Registra o cliente apontando para <c>Services:IdeaApiUrl</c>, repassando o token do usuário.</summary>
    public static IServiceCollection AddLinkAccessClient(this IServiceCollection services)
    {
        services.AddHttpClient<ILinkAccessClient, LinkAccessClient>((provider, client) =>
            {
                IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
                string baseUrl = configuration["Services:IdeaApiUrl"]
                    ?? throw new InvalidOperationException("Services:IdeaApiUrl não configurado.");
                client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
                client.Timeout = TimeSpan.FromSeconds(15);
            })
            .ForwardUserToken();

        return services;
    }
}
