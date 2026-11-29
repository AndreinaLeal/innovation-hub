using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Data;
using InnovationHub.Api.DTOs;
using InnovationHub.Api.Models;
using InnovationHub.Api.Services;
using System.Globalization;
using System.Text;

namespace InnovationHub.Api.Controllers;

[ApiController]
[Route("api/initiatives")]
public class InitiativesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;

    private static readonly string[] Types =
        { "idea", "necesidad", "reto" };

    private static readonly string[] Categories =
    {
        "tecnologia", "educacion", "sostenibilidad",
        "impacto-social", "negocios-emprendimiento",
        "salud-bienestar", "cultura-creatividad", "otro"
    };

    private static readonly string[] Visibilities =
        { "publica", "institucional", "restringida", "privada" };

    private static readonly string[] Statuses =
        { "buscando-equipo", "en-progreso", "pausada", "completada" };

    public InitiativesController(AppDbContext db, AuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    private async Task<User?> CurrentUser()
    {
        var header = Request.Headers.Authorization.ToString();

        return await _auth.Authenticate(
            header.StartsWith("Bearer ",
                StringComparison.OrdinalIgnoreCase)
                ? header[7..].Trim()
                : null);
    }

    private IActionResult ApiError(
        int status, string code, string message)
    {
        return StatusCode(status, new
        {
            error = new
            {
                code,
                message,
                details = Array.Empty<object>()
            }
        });
    }

    private static string SkillKey(string value)
    {
        return string.Concat(value.Trim()
            .Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c)
                != UnicodeCategory.NonSpacingMark))
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant();
    }

    private async Task<string> Access(
        Initiative initiative, string? viewerId)
    {
        if (initiative.Archived)
            return initiative.OwnerId == viewerId
                ? "full" : "none";

        var member = viewerId != null &&
            await _db.TeamMembers.AnyAsync(m =>
                m.InitiativeId == initiative.Id &&
                m.UserId == viewerId);

        return initiative.Visibility switch
        {
            "publica" => "full",
            "institucional" => viewerId != null
                ? "full" : "login",
            "restringida" => viewerId == null
                ? "login" : member ? "full" : "summary",
            "privada" => member ? "full" : "none",
            _ => "none"
        };
    }

    private async Task<Dictionary<string, object?>> Serialize(
        Initiative i, string? viewerId, bool detail)
    {
        var access = await Access(i, viewerId);

        var members = await _db.TeamMembers
            .Where(m => m.InitiativeId == i.Id)
            .Select(m => new
            {
                m.UserId,
                name = m.User.Name,
                m.Role,
                m.JoinedAt
            }).ToListAsync();

        var skills = access == "summary"
            ? new List<string>()
            : await _db.InitiativeSkills
                .Where(s => s.InitiativeId == i.Id)
                .Select(s => s.Skill.Name)
                .ToListAsync();

        var owner = await _db.Users
            .Where(u => u.Id == i.OwnerId)
            .Select(u => new { u.Id, u.Name })
            .FirstOrDefaultAsync();

        var result = new Dictionary<string, object?>
        {
            ["id"] = i.Id,
            ["title"] = i.Title,
            ["type"] = i.Type,
            ["category"] = i.Category,
            ["summary"] = i.Summary,
            ["visibility"] = i.Visibility,
            ["status"] = i.Status,
            ["archived"] = i.Archived,
            ["targetMembers"] = i.TargetMembers,
            ["memberCount"] = members.Count,
            ["skills"] = skills,
            ["owner"] = owner,
            ["createdAt"] = i.CreatedAt,
            ["updatedAt"] = i.UpdatedAt
        };

        if (detail)
        {
            result["restricted"] = access == "summary";
            result["isOwner"] = i.OwnerId == viewerId;
            result["isMember"] = members.Any(m =>
                m.UserId == viewerId);

            if (access == "full")
            {
                result["description"] = i.Description;
                result["problem"] = i.Problem;
                result["beneficiaries"] = i.Beneficiaries;
                result["tags"] = i.Tags;
                result["members"] = members;
            }
        }

        return result;
    }

    private static bool ValidLength(
        string? value, int min, int max)
    {
        var length = value?.Trim().Length ?? 0;
        return length >= min && length <= max;
    }

    private static bool Validate(
        InitiativeDto dto, int currentMembers)
    {
        return ValidLength(dto.Title, 5, 120)
            && ValidLength(dto.Summary, 10, 160)
            && ValidLength(dto.Description, 20, 4000)
            && ValidLength(dto.Problem, 0, 1500)
            && ValidLength(dto.Beneficiaries, 0, 300)
            && Types.Contains(dto.Type)
            && Categories.Contains(dto.Category)
            && Visibilities.Contains(dto.Visibility)
            && (dto.Status == null ||
                Statuses.Contains(dto.Status))
            && dto.TargetMembers.HasValue
            && dto.TargetMembers.Value >= currentMembers
            && dto.TargetMembers.Value <= 20
            && (dto.Tags?.Count ?? 0) <= 10
            && (dto.Tags?.All(t =>
                ValidLength(t, 1, 40)) ?? true)
            && dto.Skills != null
            && dto.Skills.Count >= 1
            && dto.Skills.Count <= 15
            && dto.Skills.All(s => ValidLength(s, 1, 60));
    }

    private static void Apply(
        Initiative initiative, InitiativeDto dto)
    {
        initiative.Title = dto.Title!.Trim();
        initiative.Type = dto.Type!;
        initiative.Category = dto.Category!;
        initiative.Summary = dto.Summary!.Trim();
        initiative.Description = dto.Description!.Trim();
        initiative.Problem = dto.Problem?.Trim() ?? "";
        initiative.Beneficiaries =
            dto.Beneficiaries?.Trim() ?? "";
        initiative.Visibility = dto.Visibility!;
        initiative.Status = dto.Status ?? initiative.Status;
        initiative.TargetMembers = dto.TargetMembers!.Value;

        initiative.Tags = (dto.Tags ?? new List<string>())
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        initiative.UpdatedAt = DateTime.UtcNow;
    }

    private async Task SaveSkills(
        string initiativeId, List<string> skills)
    {
        var previous = await _db.InitiativeSkills
            .Where(s => s.InitiativeId == initiativeId)
            .ToListAsync();

        _db.InitiativeSkills.RemoveRange(previous);
        await _db.SaveChangesAsync();

        foreach (var group in skills.GroupBy(SkillKey))
        {
            var skill = await _db.Skills
                .FirstOrDefaultAsync(s => s.Key == group.Key);

            if (skill == null)
            {
                skill = new Skill
                {
                    Name = group.First().Trim(),
                    Key = group.Key
                };

                _db.Skills.Add(skill);
                await _db.SaveChangesAsync();
            }

            _db.InitiativeSkills.Add(new InitiativeSkill
            {
                InitiativeId = initiativeId,
                SkillId = skill.Id
            });
        }

        await _db.SaveChangesAsync();
    }

    [HttpGet]
    public async Task<IActionResult> List(
        string? q,
        string? type,
        string? category,
        string? status,
        string? skill,
        string? owner,
        string? member,
        string? sort,
        bool archived = false,
        int page = 1,
        int size = 9)
    {
        var user = await CurrentUser();
        var viewerId = user?.Id;

        if ((owner == "me" || member == "me") && user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        if ((type != null && !Types.Contains(type))
            || (category != null && !Categories.Contains(category))
            || (status != null && !Statuses.Contains(status))
            || (sort != null &&
                !new[] { "newest", "oldest", "title" }.Contains(sort)))
            return ApiError(400, "VALIDATION_ERROR", "Filtro invalido.");

        page = Math.Clamp(page, 1, 1000000);
        size = Math.Clamp(size, 1, 50);

        var query = _db.Initiatives.AsQueryable();

        if (owner == "me")
            query = query.Where(i =>
                i.OwnerId == viewerId && i.Archived == archived);
        else
            query = query.Where(i => !i.Archived);

        if (viewerId == null)
            query = query.Where(i => i.Visibility == "publica");
        else
            query = query.Where(i =>
                i.Visibility != "privada" ||
                _db.TeamMembers.Any(m =>
                    m.InitiativeId == i.Id &&
                    m.UserId == viewerId));

        if (member == "me")
            query = query.Where(i =>
                _db.TeamMembers.Any(m =>
                    m.InitiativeId == i.Id &&
                    m.UserId == viewerId));

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(i => i.Type == type);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(i => i.Category == category);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(i => i.Status == status);

        if (!string.IsNullOrWhiteSpace(skill))
        {
            var key = SkillKey(skill);

            query = query.Where(i =>
                _db.InitiativeSkills.Any(s =>
                    s.InitiativeId == i.Id &&
                    s.Skill.Key == key)
                && (i.Visibility != "restringida" ||
                    _db.TeamMembers.Any(m =>
                        m.InitiativeId == i.Id &&
                        m.UserId == viewerId)));
        }

        var items = await query.ToListAsync();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            var matches = new List<Initiative>();

            foreach (var i in items)
            {
                var access = await Access(i, viewerId);

                if (i.Title.Contains(term,
                        StringComparison.OrdinalIgnoreCase)
                    || i.Summary.Contains(term,
                        StringComparison.OrdinalIgnoreCase)
                    || (access == "full" && i.Tags.Any(t =>
                        t.Contains(term,
                            StringComparison.OrdinalIgnoreCase))))
                    matches.Add(i);
            }

            items = matches;
        }

        items = sort switch
        {
            "oldest" => items.OrderBy(i => i.CreatedAt).ToList(),
            "title" => items.OrderBy(i => i.Title).ToList(),
            _ => items.OrderByDescending(i => i.CreatedAt).ToList()
        };

        var total = items.Count;
        var data = new List<object>();

        foreach (var i in items.Skip((page - 1) * size).Take(size))
            data.Add(await Serialize(i, viewerId, false));

        return Ok(new
        {
            data,
            page,
            size,
            total,
            totalPages = Math.Max(1,
                (int)Math.Ceiling((double)total / size))
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var user = await CurrentUser();
        var initiative = await _db.Initiatives.FindAsync(id);

        if (initiative == null)
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        var access = await Access(initiative, user?.Id);

        if (access == "none")
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (access == "login")
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        return Ok(await Serialize(initiative, user?.Id, true));
    }

    [HttpPost]
    public async Task<IActionResult> Create(InitiativeDto dto)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        if (!Validate(dto, 1))
            return ApiError(400, "VALIDATION_ERROR",
                "Revisa los datos de la iniciativa.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var initiative = new Initiative { OwnerId = user.Id };

        Apply(initiative, dto);

        _db.Initiatives.Add(initiative);

        _db.TeamMembers.Add(new TeamMember
        {
            InitiativeId = initiative.Id,
            UserId = user.Id,
            Role = "propietario"
        });

        await _db.SaveChangesAsync();
        await SaveSkills(initiative.Id, dto.Skills!);
        await transaction.CommitAsync();

        return StatusCode(201,
            await Serialize(initiative, user.Id, true));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id, InitiativeDto dto)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        var initiative = await _db.Initiatives.FindAsync(id);

        if (initiative == null ||
            await Access(initiative, user.Id) == "none")
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (initiative.OwnerId != user.Id)
            return ApiError(403, "FORBIDDEN",
                "Solo el propietario puede editar.");

        if (initiative.Archived)
            return ApiError(409, "INITIATIVE_ARCHIVED",
                "La iniciativa esta archivada.");

        var count = await _db.TeamMembers.CountAsync(m =>
            m.InitiativeId == id);

        if (!Validate(dto, count))
            return ApiError(400, "VALIDATION_ERROR",
                "Revisa los datos de la iniciativa.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        Apply(initiative, dto);

        await _db.SaveChangesAsync();
        await SaveSkills(id, dto.Skills!);
        await transaction.CommitAsync();

        return Ok(await Serialize(initiative, user.Id, true));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Remove(string id)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        var initiative = await _db.Initiatives.FindAsync(id);

        if (initiative == null ||
            await Access(initiative, user.Id) == "none")
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (initiative.OwnerId != user.Id)
            return ApiError(403, "FORBIDDEN",
                "Solo el propietario puede eliminar.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var related =
            await _db.Requests.AnyAsync(r => r.InitiativeId == id)
            || await _db.Projects.AnyAsync(p => p.InitiativeId == id)
            || await _db.TeamMembers.CountAsync(m =>
                m.InitiativeId == id) > 1;

        if (related)
        {
            initiative.Archived = true;
            initiative.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            await _db.InitiativeSkills
                .Where(s => s.InitiativeId == id)
                .ExecuteDeleteAsync();

            await _db.TeamMembers
                .Where(m => m.InitiativeId == id)
                .ExecuteDeleteAsync();

            _db.Initiatives.Remove(initiative);
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    [HttpGet("{id}/members")]
    public async Task<IActionResult> Members(string id)
    {
        var user = await CurrentUser();
        var initiative = await _db.Initiatives.FindAsync(id);

        if (initiative == null)
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        var access = await Access(initiative, user?.Id);

        if (access == "none")
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (access == "login")
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        if (access != "full")
            return ApiError(403, "FORBIDDEN",
                "No puedes consultar este equipo.");

        var data = await _db.TeamMembers
            .Where(m => m.InitiativeId == id)
            .Select(m => new
            {
                m.UserId,
                name = m.User.Name,
                m.Role,
                m.JoinedAt
            }).ToListAsync();

        return Ok(new { data });
    }

    [HttpDelete("{id}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(
        string id, string userId)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        var initiative = await _db.Initiatives.FindAsync(id);

        if (initiative == null ||
            await Access(initiative, user.Id) == "none")
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (initiative.OwnerId != user.Id && user.Id != userId)
            return ApiError(403, "FORBIDDEN",
                "No tienes permiso.");

        if (initiative.OwnerId == userId)
            return ApiError(409, "OWNER_CANNOT_LEAVE",
                "El propietario no puede retirarse.");

        if (initiative.Archived)
            return ApiError(409, "INITIATIVE_ARCHIVED",
                "La iniciativa esta archivada.");

        var member = await _db.TeamMembers.FindAsync(id, userId);

        if (member == null)
            return ApiError(404, "NOT_FOUND",
                "El miembro no existe.");

        _db.TeamMembers.Remove(member);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
