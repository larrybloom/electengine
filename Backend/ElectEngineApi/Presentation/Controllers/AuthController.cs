using ElectEngine.Application.DTOs.Auth;
using ElectEngine.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ElectEngine.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var response = await _authService.LoginAsync(request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var response = await _authService.RegisterAsync(request);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("verify-2fa")]
    public async Task<IActionResult> VerifyTwoFactor([FromBody] VerifyTwoFactorRequest request)
    {
        var isValid = await _authService.VerifyTwoFactorCodeAsync(request.Email, request.Code);
        if (!isValid)
        {
            return BadRequest(new { message = "Invalid 2FA code" });
        }

        // Generate full token after 2FA verification
        var user = await _authService.GetUserByEmailAsync(request.Email);
        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        var tokenResponse = await _authService.GenerateTokenResponseAsync(user);
        return Ok(tokenResponse);
    }

    [HttpPost("enable-2fa")]
    public async Task<IActionResult> EnableTwoFactor([FromBody] EnableTwoFactorRequest request)
    {
        var secret = await _authService.GenerateTwoFactorSecretAsync(request.Email);
        return Ok(new { secret, qrCodeUrl = GenerateQRCodeUrl(request.Email, secret) });
    }

    [HttpPost("confirm-enable-2fa")]
    public async Task<IActionResult> ConfirmEnableTwoFactor([FromBody] ConfirmEnableTwoFactorRequest request)
    {
        var success = await _authService.EnableTwoFactorAsync(request.Email, request.Code);
        if (!success)
        {
            return BadRequest(new { message = "Invalid verification code" });
        }

        return Ok(new { message = "2FA enabled successfully" });
    }

    [HttpPost("disable-2fa")]
    public async Task<IActionResult> DisableTwoFactor([FromBody] DisableTwoFactorRequest request)
    {
        var success = await _authService.DisableTwoFactorAsync(request.Email);
        if (!success)
        {
            return BadRequest(new { message = "Failed to disable 2FA" });
        }

        return Ok(new { message = "2FA disabled successfully" });
    }

    private string GenerateQRCodeUrl(string email, string secret)
    {
        // Generate QR code URL for authenticator apps
        return $"otpauth://totp/ElectEngine:{email}?secret={secret}&issuer=ElectEngine";
    }
}

// Additional DTOs for 2FA endpoints
public class VerifyTwoFactorRequest
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class EnableTwoFactorRequest
{
    public string Email { get; set; } = string.Empty;
}

public class ConfirmEnableTwoFactorRequest
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class DisableTwoFactorRequest
{
    public string Email { get; set; } = string.Empty;
}
