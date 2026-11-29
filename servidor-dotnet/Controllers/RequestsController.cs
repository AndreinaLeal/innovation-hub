using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Data;
using InnovationHub.Api.Models;
using InnovationHub.Api.DTOs;
using InnovationHub.Api.Services;

namespace InnovationHub.Api.Controllers;

[ApiController]
[Route("api")]
public class RequestsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;

    public RequestsController(AppDbContext db, AuthService auth)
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

    private static bool Valid(RequestDto dto)
    {
        var message = dto.Message?.Trim() ?? "";
        var skill = dto.MainSkill?.Trim() ?? "";
        var role = dto.DesiredRole?.Trim() ?? "";

        return message.Length >= 20
            && message.Length <= 600
            && skill.Length >= 1
            && skill.Length <= 60
            && role.Length >= 1
            && role.Length <= 80
            && new[] { "alta", "media", "baja" }
                .Contains(dto.Availability);
    }

    private static void Apply(
        InnovationHub.Api.Models.Request request,
        RequestDto dto)
    {
        request.Message = dto.Message!.Trim();
        request.MainSkill = dto.MainSkill!.Trim();
        request.DesiredRole = dto.DesiredRole!.Trim();
        request.Availability = dto.Availability!;
        request.UpdatedAt = DateTime.UtcNow;
    }

    private IQueryable<InnovationHub.Api.Models.Request> Query()
    {
        return _db.Requests
            .Include(r => r.Initiative)
            .Include(r => r.Applicant);
    }

    private static object Serialize(
        InnovationHub.Api.Models.Request r)
    {
        return new
        {
            r.Id,
            initiative = new
            {
                id = r.InitiativeId,
                title = r.Initiative.Title
            },
            applicant = new
            {
                id = r.ApplicantId,
                name = r.Applicant.Name,
                career = r.Applicant.Career
            },
            r.Message,
            r.MainSkill,
            r.DesiredRole,
            r.Availability,
            r.Status,
            r.CreatedAt,
            r.UpdatedAt,
            r.ResolvedAt
        };
    }

    private async Task<IActionResult> PageResult(
        IQueryable<InnovationHub.Api.Models.Request> query,
        string? status, int page, int size)
    {
        var statuses = new[]
        {
            "pendiente", "aceptada",
            "rechazada", "cancelada"
        };

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!statuses.Contains(status))
                return ApiError(400, "VALIDATION_ERROR",
                    "Estado no valido.");

            query = query.Where(r => r.Status == status);
        }

        page = Math.Clamp(page, 1, 1000000);
        size = Math.Clamp(size, 1, 50);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return Ok(new
        {
            data = items.Select(Serialize).ToList(),
            page,
            size,
            total,
            totalPages = Math.Max(1,
                (int)Math.Ceiling((double)total / size))
        });
    }

    [HttpPost("initiatives/{initiativeId}/requests")]
    public async Task<IActionResult> Create(
        string initiativeId, RequestDto dto)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        if (!Valid(dto))
            return ApiError(400, "VALIDATION_ERROR",
                "Revisa los datos de la solicitud.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var initiative = await _db.Initiatives
            .FindAsync(initiativeId);

        if (initiative == null)
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        var member = await _db.TeamMembers.AnyAsync(m =>
            m.InitiativeId == initiativeId &&
            m.UserId == user.Id);

        if (initiative.Visibility == "privada" &&
            !member && initiative.OwnerId != user.Id)
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (initiative.Archived ||
            initiative.Status == "completada")
            return ApiError(409, "INITIATIVE_CLOSED",
                "La iniciativa no recibe solicitudes.");

        if (initiative.OwnerId == user.Id)
            return ApiError(409, "OWN_INITIATIVE",
                "No puedes solicitar tu propia iniciativa.");

        if (member)
            return ApiError(409, "ALREADY_MEMBER",
                "Ya formas parte del equipo.");

        if (await _db.Requests.AnyAsync(r =>
            r.InitiativeId == initiativeId &&
            r.ApplicantId == user.Id &&
            r.Status == "pendiente"))
            return ApiError(409, "DUPLICATE_REQUEST",
                "Ya tienes una solicitud pendiente.");

        var request = new InnovationHub.Api.Models.Request
        {
            InitiativeId = initiativeId,
            ApplicantId = user.Id,
            Initiative = initiative,
            Applicant = user,
            Status = "pendiente"
        };

        Apply(request, dto);

        _db.Requests.Add(request);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is
                Microsoft.Data.Sqlite.SqliteException se
                && se.SqliteExtendedErrorCode == 2067)
        {
            return ApiError(409, "DUPLICATE_REQUEST",
                "Ya tienes una solicitud pendiente.");
        }

        await transaction.CommitAsync();

        return StatusCode(201, Serialize(request));
    }

    [HttpGet("requests/mine")]
    public async Task<IActionResult> Mine(
        string? status, int page = 1, int size = 10)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        return await PageResult(
            Query().Where(r => r.ApplicantId == user.Id),
            status, page, size);
    }

    [HttpGet("requests/received")]
    public async Task<IActionResult> Received(
        string? status, string? initiative,
        int page = 1, int size = 10)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        var query = Query().Where(r =>
            r.Initiative.OwnerId == user.Id);

        if (!string.IsNullOrWhiteSpace(initiative))
            query = query.Where(r =>
                r.InitiativeId == initiative);

        return await PageResult(query, status, page, size);
    }

    [HttpGet("initiatives/{initiativeId}/requests")]
    public async Task<IActionResult> ForInitiative(
        string initiativeId, string? status,
        int page = 1, int size = 10)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        var initiative = await _db.Initiatives
            .FindAsync(initiativeId);

        if (initiative == null)
            return ApiError(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (initiative.OwnerId != user.Id)
            return ApiError(403, "FORBIDDEN",
                "Solo el propietario puede consultar solicitudes.");

        return await PageResult(
            Query().Where(r =>
                r.InitiativeId == initiativeId),
            status, page, size);
    }

    [HttpGet("requests/{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        var request = await Query()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null ||
            (request.ApplicantId != user.Id &&
             request.Initiative.OwnerId != user.Id))
            return ApiError(404, "NOT_FOUND",
                "La solicitud no existe.");

        return Ok(Serialize(request));
    }

    [HttpPut("requests/{id}")]
    public async Task<IActionResult> Update(
        string id, RequestDto dto)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var request = await Query()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null ||
            (request.ApplicantId != user.Id &&
             request.Initiative.OwnerId != user.Id))
            return ApiError(404, "NOT_FOUND",
                "La solicitud no existe.");

        if (request.ApplicantId != user.Id)
            return ApiError(403, "FORBIDDEN",
                "Solo el solicitante puede editar.");

        if (request.Status != "pendiente")
            return ApiError(409, "REQUEST_NOT_PENDING",
                "La solicitud ya fue resuelta.");

        if (!Valid(dto))
            return ApiError(400, "VALIDATION_ERROR",
                "Revisa los datos de la solicitud.");

        Apply(request, dto);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(Serialize(request));
    }

    private async Task<IActionResult> Transition(
        string id, string decision)
    {
        var user = await CurrentUser();

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "Debes iniciar sesion.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var request = await Query()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null ||
            (request.ApplicantId != user.Id &&
             request.Initiative.OwnerId != user.Id))
            return ApiError(404, "NOT_FOUND",
                "La solicitud no existe.");

        if (decision == "cancelada")
        {
            if (request.ApplicantId != user.Id)
                return ApiError(403, "FORBIDDEN",
                    "Solo el solicitante puede cancelar.");
        }
        else if (request.Initiative.OwnerId != user.Id)
        {
            return ApiError(403, "FORBIDDEN",
                "Solo el propietario puede resolver.");
        }

        if (request.Status != "pendiente")
            return ApiError(409, "REQUEST_NOT_PENDING",
                "La solicitud ya fue resuelta.");

        if (decision == "aceptada")
        {
            var initiative = request.Initiative;

            if (initiative.Archived ||
                initiative.Status == "completada")
                return ApiError(409, "INITIATIVE_CLOSED",
                    "La iniciativa esta cerrada.");

            if (!request.Applicant.IsActive)
                return ApiError(409, "USER_INACTIVE",
                    "El solicitante esta inactivo.");

            if (await _db.TeamMembers.AnyAsync(m =>
                m.InitiativeId == initiative.Id &&
                m.UserId == request.ApplicantId))
                return ApiError(409, "ALREADY_MEMBER",
                    "El usuario ya pertenece al equipo.");

            var count = await _db.TeamMembers.CountAsync(m =>
                m.InitiativeId == initiative.Id);

            if (count >= initiative.TargetMembers)
                return ApiError(409, "TEAM_FULL",
                    "El equipo alcanzo su capacidad.");

            _db.TeamMembers.Add(new TeamMember
            {
                InitiativeId = initiative.Id,
                UserId = request.ApplicantId,
                Role = "miembro"
            });

            initiative.UpdatedAt = DateTime.UtcNow;
        }

        request.Status = decision;
        request.ResolvedAt = DateTime.UtcNow;
        request.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(Serialize(request));
    }

    [HttpPost("requests/{id}/cancel")]
    public Task<IActionResult> Cancel(string id)
    {
        return Transition(id, "cancelada");
    }

    [HttpPost("requests/{id}/accept")]
    public Task<IActionResult> Accept(string id)
    {
        return Transition(id, "aceptada");
    }

    [HttpPost("requests/{id}/reject")]
    public Task<IActionResult> Reject(string id)
    {
        return Transition(id, "rechazada");
    }
}
