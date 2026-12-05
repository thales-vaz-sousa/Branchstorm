namespace UserApiClassLibrary.Auth.Services
{
    /// <summary>Token do Google inválido, expirado, de outro client ID ou com e-mail não verificado.</summary>
    public class GoogleAuthInvalidTokenException(string message) : Exception(message);

    /// <summary>Login com Google não configurado no servidor (falta Google__ClientId).</summary>
    public class GoogleAuthNotConfiguredException()
        : Exception("Google login is not configured on the server (Google:ClientId is empty).");
}
