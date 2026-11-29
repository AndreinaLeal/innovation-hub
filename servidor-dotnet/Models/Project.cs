using System.ComponentModel.DataAnnotations;

namespace InnovationHub.Api.Models;

public class Project
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string InitiativeId { get; set; } = "";
    public string OwnerId { get; set; } = "";

    public Initiative Initiative { get; set; } = null!;
    public User Owner { get; set; } = null!;

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(2000)]
    public string Description { get; set; } = "";

    [Required, MaxLength(500)]
    public string Objective { get; set; } = "";

    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "planificacion";

    [MaxLength(200)]
    public string RepositoryUrl { get; set; } = "";

    public bool Archived { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
