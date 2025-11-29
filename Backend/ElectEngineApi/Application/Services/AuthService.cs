using ElectEngine.Application.DTOs.Auth;
using ElectEngine.Application.Interfaces;
using ElectEngine.Domain.Entities;
using ElectEngine.Domain.Interfaces;

namespace ElectEngine.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IOTPService _otpService;

    public AuthService(
        IUserRepository userRepository,
        IJwtTokenService jwtTokenService,
        IOTPService otpService)
    {
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
        _otpService = otpService;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid credentials");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("Account is disabled");
        }

        if (user.TwoFactorEnabled)
        {
            return new AuthResponse
            {
                RequiresTwoFactor = true,
                TwoFactorCode = await _otpService.GenerateOTPAsync(user.Email)
            };
        }

        var token = _jwtTokenService.GenerateToken(user);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        return new AuthResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            RequiresTwoFactor = false
        };
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("User already exists");
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            CompanyId = request.CompanyId,
            Roles = new List<string> { "User" }
        };

        await _userRepository.AddAsync(user);

        var token = _jwtTokenService.GenerateToken(user);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        return new AuthResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            RequiresTwoFactor = false
        };
    }

    public async Task<bool> VerifyTwoFactorCodeAsync(string email, string code)
    {
        return await _otpService.VerifyOTPAsync(email, code);
    }

    public async Task<string> GenerateTwoFactorSecretAsync(string email)
    {
        var user = await _userRepository.GetByEmailAsync(email);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found");
        }

        user.TwoFactorSecret = _otpService.GenerateSecret();
        await _userRepository.UpdateAsync(user);

        return user.TwoFactorSecret;
    }

    public async Task<bool> EnableTwoFactorAsync(string email, string code)
    {
        var user = await _userRepository.GetByEmailAsync(email);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found");
        }

        if (!await _otpService.VerifyOTPAsync(email, code))
        {
            return false;
        }

        user.TwoFactorEnabled = true;
        await _userRepository.UpdateAsync(user);

        return true;
    }

    public async Task<bool> DisableTwoFactorAsync(string email)
    {
        var user = await _userRepository.GetByEmailAsync(email);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found");
        }

        user.TwoFactorEnabled = false;
        user.TwoFactorSecret = null;
        await _userRepository.UpdateAsync(user);

        return true;
    }
}
