using VillaHub.Application.DTOs.Auth;
using VillaHub.Application.DTOs.Users;
using VillaHub.Application.Validators.Auth;
using VillaHub.Application.Validators.Users;
using Xunit;

namespace VillaHub.UnitTests;

public class ValidationRulesTests
{
    private static RegisterRequest ValidRegister() => new()
    {
        FullName = "John Doe",
        Email = "john@example.com",
        Password = "Str0ng!Pass",
        PhoneNumber = "+20 100 123 4567",
        Role = "Customer"
    };

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("user@domain")]
    [InlineData("user@domain.c")]
    [InlineData("user@@example.com")]
    [InlineData("user name@example.com")]
    [InlineData("")]
    public async Task Register_InvalidEmail_IsRejected(string email)
    {
        var request = ValidRegister();
        request.Email = email;

        var result = await new RegisterRequestValidator().ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Email));
    }

    [Fact]
    public async Task Register_ValidRequest_Passes()
    {
        var result = await new RegisterRequestValidator().ValidateAsync(ValidRegister());

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("Sh0rt!a", "Password must be at least 8 characters.")]
    [InlineData("lowercase1!", "Password must contain at least one uppercase letter.")]
    [InlineData("UPPERCASE1!", "Password must contain at least one lowercase letter.")]
    [InlineData("NoDigits!!Ab", "Password must contain at least one digit.")]
    [InlineData("NoSpecial1Ab", "Password must contain at least one special character.")]
    public async Task Register_WeakPassword_ShowsSpecificRuleMessage(string password, string expectedMessage)
    {
        var request = ValidRegister();
        request.Password = password;

        var result = await new RegisterRequestValidator().ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Password) && e.ErrorMessage == expectedMessage);
    }

    [Fact]
    public async Task ResetPassword_WeakPassword_UsesSamePolicy()
    {
        var validator = new ResetPasswordRequestValidator();
        var request = new ResetPasswordRequest
        {
            Email = "john@example.com",
            Code = "123456",
            NewPassword = "alllowercase1!"
        };

        var result = await validator.ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Password must contain at least one uppercase letter.");
    }

    [Fact]
    public async Task ResetPassword_StrongPasswordAndValidInput_Passes()
    {
        var result = await new ResetPasswordRequestValidator().ValidateAsync(new ResetPasswordRequest
        {
            Email = "john@example.com",
            Code = "123456",
            NewPassword = "N3w!Password"
        });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("Al")]
    [InlineData("John123")]
    [InlineData("John@Doe")]
    public async Task Register_InvalidFullName_IsRejected(string fullName)
    {
        var request = ValidRegister();
        request.FullName = fullName;

        var result = await new RegisterRequestValidator().ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.FullName));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("12")]
    [InlineData("+20-call-me")]
    [InlineData("1234567890123456789012345678901")]
    public async Task Register_InvalidPhone_IsRejected(string phone)
    {
        var request = ValidRegister();
        request.PhoneNumber = phone;

        var result = await new RegisterRequestValidator().ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.PhoneNumber));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Register_EmptyPhone_IsAllowed(string? phone)
    {
        var request = ValidRegister();
        request.PhoneNumber = phone;

        var result = await new RegisterRequestValidator().ValidateAsync(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task UpdateProfile_InvalidPhoneAndName_IsRejected()
    {
        var result = await new UpdateProfileRequestValidator().ValidateAsync(new UpdateProfileRequest
        {
            FullName = "A1",
            PhoneNumber = "abc"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProfileRequest.FullName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProfileRequest.PhoneNumber));
    }
}
