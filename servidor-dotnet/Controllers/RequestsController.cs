using Microsoft.AspNetCore.Mvc;
using InnovationHub.Api.DTOs;
using InnovationHub.Api.Models;
using InnovationHub.Api.Services;

namespace InnovationHub.Api.Controllers;

[ApiController]
[Route("api")]
public class RequestsController : ControllerBase
{
    private readonly RequestService _requests;
    private readonly AuthService _auth;

    public RequestsController(RequestService requests, AuthService auth)
    {
        _requests = requests;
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

    private IActionResult ToResponse<T>(ServiceResult<T> result)
    {
        return result.Ok
            ? StatusCode(result.Status, result.Data)
            : ApiError(result.Status, result.Code!, result.Message!);
    }

    private IActionResult Unauthorized401()
    {
        return ApiError(401, "UNAUTHORIZED", "Debes iniciar sesion.");
    }

    [HttpPost("initiatives/{initiativeId}/requests")]
    public async Task<IActionResult> Create(
        string initiativeId, RequestDto dto)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(
            await _requests.CreateAsync(initiativeId, dto, user));
    }

    [HttpGet("requests/mine")]
    public async Task<IActionResult> Mine(
        string? status, int page = 1, int size = 10)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(
            await _requests.MineAsync(user, status, page, size));
    }

    [HttpGet("requests/received")]
    public async Task<IActionResult> Received(
        string? status, string? initiative,
        int page = 1, int size = 10)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(await _requests.ReceivedAsync(
            user, status, initiative, page, size));
    }

    [HttpGet("initiatives/{initiativeId}/requests")]
    public async Task<IActionResult> ForInitiative(
        string initiativeId, string? status,
        int page = 1, int size = 10)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(await _requests.ForInitiativeAsync(
            initiativeId, user, status, page, size));
    }

    [HttpGet("requests/{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(await _requests.GetAsync(id, user));
    }

    [HttpPut("requests/{id}")]
    public async Task<IActionResult> Update(string id, RequestDto dto)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(await _requests.UpdateAsync(id, dto, user));
    }

    [HttpPost("requests/{id}/cancel")]
    public async Task<IActionResult> Cancel(string id)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(
            await _requests.TransitionAsync(id, "cancelada", user));
    }

    [HttpPost("requests/{id}/accept")]
    public async Task<IActionResult> Accept(string id)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(
            await _requests.TransitionAsync(id, "aceptada", user));
    }

    [HttpPost("requests/{id}/reject")]
    public async Task<IActionResult> Reject(string id)
    {
        var user = await CurrentUser();
        if (user == null) return Unauthorized401();

        return ToResponse(
            await _requests.TransitionAsync(id, "rechazada", user));
    }
}
