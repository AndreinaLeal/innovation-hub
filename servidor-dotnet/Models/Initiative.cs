using System.ComponentModel.DataAnnotations;

namespace InnovationHub.Api.Models;

public class Initiative
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string OwnerId { get; set; } = "";
    public User Owner { get; set; } = null!;

    [Required, MaxLength(120)]
    public string Title { get; set; } = "";

    [Required]
    public string Type { get; set; } = "idea";

    [Required]
    public string Category { get; set; } = "";

    [Required, MaxLength(160)]
    public string Summary { get; set; } = "";

    [Required, MaxLength(4000)]
    public string Description { get; set; } = "";

    [MaxLength(1500)]
    public string Problem { get; set; } = "";

    [MaxLength(300)]
    public string Beneficiaries { get; set; } = "";

    public List<string> Tags { get; set; } = new();

    public string Visibility { get; set; } = "publica";
    public string Status { get; set; } = "buscando-equipo";

    [Range(1, 20)]
    public int TargetMembers { get; set; } = 5;

    public bool Archived { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
