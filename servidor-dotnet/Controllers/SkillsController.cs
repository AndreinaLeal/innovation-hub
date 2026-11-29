using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Data;

namespace InnovationHub.Api.Controllers;

[ApiController]
[Route("api/skills")]
public class SkillsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SkillsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> List(string? q)
    {
        var query = _db.Skills.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();

            query = query.Where(s =>
                s.Name.ToLower().Contains(term));
        }

        var skills = await query
            .OrderBy(s => s.Name)
            .Take(100)
            .Select(s => s.Name)
            .ToListAsync();

        return Ok(skills);
    }
}
