using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using InnovationHub.Api.Data;
using InnovationHub.Api.Models;
using InnovationHub.Api.Services;

namespace InnovationHub.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;

    public UsersController(AppDbContext db, AuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    public record ProfileDto(
        string? Name,
        string? Email,
        string? Career,
        string? Bio,
        string? Availability,
        List<string>? Skills
    );

    private async Task<User?> CurrentUser()
    {
        var header = Request.Headers.Authorization.ToString();

        return await _auth.Authenticate(
            header.StartsWith("Bearer ",
                StringComparison.OrdinalIgnoreCase)
                ? header[7..].Trim()
                : null
        );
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

    private static string NormalizeSkill(string value)
    {
        var normalized = value.Trim()
            .Normalize(NormalizationForm.FormD);

        return string.Concat(normalized.Where(c =>
            CharUnicodeInfo.GetUnicodeCategory(c)
            != UnicodeCategory.NonSpacingMark))
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant();
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(ProfileDto dto)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        var name = dto.Name?.Trim() ?? "";
        var career = dto.Career?.Trim() ?? "";
        var bio = dto.Bio?.Trim() ?? "";
        var availability = dto.Availability ?? "";
        var skills = dto.Skills ?? new List<string>();

        if (dto.Email != null &&
            dto.Email.Trim().ToLowerInvariant() != user.Email)
            return ApiError(400, "VALIDATION_ERROR",
                "El correo no se puede modificar.");

        if (name.Length < 2 || name.Length > 80 ||
            career.Length > 80 || bio.Length > 400)
            return ApiError(400, "VALIDATION_ERROR",
                "Los datos del perfil no son validos.");

        if (!new[] { "alta", "media", "baja" }
            .Contains(availability))
            return ApiError(400, "VALIDATION_ERROR",
                "Disponibilidad no valida.");

        if (skills.Count > 20 ||
            skills.Any(s => string.IsNullOrWhiteSpace(s)
                || s.Trim().Length > 60))
            return ApiError(400, "VALIDATION_ERROR",
                "Las competencias no son validas.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        user.Name = name;
        user.Career = career;
        user.Bio = bio;
        user.Availability = availability;
        user.UpdatedAt = DateTime.UtcNow;

        var previous = await _db.UserSkills
            .Where(s => s.UserId == user.Id)
            .ToListAsync();

        var levels = previous.ToDictionary(
            s => s.SkillId, s => s.Level);

        _db.UserSkills.RemoveRange(previous);
        await _db.SaveChangesAsync();

        foreach (var group in skills.GroupBy(NormalizeSkill))
        {
            var key = group.Key;

            var skill = await _db.Skills
                .FirstOrDefaultAsync(s => s.Key == key);

            if (skill == null)
            {
                skill = new Skill
                {
                    Name = group.First().Trim(),
                    Key = key
                };

                _db.Skills.Add(skill);
                await _db.SaveChangesAsync();
            }

            _db.UserSkills.Add(new UserSkill
            {
                UserId = user.Id,
                SkillId = skill.Id,
                Level = levels.GetValueOrDefault(
                    skill.Id, "basico")
            });
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(await _auth.UserDto(user));
    }

    [HttpGet]
    public async Task<IActionResult> Search(
        string? q,
        string? skill,
        string? career,
        string? availability,
        int page = 1,
        int size = 12)
    {
        if (await CurrentUser() == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        page = Math.Clamp(page, 1, 1000000);
        size = Math.Clamp(size, 1, 50);

        var query = _db.Users.Where(u => u.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.Name.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(career))
        {
            var term = career.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.Career.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(availability))
            query = query.Where(u =>
                u.Availability == availability);

        if (!string.IsNullOrWhiteSpace(skill))
        {
            var key = NormalizeSkill(skill);

            query = query.Where(u =>
                _db.UserSkills.Any(s =>
                    s.UserId == u.Id &&
                    s.Skill.Key == key));
        }

        var total = await query.CountAsync();

        var users = await query
            .OrderBy(u => u.Name)
            .ThenBy(u => u.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        var data = new List<object>();

        foreach (var user in users)
        {
            var skills = await _db.UserSkills
                .Where(s => s.UserId == user.Id)
                .Select(s => s.Skill.Name)
                .ToListAsync();

            data.Add(new
            {
                user.Id,
                user.Name,
                user.Career,
                user.Bio,
                user.Availability,
                skills
            });
        }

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

    [HttpDelete("me")]
    public async Task<IActionResult> Deactivate()
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;

        await _db.Sessions
            .Where(s => s.UserId == user.Id)
            .ExecuteDeleteAsync();

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }
}
