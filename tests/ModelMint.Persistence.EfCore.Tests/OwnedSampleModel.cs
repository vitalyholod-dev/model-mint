using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ModelMint.Persistence.EfCore.Tests;

/// <summary>
/// A model that holds owned types: an address of a shipment written as one JSON value, the same
/// address type written as plain columns a second time, a list of parcels in one JSON value, and a
/// point nested in the address. It is the shape the extractor must read and the configuration
/// generator must write back.
/// </summary>
public class Shipment
{
	public Guid Id { get; set; }

	public string Reference { get; set; } = string.Empty;

	public DeliveryAddress ShippingAddress { get; set; } = null!;

	public DeliveryAddress? BillingAddress { get; set; }

	public List<Parcel> Parcels { get; set; } = [];
}

public class DeliveryAddress
{
	public string Line1 { get; set; } = string.Empty;

	public string City { get; set; } = string.Empty;

	public GeoPoint? Geo { get; set; }
}

public class Parcel
{
	public string Tracking { get; set; } = string.Empty;

	public GeoPoint? Geo { get; set; }
}

public class GeoPoint
{
	public decimal Latitude { get; set; }

	public decimal Longitude { get; set; }
}

public class ShippingContext : DbContext
{
	private readonly string _name = "shipping-" + Guid.NewGuid().ToString("N");

	public DbSet<Shipment> Shipments => Set<Shipment>();

	protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
			optionsBuilder.UseInMemoryDatabase(_name);

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Shipment>(entity =>
		{
			entity.Property(shipment => shipment.Reference).HasMaxLength(32);

			entity.OwnsOne(shipment => shipment.ShippingAddress, address =>
			{
				address.ToJson();
				address.Property(a => a.Line1).HasMaxLength(256);
				address.Property(a => a.City).HasMaxLength(256);
				address.OwnsOne(a => a.Geo, ConfigureGeo);
			});

			entity.OwnsOne(shipment => shipment.BillingAddress, address =>
			{
				address.Property(a => a.Line1).HasMaxLength(256);
				address.Property(a => a.City).HasMaxLength(256);
				address.OwnsOne(a => a.Geo, ConfigureGeo);
			});

			entity.OwnsMany(shipment => shipment.Parcels, parcel =>
			{
				parcel.ToJson();
				parcel.Property(p => p.Tracking).HasMaxLength(32);
				parcel.OwnsOne(p => p.Geo, ConfigureGeo);
			});
		});
	}

	/// <summary>The nested point is written the same way wherever it is held.</summary>
	private static void ConfigureGeo<T>(OwnedNavigationBuilder<T, GeoPoint> point)
			where T : class
	{
		point.Property(geo => geo.Latitude).HasPrecision(18, 4);
		point.Property(geo => geo.Longitude).HasPrecision(18, 4);
	}
}
