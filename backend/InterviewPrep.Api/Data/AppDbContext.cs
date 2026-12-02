using InterviewPrep.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InterviewPrep.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<InterviewSession> Sessions => Set<InterviewSession>();
    public DbSet<InterviewQuestion> Questions => Set<InterviewQuestion>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();

        b.Entity<InterviewSession>()
            .HasOne(s => s.User)
            .WithMany(u => u.Sessions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<InterviewQuestion>()
            .HasOne(q => q.Session)
            .WithMany(s => s.Questions)
            .HasForeignKey(q => q.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
