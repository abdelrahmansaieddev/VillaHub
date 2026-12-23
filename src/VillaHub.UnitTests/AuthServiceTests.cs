using Moq;
using VillaHub.Application.Common;
using VillaHub.Application.Common.Email;
using VillaHub.Application.DTOs.Auth;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Services;
using VillaHub.Application.Validators.Auth;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;
using Xunit;

namespace VillaHub.UnitTests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<IOtpCodeRepository> _otpCodes = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<ITokenHasher> _tokenHasher = new();
    private readonly Mock<IJwtTokenService> _jwtTokenService = new();
    private readonly Mock<IEmailService> _emailService = new();

    public AuthServiceTests()
    {
        _tokenHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns<string>(value => "H:" + value);
        _unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _jwtTokenService
            .Setup(j => j.GenerateAccessToken(It.IsAny<User>()))
            .Returns(new AccessTokenResult { Token = "access-token", ExpiresAtUtc = DateTime.UtcNow.AddMinutes(15) });
        _emailService
            .Setup(e => e.SendEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmailSendResult.Success());
    }

    private AuthService CreateService() => new(
        _users.Object,
        _refreshTokens.Object,
        _otpCodes.Object,
        _unitOfWork.Object,
        _passwordHasher.Object,
        _tokenHasher.Object,
        _jwtTokenService.Object,
        _emailService.Object,
        new RegisterRequestValidator(),
        new VerifyOtpRequestValidator(),
        new ResendOtpRequestValidator(),
        new LoginRequestValidator(),
        new RefreshTokenRequestValidator(),
        new LogoutRequestValidator(),
        new ForgotPasswordRequestValidator(),
        new ResetPasswordRequestValidator());

    private static User NewUser() => new()
    {
        Id = Guid.NewGuid(),
        FullName = "Test User",
        Email = "user@test.local",
        PasswordHash = "hashed-password",
        Role = UserRole.Customer,
        IsBlocked = false
    };

    private void SetupUserAndOtp(User user, OtpCode otp)
    {
        _users
            .Setup(u => u.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _otpCodes
            .Setup(o => o.GetLatestActiveAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(otp);
    }

    [Fact]
    public async Task VerifyOtpAsync_ExpiredOtp_ReturnsValidationErrorAndMarksUsed()
    {
        var user = NewUser();
        var otp = new OtpCode
        {
            UserId = user.Id,
            CodeHash = "H:123456",
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1),
            AttemptCount = 0,
            IsUsed = false
        };
        SetupUserAndOtp(user, otp);

        var result = await CreateService().VerifyOtpAsync(new VerifyOtpRequest { Email = user.Email, Code = "123456" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        Assert.True(otp.IsUsed);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyOtpAsync_MaxAttemptsAlreadyReached_ReturnsValidationErrorAndMarksUsed()
    {
        var user = NewUser();
        var otp = new OtpCode
        {
            UserId = user.Id,
            CodeHash = "H:123456",
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            AttemptCount = 5,
            IsUsed = false
        };
        SetupUserAndOtp(user, otp);

        var result = await CreateService().VerifyOtpAsync(new VerifyOtpRequest { Email = user.Email, Code = "123456" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        Assert.True(otp.IsUsed);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyOtpAsync_WrongCodeOnFifthAttempt_LocksOtp()
    {
        var user = NewUser();
        var otp = new OtpCode
        {
            UserId = user.Id,
            CodeHash = "H:123456",
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            AttemptCount = 4,
            IsUsed = false
        };
        SetupUserAndOtp(user, otp);

        var result = await CreateService().VerifyOtpAsync(new VerifyOtpRequest { Email = user.Email, Code = "000000" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        Assert.Equal(5, otp.AttemptCount);
        Assert.True(otp.IsUsed);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyOtpAsync_WrongCodeIncrementsAttempts()
    {
        var user = NewUser();
        var otp = new OtpCode
        {
            UserId = user.Id,
            CodeHash = "H:123456",
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            AttemptCount = 0,
            IsUsed = false
        };
        SetupUserAndOtp(user, otp);

        var result = await CreateService().VerifyOtpAsync(new VerifyOtpRequest { Email = user.Email, Code = "000000" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        Assert.Equal(1, otp.AttemptCount);
        Assert.False(otp.IsUsed);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyOtpAsync_ValidCode_MarksOtpUsed()
    {
        var user = NewUser();
        var otp = new OtpCode
        {
            UserId = user.Id,
            CodeHash = "H:123456",
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            AttemptCount = 0,
            IsUsed = false
        };
        SetupUserAndOtp(user, otp);

        var result = await CreateService().VerifyOtpAsync(new VerifyOtpRequest { Email = user.Email, Code = "123456" });

        Assert.True(result.IsSuccess);
        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.True(otp.IsUsed);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_EmailNotConfiguredInDevelopment_ReturnsDevHintWithCode()
    {
        User? addedUser = null;
        string? capturedPlainText = null;
        _users
            .Setup(u => u.EmailExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _users
            .Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => addedUser = user)
            .Returns(Task.CompletedTask);
        _passwordHasher
            .Setup(h => h.Hash(It.IsAny<string>()))
            .Returns("hashed");
        _emailService
            .Setup(e => e.SendEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string, CancellationToken>((_, _, _, plain, _) => capturedPlainText = plain)
            .ReturnsAsync(EmailSendResult.DevelopmentFallback());

        var result = await CreateService().RegisterAsync(new RegisterRequest
        {
            FullName = "Test User",
            Email = "newuser@example.com",
            Password = "Str0ng!Pass",
            PhoneNumber = "+20 100 123 4567",
            Role = "Customer"
        });

        Assert.True(result.IsSuccess);
        Assert.NotNull(addedUser);
        Assert.NotNull(result.Data!.DevelopmentHint);
        var match = System.Text.RegularExpressions.Regex.Match(result.Data.DevelopmentHint!, @"\b\d{6}\b");
        Assert.True(match.Success);
        Assert.Contains(match.Value, capturedPlainText!);
        Assert.Contains("development", result.Data.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RegisterAsync_EmailSent_DoesNotExposeDevelopmentHint()
    {
        _users
            .Setup(u => u.EmailExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _users
            .Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _passwordHasher
            .Setup(h => h.Hash(It.IsAny<string>()))
            .Returns("hashed");

        var result = await CreateService().RegisterAsync(new RegisterRequest
        {
            FullName = "Test User",
            Email = "newuser@example.com",
            Password = "Str0ng!Pass",
            Role = "Owner"
        });

        Assert.True(result.IsSuccess);
        Assert.Null(result.Data!.DevelopmentHint);
        Assert.Contains("sent to your email", result.Data.Message);
    }

    [Fact]
    public async Task LoginAsync_UnverifiedEmail_ReturnsNotVerifiedError()
    {
        var user = NewUser();
        _users
            .Setup(u => u.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.Verify("Password1!", user.PasswordHash))
            .Returns(true);
        _otpCodes
            .Setup(o => o.HasVerifiedOtpAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await CreateService().LoginAsync(new LoginRequest
        {
            Email = user.Email,
            Password = "Password1!"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Unauthorized, result.Status);
        Assert.Contains("not verified", result.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_RotatesTokenAndRevokesOld()
    {
        var user = NewUser();
        var existing = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            TokenHash = "H:old-refresh",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            RevokedAt = null,
            ReplacedByTokenHash = null
        };

        _refreshTokens
            .Setup(r => r.GetByTokenHashAsync("H:old-refresh", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        RefreshToken? added = null;
        _refreshTokens
            .Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((token, _) => added = token)
            .Returns(Task.CompletedTask);

        var result = await CreateService().RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "old-refresh" });

        Assert.True(result.IsSuccess);
        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal("access-token", result.Data!.AccessToken);
        Assert.NotEqual("old-refresh", result.Data.RefreshToken);
        Assert.NotNull(existing.RevokedAt);
        Assert.NotNull(existing.ReplacedByTokenHash);
        Assert.NotNull(added);
        Assert.Equal(existing.UserId, added!.UserId);
        Assert.Equal("H:" + result.Data.RefreshToken, added.TokenHash);
        Assert.Equal(existing.ReplacedByTokenHash, added.TokenHash);
        Assert.True(added.ExpiresAt > DateTime.UtcNow.AddDays(6));
        _refreshTokens.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_RevokedToken_ReturnsUnauthorizedAndDoesNotRotate()
    {
        var user = NewUser();
        var existing = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            TokenHash = "H:old-refresh",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            RevokedAt = DateTime.UtcNow.AddMinutes(-5)
        };

        _refreshTokens
            .Setup(r => r.GetByTokenHashAsync("H:old-refresh", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var result = await CreateService().RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "old-refresh" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Unauthorized, result.Status);
        _refreshTokens.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_ExpiredToken_ReturnsUnauthorized()
    {
        var user = NewUser();
        var existing = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            TokenHash = "H:old-refresh",
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1),
            RevokedAt = null
        };

        _refreshTokens
            .Setup(r => r.GetByTokenHashAsync("H:old-refresh", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var result = await CreateService().RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "old-refresh" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Unauthorized, result.Status);
        _refreshTokens.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_BlockedUser_ReturnsForbidden()
    {
        var user = NewUser();
        user.IsBlocked = true;
        var existing = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            TokenHash = "H:old-refresh",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            RevokedAt = null
        };

        _refreshTokens
            .Setup(r => r.GetByTokenHashAsync("H:old-refresh", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var result = await CreateService().RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "old-refresh" });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        _refreshTokens.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
