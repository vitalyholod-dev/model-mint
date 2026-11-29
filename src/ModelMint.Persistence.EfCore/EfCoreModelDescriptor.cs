using ModelMint.Core;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Concrete implementation of <see cref="IModelDescriptor"/> backed by EF Core metadata.
/// </summary>
public sealed class EfCoreModelDescriptor : IModelDescriptor
{
    public string Name { get; init; } = string.Empty;
    public string Namespace { get; init; } = string.Empty;
    public IReadOnlyList<IPropertyDescriptor> Properties { get; init; } = Array.Empty<IPropertyDescriptor>();
    public IReadOnlyList<IRelationDescriptor> Relations { get; init; } = Array.Empty<IRelationDescriptor>();
    public bool IsAbstract { get; init; }
    public string? BaseTypeName { get; init; }
    public IReadOnlyDictionary<string, object?> Metadata { get; init; } = new Dictionary<string, object?>();
}
