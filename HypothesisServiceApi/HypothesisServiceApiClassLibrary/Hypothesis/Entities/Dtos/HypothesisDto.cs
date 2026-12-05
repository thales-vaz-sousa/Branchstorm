using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HypothesisServiceApi.Hypothesis.Entities.Dtos
{
    public class HypothesisDto
    {
        [JsonIgnore]
        public string? Code { get; set; }

        [Required(ErrorMessage = "LinkCode is required")]
        [MaxLength(64)]
        public required string LinkCode { get; init; }

        [Required(ErrorMessage = "Description is required")]
        [StringLength(2000, MinimumLength = 1, ErrorMessage = "Description must have between 1 and 2000 characters")]
        public required string Description { get; init; }

        [Required(ErrorMessage = "SuccessCriteria is required")]
        [StringLength(2000, MinimumLength = 1, ErrorMessage = "SuccessCriteria must have between 1 and 2000 characters")]
        public required string SuccessCriteria { get; init; }

        [MaxLength(50)]
        public string? Result { get; init; }
    }
}

