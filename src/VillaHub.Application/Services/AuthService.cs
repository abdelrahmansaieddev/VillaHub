using System.Security.Cryptography;
using FluentValidation;
using VillaHub.Application.Common;
using VillaHub.Application.Common.Email;
using VillaHub.Application.DTOs.Auth;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Mappings;
using VillaHub.Application.Validators.Auth;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;

namespace VillaHub.Application.Services;

public class AuthService : IAuthService
{
    private const int OtpLifetimeMinutes = 10;
    private const int MaxOtpAttempts = 5;
    private const int RefreshTokenLifetimeDays = 7;

    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IOtpCodeRepository _otpCodes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenHasher _tokenHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEmailService _emailService;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<VerifyOtpRequest> _verifyOtpValidator;
    private readonly IValidator<ResendOtpRequest> _resendOtpValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<RefreshTokenRequest> _refreshTokenValidator;
    private readonly IValidator<LogoutRequest> _logoutValidator;
    private readonly IValidator<ForgotPasswordRequest> _forgotPasswordValidator;
    private readonly IValidator<ResetPasswordRequest> _resetPasswordValidator;

    public AuthService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IOtpCodeRepository otpCodes,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ITokenHasher tokenHasher,
        IJwtTokenService jwtTokenService,
        IEmailService emailService,
        IValidator<RegisterRequest> registerValidator,
        IValidator<VerifyOtpRequest> verifyOtpValidator,
        IValidator<ResendOtpRequest> resendOtpValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<RefreshTokenRequest> refreshTokenValidator,
        IValidator<LogoutRequest> logoutValidator,
        IValidator<ForgotPasswordRequest> forgotPasswordValidator,
        IValidator<ResetPasswordRequest> resetPasswordValidator)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _otpCodes = otpCodes;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _tokenHasher = tokenHasher;
        _jwtTokenService = jwtTokenService;
        _emailService = emailService;
        _registerValidator = registerValidator;
        _verifyOtpValidator = verifyOtpValidator;
        _resendOtpValidator = resendOtpValidator;
        _loginValidator = loginValidator;
        _refreshTokenValidator = refreshTokenValidator;
        _logoutValidator = logoutValidator;
        _forgotPasswordValidator = forgotPasswordValidator;
        _resetPasswordValidator = resetPasswordValidator;
    }

    public async Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<RegisterResponse>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var email = NormalizeEmail(request.Email);
        if (await _users.EmailExistsAsync(email, cancellationToken))
        {
            return Result<RegisterResponse>.Failure(ResultStatus.Conflict, "Email is already registered.");
        }

        var role = Enum.Parse<UserRole>(request.Role, ignoreCase: true);
        if (role is not (UserRole.Customer or UserRole.Owner))
        {
            return Result<RegisterResponse>.Failure(ResultStatus.ValidationError, "Public registration allows Customer or Owner only.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            Role = role,
            IsBlocked = false
        };

        await _users.AddAsync(user, cancellationToken);
        var otpCode = await IssueOtpAsync(user.Id, "Verify your VillaHub email", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var template = EmailTemplates.VerifyOtp(user.FullName, otpCode, OtpLifetimeMinutes);
        var emailResult = await _emailService.SendEmailAsync(
            user.Email,
            template.Subject,
            template.HtmlBody,
            template.PlainTextBody,
            cancellationToken);

        var message = emailResult.Sent
            ? "Registration successful. Please verify the OTP sent to your email."
            : emailResult.UsedDevelopmentFallback
                ? "Registration successful. In development the email was not sent; use the code shown below."
                : "Registration successful, but we could not send the verification email. Please try resend OTP later.";

        return Result<RegisterResponse>.Success(new RegisterResponse
        {
            UserId = user.Id,
            Email = user.Email,
            Message = message,
            DevelopmentHint = emailResult.UsedDevelopmentFallback
                ? $"Development mode: email not sent. Your verification code is {otpCode}."
                : null
        }, "Registration successful.");
    }

    public async Task<Result<string>> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _verifyOtpValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<string>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var user = await _users.GetByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            return Result<string>.Failure(ResultStatus.NotFound, "User not found.");
        }

        var otp = await _otpCodes.GetLatestActiveAsync(user.Id, cancellationToken);
        var now = DateTime.UtcNow;
        if (otp is null || otp.ExpiresAt <= now)
        {
            if (otp is not null)
            {
                otp.IsUsed = true;
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return Result<string>.Failure(ResultStatus.ValidationError, "OTP is expired or not found. Please request a new one.");
        }

        if (otp.AttemptCount >= MaxOtpAttempts)
        {
            otp.IsUsed = true;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<string>.Failure(ResultStatus.ValidationError, "Too many failed OTP attempts. Please request a new OTP.");
        }

        if (!string.Equals(otp.CodeHash, _tokenHasher.Hash(request.Code), StringComparison.Ordinal))
        {
            otp.AttemptCount++;
            if (otp.AttemptCount >= MaxOtpAttempts)
            {
                otp.IsUsed = true;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<string>.Failure(ResultStatus.ValidationError, "Invalid OTP.");
        }

        otp.IsUsed = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<string>.Success("Email verified successfully.", "Email verified successfully.");
    }

    public async Task<Result<string>> ResendOtpAsync(ResendOtpRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _resendOtpValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<string>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var user = await _users.GetByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            return Result<string>.Failure(ResultStatus.NotFound, "User not found.");
        }

        if (await _otpCodes.HasVerifiedOtpAsync(user.Id, cancellationToken))
        {
            return Result<string>.Failure(ResultStatus.ValidationError, "Email is already verified.");
        }

        var otpCode = await IssueOtpAsync(user.Id, "Verify your VillaHub email", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var template = EmailTemplates.VerifyOtp(user.FullName, otpCode, OtpLifetimeMinutes);
        var emailResult = await _emailService.SendEmailAsync(
            user.Email,
            template.Subject,
            template.HtmlBody,
            template.PlainTextBody,
            cancellationToken);

        if (!emailResult.Sent && !emailResult.UsedDevelopmentFallback)
        {
            return Result<string>.Failure(ResultStatus.ValidationError, "Could not send the verification email right now. Please try again later.");
        }

        var message = emailResult.UsedDevelopmentFallback
            ? $"A new OTP has been sent to your email. Development code: {otpCode}"
            : "A new OTP has been sent to your email.";
        return Result<string>.Success(message, emailResult.UsedDevelopmentFallback ? "OTP sent (development mode)." : "OTP sent.");
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _loginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AuthResponse>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var user = await _users.GetByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Result<AuthResponse>.Failure(ResultStatus.Unauthorized, "Invalid email or password.");
        }

        if (user.IsBlocked)
        {
            return Result<AuthResponse>.Failure(ResultStatus.Forbidden, "Account is blocked.");
        }

        if (user.Role != UserRole.Admin && !await _otpCodes.HasVerifiedOtpAsync(user.Id, cancellationToken))
        {
            return Result<AuthResponse>.Failure(ResultStatus.Unauthorized, "Email is not verified. Please verify the OTP first.");
        }

        return Result<AuthResponse>.Success(await CreateAuthResponseAsync(user, cancellationToken), "Login successful.");
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _refreshTokenValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AuthResponse>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var tokenHash = _tokenHasher.Hash(request.RefreshToken);
        var existing = await _refreshTokens.GetByTokenHashAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            return Result<AuthResponse>.Failure(ResultStatus.Unauthorized, "Invalid refresh token.");
        }

        if (existing.RevokedAt is not null)
        {
            return Result<AuthResponse>.Failure(ResultStatus.Unauthorized, "Refresh token has been revoked.");
        }

        var now = DateTime.UtcNow;
        if (existing.ExpiresAt <= now)
        {
            return Result<AuthResponse>.Failure(ResultStatus.Unauthorized, "Refresh token has expired.");
        }

        if (existing.User.IsBlocked)
        {
            return Result<AuthResponse>.Failure(ResultStatus.Forbidden, "Account is blocked.");
        }

        var newRawToken = GenerateRefreshToken();
        var newHash = _tokenHasher.Hash(newRawToken);
        existing.RevokedAt = now;
        existing.ReplacedByTokenHash = newHash;

        await _refreshTokens.AddAsync(new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = newHash,
            ExpiresAt = now.AddDays(RefreshTokenLifetimeDays)
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = _jwtTokenService.GenerateAccessToken(existing.User);
        return Result<AuthResponse>.Success(new AuthResponse
        {
            AccessToken = accessToken.Token,
            RefreshToken = newRawToken,
            ExpiresAtUtc = accessToken.ExpiresAtUtc,
            User = existing.User.ToDto()
        }, "Token refreshed successfully.");
    }

    public async Task<Result<string>> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _logoutValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<string>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var tokenHash = _tokenHasher.Hash(request.RefreshToken);
        var existing = await _refreshTokens.GetByTokenHashAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            return Result<string>.Failure(ResultStatus.NotFound, "Refresh token not found.");
        }

        existing.RevokedAt ??= DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<string>.Success("Logged out successfully.", "Logged out successfully.");
    }

    public async Task<Result<string>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _forgotPasswordValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<string>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var user = await _users.GetByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            return Result<string>.Failure(ResultStatus.NotFound, "User not found.");
        }

        if (user.IsBlocked)
        {
            return Result<string>.Failure(ResultStatus.Forbidden, "Account is blocked.");
        }

        var otpCode = await IssueOtpAsync(user.Id, "Reset your VillaHub password", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var template = EmailTemplates.ResetPassword(user.FullName, otpCode, OtpLifetimeMinutes);
        var emailResult = await _emailService.SendEmailAsync(
            user.Email,
            template.Subject,
            template.HtmlBody,
            template.PlainTextBody,
            cancellationToken);

        if (!emailResult.Sent && !emailResult.UsedDevelopmentFallback)
        {
            return Result<string>.Failure(ResultStatus.ValidationError, "Could not send the password reset email right now. Please try again later.");
        }

        var message = emailResult.UsedDevelopmentFallback
            ? $"Password reset OTP has been sent to your email. Development code: {otpCode}"
            : "Password reset OTP has been sent to your email.";
        return Result<string>.Success(message, emailResult.UsedDevelopmentFallback ? "OTP sent (development mode)." : "OTP sent.");
    }

    public async Task<Result<string>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _resetPasswordValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<string>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var user = await _users.GetByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            return Result<string>.Failure(ResultStatus.NotFound, "User not found.");
        }

        var otp = await _otpCodes.GetLatestActiveAsync(user.Id, cancellationToken);
        var now = DateTime.UtcNow;
        if (otp is null || otp.ExpiresAt <= now)
        {
            if (otp is not null)
            {
                otp.IsUsed = true;
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return Result<string>.Failure(ResultStatus.ValidationError, "OTP is expired or not found. Please request a new one.");
        }

        if (otp.AttemptCount >= MaxOtpAttempts)
        {
            otp.IsUsed = true;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<string>.Failure(ResultStatus.ValidationError, "Too many failed OTP attempts. Please request a new OTP.");
        }

        if (!string.Equals(otp.CodeHash, _tokenHasher.Hash(request.Code), StringComparison.Ordinal))
        {
            otp.AttemptCount++;
            if (otp.AttemptCount >= MaxOtpAttempts)
            {
                otp.IsUsed = true;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<string>.Failure(ResultStatus.ValidationError, "Invalid OTP.");
        }

        otp.IsUsed = true;
        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        await _refreshTokens.RevokeAllForUserAsync(user.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<string>.Success("Password reset successfully.", "Password reset successfully.");
    }

    private async Task<AuthResponse> CreateAuthResponseAsync(User user, CancellationToken cancellationToken)
    {
        var accessToken = _jwtTokenService.GenerateAccessToken(user);
        var rawRefreshToken = GenerateRefreshToken();

        await _refreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenHasher.Hash(rawRefreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(RefreshTokenLifetimeDays)
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponse
        {
            AccessToken = accessToken.Token,
            RefreshToken = rawRefreshToken,
            ExpiresAtUtc = accessToken.ExpiresAtUtc,
            User = user.ToDto()
        };
    }

    private async Task<string> IssueOtpAsync(Guid userId, string subject, CancellationToken cancellationToken)
    {
        await _otpCodes.InvalidateActiveAsync(userId, cancellationToken);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        await _otpCodes.AddAsync(new OtpCode
        {
            UserId = userId,
            CodeHash = _tokenHasher.Hash(code),
            ExpiresAt = DateTime.UtcNow.AddMinutes(OtpLifetimeMinutes),
            AttemptCount = 0,
            IsUsed = false
        }, cancellationToken);

        return code;
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
