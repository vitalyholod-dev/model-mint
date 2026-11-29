using ModelMint.Core.Domains;
using ModelMint.Core.Generation;

namespace ModelMint.Templates.Tests;

/// <summary>
/// Generation for the enums of a domain: a plain enum becomes a plain enum in both languages, a
/// state also gets the rules its declared moves describe, and a property names it like any type.
/// </summary>
public class EnumGenerationTests
{
	[Fact]
	public void EveryEnumOfTheDomainBecomesAFileOfItsOwn()
	{
		var paths = CSharp().Select(file => file.RelativePath).ToList();

		Assert.Contains("Enums/OrderStatus.cs", paths);
		Assert.Contains("Enums/PaymentMethod.cs", paths);
		Assert.Contains("Entities/Order.cs", paths);
	}

	[Fact]
	public void AStateCarriesTheRulesItsDeclaredMovesDescribe()
	{
		var content = ContentOf(CSharp(), "Enums/OrderStatus.cs");

		Assert.Contains("public enum OrderStatus", content);
		Assert.Contains("public static class OrderStatusTransitions", content);
		Assert.Contains("public const OrderStatus Initial = OrderStatus.Draft;", content);
		Assert.Contains("[OrderStatus.Draft] = new OrderStatus[] { OrderStatus.Placed, OrderStatus.Cancelled },", content);
		Assert.Contains("[OrderStatus.Cancelled] = Array.Empty<OrderStatus>(),", content);
		Assert.Contains("public static IReadOnlyList<OrderStatus> AllowedFrom(OrderStatus from)", content);
		Assert.Contains("public static bool CanMoveTo(OrderStatus from, OrderStatus to)", content);
		Assert.Contains("public static void ThrowIfCanMoveTo(OrderStatus from, OrderStatus to)", content);
	}

	[Fact]
	public void APlainEnumIsItsMembersAndNothingElse()
	{
		var content = ContentOf(CSharp(), "Enums/PaymentMethod.cs");

		Assert.Contains("public enum PaymentMethod", content);
		Assert.Contains("Invoice = 10,", content);
		Assert.DoesNotContain("Transitions", content);
	}

	[Fact]
	public void AMemberWithoutAValueWrittenIsNumberedByItsPosition()
	{
		var content = ContentOf(CSharp(), "Enums/OrderStatus.cs");

		Assert.Contains("Draft = 0,", content);
		Assert.Contains("Placed = 1,", content);
		Assert.Contains("Shipped = 3,", content);
	}

	[Fact]
	public void AnEntityAndItsDtoHoldTheEnumAndStayAsTheyWere()
	{
		var entity = ContentOf(CSharp(), "Entities/Order.cs");
		var dto = ContentOf(CSharp(), "Dtos/OrderDto.cs");

		Assert.Contains("public OrderStatus Status { get; set; }", entity);
		Assert.Contains("public PaymentMethod? Payment { get; set; }", entity);
		Assert.DoesNotContain("Transitions", entity);

		Assert.Contains("public OrderStatus Status { get; init; }", dto);
		Assert.Contains("public PaymentMethod? Payment { get; init; }", dto);

		// 'required' is written where C# would warn about an uninitialized reference type; an enum,
		// like a decimal, has a value of its own.
		Assert.DoesNotContain("required OrderStatus", dto);
	}

	[Fact]
	public void OneFileForTheWholeDomainCarriesEveryEnumOnce()
	{
		var files = CSharp(GenerationContext.Create().WithLayout(OutputLayout.PerDomain));

		var content = ContentOf(files, "Sales.Enums.cs");

		Assert.Contains("public enum OrderStatus", content);
		Assert.Contains("public enum PaymentMethod", content);
		Assert.Contains("public static class OrderStatusTransitions", content);
		Assert.Equal(1, Count(content, "namespace Acme.Sales;"));
		Assert.DoesNotContain("Enums/OrderStatus.cs", files.Select(file => file.RelativePath));
	}

	[Fact]
	public void ADomainWithoutEnumsWritesNoEnumFiles()
	{
		var context = GenerationContext.Create();

		var csharp = new CSharpGenerator(new ScribanTemplateEngine()).Generate(SampleSales.Domain(), context);
		var typescript = new TypeScriptGenerator(new ScribanTemplateEngine()).Generate(SampleSales.Domain(), context);

		Assert.DoesNotContain(csharp.Select(file => file.RelativePath), path => path.StartsWith("Enums/", StringComparison.Ordinal));
		Assert.DoesNotContain(typescript.Select(file => file.RelativePath), path => path.StartsWith("Enums/", StringComparison.Ordinal));
	}

	[Fact]
	public void CommentsLeaveTheEnumBareWhenTheyAreSwitchedOff()
	{
		var without = GenerationContext.Create().WithComments(false);

		Assert.DoesNotContain("<summary>", ContentOf(CSharp(without), "Enums/OrderStatus.cs"));
		Assert.DoesNotContain("Order being edited", ContentOf(CSharp(without), "Enums/OrderStatus.cs"));
		Assert.DoesNotContain("/**", ContentOf(TypeScript(without), "Enums/OrderStatus.ts"));
	}

	[Fact]
	public void TypeScriptWritesTheEnumAndATableOfItsMoves()
	{
		var paths = TypeScript().Select(file => file.RelativePath).ToList();

		Assert.Contains("Enums/OrderStatus.ts", paths);
		Assert.Contains("Enums/PaymentMethod.ts", paths);

		var content = ContentOf(TypeScript(), "Enums/OrderStatus.ts");

		Assert.Contains("export enum OrderStatus {", content);
		Assert.Contains("export const orderStatusTransitions: Partial<Record<OrderStatus, OrderStatus[]>> = {", content);
		Assert.Contains("[OrderStatus.Draft]: [OrderStatus.Placed, OrderStatus.Cancelled],", content);
		Assert.Contains("[OrderStatus.Cancelled]: [],", content);
		Assert.Contains("export const initialOrderStatus: OrderStatus = OrderStatus.Draft;", content);
		Assert.Contains("export function allowedOrderStatusFrom(from: OrderStatus): OrderStatus[]", content);
		Assert.Contains("export function canMoveOrderStatus(from: OrderStatus, to: OrderStatus): boolean", content);
	}

	[Fact]
	public void APlainTypeScriptEnumHasNoMovesAndNoInitialValue()
	{
		var content = ContentOf(TypeScript(), "Enums/PaymentMethod.ts");

		Assert.Contains("export enum PaymentMethod {", content);
		Assert.Contains("Invoice = 10,", content);
		Assert.DoesNotContain("Transitions", content);
		Assert.DoesNotContain("initialPaymentMethod", content);
	}

	[Fact]
	public void AnInterfaceImportsTheEnumsOfItsMembers()
	{
		var content = ContentOf(TypeScript(), "Dtos/OrderDto.ts");

		Assert.Contains("import { OrderStatus } from \"../Enums/OrderStatus\";", content);
		Assert.Contains("import { PaymentMethod } from \"../Enums/PaymentMethod\";", content);
		Assert.Contains("Status: OrderStatus;", content);
		Assert.Contains("Payment?: PaymentMethod;", content);
	}

	[Fact]
	public void OneTypeScriptFileForTheWholeDomainCarriesEveryEnum()
	{
		var files = TypeScript(GenerationContext.Create().WithLayout(OutputLayout.PerDomain));

		var content = ContentOf(files, "Sales.Enums.ts");

		Assert.Contains("export enum OrderStatus", content);
		Assert.Contains("export enum PaymentMethod", content);
		Assert.Contains("export const orderStatusTransitions", content);
		Assert.Contains("from \"./Sales.Enums\"", ContentOf(files, "Sales.Dtos.ts"));
	}

	private static IReadOnlyList<GeneratedFile> CSharp() => CSharp(GenerationContext.Create());

	private static IReadOnlyList<GeneratedFile> TypeScript() => TypeScript(GenerationContext.Create());

	private static IReadOnlyList<GeneratedFile> CSharp(GenerationContext context) =>
			new CSharpGenerator(new ScribanTemplateEngine()).Generate(SampleWithStates.Domain(), context);

	private static IReadOnlyList<GeneratedFile> TypeScript(GenerationContext context) =>
			new TypeScriptGenerator(new ScribanTemplateEngine()).Generate(SampleWithStates.Domain(), context);

	private static string ContentOf(IReadOnlyList<GeneratedFile> files, string relativePath) =>
			Assert.Single(files, file => file.RelativePath == relativePath).Content;

	private static int Count(string text, string value)
	{
		var count = 0;
		for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0;
				index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
			count++;

		return count;
	}
}
