using Microsoft.EntityFrameworkCore;

namespace Folio.Fulfilment;

public sealed class FulfilmentDbContext(DbContextOptions<FulfilmentDbContext> options) : DbContext(options)
{
    private const int EnumMaxLength = 30;
    private const int EmailMaxLength = 320;
    private const int TextMaxLength = 200;
    private const int BaggageMaxLength = 8192;

    public DbSet<Shipment> Shipments => Set<Shipment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var shipment = modelBuilder.Entity<Shipment>();
        shipment.ToTable("shipments");
        shipment.HasKey(s => s.Id);
        shipment.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        shipment.Property(s => s.OrderId).HasColumnName("order_id");
        shipment.HasIndex(s => s.OrderId).IsUnique();
        shipment.Property(s => s.CustomerEmail).HasColumnName("customer_email").HasMaxLength(EmailMaxLength);
        shipment.Property(s => s.Items).HasColumnName("items");
        shipment.Property(s => s.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(EnumMaxLength);
        shipment.HasIndex(s => s.Status);
        shipment.Property(s => s.CarrierShipmentId).HasColumnName("carrier_shipment_id").HasMaxLength(TextMaxLength);
        shipment.HasIndex(s => s.CarrierShipmentId);
        shipment.Property(s => s.TrackingReference).HasColumnName("tracking_reference").HasMaxLength(TextMaxLength);
        shipment.Property(s => s.TestContext).HasColumnName("test_context").HasMaxLength(BaggageMaxLength);
        shipment.Property(s => s.CreatedAt).HasColumnName("created_at");
        shipment.Ignore(s => s.Booking);
    }
}
