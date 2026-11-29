namespace InnovationHub.Api.DTOs;

public record InitiativeDto(
    string? Title,
    string? Type,
    string? Category,
    string? Summary,
    string? Description,
    string? Problem,
    string? Beneficiaries,
    List<string>? Tags,
    List<string>? Skills,
    string? Visibility,
    string? Status,
    int? TargetMembers
);
