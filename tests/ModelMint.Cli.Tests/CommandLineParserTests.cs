using ModelMint.Core.Generation;

namespace ModelMint.Cli.Tests;

public class CommandLineParserTests
{
	[Fact]
	public void NoArgumentsAtAllAskForTheUsageText()
	{
		var parsed = CommandLineParser.TryParse([], out var request, out var error);

		Assert.True(parsed);
		Assert.Null(error);
		Assert.Equal(CliCommand.Help, request!.Command);
	}

	[Theory]
	[InlineData("-h")]
	[InlineData("--help")]
	[InlineData("help")]
	public void EveryHelpSpellingAsksForTheUsageText(string flag)
	{
		Assert.True(CommandLineParser.TryParse([flag], out var request, out _));
		Assert.Equal(CliCommand.Help, request!.Command);
	}

	[Fact]
	public void ACommandNobodyKnowsIsNamed()
	{
		var parsed = CommandLineParser.TryParse(["frobnicate", "sales.yaml"], out var request, out var error);

		Assert.False(parsed);
		Assert.Null(request);
		Assert.Contains("Unknown command 'frobnicate'", error!);
	}

	[Theory]
	[InlineData]
	[InlineData("sales.yaml", "out")]
	public void ValidateWantsExactlyOneArgument(params string[] extra)
	{
		var parsed = CommandLineParser.TryParse(["validate", .. extra], out var request, out var error);

		Assert.False(parsed);
		Assert.Contains("needs one argument", error!);
	}

	[Theory]
	[InlineData("sales.yaml")]
	[InlineData("sales.yaml", "out", "more")]
	public void GenerateWantsExactlyTwoArguments(params string[] positional)
	{
		var parsed = CommandLineParser.TryParse(["generate", .. positional], out var request, out var error);

		Assert.False(parsed);
		Assert.Contains("needs two arguments", error!);
	}

	[Fact]
	public void AnOptionNobodyKnowsIsNamed()
	{
		var parsed = CommandLineParser.TryParse(["generate", "sales.yaml", "out", "--colour", "red"], out _, out var error);

		Assert.False(parsed);
		Assert.Contains("Unknown option '--colour'", error!);
	}

	[Fact]
	public void AnOptionWithoutItsValueSaysWhichOne()
	{
		var parsed = CommandLineParser.TryParse(["generate", "sales.yaml", "out", "--layout"], out _, out var error);

		Assert.False(parsed);
		Assert.Contains("'--layout' needs a value", error!);
	}

	[Fact]
	public void AValueThatLooksLikeAnOptionIsStillAValue()
	{
		// "--header - written by hand -" is a header that starts with a dash, not a missing value.
		Assert.True(CommandLineParser.TryParse(
				["generate", "sales.yaml", "out", "--header", "- written by hand -"], out var request, out _));

		Assert.Equal("- written by hand -", request!.Context.FileHeader);
	}

	[Theory]
	[InlineData("per-class", OutputLayout.PerClass)]
	[InlineData("perclass", OutputLayout.PerClass)]
	[InlineData("per-domain", OutputLayout.PerDomain)]
	[InlineData("PER-DOMAIN", OutputLayout.PerDomain)]
	public void TheLayoutFlagAcceptsBothSpellings(string value, OutputLayout expected)
	{
		Assert.True(CommandLineParser.TryParse(["generate", "sales.yaml", "out", "--layout", value], out var request, out _));
		Assert.Equal(expected, request!.Context.Layout);
	}

	[Fact]
	public void AnUnknownLayoutIsNamed()
	{
		var parsed = CommandLineParser.TryParse(["generate", "sales.yaml", "out", "--layout", "one-big-file"], out _, out var error);

		Assert.False(parsed);
		Assert.Contains("Unknown layout 'one-big-file'", error!);
	}

	[Theory]
	[InlineData("csharp", true, false)]
	[InlineData("typescript", false, true)]
	[InlineData("TypeScript", false, true)]
	[InlineData("csharp,typescript", true, true)]
	[InlineData("typescript, csharp", true, true)]
	public void TheLanguagesFlagPicksWhichSidesToWrite(string value, bool csharp, bool typescript)
	{
		Assert.True(CommandLineParser.TryParse(["generate", "sales.yaml", "out", "--languages", value], out var request, out _));

		Assert.Equal(csharp, request!.GenerateCSharp);
		Assert.Equal(typescript, request.GenerateTypeScript);
	}

	[Fact]
	public void AnUnknownLanguageIsNamed()
	{
		var parsed = CommandLineParser.TryParse(["generate", "sales.yaml", "out", "--languages", "java"], out _, out var error);

		Assert.False(parsed);
		Assert.Contains("Unknown language 'java'", error!);
	}

	[Fact]
	public void EverythingIsOnUnlessTheCallerTurnsItOff()
	{
		Assert.True(CommandLineParser.TryParse(["generate", "sales.yaml", "out"], out var request, out _));

		var context = request!.Context;
		Assert.Equal(OutputLayout.PerClass, context.Layout);
		Assert.True(context.GenerateComments);
		Assert.True(context.UseNullableAnnotations);
		Assert.True(context.GenerateRelations);
		Assert.Null(context.FileHeader);
		Assert.True(request.GenerateCSharp);
		Assert.True(request.GenerateTypeScript);
	}

	[Fact]
	public void TheSwitchesTurnTheirSideOff()
	{
		Assert.True(CommandLineParser.TryParse(
				["generate", "sales.yaml", "out", "--no-comments", "--no-nullable", "--no-relations"], out var request, out _));

		var context = request!.Context;
		Assert.False(context.GenerateComments);
		Assert.False(context.UseNullableAnnotations);
		Assert.False(context.GenerateRelations);
	}

	[Fact]
	public void AnEmptyHeaderIsAnAnswerAndNotAMissingValue()
	{
		Assert.True(CommandLineParser.TryParse(["generate", "sales.yaml", "out", "--header", ""], out var request, out _));

		Assert.Equal(string.Empty, request!.Context.FileHeader);
	}

	[Fact]
	public void OptionsAndArgumentsCanBeWrittenInAnyOrder()
	{
		Assert.True(CommandLineParser.TryParse(
				["generate", "--layout", "per-domain", "sales.yaml", "generated", "--no-comments"], out var request, out _));

		Assert.Equal("sales.yaml", request!.DomainFile);
		Assert.Equal("generated", request.OutputDirectory);
		Assert.Equal(OutputLayout.PerDomain, request.Context.Layout);
		Assert.False(request.Context.GenerateComments);
	}

	[Fact]
	public void ValidateKeepsItsFileAndIgnoresGenerationSwitches()
	{
		Assert.True(CommandLineParser.TryParse(["validate", "sales.yaml"], out var request, out _));

		Assert.Equal(CliCommand.Validate, request!.Command);
		Assert.Equal("sales.yaml", request.DomainFile);
		Assert.Equal(string.Empty, request.OutputDirectory);
	}
}
