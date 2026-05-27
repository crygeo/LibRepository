using LibEvents.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibEvents.Data;

public class EventsDbContext : DbContext
{
    public EventsDbContext(DbContextOptions<EventsDbContext> options) : base(options) { }

    public DbSet<Build>          Builds          { get; set; }
    public DbSet<BuildGroup>     BuildGroups     { get; set; }
    public DbSet<BuildGroupSlot> BuildGroupSlots { get; set; }
    public DbSet<GuildEvent>       GuildEvents       { get; set; }
    public DbSet<EventParticipant> EventParticipants { get; set; }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Build>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
            b.Property(x => x.PotionQuantity).HasDefaultValue(1);
            b.Property(x => x.FoodQuantity).HasDefaultValue(1);
        });

        mb.Entity<BuildGroup>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        });

        mb.Entity<BuildGroupSlot>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Emoji).HasMaxLength(10).IsRequired(false);
            b.HasOne(x => x.BuildGroup)
             .WithMany(x => x.Slots)
             .HasForeignKey(x => x.BuildGroupId)
             .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Build)
             .WithMany(x => x.GroupSlots)
             .HasForeignKey(x => x.BuildId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<GuildEvent>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(150);
            b.Property(x => x.Status).HasConversion<int>();
            b.Property(x => x.ScheduledAt).IsRequired(false);
            b.Property(x => x.DiscordMessageId).IsRequired(false);
            b.Property(x => x.DiscordChannelId).IsRequired(false);
            b.Ignore(x => x.IsPublished);
            b.Property(x => x.InProgressStartedAt).IsRequired(false);
            b.Property(x => x.ElapsedBeforePause)
             .HasDefaultValue(TimeSpan.Zero)
             .HasConversion(
                 v => v.ToString("c"),
                 v => TimeSpan.Parse(v));
            b.Property(x => x.CancelledFromStatus)
             .HasConversion<int?>()
             .IsRequired(false);
            b.Property(x => x.CancelledElapsedTime)
             .IsRequired(false)
             .HasConversion(
                 v => v.HasValue ? v.Value.ToString("c") : null,
                 v => v != null ? TimeSpan.Parse(v) : (TimeSpan?)null);
            b.HasOne(x => x.BuildGroup)
             .WithMany()
             .HasForeignKey(x => x.BuildGroupId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        mb.Entity<EventParticipant>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.DiscordUsername).IsRequired().HasMaxLength(100);
            b.Property(x => x.DiscordNickname).IsRequired(false).HasMaxLength(100);
            b.HasOne(x => x.Event)
             .WithMany(x => x.Participants)
             .HasForeignKey(x => x.EventId)
             .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Build)
             .WithMany()
             .HasForeignKey(x => x.BuildId)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
