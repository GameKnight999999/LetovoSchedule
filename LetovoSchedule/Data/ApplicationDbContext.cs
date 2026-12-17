using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LetovoSchedule.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ScheduleEvent> Events => Set<ScheduleEvent>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ScheduleEvent>(entity =>
        {
            entity.Property(e => e.StartsAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).IsRequired();
        });

        builder.Entity<Feedback>(entity =>
        {
            entity.Property(e => e.Message).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.Contact).HasMaxLength(200);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone");
        });
    }
}
