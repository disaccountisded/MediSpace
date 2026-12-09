using Microsoft.EntityFrameworkCore;
using MultiMediaRoomReservationSystem.Models;

namespace MultiMediaRoomReservationSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ReservationAttachment> ReservationAttachments => Set<ReservationAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.ReservationDate).HasColumnType("date");
            entity.Property(r => r.StartTime).HasColumnType("time");
            entity.Property(r => r.EndTime).HasColumnType("time");
            entity.Property(r => r.ApprovedEndTime).HasColumnType("time");
            entity.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
            entity.Ignore(r => r.EffectiveEndTime);

            entity.HasIndex(r => new { r.ReservationDate, r.StartTime, r.EndTime });

            entity.HasOne(r => r.User)
                .WithMany(u => u.Reservations)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(r => r.Attachment)
                .WithOne(a => a.Reservation)
                .HasForeignKey<ReservationAttachment>(a => a.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
