using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TeamApiClassLibrary.Team.Entities.Dtos
{
    public class TeamDto
    {
        [JsonIgnore]
        public string? Code { get; set; }

        [Required(ErrorMessage = "Name is required")]
        public string Name { get; init; }

        // Opcional: o frontend não envia descrição. Grava "" porque a coluna é NOT NULL.
        private readonly string description = string.Empty;

        public string? Description
        {
            get => description;
            init => description = value ?? string.Empty;
        }

        [Required(ErrorMessage = "Members collection is required")]
        public IEnumerable<TeamMember> Members { get; init; }
    }
}
