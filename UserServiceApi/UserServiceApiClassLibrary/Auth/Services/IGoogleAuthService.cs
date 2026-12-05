using UserApiClassLibrary.Auth.Entities.Dtos;
using UserApiClassLibrary.User.Entities.Results;

namespace UserApiClassLibrary.Auth.Services
{
    public interface IGoogleAuthService
    {
        /// <summary>
        /// Valida o ID token do Google e devolve o usuário com o mesmo e-mail,
        /// criando-o na primeira vez que a pessoa entra.
        /// </summary>
        Task<UserResult> SignInAsync(GoogleLoginDto dto);
    }
}
