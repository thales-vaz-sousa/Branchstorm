using IdeaApiClassLibrary.Link.Security;
using Microsoft.Extensions.DependencyInjection;

namespace IdeaApiClassLibrary.Link.Services
{
    public static class LinkServiceUtil
    {
        public static IServiceCollection UseLinkService(this IServiceCollection services)
        {
            services.AddTransient<ILinkService, LinkService>();
            services.AddTransient<ILinkAuthorizer, LinkAuthorizer>();
            services.UseTeamMembershipClient();
            return services;
        }
    }
}
