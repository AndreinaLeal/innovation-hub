using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Data;
using InnovationHub.Api.DTOs;
using InnovationHub.Api.Models;
using Req = InnovationHub.Api.Models.Request;

namespace InnovationHub.Api.Services;

public class RequestService
{
    private static readonly string[] Statuses =
        { "pendiente", "aceptada", "rechazada", "cancelada" };

    private readonly AppDbContext _db;

    public RequestService(AppDbContext db)
    {
        _db = db;
    }

    // Una sola definicion del DTO: sirve para consultas (Select en la base)
    // y, compilada, para convertir entidades que ya estan en memoria.
    private static readonly Expression<Func<Req, RequestResponseDto>> ToDto =
        r => new RequestResponseDto(
            r.Id,
            new InitiativeRefDto(r.InitiativeId, r.Initiative.Title),
            new ApplicantRefDto(
                r.ApplicantId, r.Applicant.Name, r.Applicant.Career),
            r.Message,
            r.MainSkill,
            r.DesiredRole,
            r.Availability,
            r.Status,
            r.CreatedAt,
            r.UpdatedAt,
            r.ResolvedAt);

    private static readonly Func<Req, RequestResponseDto> Map =
        ToDto.Compile();

    private static ServiceResult<T> Fail<T>(
        int status, string code, string message)
    {
        return ServiceResult<T>.Fail(status, code, message);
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

    private static void Apply(Req request, RequestDto dto)
    {
        request.Message = dto.Message!.Trim();
        request.MainSkill = dto.MainSkill!.Trim();
        request.DesiredRole = dto.DesiredRole!.Trim();
        request.Availability = dto.Availability!;
        request.UpdatedAt = DateTime.UtcNow;
    }

    private IQueryable<Req> TrackedQuery()
    {
        return _db.Requests
            .Include(r => r.Initiative)
            .Include(r => r.Applicant);
    }

    private async Task<ServiceResult<PagedResponseDto<RequestResponseDto>>>
        PageAsync(IQueryable<Req> query, string? status, int page, int size)
    {
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Statuses.Contains(status))
                return Fail<PagedResponseDto<RequestResponseDto>>(
                    400, "VALIDATION_ERROR", "Estado no valido.");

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
            .Select(ToDto)
            .ToListAsync();

        var totalPages = Math.Max(1,
            (int)Math.Ceiling((double)total / size));

        return ServiceResult<PagedResponseDto<RequestResponseDto>>.Success(
            new PagedResponseDto<RequestResponseDto>(
                items, page, size, total, totalPages));
    }

    public async Task<ServiceResult<RequestResponseDto>> CreateAsync(
        string initiativeId, RequestDto dto, User user)
    {
        if (!Valid(dto))
            return Fail<RequestResponseDto>(400, "VALIDATION_ERROR",
                "Revisa los datos de la solicitud.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var initiative = await _db.Initiatives.FindAsync(initiativeId);

        if (initiative == null)
            return Fail<RequestResponseDto>(404, "NOT_FOUND",
                "La iniciativa no existe.");

        var member = await _db.TeamMembers.AnyAsync(m =>
            m.InitiativeId == initiativeId &&
            m.UserId == user.Id);

        if (initiative.Visibility == "privada" &&
            !member && initiative.OwnerId != user.Id)
            return Fail<RequestResponseDto>(404, "NOT_FOUND",
                "La iniciativa no existe.");

        if (initiative.Archived || initiative.Status == "completada")
            return Fail<RequestResponseDto>(409, "INITIATIVE_CLOSED",
                "La iniciativa no recibe solicitudes.");

        if (initiative.OwnerId == user.Id)
            return Fail<RequestResponseDto>(409, "OWN_INITIATIVE",
                "No puedes solicitar tu propia iniciativa.");

        if (member)
            return Fail<RequestResponseDto>(409, "ALREADY_MEMBER",
                "Ya formas parte del equipo.");

        if (await _db.Requests.AnyAsync(r =>
            r.InitiativeId == initiativeId &&
            r.ApplicantId == user.Id &&
            r.Status == "pendiente"))
            return Fail<RequestResponseDto>(409, "DUPLICATE_REQUEST",
                "Ya tienes una solicitud pendiente.");

        var request = new Req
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
            return Fail<RequestResponseDto>(409, "DUPLICATE_REQUEST",
                "Ya tienes una solicitud pendiente.");
        }

        await transaction.CommitAsync();

        return ServiceResult<RequestResponseDto>.Success(
            Map(request), 201);
    }

    public Task<ServiceResult<PagedResponseDto<RequestResponseDto>>>
        MineAsync(User user, string? status, int page, int size)
    {
        return PageAsync(
            _db.Requests.AsNoTracking()
                .Where(r => r.ApplicantId == user.Id),
            status, page, size);
    }

    public Task<ServiceResult<PagedResponseDto<RequestResponseDto>>>
        ReceivedAsync(User user, string? status, string? initiative,
            int page, int size)
    {
        var query = _db.Requests.AsNoTracking()
            .Where(r => r.Initiative.OwnerId == user.Id);

        if (!string.IsNullOrWhiteSpace(initiative))
            query = query.Where(r => r.InitiativeId == initiative);

        return PageAsync(query, status, page, size);
    }

    public async Task<ServiceResult<PagedResponseDto<RequestResponseDto>>>
        ForInitiativeAsync(string initiativeId, User user,
            string? status, int page, int size)
    {
        var initiative = await _db.Initiatives.FindAsync(initiativeId);

        if (initiative == null)
            return Fail<PagedResponseDto<RequestResponseDto>>(
                404, "NOT_FOUND", "La iniciativa no existe.");

        if (initiative.OwnerId != user.Id)
            return Fail<PagedResponseDto<RequestResponseDto>>(
                403, "FORBIDDEN",
                "Solo el propietario puede consultar solicitudes.");

        return await PageAsync(
            _db.Requests.AsNoTracking()
                .Where(r => r.InitiativeId == initiativeId),
            status, page, size);
    }

    public async Task<ServiceResult<RequestResponseDto>> GetAsync(
        string id, User user)
    {
        var dto = await _db.Requests.AsNoTracking()
            .Where(r => r.Id == id &&
                (r.ApplicantId == user.Id ||
                 r.Initiative.OwnerId == user.Id))
            .Select(ToDto)
            .FirstOrDefaultAsync();

        if (dto == null)
            return Fail<RequestResponseDto>(404, "NOT_FOUND",
                "La solicitud no existe.");

        return ServiceResult<RequestResponseDto>.Success(dto);
    }

    public async Task<ServiceResult<RequestResponseDto>> UpdateAsync(
        string id, RequestDto dto, User user)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var request = await TrackedQuery()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null ||
            (request.ApplicantId != user.Id &&
             request.Initiative.OwnerId != user.Id))
            return Fail<RequestResponseDto>(404, "NOT_FOUND",
                "La solicitud no existe.");

        if (request.ApplicantId != user.Id)
            return Fail<RequestResponseDto>(403, "FORBIDDEN",
                "Solo el solicitante puede editar.");

        if (request.Status != "pendiente")
            return Fail<RequestResponseDto>(409, "REQUEST_NOT_PENDING",
                "La solicitud ya fue resuelta.");

        if (!Valid(dto))
            return Fail<RequestResponseDto>(400, "VALIDATION_ERROR",
                "Revisa los datos de la solicitud.");

        Apply(request, dto);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult<RequestResponseDto>.Success(Map(request));
    }

    public async Task<ServiceResult<RequestResponseDto>> TransitionAsync(
        string id, string decision, User user)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var request = await TrackedQuery()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null ||
            (request.ApplicantId != user.Id &&
             request.Initiative.OwnerId != user.Id))
            return Fail<RequestResponseDto>(404, "NOT_FOUND",
                "La solicitud no existe.");

        if (decision == "cancelada")
        {
            if (request.ApplicantId != user.Id)
                return Fail<RequestResponseDto>(403, "FORBIDDEN",
                    "Solo el solicitante puede cancelar.");
        }
        else if (request.Initiative.OwnerId != user.Id)
        {
            return Fail<RequestResponseDto>(403, "FORBIDDEN",
                "Solo el propietario puede resolver.");
        }

        if (request.Status != "pendiente")
            return Fail<RequestResponseDto>(409, "REQUEST_NOT_PENDING",
                "La solicitud ya fue resuelta.");

        if (decision == "aceptada")
        {
            var initiative = request.Initiative;

            if (initiative.Archived || initiative.Status == "completada")
                return Fail<RequestResponseDto>(409, "INITIATIVE_CLOSED",
                    "La iniciativa esta cerrada.");

            if (!request.Applicant.IsActive)
                return Fail<RequestResponseDto>(409, "USER_INACTIVE",
                    "El solicitante esta inactivo.");

            if (await _db.TeamMembers.AnyAsync(m =>
                m.InitiativeId == initiative.Id &&
                m.UserId == request.ApplicantId))
                return Fail<RequestResponseDto>(409, "ALREADY_MEMBER",
                    "El usuario ya pertenece al equipo.");

            var count = await _db.TeamMembers.CountAsync(m =>
                m.InitiativeId == initiative.Id);

            if (count >= initiative.TargetMembers)
                return Fail<RequestResponseDto>(409, "TEAM_FULL",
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

        return ServiceResult<RequestResponseDto>.Success(Map(request));
    }
}