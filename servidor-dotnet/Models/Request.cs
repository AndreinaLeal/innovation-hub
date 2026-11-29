using System.ComponentModel.DataAnnotations;

namespace InnovationHub.Api.Models;

public class Request
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string InitiativeId { get; set; } = "";
    public string ApplicantId { get; set; } = "";

    public Initiative Initiative { get; set; } = null!;
    public User Applicant { get; set; } = null!;

    [Required, MinLength(20), MaxLength(600)]
    public string Message { get; set; } = "";

    [Required, MaxLength(60)]
    public string MainSkill { get; set; } = "";

    [Required, MaxLength(80)]
    public string DesiredRole { get; set; } = "";

    public string Availability { get; set; } = "media";
    public string Status { get; set; } = "pendiente";

    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
