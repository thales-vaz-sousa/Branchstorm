using System.Net;
using System.Net.Http.Json;
using BranchstormDomain.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IdeaApiClassLibrary.Link.Security
{
    /// <summary>Papel do usuário do token numa equipe, perguntado ao serviço de Equipes.</summary>
    public interface ITeamMembershipClient
    {
        /// <summary>Papel (Admin, Owner, Collaborator, Evaluator) ou null se não for membro.</summary>
        Task<string?> GetRoleAsync(string teamCode, string userCode, CancellationToken cancellationToken = default);
    }

    public sealed class TeamMembershipClient(HttpClient httpClient) : ITeamMembershipClient
    {
        private sealed record TeamMemberResponse(string? UserCode, string? Role);
        private sealed record TeamResponse(IEnumerable<TeamMemberResponse>? Members);

        public async Task<string?> GetRoleAsync(string teamCode, string userCode, CancellationToken cancellationToken = default)
        {
            // O token do usuário vai junto (ForwardUserToken): o serviço de Equipes responde 404
            // se ele não for membro. Ninguém confia na palavra do serviço de Ideias.
            using HttpResponseMessage response = await httpClient.GetAsync(
                $"api/team/{Uri.EscapeDataString(teamCode)}", cancellationToken);

            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            TeamResponse? team = await response.Content.ReadFromJsonAsync<TeamResponse>(cancellationToken);
            return team?.Members?.FirstOrDefault(m => m.UserCode == userCode)?.Role;
        }
    }

    public static class TeamMembershipClientUtil
    {
        public static IServiceCollection UseTeamMembershipClient(this IServiceCollection services)
        {
            services.AddHttpClient<ITeamMembershipClient, TeamMembershipClient>((provider, client) =>
                {
                    IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
                    string baseUrl = configuration["Services:TeamApiUrl"]
                        ?? throw new InvalidOperationException("Services:TeamApiUrl não configurado.");
                    client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
                    client.Timeout = TimeSpan.FromSeconds(15);
                })
                .ForwardUserToken();

            return services;
        }
    }
}
