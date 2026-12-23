using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LetovoSchedule.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{

    public DbSet<ScheduleEvent> Events => Set<ScheduleEvent>();
    public DbSet<EventRegistration> EventRegistrations => Set<EventRegistration>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ScheduleEvent>(entity =>
        {
            entity.ToTable("Events", t =>
            {
                t.HasCheckConstraint("CK_Events_Title_NotEmpty", "length(btrim(\"Title\")) > 0");
                t.HasCheckConstraint("CK_Events_Description_NotEmpty", "length(btrim(\"Description\")) > 0");
                t.HasCheckConstraint("CK_Events_Title_Length", "char_length(\"Title\") <= 200");
                t.HasCheckConstraint("CK_Events_Scope_Valid", "\"Scope\" IN (0, 1)");
            });
            entity.Property(e => e.StartsAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(4000).IsRequired();
            entity.Property(e => e.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(e => e.Scope).HasConversion<int>();

            // Оптимистическая блокировка через системный столбец xmin PostgreSQL.
            entity.Property(e => e.Version).IsRowVersion();

            // Индексы под реальные запросы: сортировка расписания по дате
            // и выборка мероприятий автора для проверки прав.
            entity.HasIndex(e => e.StartsAt).HasDatabaseName("IX_Events_StartsAt");
            entity.HasIndex(e => e.OwnerUserId).HasDatabaseName("IX_Events_OwnerUserId");
            // Школьные события не должны дублироваться (частичный уникальный индекс).
            entity.HasIndex(e => new { e.Title, e.StartsAt })
                .IsUnique()
                .HasFilter("\"Scope\" = 0")
                .HasDatabaseName("UX_Events_School_Title_StartsAt");
            // Личные события уникальны внутри одного владельца.
            entity.HasIndex(e => new { e.OwnerUserId, e.Title, e.StartsAt })
                .IsUnique()
                .HasFilter("\"Scope\" = 1")
                .HasDatabaseName("UX_Events_Personal_Owner_Title_StartsAt");

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Events_AspNetUsers_OwnerUserId");
        });

        builder.Entity<EventRegistration>(entity =>
        {
            entity.ToTable("EventRegistrations");
            entity.Property(e => e.UserId).HasMaxLength(450).IsRequired();
            entity.Property(e => e.RegisteredAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => new { e.EventId, e.UserId }).IsUnique().HasDatabaseName("UX_EventRegistrations_Event_User");
            entity.HasIndex(e => e.UserId).HasDatabaseName("IX_EventRegistrations_UserId");

            entity.HasOne(e => e.Event)
                .WithMany()
                .HasForeignKey(e => e.EventId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_EventRegistrations_Events_EventId");

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_EventRegistrations_AspNetUsers_UserId");
        });

        builder.Entity<Feedback>(entity =>
        {
            entity.ToTable("Feedbacks", t =>
            {
                t.HasCheckConstraint("CK_Feedbacks_Message_NotEmpty", "length(btrim(\"Message\")) > 0");
            });
            entity.Property(e => e.Message).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.Contact).HasMaxLength(200);
            entity.Property(e => e.AuthorUserId).HasMaxLength(450);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => e.CreatedAt).HasDatabaseName("IX_Feedbacks_CreatedAt");
            entity.HasIndex(e => e.AuthorUserId).HasDatabaseName("IX_Feedbacks_AuthorUserId");
        });
    }
}
