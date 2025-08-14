using VoxSpend.Core.DTOs;

namespace VoxSpend.Tests.Helpers;

public class TestAuthResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public UserDto? User { get; set; }
}