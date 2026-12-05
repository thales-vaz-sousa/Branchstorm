using UserApiClassLibrary.User.Entities.Results;

namespace UserApiClassLibrary.Auth.Entities.Results
{
    /// <summary>
    /// Resposta do login: o usuário e o token de sessão do Branchstorm.
    /// O frontend manda o token em <c>Authorization: Bearer</c> em toda requisição.
    /// </summary>
    public record AuthSessionResult
    {
        public required UserResult User { get; init; }
        public required string AccessToken { get; init; }
        public string TokenType { get; init; } = "Bearer";
        public required DateTimeOffset ExpiresAt { get; init; }
    }
}
