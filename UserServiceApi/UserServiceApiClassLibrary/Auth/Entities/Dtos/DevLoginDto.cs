using System.ComponentModel.DataAnnotations;

namespace UserApiClassLibrary.Auth.Entities.Dtos
{
    /// <summary>Login de desenvolvimento (só com Auth:AllowDevLogin em Development).</summary>
    public record DevLoginDto
    {
        [Required(ErrorMessage = "code is required")]
        [MaxLength(64)]
        public string Code { get; init; } = string.Empty;
    }
}
