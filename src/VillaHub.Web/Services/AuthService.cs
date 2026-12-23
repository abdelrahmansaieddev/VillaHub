using Microsoft.Extensions.Options;
using VillaHub.Web.Configuration;
using VillaHub.Web.Models.Api;

namespace VillaHub.Web.Services;

public class AuthService : BaseService
{
    public AuthService(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ApiSettings> apiSettings)
        : base(httpClientFactory, httpContextAccessor, apiSettings)
    {
    }

    public Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        PostAnonymousAsync<AuthResponse>("/api/auth/login", request, cancellationToken);

    public Task<ApiResponse<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default) =>
        PostAnonymousAsync<RegisterResponse>("/api/auth/register", request, cancellationToken);

    public Task<ApiResponse<string>> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken cancellationToken = default) =>
        PostAnonymousAsync<string>("/api/auth/verify-otp", request, cancellationToken);

    public Task<ApiResponse<string>> ResendOtpAsync(ResendOtpRequest request, CancellationToken cancellationToken = default) =>
        PostAnonymousAsync<string>("/api/auth/resend-otp", request, cancellationToken);

    public Task<ApiResponse<string>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        PostAnonymousAsync<string>("/api/auth/forgot-password", request, cancellationToken);

    public Task<ApiResponse<string>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        PostAnonymousAsync<string>("/api/auth/reset-password", request, cancellationToken);

    public async Task<ApiResponse<string>> LogoutAsync(CancellationToken cancellationToken = default)
    {
        var refreshToken = GetSessionValue(SessionKeys.RefreshToken);
        ApiResponse<string> response;

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            response = new ApiResponse<string> { Success = true, Message = "Logged out successfully." };
        }
        else
        {
            response = await PostAnonymousAsync<string>(
                "/api/auth/logout",
                new LogoutRequest { RefreshToken = refreshToken },
                cancellationToken);
        }

        ClearAuthSession();
        return response;
    }

    public void StoreAuth(AuthResponse auth) => StoreAuthSession(auth);
}
