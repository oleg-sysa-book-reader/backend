using System.ComponentModel.DataAnnotations;

namespace BookReader.API.Models.Requests
{
    public record RegisterRequest(
    [Required]
    [EmailAddress]
    string Email,
    [Required]
    [MinLength(8)]
    string Password,
    [Required]
    [MaxLength(100)]
    string Name,
    [Required]
    [RegularExpression("^[a-z]{2}$")]
    string PrimaryLanguage,
    [Required]
    [RegularExpression("^[a-z]{2}$")]
    string LearningLanguage);
}
