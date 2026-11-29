using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Data;
using InnovationHub.Api.Models;

namespace InnovationHub.Api.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthService(AppDbContext db)
    {
        _db = db;
    }

    public string HashPassword(User user, string password)
    {
        return _hasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password)
    {
        return _hasher.VerifyHashedPassword(
            user, user.PasswordHash, password
        ) != PasswordVerificationResult.Failed;
    }

    public static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token))
        );
    }

    public async Task<string> OpenSession(User user)
    {
        var token = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32)
        );

        _db.Sessions.Add(new Session
        {
            UserId = user.Id,
            TokenHash = HashToken(token),
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        });

        await _db.SaveChangesAsync();
        return token;
    }

    public async Task<User?> Authenticate(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var hash = HashToken(token);

        var session = await _db.Sessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s =>
                s.TokenHash == hash &&
                s.ExpiresAt > DateTime.UtcNow &&
                s.User.IsActive);

        return session?.User;
    }

    public async Task Logout(string token)
    {
        var hash = HashToken(token);

        await _db.Sessions
            .Where(s => s.TokenHash == hash)
            .ExecuteDeleteAsync();
    }

    public async Task<object> UserDto(User user)
    {
        var skills = await _db.UserSkills
            .Where(s => s.UserId == user.Id)
            .Select(s => s.Skill.Name)
            .ToListAsync();

        return new
        {
            user.Id,
            user.Name,
            user.Email,
            user.Career,
            user.Bio,
            user.Availability,
            user.CreatedAt,
            skills
        };
    }
}
