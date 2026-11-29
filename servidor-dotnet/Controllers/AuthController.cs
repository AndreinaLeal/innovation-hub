using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Data;
using InnovationHub.Api.Models;
using InnovationHub.Api.Services;

namespace InnovationHub.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;

    public AuthController(AppDbContext db, AuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    public record RegisterDto(
        string? Name,
        string? Email,
        string? Password,
        string? Career
    );

    public record LoginDto(
        string? Email,
        string? Password
    );

    private string? ReadToken()
    {
        var header = Request.Headers.Authorization.ToString();

        return header.StartsWith("Bearer ",
            StringComparison.OrdinalIgnoreCase)
            ? header[7..].Trim()
            : null;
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

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var name = dto.Name?.Trim() ?? "";
        var email = dto.Email?.Trim().ToLowerInvariant() ?? "";
        var password = dto.Password ?? "";
        var career = dto.Career?.Trim() ?? "";

        if (name.Length < 2 || name.Length > 80)
            return ApiError(400, "VALIDATION_ERROR",
                "El nombre debe tener entre 2 y 80 caracteres.");

        if (email.Length > 120 ||
            !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
            return ApiError(400, "VALIDATION_ERROR",
                "El correo no es valido.");

        if (password.Length < 8 || password.Length > 72 ||
            !Regex.IsMatch(password, "[A-Za-z]") ||
            !Regex.IsMatch(password, "[0-9]"))
            return ApiError(400, "VALIDATION_ERROR",
                "La contrasena debe incluir letras y numeros.");

        if (career.Length > 80)
            return ApiError(400, "VALIDATION_ERROR",
                "La carrera no puede superar 80 caracteres.");

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return ApiError(409, "EMAIL_TAKEN",
                "Ya existe una cuenta con ese correo.");

        var user = new User
        {
            Name = name,
            Email = email,
            Career = career
        };

        user.PasswordHash = _auth.HashPassword(user, password);

        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is Microsoft.Data.Sqlite.SqliteException se
            && se.SqliteExtendedErrorCode == 2067)
        {
            return ApiError(409, "EMAIL_TAKEN",
                "Ya existe una cuenta con ese correo.");
        }

        var token = await _auth.OpenSession(user);

        return StatusCode(201, new
        {
            user = await _auth.UserDto(user),
            token
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var email = dto.Email?.Trim().ToLowerInvariant() ?? "";
        var password = dto.Password ?? "";

        if (email.Length > 120 || password.Length > 72)
            return ApiError(400, "VALIDATION_ERROR",
                "Credenciales no validas.");

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !user.IsActive ||
            !_auth.VerifyPassword(user, password))
            return ApiError(401, "UNAUTHORIZED",
                "Correo o contrasena incorrectos.");

        var token = await _auth.OpenSession(user);

        return Ok(new
        {
            user = await _auth.UserDto(user),
            token
        });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await _auth.Authenticate(ReadToken());

        if (user == null)
            return ApiError(401, "UNAUTHORIZED",
                "La sesion no es valida o expiro.");

        return Ok(await _auth.UserDto(user));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var token = ReadToken();

        if (token != null)
            await _auth.Logout(token);

        return NoContent();
    }
}
