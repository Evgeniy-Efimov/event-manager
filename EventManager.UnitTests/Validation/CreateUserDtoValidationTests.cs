using EventManager.Application.Models.DTO.Users;

namespace EventManager.UnitTests.Validation;

[Collection("UserDtoValidation")]
public class CreateUserDtoValidationTests : ValidationTestBase
{
    public static IEnumerable<object?[]> Validate_Login_ReturnsExpected_TestData() =>
    [
        [null, new string[] { "The Login field is required." }],
        ["", new string[] { "The Login field is required." }],
        [new string('A', 51), new string[] { "The field Login must be a string with a minimum length of 3 and a maximum length of 50." }],
        ["AA", new string[] { "The field Login must be a string with a minimum length of 3 and a maximum length of 50." }],
        ["AAA", Array.Empty<string>()]
    ];

    [Theory]
    [MemberData(nameof(Validate_Login_ReturnsExpected_TestData))]
    public void Validate_Login_ReturnsExpected(string? login, string[] expectedErrors)
    {
        // Arrange
        var userDto = new CreateUserDto
        {
            Login = login!,
            Password = "TestPassword123!"
        };

        // Act
        var validationResults = Validate(userDto);

        // Assert
        AssertValidationResults(expectedErrors, validationResults);
    }

    public static IEnumerable<object?[]> Validate_Password_ReturnsExpected_TestData() =>
    [
        [null, new string[] { "The Password field is required." }],
        ["", new string[] { "The Password field is required." }],
        [new string('A', 51), new string[] { "The field Password must be a string with a minimum length of 10 and a maximum length of 50." }],
        [new string('A', 9), new string[] { "The field Password must be a string with a minimum length of 10 and a maximum length of 50." }],
        ["Password1!", Array.Empty<string>()],
        ["password1!", new string[] { "Password must contain at least one uppercase letter" }],
        ["PASSWORD1!", new string[] { "Password must contain at least one lowercase letter" }],
        ["Passwordd!", new string[] { "Password must contain at least one digit" }],
        ["Password12", new string[] { "Password must contain at least one special character" }]
    ];

    [Theory]
    [MemberData(nameof(Validate_Password_ReturnsExpected_TestData))]
    public void Validate_Password_ReturnsExpected(string? password, string[] expectedErrors)
    {
        // Arrange
        var userDto = new CreateUserDto
        {
            Login = "user",
            Password = password!
        };

        // Act
        var validationResults = Validate(userDto);

        // Assert
        AssertValidationResults(expectedErrors, validationResults);
    }
}
