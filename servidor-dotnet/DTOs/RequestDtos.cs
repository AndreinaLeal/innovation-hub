namespace InnovationHub.Api.DTOs;

public record RequestDto(
    string? Message,
    string? MainSkill,
    string? DesiredRole,
    string? Availability
);
