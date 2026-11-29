using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Models;

namespace InnovationHub.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<UserSkill> UserSkills => Set<UserSkill>();
    public DbSet<Initiative> Initiatives => Set<Initiative>();
    public DbSet<InitiativeSkill> InitiativeSkills => Set<InitiativeSkill>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Session> Sessions => Set<Session>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(x => x.Email)
            .IsUnique();

        modelBuilder.Entity<Skill>()
            .HasIndex(x => x.Key)
            .IsUnique();

        modelBuilder.Entity<UserSkill>()
            .HasKey(x => new { x.UserId, x.SkillId });

        modelBuilder.Entity<InitiativeSkill>()
            .HasKey(x => new { x.InitiativeId, x.SkillId });

        modelBuilder.Entity<TeamMember>()
            .HasKey(x => new { x.InitiativeId, x.UserId });

        modelBuilder.Entity<Project>()
            .HasIndex(x => x.InitiativeId)
            .IsUnique();

        modelBuilder.Entity<Session>()
            .HasIndex(x => x.TokenHash)
            .IsUnique();

        modelBuilder.Entity<Session>()
            .HasIndex(x => x.ExpiresAt);

        modelBuilder.Entity<Request>()
            .HasIndex(x => new { x.InitiativeId, x.ApplicantId })
            .IsUnique()
            .HasFilter("\"Status\" = 'pendiente'");

        modelBuilder.Entity<Initiative>()
            .HasIndex(x => new { x.Type, x.Category, x.CreatedAt });

        foreach (var relationship in modelBuilder.Model
            .GetEntityTypes()
            .SelectMany(x => x.GetForeignKeys()))
        {
            relationship.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
