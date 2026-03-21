using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Axis_BankProjectAPI.Data;
using Axis_BankProjectAPI.Model;
using Microsoft.AspNetCore.Authorization;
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
            User = user
        });
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] LoginRequest request)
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

        var existingUser = await _context.Users
            .FirstOrDefaultAsync(x => x.Email == request.Email && x.Role == request.Role);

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
            Name = request.Email.Split('@')[0],
            Email = request.Email,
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
            }
        });
    }

    private async Task<LoginUser?> ValidateUserAsync(LoginRequest request)
    {
        return await _context.Users
            .FirstOrDefaultAsync(x =>
                x.Email == request.Email &&
                x.Password == request.Password &&
                x.Role == request.Role);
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
