using ModelMint.Core;

namespace ModelMint.Templates;

/// <summary>
/// Default code generator that orchestrates layer strategies and the template engine.
/// </summary>
public sealed class DefaultCodeGenerator : ICodeGenerator
{
	private readonly ITemplateEngine _engine;
	private readonly IReadOnlyList<ILayerStrategy> _strategies;

	public DefaultCodeGenerator(ITemplateEngine engine, IReadOnlyList<ILayerStrategy> strategies)
	{
		_engine = engine ?? throw new ArgumentNullException(nameof(engine));
		_strategies = strategies ?? throw new ArgumentNullException(nameof(strategies));
	}

	/// <inheritdoc />
	public IReadOnlyList<GeneratedFile> Generate(IModelDescriptor model, GenerationContext context)
	{
		var files = new List<GeneratedFile>();
		foreach (var strategy in _strategies)
		{
			files.AddRange(GenerateLayer(model, strategy.LayerName, context));
		}
		return files;
	}

	/// <inheritdoc />
	public IReadOnlyList<GeneratedFile> GenerateLayer(IModelDescriptor model, string layer, GenerationContext context)
	{
		var strategy = _strategies.FirstOrDefault(s =>
				string.Equals(s.LayerName, layer, StringComparison.OrdinalIgnoreCase))
				?? throw new KeyNotFoundException($"Layer '{layer}' is not registered. Available: {string.Join(", ", _strategies.Select(s => s.LayerName))}");

		var transformed = strategy.Transform(model);
		var files = new List<GeneratedFile>();

		foreach (var mapping in strategy.GetTemplates(transformed))
		{
			var content = _engine.Render(mapping.TemplateName, transformed, context);
			files.Add(new GeneratedFile
			{
				RelativePath = mapping.OutputPath,
				Content = content,
				Layer = strategy.LayerName,
				SourceEntity = model.Name
			});
		}

		return files;
	}

	/// <inheritdoc />
	public void WriteToDisk(IReadOnlyList<GeneratedFile> files, string outputDirectory)
	{
		foreach (var file in files)
		{
			var fullPath = Path.Combine(outputDirectory, file.RelativePath);
			var dir = Path.GetDirectoryName(fullPath);
			if (!string.IsNullOrEmpty(dir))
				Directory.CreateDirectory(dir);

			File.WriteAllText(fullPath, file.Content);
		}
	}
}
