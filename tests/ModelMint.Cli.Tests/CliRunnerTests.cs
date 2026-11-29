namespace ModelMint.Cli.Tests;

public class CliRunnerTests
{
	[Fact]
	public void NoArgumentsPrintTheUsageTextWithoutAnError()
	{
		var (exitCode, output, error) = Run();

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Contains("modelmint validate", output);
		Assert.Equal(string.Empty, error.Trim());
	}

	[Fact]
	public void ACommandNobodyKnowsIsRefusedAndTheUsageTextFollows()
	{
		var (exitCode, output, error) = Run("frobnicate", "sales.yaml");

		Assert.Equal(CliRunner.ExitUsage, exitCode);
		Assert.Contains("Unknown command 'frobnicate'", error);
		Assert.Contains("modelmint generate", output);
	}

	[Fact]
	public void GenerateWithoutTheOutputDirectorySaysWhatIsMissing()
	{
		var (exitCode, _, error) = Run("generate", "sales.yaml");

		Assert.Equal(CliRunner.ExitUsage, exitCode);
		Assert.Contains("needs two arguments", error);
	}

	[Fact]
	public void AnOptionNobodyKnowsIsNamedInError()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);

		var (exitCode, _, error) = Run("validate", domain, "--colour", "red");

		Assert.Equal(CliRunner.ExitUsage, exitCode);
		Assert.Contains("Unknown option '--colour'", error);
	}

	[Fact]
	public void ADomainFileThatIsNotThereIsReportedAsOne()
	{
		using var folder = new TempFolder();

		var (exitCode, _, error) = Run("validate", Path.Combine(folder.FullPath, "absent.yaml"));

		Assert.Equal(CliRunner.ExitLoadFailed, exitCode);
		Assert.Contains("was not found", error);
	}

	[Fact]
	public void AValidDomainIsSaidSoAndExitsZero()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);

		var (exitCode, output, error) = Run("validate", domain);

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Contains("Domain 'Sales': 2 classes", output);
		Assert.Contains("No violations", output);
		Assert.Equal(string.Empty, error.Trim());
	}

	[Fact]
	public void APropertyTwoClassesSpellDifferentlyStopsValidationWithANamedRule()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("inventory.domain.yaml", CliSamples.ConflictingCount);

		var (exitCode, output, _) = Run("validate", domain);

		Assert.Equal(CliRunner.ExitValidation, exitCode);
		Assert.Contains("consistent_property_types", output);
		Assert.Contains("Count", output);
		Assert.Contains("error(s)", output);
	}

	[Fact]
	public void GenerateWritesOneFilePerClassForBothLanguages()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		var (exitCode, output, error) = Run("generate", domain, outputDirectory);

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Equal(string.Empty, error.Trim());
		Assert.Contains("one file per class", output);
		Assert.Contains("13 files written.", output);

		Assert.True(folder.HasGenerated("Entities/Order.cs"));
		Assert.True(folder.HasGenerated("Entities/OrderLine.cs"));
		Assert.True(folder.HasGenerated("Dtos/OrderDto.cs"));
		Assert.True(folder.HasGenerated("Mappings/OrderLineMapping.cs"));
		Assert.True(folder.HasGenerated("Services/OrderService.cs"));
		Assert.True(folder.HasGenerated("Repositories/OrderRepository.cs"));
		Assert.True(folder.HasGenerated("Sales.Types.ts"));
		Assert.True(folder.HasGenerated("Dtos/OrderLineDto.ts"));

		var entity = folder.ReadGenerated("Entities/Order.cs");
		Assert.Contains("namespace Acme.Sales;", entity);
		Assert.Contains("<summary>", entity);
		Assert.Contains("public ICollection<OrderLine>? Lines", entity);

		var types = folder.ReadGenerated("Sales.Types.ts");
		Assert.Contains("export type Money = number;", types);
		Assert.Contains("export type Sku = string;", types);
	}

	[Fact]
	public void TheDomainLayoutPutsEveryClassOfALayerIntoOneFile()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		var (exitCode, output, _) = Run("generate", domain, outputDirectory, "--layout", "per-domain");

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Contains("one file per layer for the whole domain", output);
		Assert.Contains("7 files written.", output);

		Assert.True(folder.HasGenerated("Sales.Entities.cs"));
		Assert.True(folder.HasGenerated("Sales.Dtos.cs"));
		Assert.True(folder.HasGenerated("Sales.Services.cs"));
		Assert.True(folder.HasGenerated("Sales.Types.ts"));
		Assert.True(folder.HasGenerated("Sales.Dtos.ts"));
		Assert.False(folder.HasGenerated("Entities/Order.cs"));

		var entities = folder.ReadGenerated("Sales.Entities.cs");
		Assert.Contains("public class Order", entities);
		Assert.Contains("public class OrderLine", entities);
		Assert.Contains("namespace Acme.Sales;", entities);
	}

	[Fact]
	public void TheLanguagesOptionWritesOnlyTheSideItIsGiven()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		var (exitCode, output, _) = Run("generate", domain, outputDirectory, "--languages", "typescript");

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Contains("3 files written.", output);
		Assert.True(folder.HasGenerated("Dtos/OrderDto.ts"));
		Assert.False(folder.HasGenerated("Entities/Order.cs"));
	}

	[Fact]
	public void NoCommentsLeavesDocumentationOutOfTheFiles()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		Assert.Equal(CliRunner.ExitOk, Run("generate", domain, outputDirectory, "--no-comments").ExitCode);

		var entity = folder.ReadGenerated("Entities/Order.cs");
		Assert.DoesNotContain("<summary>", entity);
		Assert.DoesNotContain("Human readable order number.", entity);
	}

	[Fact]
	public void NoNullableLeavesTheAnnotationAndTheQuestionMarksOut()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		Assert.Equal(CliRunner.ExitOk, Run("generate", domain, outputDirectory, "--no-nullable").ExitCode);

		var entity = folder.ReadGenerated("Entities/Order.cs");
		Assert.DoesNotContain("#nullable enable", entity);
	}

	[Fact]
	public void NoRelationsLeavesNavigationsOutOfTheEntities()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		Assert.Equal(CliRunner.ExitOk, Run("generate", domain, outputDirectory, "--no-relations").ExitCode);

		var entity = folder.ReadGenerated("Entities/Order.cs");
		Assert.DoesNotContain("ICollection<OrderLine>", entity);
	}

	[Fact]
	public void AHeaderGivenOnTheCommandLineReplacesTheDefaultOne()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		Assert.Equal(CliRunner.ExitOk, Run("generate", domain, outputDirectory, "--header", "// mine").ExitCode);

		var entity = folder.ReadGenerated("Entities/Order.cs");
		Assert.StartsWith("// mine", entity);
		Assert.DoesNotContain("<auto-generated />", entity);
	}

	[Fact]
	public void AnEmptyHeaderMeansNoHeaderLineAtAll()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.Sales);
		var outputDirectory = folder.Output;

		Assert.Equal(CliRunner.ExitOk, Run("generate", domain, outputDirectory, "--header", string.Empty).ExitCode);

		var entity = folder.ReadGenerated("Entities/Order.cs");
		Assert.StartsWith("#nullable enable", entity);
	}

	[Fact]
	public void ADomainThatBreaksErrorRulesWritesNothingAndSaysWhy()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("inventory.domain.yaml", CliSamples.ConflictingCount);
		var outputDirectory = folder.Output;

		var (exitCode, _, error) = Run("generate", domain, outputDirectory);

		Assert.Equal(CliRunner.ExitValidation, exitCode);
		Assert.Contains("failed validation", error);
		Assert.Contains("consistent_property_types", error);
		Assert.Empty(folder.GeneratedEntries());
	}

	[Fact]
	public void TheEnumsOfADomainAreCountedAndItsStatesNamed()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.SalesWithStates);

		var (exitCode, output, error) = Run("validate", domain);

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Contains("2 enums (1 state)", output);
		Assert.Contains("No violations", output);
		Assert.Equal(string.Empty, error.Trim());
	}

	[Fact]
	public void AStateThatAllowsAnUnknownStateStopsValidationLikeAnyOtherError()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile(
				"sales.domain.yaml",
				CliSamples.SalesWithStates.Replace("to: [Paid, Cancelled]", "to: [Paid, Archived]"));
		var outputDirectory = folder.Output;

		var (exitCode, _, error) = Run("generate", domain, outputDirectory);

		Assert.Equal(CliRunner.ExitValidation, exitCode);
		Assert.Contains("state_transitions_are_known", error);
		Assert.Empty(folder.GeneratedEntries());
	}

	[Fact]
	public void GenerateWritesEveryEnumAndTheRulesOfAState()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.SalesWithStates);
		var outputDirectory = folder.Output;

		var (exitCode, output, _) = Run("generate", domain, outputDirectory);

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Contains("17 files written.", output);

		var status = folder.ReadGenerated("Enums/OrderStatus.cs");
		Assert.Contains("public enum OrderStatus", status);
		Assert.Contains("Draft = 0,", status);
		Assert.Contains("public static class OrderStatusTransitions", status);
		Assert.Contains("public const OrderStatus Initial = OrderStatus.Draft;", status);
		Assert.Contains("public static bool CanMoveTo(OrderStatus from, OrderStatus to)", status);

		var payment = folder.ReadGenerated("Enums/PaymentMethod.cs");
		Assert.Contains("public enum PaymentMethod", payment);
		Assert.DoesNotContain("Transitions", payment);

		var entity = folder.ReadGenerated("Entities/Order.cs");
		Assert.Contains("public OrderStatus Status { get; set; }", entity);
		Assert.Contains("public PaymentMethod? Payment { get; set; }", entity);

		var dto = folder.ReadGenerated("Dtos/OrderDto.ts");
		Assert.Contains("import { OrderStatus } from \"../Enums/OrderStatus\";", dto);
		Assert.Contains("Status: OrderStatus;", dto);
		Assert.True(folder.HasGenerated("Enums/OrderStatus.ts"));
	}

	[Fact]
	public void TheDomainLayoutWritesEveryEnumOfTheDomainIntoOneFile()
	{
		using var folder = new TempFolder();
		var domain = folder.WriteFile("sales.domain.yaml", CliSamples.SalesWithStates);
		var outputDirectory = folder.Output;

		var (exitCode, output, _) = Run("generate", domain, outputDirectory, "--layout", "per-domain");

		Assert.Equal(CliRunner.ExitOk, exitCode);
		Assert.Contains("9 files written.", output);

		var enums = folder.ReadGenerated("Sales.Enums.cs");
		Assert.Contains("public enum OrderStatus", enums);
		Assert.Contains("public enum PaymentMethod", enums);
		Assert.Contains("public static class OrderStatusTransitions", enums);

		var types = folder.ReadGenerated("Sales.Enums.ts");
		Assert.Contains("export enum OrderStatus", types);
		Assert.Contains("export const orderStatusTransitions", types);

		var dtos = folder.ReadGenerated("Sales.Dtos.ts");
		Assert.Contains("from \"./Sales.Enums\"", dtos);

		Assert.False(folder.HasGenerated("Enums/OrderStatus.cs"));
	}

	private static (int ExitCode, string Output, string Error) Run(params string[] args)
	{
		var output = new StringWriter();
		var error = new StringWriter();

		return (CliRunner.Run(args, output, error), output.ToString(), error.ToString());
	}
}
