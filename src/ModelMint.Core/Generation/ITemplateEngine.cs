using ModelMint.Core.Domains;

namespace ModelMint.Core.Generation;

/// <summary>Renders code from a template name and a domain model.</summary>
public interface ITemplateEngine
{
	/// <summary>Template names the engine can render, for example "CSharp/Entity".</summary>
	IReadOnlyCollection<string> TemplateNames { get; }

	bool HasTemplate(string templateName);

	/// <summary>Render one file. A template may pull in other templates.</summary>
	string Render(string templateName, TemplateModel model);
}
