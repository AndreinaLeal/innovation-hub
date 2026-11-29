namespace InnovationHub.Api.Models;

public class InitiativeSkill
{
    public string InitiativeId { get; set; } = "";
    public string SkillId { get; set; } = "";

    public Initiative Initiative { get; set; } = null!;
    public Skill Skill { get; set; } = null!;
}
