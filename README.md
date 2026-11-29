# ModelMint

Model-driven C# code generator. You describe a model — either with your own `IModelDescriptor`
implementation or by extracting it from an EF Core `IModel` — and ModelMint renders the
boring layers around it (entity, DTO, mapping, service, repository) from Scriban templates.

Templates are plain text files inside the repository, so customising the shape of the
generated code does not require changing C#.

> Version `0.1.0`. The library is usable as an API; there is no CLI yet. 23 tests pass on .NET 8.

## Why

Hand-written entity → DTO → service → repository scaffolding is repetitive and drifts:
a new column means touching four files, and each project does it slightly differently.
ModelMint keeps that scaffolding in templates you own, and derives the model from the
EF Core model you already have, so the two stay in sync.

## Repository layout

```
src/
  ModelMint.Core/              abstractions: IModelDescriptor, ICodeGenerator,
                               ILayerStrategy, GenerationContext, GeneratedFile
  ModelMint.Templates/         Scriban engine, DefaultCodeGenerator, layer strategies,
                               Templates/**\*.scriban (embedded resources)
  ModelMint.Persistence.EfCore/ EF Core adapter: IModel → IModelDescriptor
tests/
  ModelMint.Core.Tests/
  ModelMint.Templates.Tests/
  ModelMint.Persistence.EfCore.Tests/
```

## Build and test

```powershell
dotnet build ModelMint.sln -c Release
dotnet test  ModelMint.sln -c Release
```

Target framework: net8.0. Warnings are treated as errors, so a clean build is part of the contract.

## Quick start

```csharp
using ModelMint.Core;
using ModelMint.Templates;

var engine = new ScribanTemplateEngine();
var generator = new DefaultCodeGenerator(engine, new ILayerStrategy[]
{
    new EntityLayerStrategy(),
    new DtoLayerStrategy(),
    new ServiceLayerStrategy(),
    new RepositoryLayerStrategy()
});

var context = GenerationContext.Create("MyApp");

IReadOnlyList<GeneratedFile> files = generator.Generate(model, context);
generator.WriteToDisk(files, @"C:\generated");
```

`model` is anything implementing `IModelDescriptor` (`Name`, `Namespace`, `IsAbstract`,
`BaseTypeName`, `Properties`, `Relations`, `Metadata`).

## Generating from an EF Core model

```csharp
using ModelMint.Persistence.EfCore;

foreach (var model in EfCoreModelAdapter.ExtractAll(myDbContext.Model, "MyApp"))
{
    var files = generator.Generate(model, GenerationContext.Create("MyApp"));
    generator.WriteToDisk(files, outputDirectory);
}
```

`EfCoreModelAdapter.Extract(model, "Customer", "MyApp")` also accepts a short type name,
not only the namespace-qualified one. Owned types are skipped; CLR types are mapped to
C# keywords, so templates get `int` instead of `Int32`.

## What gets generated

For a model named `Customer`:

| Output | Template |
| --- | --- |
| `Entities/Customer.cs` | `Entity/Entity` |
| `Dtos/CustomerDto.cs` | `Dto/Dto` |
| `Dtos/CustomerMapping.cs` | `Dto/Mapping` |
| `Services/ICustomerService.cs` | `Service/IService` |
| `Services/CustomerService.cs` | `Service/Service` |
| `Repositories/ICustomerRepository.cs` | `Repository/IRepository` |
| `Repositories/CustomerRepository.cs` | `Repository/Repository` |

DTOs are `sealed record`s with `init` accessors, mappings are extension methods
(`ToDto` / `ToEntity`) on a static class, and services map entities to DTOs and back.
`Repository/Repository` renders an abstract base class — the persistence-specific
implementation is left to you.

## Generation options

`GenerationContext` controls everything the templates need:

| Option | Default | Effect |
| --- | --- | --- |
| `RootNamespace` | `"MyApp"` | Namespace used when a descriptor has none |
| `GenerateXmlDocs` | `true` | Emit `///` doc comments |
| `UseNullableReferenceTypes` | `true` | Append `?` to nullable properties |
| `FileHeader` | auto-generated marker | Written at the top of every file |
| `Options` | empty | Free-form bag exposed to templates as `options` |

## Writing templates

Templates live in `src/ModelMint.Templates/Templates/<Layer>/<Name>.scriban` and are embedded
automatically; the resource path becomes the template name (`Entity/Entity`).

Available values:

- model: `name`, `namespace`, `is_abstract`, `base_type`, `properties`, `relations`, `metadata`
- per property: `name`, `type_name`, `is_nullable`, `is_primary_key`, `is_foreign_key`,
  `max_length`, `default_value`, `is_read_only`, `is_computed`
- per relation: `name`, `target_type`, `is_collection`, `is_required`, `is_inverse`, `foreign_key`
- context: `root_namespace`, `generate_xml_docs`, `use_nullable`, `file_header`, `options`
- global functions: `to_camel_case`, `to_pascal_case`, `pluralize`, `singularize`

Two rules that matter in practice:

1. Scriban uses `!`, `&&`, `||` — not Liquid's `not`, `and`, `or`.
2. `{{~ ... ~}}` trims surrounding whitespace greedily, which is right for whole control-flow
   lines (`{{~ if ... ~}}`) and wrong inside a line of C#: it glues tokens together
   (`publicclass Customer`). Use plain `{{ ... }}` for inline conditionals and keep the
   spacing in the template text.

## Known gaps

- `EfCoreLayerStrategy` asks for the `EfCore/Repository` template, but the engine only loads
  templates embedded in `ModelMint.Templates`, so `src/ModelMint.Persistence.EfCore/EfCoreRepositoryTemplate.scriban`
  is not wired in yet. Registering that strategy with the stock engine currently fails.
- `IsComputed` and `IsReadOnly` are not derived from the EF model (always `false`); EF's
  `ValueGeneratedOnAdd` on identity columns is not the same thing as a computed column.
- No CLI, no MSBuild task, no source-generator: generation is API-driven only.
- No LICENSE file yet.
