namespace InnovationHub.Api.DTOs;

public record ProjectDto(
    string? InitiativeId,
    string? Name,
    string? Description,
    string? Objective,
    string? StartDate,
    string? Status,
    string? RepositoryUrl
);
