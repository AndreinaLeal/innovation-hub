namespace InnovationHub.Api.Models;

public class TeamMember
{
    public string InitiativeId { get; set; } = "";
    public string UserId { get; set; } = "";

    public string Role { get; set; } = "miembro";
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public Initiative Initiative { get; set; } = null!;
    public User User { get; set; } = null!;
}
