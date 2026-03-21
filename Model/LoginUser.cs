using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace Axis_BankProjectAPI.Model;

public class LoginUser
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    [JsonIgnore]
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    [JsonIgnore]
    public string? ProfileImageBase64 { get; set; }
    [JsonIgnore]
    public string? ProfileImageContentType { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class LoginResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public LoginUser? User { get; set; }
    public UserProfileResponse? Profile { get; set; }
}

public class UserProfileResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string Portal { get; set; } = string.Empty;
    public string LastLogin { get; set; } = "Today · Just now";
    public string Initials { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
}

public class UploadProfileImageRequest
{
    public int? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IFormFile? File { get; set; }
}
