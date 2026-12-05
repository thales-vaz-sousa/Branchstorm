using System.ComponentModel.DataAnnotations;

namespace UserApiClassLibrary.User.Entities.Queries
{
    public record FindUsersQuery
    {
        [MaxLength(64)]
        public string? Code { get; init; }

        [MaxLength(120)]
        public string? Name { get; init; }

        [MaxLength(254)]
        public string? Email { get; init; }

        [MaxLength(100, ErrorMessage = "max 100 codes per query")]
        public string[]? Codes { get; init; }
    }
}
