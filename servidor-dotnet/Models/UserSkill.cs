namespace InnovationHub.Api.Models;

public class UserSkill
{
    public string UserId { get; set; } = "";
    public string SkillId { get; set; } = "";
    public string Level { get; set; } = "basico";

    public User User { get; set; } = null!;
    public Skill Skill { get; set; } = null!;
}
