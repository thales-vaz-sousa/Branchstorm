using System.ComponentModel.DataAnnotations;

namespace UserApiClassLibrary.Auth.Entities.Dtos
{
    /// <summary>ID token (JWT) devolvido pelo Google Identity Services no navegador.</summary>
    public record GoogleLoginDto
    {
        [Required(ErrorMessage = "credential is required")]
        public string Credential { get; init; } = string.Empty;
    }
}
