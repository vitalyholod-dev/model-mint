using Microsoft.EntityFrameworkCore;
using ModelMint.Persistence.EfCore;
using Xunit;

namespace ModelMint.Persistence.EfCore.Tests;

public class EfCoreModelAdapterTests
{
	private sealed class TestDbContext : DbContext
	{
		public DbSet<Customer> Customers => Set<Customer>();
		public DbSet<Order> Orders => Set<Order>();

		protected override void OnConfiguring(DbContextOptionsBuilder options)
				=> options.UseInMemoryDatabase("TestDb");

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<Customer>(entity =>
			{
				entity.HasKey(e => e.Id);
				entity.Property(e => e.Name).HasMaxLength(100);
				entity.Property(e => e.Email).HasMaxLength(255);
			});

			modelBuilder.Entity<Order>(entity =>
			{
				entity.HasKey(e => e.Id);
				entity.Property(e => e.Total).HasPrecision(18, 2);
			});
		}
	}

	private sealed class Customer
	{
		public int Id { get; set; }
		public string Name { get; set; } = "";
		public string? Email { get; set; }
		public int Age { get; set; }
		public DateTime CreatedAt { get; set; }
		public List<Order> Orders { get; set; } = new();
	}

	private sealed class Order
	{
		public int Id { get; set; }
		public int CustomerId { get; set; }
		public decimal Total { get; set; }
		public Customer? Customer { get; set; }
	}

	[Fact]
	public void ExtractAll_ShouldReturnAllEntities()
	{
		using var context = new TestDbContext();
		var model = context.Model;

		var descriptors = EfCoreModelAdapter.ExtractAll(model, "TestApp");

		Assert.Equal(2, descriptors.Count);
		Assert.Contains(descriptors, d => d.Name == "Customer");
		Assert.Contains(descriptors, d => d.Name == "Order");
	}

	[Fact]
	public void Extract_ShouldMapPropertiesCorrectly()
	{
		using var context = new TestDbContext();
		var model = context.Model;

		var descriptor = EfCoreModelAdapter.Extract(model, nameof(Customer), "TestApp");

		Assert.NotNull(descriptor);
		Assert.Equal("Customer", descriptor!.Name);

		var idProp = descriptor.Properties.First(p => p.Name == "Id");
		Assert.True(idProp.IsPrimaryKey);
		Assert.Equal("int", idProp.TypeName);

		var nameProp = descriptor.Properties.First(p => p.Name == "Name");
		Assert.Equal(100, nameProp.MaxLength);

		var emailProp = descriptor.Properties.First(p => p.Name == "Email");
		Assert.True(emailProp.IsNullable);
	}

	[Fact]
	public void Extract_ShouldMapRelations()
	{
		using var context = new TestDbContext();
		var model = context.Model;

		var descriptor = EfCoreModelAdapter.Extract(model, nameof(Customer), "TestApp");

		Assert.NotNull(descriptor);
		var ordersRel = descriptor!.Relations.FirstOrDefault(r => r.Name == "Orders");
		Assert.NotNull(ordersRel);
		Assert.True(ordersRel!.IsCollection);
		Assert.Equal("Order", ordersRel.TargetTypeName);
	}

	[Fact]
	public void Extract_UnknownEntity_ShouldReturnNull()
	{
		using var context = new TestDbContext();
		var model = context.Model;

		var descriptor = EfCoreModelAdapter.Extract(model, "NonExistent", "TestApp");

		Assert.Null(descriptor);
	}

	[Fact]
	public void Extract_ShouldIncludeEfMetadata()
	{
		using var context = new TestDbContext();
		var model = context.Model;

		var descriptor = EfCoreModelAdapter.Extract(model, nameof(Customer), "TestApp");

		Assert.NotNull(descriptor);
		Assert.True(descriptor!.Metadata.ContainsKey("ef_table_name"));
	}
}
