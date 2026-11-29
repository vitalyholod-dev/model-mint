namespace ModelMint.Core.Types;

/// <summary>Thrown when a type name is not registered in a <see cref="TypeFactory"/>.</summary>
public sealed class UnknownTypeException : InvalidOperationException
{
	public UnknownTypeException(string typeName, IEnumerable<string> knownTypes)
			: base($"Unknown data type '{typeName}'. Known types: {string.Join(", ", knownTypes)}. "
					+ "Declare the type under 'types:' in the domain file or register it in the TypeFactory.")
	{
		TypeName = typeName;
	}

	public string TypeName { get; }
}
