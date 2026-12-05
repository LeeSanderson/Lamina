using Microsoft.EntityFrameworkCore;

namespace Folio.Notifications;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    private const int KindMaxLength = 50;
    private const int EmailMaxLength = 320;
    private const int TextMaxLength = 200;
    private const int BaggageMaxLength = 8192;

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var message = modelBuilder.Entity<OutboxMessage>();
        message.ToTable("outbox");
        message.HasKey(m => m.Id);
        message.Property(m => m.Id).HasColumnName("id").ValueGeneratedNever();
        message.Property(m => m.OrderId).HasColumnName("order_id");
        message.Property(m => m.Kind).HasColumnName("kind").HasMaxLength(KindMaxLength);
        message.HasIndex(m => new { m.OrderId, m.Kind }).IsUnique();
        message.Property(m => m.Recipient).HasColumnName("recipient").HasMaxLength(EmailMaxLength);
        message.Property(m => m.TrackingReference).HasColumnName("tracking_reference").HasMaxLength(TextMaxLength);
        message.Property(m => m.TestContext).HasColumnName("test_context").HasMaxLength(BaggageMaxLength);
        message.Property(m => m.CreatedAt).HasColumnName("created_at");
        message.Property(m => m.Attempts).HasColumnName("attempts");
        message.Property(m => m.NextAttemptAt).HasColumnName("next_attempt_at");
        message.Property(m => m.SentAt).HasColumnName("sent_at");
        message.HasIndex(m => m.NextAttemptAt).HasFilter("sent_at IS NULL");
    }
}
