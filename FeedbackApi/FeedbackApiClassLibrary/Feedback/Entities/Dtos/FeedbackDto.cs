using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FeedbackApiClassLibrary.Feedback.Entities.Dtos;

public class FeedbackDto
{
    [JsonIgnore]
    public string? Code { get; set; }

    [Required(ErrorMessage = "LinkCode is required")]
    [MaxLength(64)]
    public string LinkCode { get; init; } = string.Empty;

    /// <summary>Preenchido pelo servidor com o usuário do token; o valor do JSON é ignorado.</summary>
    [JsonIgnore]
    public string AutorCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Text is required")]
    [StringLength(5000, MinimumLength = 1, ErrorMessage = "Text must have between 1 and 5000 characters")]
    public string Text { get; init; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public decimal Rating { get; init; }
}
