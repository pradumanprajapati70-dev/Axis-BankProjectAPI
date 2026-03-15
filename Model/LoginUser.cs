using System.Text.Json.Serialization;

namespace Axis_BankProjectAPI.Model;

public class LoginUser
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    [JsonIgnore]
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
