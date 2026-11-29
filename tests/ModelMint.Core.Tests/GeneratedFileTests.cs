using ModelMint.Core;
using Xunit;

namespace ModelMint.Core.Tests;

public class GeneratedFileTests
{
    [Fact]
    public void GeneratedFile_ShouldStoreAllProperties()
    {
        var file = new GeneratedFile
        {
            RelativePath = "Entities/Customer.cs",
            Content = "public class Customer { }",
            Layer = "Entity",
            SourceEntity = "Customer"
        };

        Assert.Equal("Entities/Customer.cs", file.RelativePath);
        Assert.Equal("public class Customer { }", file.Content);
        Assert.Equal("Entity", file.Layer);
        Assert.Equal("Customer", file.SourceEntity);
    }

    [Fact]
    public void GeneratedFile_ShouldBeImmutable()
    {
        var file = new GeneratedFile
        {
            RelativePath = "Test.cs",
            Content = "code",
            Layer = "Entity",
            SourceEntity = "Test"
        };

        var copy = file with { Content = "new code" };

        Assert.Equal("code", file.Content);
        Assert.Equal("new code", copy.Content);
    }
}
