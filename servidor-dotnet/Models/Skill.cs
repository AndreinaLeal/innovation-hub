using System.ComponentModel.DataAnnotations;

namespace InnovationHub.Api.Models;

public class Skill
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required, MaxLength(60)]
    public string Name { get; set; } = "";

    [Required]
    public string Key { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
