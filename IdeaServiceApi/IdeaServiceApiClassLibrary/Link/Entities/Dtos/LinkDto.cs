using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IdeaApiClassLibrary.Link.Entities;

namespace IdeaApiClassLibrary.Link.Entities.Dtos
{
    public class LinkDto
    {
        [JsonIgnore]
        public string? Code { get; set; }

        [MaxLength(64)]
        public string? FatherCode { get; init; }

        [Required(ErrorMessage = "Type is required")]
        public LinkType Type { get; init; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must have between 1 and 200 characters")]
        public string Title { get; init; }

        [MaxLength(20000, ErrorMessage = "Description must have at most 20000 characters")]
        public string? Description { get; init; }

        /// <summary>Preenchido pelo servidor com o usuário do token; o valor do JSON é ignorado.</summary>
        public string? AutorCode { get; set; }

        /// <summary>Equipe da árvore. Nos filhos, o servidor copia a equipe da raiz.</summary>
        [MaxLength(64)]
        public string? TeamCode { get; set; }

        [MaxLength(2000, ErrorMessage = "Reason must have at most 2000 characters")]
        public string? Reason { get; init; }
    }
}
