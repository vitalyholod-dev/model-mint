using System.Text.RegularExpressions;

namespace ModelMint.Core.Types;

/// <summary>
/// Registry of semantic data types and the per-language names they resolve to.
/// Types come from three places: built in, declared by a domain file, or derived from a
/// parametrized name such as "string256".
/// </summary>
public sealed class TypeFactory
{
	private static readonly Regex ParametrizedPattern = new(
			@"^(?<base>string|char|binary)(?<length>\d{1,4})$",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private readonly Dictionary<string, DataType> _types = new(StringComparer.OrdinalIgnoreCase);

	public TypeFactory() : this(includeBuiltInTypes: true)
	{
	}

	public TypeFactory(bool includeBuiltInTypes)
	{
		if (!includeBuiltInTypes)
			return;

		foreach (var type in BuiltInTypes)
			_types[type.Name] = type;
	}

	/// <summary>A factory holding the built-in semantic types.</summary>
	public static TypeFactory CreateDefault() => new();

	/// <summary>Names currently known to the factory, sorted.</summary>
	public IReadOnlyList<string> KnownTypes =>
			_types.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();

	/// <summary>Adds or replaces a type, and returns the factory so calls can be chained.</summary>
	public TypeFactory Register(DataType type)
	{
		ArgumentNullException.ThrowIfNull(type);
		if (string.IsNullOrWhiteSpace(type.Name))
			throw new ArgumentException("A data type must have a name.", nameof(type));

		_types[type.Name] = type;
		return this;
	}

	/// <summary>Resolves a type name, deriving parametrized names such as "string256" on the fly.</summary>
	public bool TryResolve(string typeName, out DataType? type)
	{
		type = null;
		if (string.IsNullOrWhiteSpace(typeName))
			return false;

		if (_types.TryGetValue(typeName, out var known))
		{
			type = known;
			return true;
		}

		var match = ParametrizedPattern.Match(typeName);
		if (!match.Success)
			return false;

		type = BuildParametrized(match.Groups["base"].Value, int.Parse(match.Groups["length"].Value));
		_types[type.Name] = type;
		return true;
	}

	/// <exception cref="UnknownTypeException">The name is neither registered nor derivable.</exception>
	public DataType Resolve(string typeName)
	{
		if (TryResolve(typeName, out var type) && type is not null)
			return type;

		throw new UnknownTypeException(typeName, KnownTypes);
	}

	/// <summary>
	/// Reverse mapping used by persistence adapters: a CLR type plus the facets the store
	/// reports, expressed as a semantic type. A decimal(18,2) column becomes "money", a
	/// varchar(256) column becomes "string256".
	/// </summary>
	public DataType ResolveClrType(Type clrType, int? maxLength = null, int? precision = null, int? scale = null)
	{
		ArgumentNullException.ThrowIfNull(clrType);
		var type = Nullable.GetUnderlyingType(clrType) ?? clrType;

		// An enum is stored as the numbers behind it, so it resolves like its underlying type.
		if (type.IsEnum)
			type = Enum.GetUnderlyingType(type);

		if (type == typeof(string))
			return maxLength is > 0 ? Resolve($"string{maxLength}") : Resolve("string");
		if (type == typeof(char))
			return maxLength is > 1 ? Resolve($"string{maxLength}") : Resolve("string1");
		if (type == typeof(Guid))
			return Resolve("guid");
		if (type == typeof(bool))
			return Resolve("bool");
		if (type == typeof(DateOnly))
			return Resolve("date");
		if (type == typeof(DateTime) || type == typeof(DateTimeOffset))
			return Resolve("datetime");
		if (type == typeof(long))
			return Resolve("bigint");
		if (type == typeof(double))
			return Resolve("double");
		if (type == typeof(float))
			return Resolve("float");
		if (IsInteger(type))
			return Resolve("integer");
		if (type == typeof(byte[]))
			return maxLength is > 0 ? Resolve($"binary{maxLength}") : Resolve("binary");

		if (type != typeof(decimal))
			throw new UnknownTypeException(clrType.FullName ?? clrType.Name, KnownTypes);

		if (precision is null && scale is null)
			return Resolve("money");

		return ResolveDecimal(precision ?? 18, scale ?? 2);
	}

	private static bool IsInteger(Type type) =>
			type == typeof(int) || type == typeof(short) || type == typeof(byte) ||
			type == typeof(uint) || type == typeof(ushort) || type == typeof(ulong) || type == typeof(sbyte);

	/// <summary>
	/// A decimal with declared facets: a type already registered with the same precision and scale
	/// is reused, so a numeric(18, 2) column reads back as "money" instead of a second name for the
	/// same thing. Only a new combination gets a name of its own.
	/// </summary>
	private DataType ResolveDecimal(int precision, int scale)
	{
		var existing = _types.Values.FirstOrDefault(known =>
				known.Kind == TypeKind.Decimal && known.Precision == precision && known.Scale == scale);
		if (existing is not null)
			return existing;

		var declared = new DataType(
				$"number{precision}_{scale}",
				TypeKind.Decimal,
				"decimal",
				"number",
				$"numeric({precision}, {scale})",
				Precision: precision,
				Scale: scale,
				Description: $"Numeric value with {precision} digits, {scale} of them fractional.");

		Register(declared);
		return declared;
	}

	private static DataType BuildParametrized(string baseName, int length) => baseName.ToLowerInvariant() switch
	{
		"string" => new DataType(
				$"string{length}", TypeKind.String, "string", "string", $"nvarchar({length})",
				MaxLength: length, Description: $"String of at most {length} characters."),
		"char" => new DataType(
				$"char{length}", TypeKind.String, "string", "string", $"char({length})",
				MaxLength: length, Description: $"Fixed-width string of {length} characters."),
		_ => new DataType(
				$"binary{length}", TypeKind.Binary, "byte[]", "string", $"varbinary({length})",
				MaxLength: length, Description: $"Binary value of at most {length} bytes.")
	};

	private static readonly DataType[] BuiltInTypes =
	[
		new("id", TypeKind.Guid, "Guid", "string", "uniqueidentifier",
				Description: "Entity identifier."),
		new("guid", TypeKind.Guid, "Guid", "string", "uniqueidentifier",
				Description: "Globally unique identifier."),
		new("string", TypeKind.String, "string", "string", "nvarchar(max)",
				Description: "Text of unbounded length."),
		new("text", TypeKind.Text, "string", "string", "nvarchar(max)",
				Description: "Long text, never compared for equality."),
		new("bool", TypeKind.Boolean, "bool", "boolean", "bit",
				Description: "True or false."),
		new("integer", TypeKind.Integer, "int", "number", "int",
				Description: "32-bit whole number."),
		new("bigint", TypeKind.Integer, "long", "number", "bigint",
				Description: "64-bit whole number."),
		new("number", TypeKind.Decimal, "decimal", "number", "numeric(18, 4)",
				Precision: 18, Scale: 4, Description: "General-purpose decimal number."),
		new("money", TypeKind.Decimal, "decimal", "number", "numeric(18, 2)",
				Precision: 18, Scale: 2, Description: "Money amount: numeric(18, 2) in T-SQL, decimal in C#, number in TypeScript."),
		new("double", TypeKind.Floating, "double", "number", "float",
				Description: "Approximate 64-bit number; not for money."),
		new("float", TypeKind.Floating, "float", "number", "real",
				Description: "Approximate 32-bit number; not for money."),
		new("datetime", TypeKind.DateTime, "DateTime", "string", "datetime2",
				Description: "Date and time."),
		new("date", TypeKind.DateTime, "DateTime", "string", "date",
				Description: "Calendar date."),
		new("binary", TypeKind.Binary, "byte[]", "string", "varbinary(max)",
				Description: "Binary value of unbounded length.")
	];
}
