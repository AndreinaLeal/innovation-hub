using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace InnovationHub.Api.Models;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required, MaxLength(80)]
    public string Name { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, JsonIgnore]
    public string PasswordHash { get; set; } = "";

    [MaxLength(80)]
    public string Career { get; set; } = "";

    [MaxLength(400)]
    public string Bio { get; set; } = "";

    public string Availability { get; set; } = "media";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
