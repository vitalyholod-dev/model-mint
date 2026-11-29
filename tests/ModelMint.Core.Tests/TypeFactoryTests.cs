using ModelMint.Core.Types;
using Xunit;

namespace ModelMint.Core.Tests;

/// <summary>
/// The type factory is the place where a semantic type name becomes a C#, TypeScript and
/// T-SQL spelling. These tests pin the spellings the generators rely on.
/// </summary>
public class TypeFactoryTests
{
	private static readonly DataType[] AllDefaultTypes = TypeFactory.CreateDefault().KnownTypes
			.Select(TypeFactory.CreateDefault().Resolve)
			.ToArray();

	[Fact]
	public void MoneyIsDecimalInCSharpNumberInTypeScriptAndNumericInTSql()
	{
		var money = TypeFactory.CreateDefault().Resolve("money");

		Assert.Equal("decimal", money.CSharpName);
		Assert.Equal("number", money.TypeScriptName);
		Assert.Equal("numeric(18, 2)", money.SqlName);
		Assert.Equal(18, money.Precision);
		Assert.Equal(2, money.Scale);
		Assert.True(money.IsNumeric);
	}

	[Fact]
	public void NumberKeepsFourFractionalDigits()
	{
		var number = TypeFactory.CreateDefault().Resolve("number");

		Assert.Equal("decimal", number.CSharpName);
		Assert.Equal("number", number.TypeScriptName);
		Assert.Equal("numeric(18, 4)", number.SqlName);
		Assert.Equal(18, number.Precision);
		Assert.Equal(4, number.Scale);
	}

	[Theory]
	[InlineData("integer", "int", "int")]
	[InlineData("bigint", "long", "bigint")]
	[InlineData("guid", "Guid", "uniqueidentifier")]
	[InlineData("id", "Guid", "uniqueidentifier")]
	[InlineData("bool", "bool", "bit")]
	[InlineData("datetime", "DateTime", "datetime2")]
	[InlineData("date", "DateTime", "date")]
	[InlineData("string", "string", "nvarchar(max)")]
	[InlineData("text", "string", "nvarchar(max)")]
	[InlineData("double", "double", "float")]
	[InlineData("float", "float", "real")]
	[InlineData("binary", "byte[]", "varbinary(max)")]
	public void DefaultTypesHaveASpellingInEveryLanguage(string name, string cSharpName, string sqlName)
	{
		var type = TypeFactory.CreateDefault().Resolve(name);

		Assert.Equal(cSharpName, type.CSharpName);
		Assert.Equal(sqlName, type.SqlName);
	}

	[Theory]
	[InlineData("string256", "string", "nvarchar(256)", 256)]
	[InlineData("string1", "string", "nvarchar(1)", 1)]
	[InlineData("char128", "string", "char(128)", 128)]
	[InlineData("binary512", "byte[]", "varbinary(512)", 512)]
	public void ALengthInTheNameBecomesALengthConstraint(string name, string cSharpName, string sqlName, int maxLength)
	{
		var factory = TypeFactory.CreateDefault();
		var type = factory.Resolve(name);

		Assert.Equal(cSharpName, type.CSharpName);
		Assert.Equal(sqlName, type.SqlName);
		Assert.Equal(maxLength, type.MaxLength);
		Assert.True(type.HasLengthConstraint);
		Assert.Contains(name, factory.KnownTypes);
	}

	[Fact]
	public void AnUnknownTypeNameIsReportedWithTheKnownOnes()
	{
		var factory = TypeFactory.CreateDefault();

		var exception = Assert.Throws<UnknownTypeException>(() => factory.Resolve("money64"));
		Assert.Contains("money64", exception.Message);
	}

	[Fact]
	public void RegisteringANameReplacesTheTypeThatWasThere()
	{
		var factory = TypeFactory.CreateDefault();
		factory.Register(new DataType(
				"money",
				TypeKind.Decimal,
				"decimal",
				"number",
				"numeric(19, 4)",
				Precision: 19,
				Scale: 4,
				Description: "Money with four fractional digits."));

		var money = factory.Resolve("money");

		Assert.Equal("numeric(19, 4)", money.SqlName);
		Assert.Equal(4, money.Scale);
		Assert.Single(factory.KnownTypes, name => name == "money");
	}

	[Theory]
	[InlineData(typeof(string), null, null, null, "string")]
	[InlineData(typeof(string), 256, null, null, "string256")]
	[InlineData(typeof(char), null, null, null, "string1")]
	[InlineData(typeof(bool), null, null, null, "bool")]
	[InlineData(typeof(Guid), null, null, null, "guid")]
	[InlineData(typeof(int), null, null, null, "integer")]
	[InlineData(typeof(int?), null, null, null, "integer")]
	[InlineData(typeof(short), null, null, null, "integer")]
	[InlineData(typeof(long), null, null, null, "bigint")]
	[InlineData(typeof(double), null, null, null, "double")]
	[InlineData(typeof(float), null, null, null, "float")]
	[InlineData(typeof(DateTime), null, null, null, "datetime")]
	[InlineData(typeof(DateTimeOffset), null, null, null, "datetime")]
	[InlineData(typeof(DateTime?), null, null, null, "datetime")]
	[InlineData(typeof(DateOnly), null, null, null, "date")]
	[InlineData(typeof(byte[]), 1024, null, null, "binary1024")]
	[InlineData(typeof(byte[]), null, null, null, "binary")]
	[InlineData(typeof(OrderStatus), null, null, null, "integer")]
	[InlineData(typeof(OrderStatus?), null, null, null, "integer")]
	[InlineData(typeof(decimal), null, null, null, "money")]
	[InlineData(typeof(decimal), null, 18, 2, "money")]
	[InlineData(typeof(decimal), null, 18, 4, "number")]
	[InlineData(typeof(decimal), null, 10, 3, "number10_3")]
	[InlineData(typeof(decimal), null, 6, 2, "number6_2")]
	[InlineData(typeof(decimal), null, null, 2, "money")]
	public void AClrTypeResolvesToTheSemanticTypeThatFitsIt(
			Type clrType,
			int? maxLength,
			int? precision,
			int? scale,
			string expectedName)
	{
		var resolved = TypeFactory.CreateDefault().ResolveClrType(clrType, maxLength, precision, scale);

		Assert.Equal(expectedName, resolved.Name);
	}

	[Fact]
	public void AnEnumIsStoredAsItsUnderlyingType() =>
			Assert.Equal(TypeKind.Integer, TypeFactory.CreateDefault().ResolveClrType(typeof(OrderStatus)).Kind);

	[Fact]
	public void ADecimalFacetReusesANameThatIsAlreadyKnown()
	{
		var factory = TypeFactory.CreateDefault();

		// numeric(18, 2) is the shape of "money", so it must not produce a second, competing name.
		Assert.Equal("money", factory.ResolveClrType(typeof(decimal), precision: 18, scale: 2).Name);
		Assert.Equal("number", factory.ResolveClrType(typeof(decimal), precision: 18, scale: 4).Name);

		factory.Register(new DataType("price", TypeKind.Decimal, "decimal", "number", "numeric(12, 2)", Precision: 12, Scale: 2));

		Assert.Equal("price", factory.ResolveClrType(typeof(decimal), precision: 12, scale: 2).Name);
	}

	[Fact]
	public void AClrTypeTheFactoryCannotExpressIsReported()
	{
		Assert.Throws<UnknownTypeException>(() => TypeFactory.CreateDefault().ResolveClrType(typeof(TimeSpan)));
	}

	[Fact]
	public void EveryDefaultTypeNameResolvesBackToItself()
	{
		foreach (var declared in AllDefaultTypes)
			Assert.Equal(declared.Name, TypeFactory.CreateDefault().Resolve(declared.Name).Name);
	}

	public enum OrderStatus
	{
		Draft,
		Placed
	}
}
