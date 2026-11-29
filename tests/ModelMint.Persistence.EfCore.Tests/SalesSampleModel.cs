using Microsoft.EntityFrameworkCore;

namespace ModelMint.Persistence.EfCore.Tests;

/// <summary>
/// The Sales domain as an EF Core model: table-per-hierarchy inheritance, comments, facets, a
/// computed column, a converted collection and a foreign key. It is the same shape the README shows.
/// </summary>
public abstract class AuditedEntity
{
	public Guid Id { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime? UpdatedAt { get; set; }
}

public class Customer : AuditedEntity
{
	public string? Email { get; set; }

	public string FullName { get; set; } = string.Empty;

	public bool IsVip { get; set; }

	public List<string> Tags { get; set; } = [];

	public List<Order> Orders { get; set; } = [];
}

public class Order : AuditedEntity
{
	public string Number { get; set; } = string.Empty;

	public decimal Total { get; set; }

	public decimal? Discount { get; set; }

	public DateTime PlacedAt { get; set; }

	public string? Note { get; set; }

	public Guid CustomerId { get; set; }

	public Customer Customer { get; set; } = null!;

	public List<OrderLine> Lines { get; set; } = [];
}

public class OrderLine
{
	public Guid Id { get; set; }

	public string Sku { get; set; } = string.Empty;

	public int Quantity { get; set; }

	public decimal UnitPrice { get; set; }

	public decimal LineTotal { get; set; }

	public Guid OrderId { get; set; }

	public Order Order { get; set; } = null!;
}

public class SalesContext : DbContext
{
	private readonly string _name = "sales-" + Guid.NewGuid().ToString("N");

	public DbSet<AuditedEntity> Entities => Set<AuditedEntity>();

	public DbSet<Customer> Customers => Set<Customer>();

	public DbSet<Order> Orders => Set<Order>();

	public DbSet<OrderLine> OrderLines => Set<OrderLine>();

	protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
			optionsBuilder.UseInMemoryDatabase(_name);

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<AuditedEntity>()
				.ToTable("audit_rows")
				.Property(entity => entity.CreatedAt)
				.HasComment("Moment the row was created.");

		modelBuilder.Entity<Customer>(entity =>
		{
			entity.Property(customer => customer.FullName)
					.HasMaxLength(256)
					.HasComment("Name as the customer writes it.");

			entity.Property(customer => customer.Tags)
					.HasConversion(
							tags => string.Join(",", tags),
							text => text.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList());
		});

		modelBuilder.Entity<Order>(entity =>
		{
			entity.Property(order => order.Number)
					.HasMaxLength(32)
					.HasComment("Number as it is printed on the invoice.");

			entity.Property(order => order.Total).HasPrecision(18, 2);
			entity.Property(order => order.Discount).HasPrecision(18, 2);
		});

		modelBuilder.Entity<OrderLine>(entity =>
		{
			entity.Property(line => line.Sku).HasMaxLength(32);
			entity.Property(line => line.Quantity).HasDefaultValue(1);
			entity.Property(line => line.UnitPrice).HasPrecision(18, 2);
			entity.Property(line => line.LineTotal).HasPrecision(18, 2).ValueGeneratedOnAddOrUpdate();
		});
	}
}

/// <summary>A model the type factory has no semantic name for.</summary>
public class UntypedEntity
{
	public Guid Id { get; set; }

	public TimeSpan DeliveryWindow { get; set; }
}

public class UntypedContext : DbContext
{
	private readonly string _name = "untyped-" + Guid.NewGuid().ToString("N");

	public DbSet<UntypedEntity> Entities => Set<UntypedEntity>();

	protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
			optionsBuilder.UseInMemoryDatabase(_name);
}
