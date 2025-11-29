using ElectEngine.Application.DTOs.Auth;

namespace ElectEngine.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<bool> VerifyTwoFactorCodeAsync(string email, string code);
    Task<string> GenerateTwoFactorSecretAsync(string email);
    Task<bool> EnableTwoFactorAsync(string email, string code);
    Task<bool> DisableTwoFactorAsync(string email);
}
