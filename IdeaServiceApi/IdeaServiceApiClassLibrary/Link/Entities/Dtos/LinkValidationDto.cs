using System.ComponentModel.DataAnnotations;
using IdeaApiClassLibrary.Link.Entities;

namespace IdeaApiClassLibrary.Link.Entities.Dtos
{
    public class LinkValidationDto
    {
        [Required(ErrorMessage = "Validation is required")]
        public LinkValidation Validation { get; init; }

        [MaxLength(2000, ErrorMessage = "Reason must have at most 2000 characters")]
        public string? Reason { get; init; }
    }
}
