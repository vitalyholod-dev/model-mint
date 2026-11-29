using ModelMint.Core;

namespace ModelMint.Templates.Tests;

/// <summary>
/// Shared test model descriptors.
/// </summary>
public static class TestModels
{
	public static IModelDescriptor Customer { get; } = new CustomerModel();

	private sealed class CustomerModel : IModelDescriptor
	{
		public string Name => "Customer";
		public string Namespace => "TestApp";
		public bool IsAbstract => false;
		public string? BaseTypeName => null;
		public IReadOnlyDictionary<string, object?> Metadata { get; } = new Dictionary<string, object?>();

		public IReadOnlyList<IPropertyDescriptor> Properties { get; } = new IPropertyDescriptor[]
		{
			new TestProp("Id", "int", isPrimaryKey: true),
			new TestProp("Name", "string", isNullable: true, maxLength: 100),
			new TestProp("Email", "string", isNullable: true, maxLength: 255),
			new TestProp("Age", "int"),
			new TestProp("CreatedAt", "DateTime")
		};

		public IReadOnlyList<IRelationDescriptor> Relations { get; } = new IRelationDescriptor[]
		{
			new TestRel("Orders", "Order", isCollection: true, isRequired: false)
		};
	}

	private sealed class TestProp : IPropertyDescriptor
	{
		public TestProp(string name, string typeName, bool isNullable = false, bool isPrimaryKey = false, int? maxLength = null)
		{
			Name = name;
			TypeName = typeName;
			IsNullable = isNullable;
			IsPrimaryKey = isPrimaryKey;
			MaxLength = maxLength;
		}

		public string Name { get; }
		public string TypeName { get; }
		public bool IsNullable { get; }
		public bool IsPrimaryKey { get; }
		public bool IsForeignKey => false;
		public int? MaxLength { get; }
		public string? DefaultValue => null;
		public bool IsReadOnly => false;
		public bool IsComputed => false;
	}

	private sealed class TestRel : IRelationDescriptor
	{
		public TestRel(string name, string target, bool isCollection, bool isRequired)
		{
			Name = name;
			TargetTypeName = target;
			IsCollection = isCollection;
			IsRequired = isRequired;
		}

		public string Name { get; }
		public string TargetTypeName { get; }
		public bool IsCollection { get; }
		public bool IsRequired { get; }
		public bool IsInverse => false;
		public string? ForeignKeyName => null;
	}
}
