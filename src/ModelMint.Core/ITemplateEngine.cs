namespace ModelMint.Core;

/// <summary>
/// Abstraction over a template rendering engine (e.g. Scriban, Mustache, Razor).
/// </summary>
public interface ITemplateEngine
{
	/// <summary>
	/// Renders a template by its registered name with the given model data.
	/// </summary>
	/// <param name="templateName">Registered template identifier (e.g. "Entity/Entity").</param>
	/// <param name="model">The model descriptor to render.</param>
	/// <param name="context">Additional generation context (options, conventions).</param>
	/// <returns>Rendered source code.</returns>
	string Render(string templateName, IModelDescriptor model, GenerationContext context);

	/// <summary>
	/// Renders a raw template string with the given model data.
	/// </summary>
	string RenderRaw(string templateContent, IModelDescriptor model, GenerationContext context);

	/// <summary>
	/// Returns all registered template names.
	/// </summary>
	IReadOnlyCollection<string> GetTemplateNames();
}
