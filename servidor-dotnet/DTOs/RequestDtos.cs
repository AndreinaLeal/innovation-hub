namespace InnovationHub.Api.DTOs;

public record RequestDto(
    string? Message,
    string? MainSkill,
    string? DesiredRole,
    string? Availability
);

public record InitiativeRefDto(
    string Id,
    string Title
);

public record ApplicantRefDto(
    string Id,
    string Name,
    string Career
);

public record RequestResponseDto(
    string Id,
    InitiativeRefDto Initiative,
    ApplicantRefDto Applicant,
    string Message,
    string MainSkill,
    string DesiredRole,
    string Availability,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ResolvedAt
);
public record PagedResponseDto<T>(
    List<T> Data,
    int Page,
    int Size,
    int Total,
    int TotalPages
);