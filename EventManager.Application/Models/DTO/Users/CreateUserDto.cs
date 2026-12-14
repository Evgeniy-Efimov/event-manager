using EventManager.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace EventManager.Application.Models.DTO.Users;

public class CreateUserDto : IValidatableObject
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public required string Login { get; init; }

    public UserRole? Role { get; init; }

    [Required]
    [StringLength(50, MinimumLength = 10)]
    public required string Password { get; init; }

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Password.Any(char.IsUpper))
        {
            yield return new ValidationResult(
                "Password must contain at least one uppercase letter",
                [nameof(Password)]);
        }

        if (!Password.Any(char.IsLower))
        {
            yield return new ValidationResult(
                "Password must contain at least one lowercase letter",
                [nameof(Password)]);
        }

        if (!Password.Any(char.IsDigit))
        {
            yield return new ValidationResult(
                "Password must contain at least one digit",
                [nameof(Password)]);
        }

        if (!Password.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            yield return new ValidationResult(
                "Password must contain at least one special character",
                [nameof(Password)]);
        }
    }
}
