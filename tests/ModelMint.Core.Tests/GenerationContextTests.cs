using ModelMint.Core;
using Xunit;

namespace ModelMint.Core.Tests;

public class GenerationContextTests
{
    [Fact]
    public void Create_ShouldSetRootNamespace()
    {
        var ctx = GenerationContext.Create("MyApp");

        Assert.Equal("MyApp", ctx.RootNamespace);
    }

    [Fact]
    public void Create_ShouldHaveDefaultOptions()
    {
        var ctx = GenerationContext.Create("MyApp");

        Assert.True(ctx.GenerateXmlDocs);
        Assert.True(ctx.UseNullableReferenceTypes);
        Assert.NotNull(ctx.FileHeader);
        Assert.Contains("auto-generated", ctx.FileHeader);
    }

    [Fact]
    public void Options_ShouldBeEmptyByDefault()
    {
        var ctx = GenerationContext.Create("MyApp");

        Assert.Empty(ctx.Options);
    }
}
