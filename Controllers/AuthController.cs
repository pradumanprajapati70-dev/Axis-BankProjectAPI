using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using Axis_BankProjectAPI.Data;
using Axis_BankProjectAPI.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace Axis_BankProjectAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _context;

    public AuthController(IConfiguration configuration, ApplicationDbContext context)
    {
        _configuration = configuration;
        _context = context;
    }

    [HttpGet("profile/{email}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProfile(string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == normalizedEmail);
        if (user is null)
        {
            return NotFound(new LoginResponse
            {
                Success = false,
                Message = "User profile not found."
            });
        }

        return Ok(CreateUserProfile(user));
    }

    [HttpGet("profile/id/{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProfileById(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (user is null)
        {
            return NotFound(new LoginResponse
            {
                Success = false,
                Message = "User profile not found."
            });
        }

        return Ok(CreateUserProfile(user));
    }

    [HttpPost("profile/upload")]
    [AllowAnonymous]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadProfileImage([FromForm] UploadProfileImageRequest request)
    {
        return await SaveProfileImage(request, "Profile image uploaded successfully.");
    }

    [HttpPatch("profile/update-image")]
    [AllowAnonymous]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateProfileImage([FromForm] UploadProfileImageRequest request)
    {
        return await SaveProfileImage(request, "Profile image updated successfully.");
    }

    private async Task<IActionResult> SaveProfileImage(UploadProfileImageRequest request, string successMessage)
    {
        var email = NormalizeEmail(request.Email);
        var id = request.Id;
        var name = request.Name?.Trim();
        var file = request.File;

        if (id is null && string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new LoginResponse
            {
                Success = false,
                Message = "Id or email is required."
            });
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new LoginResponse
            {
                Success = false,
                Message = "Profile image file is required."
            });
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || !allowedExtensions.Contains(extension))
        {
            return BadRequest(new LoginResponse
            {
                Success = false,
                Message = "Only jpg, jpeg, png, and webp files are allowed."
            });
        }

        var user = await FindUserAsync(id, email);
        if (user is null)
        {
            return NotFound(new LoginResponse
            {
                Success = false,
                Message = "User profile not found."
            });
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            user.Name = name;
        }

        await using (var stream = new MemoryStream())
        {
            await file.CopyToAsync(stream);
            user.ProfileImageBase64 = Convert.ToBase64String(stream.ToArray());
        }

        user.ProfileImageContentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? GetContentTypeFromExtension(extension)
            : file.ContentType;

        await _context.SaveChangesAsync();

        return Ok(new LoginResponse
        {
            Success = true,
            Message = successMessage,
            User = new LoginUser
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role
            },
            Profile = CreateUserProfile(user)
        });
    }

    [HttpGet("users")]
    [AllowAnonymous]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _context.Users
            .Select(x => new LoginUser
            {
                Id = x.Id,
                Name = x.Name,
                Email = x.Email,
                Role = x.Role
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.Role))
        {
            return BadRequest(new LoginResponse
            {
                Success = false,
                Message = "Email, password, and role are required."
            });
        }

        var user = await ValidateUserAsync(request);
        if (user is null)
        {
            return Unauthorized(new LoginResponse
            {
                Success = false,
                Message = "Invalid credentials. Please try again."
            });
        }

        var token = GenerateToken(user);

        return Ok(new LoginResponse
        {
            Success = true,
            Message = "Login successful.",
            Token = token,
            User = user,
            Profile = CreateUserProfile(user)
        });
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] LoginRequest request)
    {
        var normalizedEmail = NormalizeEmail(request.Email);

        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.Role))
        {
            return BadRequest(new LoginResponse
            {
                Success = false,
                Message = "Email, password, and role are required."
            });
        }

        var existingUser = await _context.Users
            .FirstOrDefaultAsync(x => x.Email == normalizedEmail && x.Role == request.Role);

        if (existingUser is not null)
        {
            return Conflict(new LoginResponse
            {
                Success = false,
                Message = "User already exists."
            });
        }

        var newUser = new LoginUser
        {
            Name = normalizedEmail.Split('@')[0],
            Email = normalizedEmail,
            Password = request.Password,
            Role = request.Role
        };

        _context.Users.Add(newUser);
        await _context.SaveChangesAsync();

        var token = GenerateToken(newUser);

        return Ok(new LoginResponse
        {
            Success = true,
            Message = "Registration successful.",
            Token = token,
            User = new LoginUser
            {
                Id = newUser.Id,
                Name = newUser.Name,
                Email = newUser.Email,
                Role = newUser.Role
            },
            Profile = CreateUserProfile(newUser)
        });
    }

    private async Task<LoginUser?> ValidateUserAsync(LoginRequest request)
    {
        return await _context.Users
            .FirstOrDefaultAsync(x =>
                x.Email == NormalizeEmail(request.Email) &&
                x.Password == request.Password &&
                x.Role == request.Role);
    }

    private UserProfileResponse CreateUserProfile(LoginUser user)
    {
        return new UserProfileResponse
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role,
            Status = "Active",
            Portal = user.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                ? "Admin Dashboard"
                : "User Dashboard",
            LastLogin = "Today · Just now",
            Initials = GetInitials(user.Name),
            ProfileImageUrl = GetProfileImageUrl(user.Email)
        };
    }

    private async Task<LoginUser?> FindUserAsync(int? id, string? email)
    {
        if (id.HasValue)
        {
            return await _context.Users.FirstOrDefaultAsync(x => x.Id == id.Value);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        return await _context.Users.FirstOrDefaultAsync(x => x.Email == email);
    }

    private string? GetProfileImageUrl(string email)
    {
        var normalizedEmail = NormalizeEmail(email);

        var user = _context.Users
            .AsNoTracking()
            .Where(x => x.Email == normalizedEmail)
            .Select(x => new { x.ProfileImageBase64, x.ProfileImageContentType })
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(user?.ProfileImageBase64))
        {
            return null;
        }

        var contentType = string.IsNullOrWhiteSpace(user.ProfileImageContentType)
            ? "image/jpeg"
            : user.ProfileImageContentType;

        return $"data:{contentType};base64,{user.ProfileImageBase64}";
    }

    private static string GetContentTypeFromExtension(string extension)
    {
        return extension switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };
    }

    private static string NormalizeEmail(string? email)
    {
        return string.IsNullOrWhiteSpace(email)
            ? string.Empty
            : email.Trim().ToLowerInvariant();
    }

    private static string GetInitials(string name)
    {
        var parts = name
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(part => char.ToUpperInvariant(part[0]));

        return string.Concat(parts);
    }

    private string GenerateToken(LoginUser user)
    {
        var jwtSettings = _configuration.GetSection("Jwt");
        var key = jwtSettings["Key"] ?? throw new InvalidOperationException("JWT key is missing.");
        var issuer = jwtSettings["Issuer"];
        var audience = jwtSettings["Audience"];
        var expiryMinutes = int.TryParse(jwtSettings["ExpiryMinutes"], out var minutes) ? minutes : 60;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Email),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
