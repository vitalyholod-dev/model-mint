using ModelMint.Core;

namespace ModelMint.Persistence.EfCore;

/// <summary>
/// Property descriptor extracted from EF Core <c>IProperty</c>.
/// </summary>
public sealed class EfCorePropertyDescriptor : IPropertyDescriptor
{
    public string Name { get; init; } = string.Empty;
    public string TypeName { get; init; } = string.Empty;
    public bool IsNullable { get; init; }
    public bool IsPrimaryKey { get; init; }
    public bool IsForeignKey { get; init; }
    public int? MaxLength { get; init; }
    public string? DefaultValue { get; init; }
    public bool IsReadOnly { get; init; }
    public bool IsComputed { get; init; }
}
