using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TeamApiClassLibrary.Team.Entities.Dtos
{
    public class TeamDto
    {
        [JsonIgnore]
        public string? Code { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [StringLength(120, MinimumLength = 1, ErrorMessage = "Name must have between 1 and 120 characters")]
        public string Name { get; init; }

        // Opcional: o frontend não envia descrição. Grava "" porque a coluna é NOT NULL.
        private readonly string description = string.Empty;

        [MaxLength(2000, ErrorMessage = "Description must have at most 2000 characters")]
        public string? Description
        {
            get => description;
            init => description = value ?? string.Empty;
        }

        [Required(ErrorMessage = "Members collection is required")]
        [MaxLength(100, ErrorMessage = "max 100 members per team")]
        public IEnumerable<TeamMember> Members { get; init; }
    }
}
