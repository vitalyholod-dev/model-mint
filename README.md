# ModelMint

Describe a domain once — in YAML or from an EF Core model you already have — and ModelMint
renders the boring layers around it: C# entities, DTOs, mappings, services, repositories, and
TypeScript DTO interfaces with JSDoc. Comments travel from the description into the generated
code, and every type is named by what it means (`money`, `string256`) rather than by a CLR name.

> Version `0.1.0`. 187 tests pass on .NET 8. There is a command line for the common case and an API
> for everything else.

## Why

Hand-written entity → DTO → mapping → service → repository scaffolding is repetitive and drifts:
one new column means touching four files, and every project does it slightly differently.
ModelMint keeps the shape of that code in templates you own, and keeps the *meaning* of each
member in one domain description that C# and TypeScript both read.

## Repository layout

```
src/
  ModelMint.Core/                 Domain, ClassDescription, PropertyDescription, RelationDescription,
                                  TypeFactory + DataType, domain rules, DomainValidator,
                                  DomainLoader (YAML), GenerationContext, GeneratedFile
  ModelMint.Templates/            ScribanTemplateEngine, CSharpGenerator, TypeScriptGenerator,
                                  GenerationUnit, Templates/**/*.scriban (embedded resources)
  ModelMint.Persistence.EfCore/   EfCoreDomainExtractor (IModel → Domain),
                                  EfCoreRepositoryGenerator, Templates/EfCore/Repository.scriban
  ModelMint.Cli/                  CommandLineParser, CliRunner, CliUsage (assembly: modelmint)
tests/
  ModelMint.Core.Tests/           91 tests
  ModelMint.Templates.Tests/      36 tests
  ModelMint.Persistence.EfCore.Tests/ 16 tests
  ModelMint.Cli.Tests/            44 tests
examples/
  sales.domain.yaml               the domain used through this README
```

## Build and test

```powershell
dotnet build ModelMint.sln -c Release
dotnet test  ModelMint.sln -c Release
```

Target framework: net8.0. Warnings are treated as errors, so a clean build is part of the contract.

## Command line

The CLI reads a domain file and writes the generated files, which is the case most people start
with. Run it through `dotnet run`, or build `src/ModelMint.Cli` and use `modelmint.exe`:

```powershell
dotnet run --project src/ModelMint.Cli -- validate examples/sales.domain.yaml

dotnet run --project src/ModelMint.Cli -- generate examples/sales.domain.yaml C:\generated

dotnet run --project src/ModelMint.Cli -- generate examples/sales.domain.yaml C:\generated `
    --layout per-domain --languages csharp --no-relations --header "// mine"
```

`validate` prints what the rules say and changes nothing; `generate` refuses to write a single file
when the domain breaks a rule that carries the error severity, and prints the violations instead.

| Option | Effect |
| --- | --- |
| `--layout per-class\|per-domain` | One file per class (default), or one file per unit for the whole domain |
| `--languages csharp,typescript` | Which sides to write; the default is both |
| `--no-comments` | Leave XML docs and JSDoc out |
| `--no-nullable` | Leave `#nullable enable` and `?` annotations out |
| `--no-relations` | Leave relation navigations and DTO relation references out |
| `--header <text>` | Header line for every file; `--header ""` writes none |

Exit codes: `0` ok, `1` the arguments do not describe a command, `2` the domain breaks rules that
carry the error severity, `3` the domain file could not be read. The EF Core adapter is not wired
into the CLI yet — reading a `DbContext` needs its assembly, so that one stays an API call.

## The domain

A domain is one file, and it owns the namespace, the extra data types, the rules and the classes.
`examples/sales.domain.yaml`:

```yaml
name: Sales
namespace: Acme.Sales            # the namespace every generated file lands in
description: Customers place orders that carry product lines.

types:                           # types this domain adds to the built-in ones
  - name: sku
    kind: string
    max_length: 32
    description: Product stock keeping unit.
  - name: quantity
    kind: integer

rules:                           # built-in rules: on, off, error, warning or info
  all_members_documented: warning
  primary_key_per_class: error

classes:
  - name: AuditedEntity
    abstract: true
    description: Base class with the audit stamps every stored entity shares.
    properties:
      - name: CreatedAt
        type: datetime
        required: true
        description: When the row was created.

  - name: Customer
    properties:
      - name: Id
        type: id
        key: true
        required: true
      - name: FullName
        type: string256          # a length is part of the type, not of the property
        required: true
        description: Full name as the customer wrote it.
      - name: Tags
        type: string64
        collection: true         # a collection is a dimension of the member, not a new type
      - name: IsVip
        type: bool
        required: true
        default: "false"
    relations:
      - name: Orders
        target: Order
        cardinality: many        # one or many
        backref: Customer        # the name the other side knows this by

  - name: Order
    base: AuditedEntity          # inherits CreatedAt, UpdatedAt and the key
    properties:
      - name: Number
        type: string32
        required: true
        description: Human readable order number.
      - name: Total
        type: money
        required: true
      - name: Discount
        type: money              # not required, so it is nullable / optional

  - name: OrderLine
    properties:
      - name: Sku
        type: sku                # a type declared at the top of this file
        required: true
      - name: Quantity
        type: quantity
        required: true
      - name: LineTotal
        type: money
        computed: true           # read-only in C#, skipped by FromDto
```

A **property** carries: `name`, `type`, `collection`, `required`, `key`, `computed`,
`description`, `default`. A **relation** carries: `name`, `target`, `cardinality`, `required`,
`backref`, `description`. Class level: `name`, `description`, `abstract`, `base`, `properties`,
`relations`. Unknown keys and unreadable values are reported with the place that caused them
(`classes[2].properties[1]`), not as a stack trace.

## Data types

`TypeFactory` maps a semantic name to the name each language uses. A type is not a CLR name:
`money` is `numeric(18, 2)` in T-SQL, `decimal` in C# and `number` in TypeScript.

| Type | C# | TypeScript | T-SQL |
| --- | --- | --- | --- |
| `id`, `guid` | `Guid` | `string` | `uniqueidentifier` |
| `string` | `string` | `string` | `nvarchar(max)` |
| `string256`, `char128`, `binary512` | `string`, `string`, `byte[]` | `string` | `nvarchar(256)`, `char(128)`, `varbinary(512)` |
| `text` | `string` | `string` | `nvarchar(max)` |
| `bool` | `bool` | `boolean` | `bit` |
| `integer` | `int` | `number` | `int` |
| `bigint` | `long` | `number` | `bigint` |
| `number` | `decimal` | `number` | `numeric(18, 4)` |
| `money` | `decimal` | `number` | `numeric(18, 2)` |
| `number18_3` | `decimal` | `number` | `numeric(18, 3)` |
| `double`, `float` | `double`, `float` | `number` | `float`, `real` |
| `datetime`, `date` | `DateTime` | `string` | `datetime2`, `date` |
| `binary` | `byte[]` | `string` | `varbinary(max)` |
| declared in the domain file | as declared | as declared | as declared |

Three ways a name is resolved:

1. **Built in** — the names above.
2. **Declared by the domain** — the `types:` section; `max_length`, `precision`, `scale` and
   `description` are part of the declaration.
3. **Derived from a parametrized name** — `string256`, `char32`, `binary1024`; or, when a CLR
   type is being described (EF Core extraction), `decimal` with precision 18 and scale 2 resolves
   to `money`, and any other pair becomes `number{precision}_{scale}`.

A property that uses an unknown type is an error, and the message lists the names that do exist.

## Rules

Rules are domain-wide checks, run before anything is generated (`CSharpGenerator` and
`TypeScriptGenerator` call them; generation stops on an `error`).

| Rule | Default | What it checks |
| --- | --- | --- |
| `unique_class_names` | error | No two classes in the domain share a name. |
| `unique_member_names` | error | A class has no two members (property or relation) with the same name. |
| `consistent_property_types` | error | **A property name means one thing in the whole domain**: `Total` in `Order` and `Total` in `OrderLine` must have the same type and the same dimensionality (collection or single value). |
| `known_property_types` | error | Every property type is a type the factory can name. |
| `relation_targets_exist` | error | Every relation points at a class of the domain. |
| `primary_key_per_class` | warning | Every concrete class has a key, its own or an inherited one. |
| `all_members_documented` | warning | Class, property and relation comments are present. |

Change severity or switch a rule off in the domain file (`rules:`), or in code:

```csharp
domain = domain.WithRules(DomainRules.PrimaryKeyPerClass(RuleSeverity.Error))
               .WithoutRule("all_members_documented");

var violations = new DomainValidator().Validate(domain);   // errors first, then warnings
new DomainValidator().ValidateOrThrow(domain);             // throws DomainValidationException
```

Your own rule is a name, a severity and a function over the domain:

```csharp
DomainRules.For("no_float_money", RuleSeverity.Error, domain =>
        from cls in domain.Classes
        from prop in cls.Properties
        where prop.Type == "money" && domain.Types.Resolve(prop.Type).Kind == TypeKind.Floating
        select ($"{cls.Name}.{prop.Name}", "Money must not be an approximate type."));
```

## Quick start

```csharp
using ModelMint.Core.Generation;
using ModelMint.Core.Loading;
using ModelMint.Templates;

var domain = new DomainLoader().LoadFromFile("examples/sales.domain.yaml");
var engine = new ScribanTemplateEngine();

var files = new CSharpGenerator(engine).Generate(domain)
        .Concat(new TypeScriptGenerator(engine).Generate(domain));

FileOutput.WriteToDisk(files, @"C:\generated");
```

`DomainLoader` also has `LoadFromText`, and a domain can be built in code with `Domain`,
`ClassDescription`, `PropertyDescription` and `RelationDescription`.

## What gets generated

Default layout is `PerClass`: one file per class per unit. For `Order`:

| Output | Unit | Template |
| --- | --- | --- |
| `Entities/Order.cs` | Entity | `CSharp/Entity` |
| `Dtos/OrderDto.cs` | Dto | `CSharp/Dto` |
| `Mappings/OrderMapping.cs` | Mapping | `CSharp/Mapping` |
| `Services/OrderService.cs` (with `IOrderService`) | Service | `CSharp/Service` + `CSharp/IService` |
| `Repositories/OrderRepository.cs` (with `IOrderRepository`) | Repository | `CSharp/Repository` + `CSharp/IRepository` |
| `Dtos/OrderDto.ts` | DtoInterface | `TypeScript/Dto` |
| `Sales.Types.ts` (once per domain) | Types | `TypeScript/Types` |

Abstract classes get an entity and nothing else — a DTO or a repository for a base class is not a
thing anybody wants. `Sales.Types.ts` declares a named TypeScript alias for every type that carries
a length or a precision (`export type Money = number;`, `export type String256 = string;`) and the
DTO interfaces import the aliases they use.

`OutputLayout.PerDomain` writes the whole domain as **one file per unit**:

```
Sales.Entities.cs   Sales.Dtos.cs   Sales.Mappings.cs   Sales.Services.cs   Sales.Repositories.cs
Sales.Types.ts      Sales.Dtos.ts
```

Style notes on the C# output: DTOs are records with `{ get; init; }`, required members are
`required`, optional ones are nullable; collections are `ICollection<T>` initialized to a `List<T>`;
mappings are extension methods `ToDto` / `FromDto`, and `FromDto` skips computed properties because
the store writes those.

## Generation options

| Option | Default | Effect |
| --- | --- | --- |
| `Layout` | `PerClass` | One file per class, or one file per unit for the whole domain |
| `GenerateComments` | `true` | XML docs in C#, JSDoc in TypeScript |
| `UseNullableAnnotations` | `true` | `string?` in C#, `name?: string` in TypeScript, `#nullable enable` |
| `GenerateRelations` | `true` | Render relation navigations |
| `FileHeader` | per language | `// <auto-generated />` for C#, a one-line marker for TypeScript |
| `Options` | empty | Free-form bag templates see as `options` |

```csharp
var context = GenerationContext.Create()
        .WithLayout(OutputLayout.PerDomain)
        .WithComments(false)
        .WithNullableAnnotations(true);

new CSharpGenerator(engine).Generate(domain, context);
```

## Generating from an existing EF Core model

```csharp
using ModelMint.Persistence.EfCore;

using var context = new SalesDbContext();
var domain = EfCoreDomainExtractor.Extract(context, "Sales", "Acme.Sales");

var engine = EfCoreTemplates.ExtendEngine(new ScribanTemplateEngine());
var files = new CSharpGenerator(engine).Generate(domain)
        .Concat(EfCoreRepositoryGenerator.Create().Generate(domain));
```

The extractor reads the **design-time** model (`context.GetService<IDesignTimeModel>()`), because
that is where comments, max lengths and precisions live. What it carries over: entity comments into
class comments, column comments into property comments, `HasMaxLength` and `HasPrecision` into
semantic type names, `ValueGeneratedOnAddOrUpdate` into `computed`, non-zero `HasDefaultValue` into
`default`, converted collections into `collection: true`, shadow properties of inheritance left
out, and keys that come from a base class kept as inherited. Relations are read from navigations,
with `backref` set to the inverse navigation name.

`EfCoreRepositoryGenerator` writes `DbContext`-backed implementations of the same repository
contracts, into their own folder so they never collide with the memory-backed ones:

```
EfCore/OrderEfCoreRepository.cs      (per class)
Sales.EfCore.cs                      (per domain)
```

The interface itself comes from the `Repository` unit of `CSharpGenerator`: run that unit, and the
EF file implements what it declares.

## Writing templates

Templates are plain text files embedded as resources; the path under `Templates/` becomes the
template name.

```
CSharp/File      CSharp/Entity    CSharp/Dto      CSharp/Mapping
CSharp/IService  CSharp/Service   CSharp/IRepository  CSharp/Repository
TypeScript/File  TypeScript/Dto   TypeScript/Types
EfCore/Repository                 (embedded in ModelMint.Persistence.EfCore)
```

`CSharp/File` and `TypeScript/File` are the wrappers: header, `#nullable enable`, usings or imports,
the `namespace` statement, then either `{{ include fragment }}` once (`domain_scoped`) or once per
class. A generator is a list of `GenerationUnit`s (folder, extension, suffix, which classes to skip,
whether the file covers the whole domain), so a different set of layers is a list, not a code change.

Inside a fragment:

- domain: `domain.name`, `domain.namespace`, `domain.description`, `domain.has_description`
- file: `cls` (single class or null), `classes`, `is_whole_domain_file`, `domain_scoped`,
  `unit`, `fragment`, `usings`, `file_header`, `type_aliases`
- class: `name`, `description`, `has_description`, `is_abstract`, `base_class_name`,
  `has_base_class`, `properties`, `mutable_properties` (computed ones left out), `relations`,
  `key_name`, `key_type`, `key_type_script`, `dto_name`, `mapping_name`, `service_name`,
  `service_interface_name`, `repository_name`, `repository_interface_name`
- property: `name`, `type_name`, `type.csharp`, `type.sql`, `type.script`, `type.kind`,
  `script_type`, `script_type_full`, `is_collection`, `is_required`, `is_optional`, `is_key`,
  `is_computed`, `is_mutable`, `is_reference`, `needs_required`, `needs_null_initializer`,
  `description`, `has_description`, `default_value`, `has_default_value`
- relation: `name`, `target_class`, `target_dto_name`, `script_type_full`, `is_collection`,
  `is_required`, `is_optional`, `needs_null_initializer`, `backref_name`, `description`
- context: `generate_comments`, `use_nullable`, `generate_relations`, `layout`, `options`
- functions: `to_camel_case`, `to_pascal_case`, `pluralize`, `singularize`

Two rules that matter in practice:

1. Scriban uses `!`, `&&`, `||` — not Liquid's `not`, `and`, `or`.
2. `{{~ ... ~}}` trims whitespace greedily: right for whole control-flow lines, wrong inside a line
   of C# where it glues tokens (`publicclass Customer`). Use plain `{{ ... }}` inline.

Rendered output is normalized: CRLF to LF, trailing spaces gone, runs of blank lines collapsed, no
blank line after `{` or right after a doc comment, exactly one final newline. For a scratch try of a
new template, `engine.WithTemplate("CSharp/Entity", source)` returns a new engine that uses your
text and leaves the original untouched.

## Known gaps

- The CLI reads a domain file only: there is no command that loads an assembly holding a
  `DbContext`, and no MSBuild task or source generator.
- The EF extractor does not read indexes, check constraints, `HasDefaultValueSql` or sequences;
  `HasComputedColumnSql` is only reported through `ValueGeneratedOnAddOrUpdate`.
- EF Core has no comment on navigations, so relation comments are empty in an extracted domain.
- Generated repositories use `DbSet.FindAsync` and `Entry(...).State = Modified` — enough for a
  starting point, not a full data access story (no concurrency tokens, no compiled queries).
- No SQL DDL generator yet: `DataType.SqlName` is there, a schema writer is not.
- No LICENSE file yet.
