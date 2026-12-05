using Microsoft.Extensions.DependencyInjection;

namespace UserApiClassLibrary.Auth.Services
{
    public static class GoogleAuthServiceUtil
    {
        public static IServiceCollection UseGoogleAuthService(this IServiceCollection services)
        {
            services.AddTransient<IGoogleAuthService, GoogleAuthService>();
            return services;
        }
    }
}
