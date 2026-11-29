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
                                  EnumDescription + EnumMemberDescription + StateTransition,
                                  TypeFactory + DataType, domain rules, DomainValidator,
                                  DomainLoader (YAML), GenerationContext, GeneratedFile
  ModelMint.Templates/            ScribanTemplateEngine, CSharpGenerator, TypeScriptGenerator,
                                  GenerationUnit, Templates/**/*.scriban (embedded resources)
  ModelMint.Persistence.EfCore/   EfCoreDomainExtractor (IModel → Domain),
                                  EfCoreRepositoryGenerator, Templates/EfCore/Repository.scriban
  ModelMint.Cli/                  CommandLineParser, CliRunner, CliUsage (assembly: modelmint)
tests/
  ModelMint.Core.Tests/           111 tests
  ModelMint.Templates.Tests/      48 tests
  ModelMint.Persistence.EfCore.Tests/ 16 tests
  ModelMint.Cli.Tests/            48 tests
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

```
Domain 'Sales': 4 classes, 19 data types, 2 enums (1 state).
No violations: the domain is valid.
```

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

A domain is one file, and it owns the namespace, the extra data types, the enums, the rules and the
classes. `examples/sales.domain.yaml`:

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

enums:                           # enums live at the domain level, like the namespace does
  - name: OrderStatus
    kind: state                  # an enum that also says how it is allowed to change
    description: How an order moves through the sales process.
    initial: Draft
    members:
      - name: Draft
        description: Order being edited; the warehouse does not see it yet.
      - name: Placed
        description: Order accepted and waiting for payment.
      - name: Paid
        description: Payment received.
      - name: Shipped
        description: Goods handed to the carrier.
      - name: Cancelled
        description: Order withdrawn before shipping.
    transitions:
      - from: Draft
        to: [Placed, Cancelled]
      - from: Placed
        to: [Paid, Cancelled]
      - from: Paid
        to: Shipped              # one target, or a list of them
      - from: Cancelled
        # no target on purpose: a cancelled order goes nowhere

  - name: PaymentMethod          # kind defaults to a plain enum
    description: How the customer pays.
    members:
      - name: Card
        description: Paid by bank card.
      - name: Invoice
        description: Paid by bank transfer against an invoice.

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
      - name: Status
        type: OrderStatus        # an enum of the domain, named like "money" is
        state: true              # this member takes part in the rules of that state
        required: true
      - name: Payment
        type: PaymentMethod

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

A **property** carries: `name`, `type`, `collection`, `required`, `key`, `computed`, `state`,
`description`, `default`. A **relation** carries: `name`, `target`, `cardinality`, `required`,
`backref`, `description`. Class level: `name`, `description`, `abstract`, `base`, `properties`,
`relations`. Enum level: `name`, `kind`, `description`, `members`, `initial`, `transitions`. Unknown
keys and unreadable values are reported with the place that caused them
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
| an enum of the domain (`OrderStatus`) | `OrderStatus` | `OrderStatus` | `int` |
| declared in the domain file | as declared | as declared | as declared |

Four ways a name is resolved:

1. **Built in** — the names above.
2. **Declared by the domain** — the `types:` section; `max_length`, `precision`, `scale` and
   `description` are part of the declaration.
3. **Declared as an enum of the domain** — the `enums:` section; the property names the enum, and the
   enum keeps its own name in C# and TypeScript and lands as an `int` in T-SQL.
4. **Derived from a parametrized name** — `string256`, `char32`, `binary1024`; or, when a CLR
   type is being described (EF Core extraction), `decimal` with precision 18 and scale 2 resolves
   to `money`, and any other pair becomes `number{precision}_{scale}`.

A property that uses an unknown type is an error, and the message lists the names that do exist.

## Enums and states

An enum belongs to the domain, not to a class: it is named once, it lands in the namespace of the
domain, and a property names it the way it names `money` or `sku`.

```yaml
enums:
  - name: OrderStatus
    kind: state              # 'enum' (the default) or 'state'
    initial: Draft           # only a state says where it starts
    members:
      - name: Draft
      - name: Placed
        value: 7             # a value is written, or taken from the position: Draft 0, Placed 1, …
    transitions:             # only a state declares moves
      - from: Draft
        to: [Placed, Cancelled]
        description: A draft is either accepted or dropped.
```

A state is an enum plus the rules of how it changes. What a state adds on top:

- `initial: <member>` — where a new object starts. Required for a state.
- `transitions:` — `from` one member to one target (`to: Shipped`) or several (`to: [Paid,
  Cancelled]`). `from` has to be a member of the same state.
- No `to`, or an empty one, says the state is **final** and goes nowhere. A member with no
  `transitions:` line at all, such as `Shipped` in the sample, says the same thing.
- `initial` or `transitions` written on a plain `kind: enum` is reported while the file is read: a
  plain enum does not change, so the line belongs in a state.

Members are numbered the same way in both languages: an explicit `value` is written as written, and a
member without one takes its position in the list. `Draft = 0` in C# and `Draft = 0` in TypeScript are
the same number, so a value that travels as an `int` keeps its meaning.

A property that holds a state says so with `state: true`. Nothing else about the class changes: the
state is a type, and its rules stay beside it.

What is written for `OrderStatus`, which is a state:

| Output | What is in it |
| --- | --- |
| `Enums/OrderStatus.cs` | `public enum OrderStatus { Draft = 0, … }` and `public static class OrderStatusTransitions` with `Initial`, `AllowedFrom(from)`, `CanMoveTo(from, to)` and `ThrowIfCanMoveTo(from, to)` |
| `Enums/OrderStatus.ts` | `export enum OrderStatus { … }`, `orderStatusTransitions` typed as `Partial<Record<OrderStatus, OrderStatus[]>>`, `initialOrderStatus`, `allowedOrderStatusFrom(from)`, `canMoveOrderStatus(from, to)` |
| `Enums/PaymentMethod.cs` and `Enums/PaymentMethod.ts` | the members and nothing else — a plain enum has no rules to write |

The entity, the DTO and the TypeScript interface just use the enum (`public OrderStatus Status { get;
set; }`, `Status: OrderStatus;`) and import the file that declares it. The rules of a state stay out
of the entity: moving an order from `Placed` to `Shipped` is a call to
`OrderStatusTransitions.CanMoveTo`, and it is the code around the entity that decides when to make it
and what to do when the answer is no.

## Rules

Rules are domain-wide checks, run before anything is generated (`CSharpGenerator` and
`TypeScriptGenerator` call them; generation stops on an `error`).

| Rule | Default | What it checks |
| --- | --- | --- |
| `unique_class_names` | error | No two classes in the domain share a name. |
| `unique_member_names` | error | A class has no two members (property or relation) with the same name. |
| `consistent_property_types` | error | **A property name means one thing in the whole domain**: `Total` in `Order` and `Total` in `OrderLine` must have the same type and the same dimensionality (collection or single value). |
| `known_property_types` | error | Every property type is a type the factory can name, or an enum of the domain. |
| `relation_targets_exist` | error | Every relation points at a class of the domain. |
| `primary_key_per_class` | warning | Every concrete class has a key, its own or an inherited one. |
| `all_members_documented` | warning | Class, property, relation, enum and enum member comments are present. |
| `unique_enum_names` | error | No two enums share a name, and no enum is named like a class of the domain. |
| `unique_enum_members` | error | An enum declares each member name once. |
| `state_transitions_are_known` | error | Both ends of a declared move are members of that state. |
| `state_initial_declared` | error | A state declares an initial member, and it is one of its own members. |
| `states_are_reachable` | warning | Every member of a state is reachable from its initial member through the declared moves. |
| `state_properties_marked` | warning | A property that holds a state carries `state: true`, so its rules apply to it. |
| `marked_property_is_state` | error | Only a property whose type is a state enum of the domain may carry `state: true`. |

Fourteen rules ship by default. The seven that concern enums and states are domain rules like any
other: switch one off with `rules:` in the domain file, or with `WithoutRule("states_are_reachable")`.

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
`ClassDescription`, `PropertyDescription`, `RelationDescription` and `EnumDescription` (with
`EnumMemberDescription` and `StateTransition`).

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
| `Enums/OrderStatus.cs` (one per enum) | Enum | `CSharp/Enum` |
| `Enums/OrderStatus.ts` (one per enum) | Enum | `TypeScript/Enum` |

Abstract classes get an entity and nothing else — a DTO or a repository for a base class is not a
thing anybody wants. `Sales.Types.ts` declares a named TypeScript alias for every type that carries
a length or a precision (`export type Money = number;`, `export type String256 = string;`) and the
DTO interfaces import the aliases they use. Enum files are written only for a domain that declares
enums: a domain without them gets no `Enums/` folder at all.

`OutputLayout.PerDomain` writes the whole domain as **one file per unit**:

```
Sales.Entities.cs   Sales.Dtos.cs   Sales.Mappings.cs   Sales.Services.cs   Sales.Repositories.cs
Sales.Enums.cs
Sales.Types.ts      Sales.Enums.ts  Sales.Dtos.ts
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
CSharp/IService  CSharp/Service   CSharp/IRepository  CSharp/Repository   CSharp/Enum
TypeScript/File  TypeScript/Dto   TypeScript/Types    TypeScript/Enum
EfCore/Repository                 (embedded in ModelMint.Persistence.EfCore)
```

`CSharp/File` and `TypeScript/File` are the wrappers: header, `#nullable enable`, usings or imports,
the `namespace` statement, then either `{{ include fragment }}` once (`domain_scoped`), once per enum
(`enum_scoped`) or once per class. A generator is a list of `GenerationUnit`s (folder, extension,
suffix, which classes to skip, whether the file covers the whole domain), so a different set of layers
is a list, not a code change.

Inside a fragment:

- domain: `domain.name`, `domain.namespace`, `domain.description`, `domain.has_description`
- file: `cls` (single class or null), `classes`, `enums`, `is_whole_domain_file`, `domain_scoped`,
  `enum_scoped`, `unit`, `fragment`, `usings`, `file_header`, `type_aliases`
- class: `name`, `description`, `has_description`, `is_abstract`, `base_class_name`,
  `has_base_class`, `properties`, `mutable_properties` (computed ones left out), `relations`,
  `key_name`, `key_type`, `key_type_script`, `dto_name`, `mapping_name`, `service_name`,
  `service_interface_name`, `repository_name`, `repository_interface_name`
- property: `name`, `type_name`, `type.csharp`, `type.sql`, `type.script`, `type.kind`,
  `type.is_enum`, `script_type`, `script_type_full`, `is_collection`, `is_required`, `is_optional`,
  `is_key`, `is_computed`, `is_mutable`, `is_reference`, `is_state`, `needs_required`,
  `needs_null_initializer`, `description`, `has_description`, `default_value`, `has_default_value`
- enum: `name`, `kind` (`enum` or `state`), `is_state`, `is_enum`, `description`, `has_description`,
  `members`, `member_count`, `transitions`, `has_transitions`, `initial`, `has_initial`, `rules_name`
  (the name of the rules class, `OrderStatusTransitions`)
- enum member: `name`, `value` (written or taken from the position), `has_explicit_value`,
  `description`, `has_description`
- transition: `from`, `to` (list of member names), `target_count`, `is_final`, `description`,
  `has_description`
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
- The EF extractor reads a CLR enum as an `integer`: an extracted domain has no enums of its own, so
  an enum or a state that already lives in the database has to be described in the `enums:` section
  before its rules exist.
- Generated repositories use `DbSet.FindAsync` and `Entry(...).State = Modified` — enough for a
  starting point, not a full data access story (no concurrency tokens, no compiled queries).
- No SQL DDL generator yet: `DataType.SqlName` is there, a schema writer is not.
- No LICENSE file yet.
