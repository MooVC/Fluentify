# Fluentify [![NuGet](https://img.shields.io/nuget/v/Fluentify?logo=nuget)](https://www.nuget.org/packages/Fluentify/) [![License](https://img.shields.io/github/license/MooVC/Fluentify)](LICENSE.md)

**Generate fluent APIs from your C# models. Stop maintaining repetitive builder methods.**

Fluentify is a Roslyn source generator for classes and records. Add `[Fluentify]` to a type and get fluent extension methods at compile time, including support for nested objects, collections, custom method names and null-aware assignments.

Use it for reusable test-data fixtures, configuration models and builder types whose fluent APIs need to stay aligned with their properties.

## The code you no longer have to maintain

A small immutable fixture can start with a few handwritten methods:

```csharp
namespace Examples;

public sealed record CustomerFixture(string Name, string Email, string Country)
{
    public static CustomerFixture Default => new(
        "Alex Murphy",
        "alex@example.com",
        "IE");

    public CustomerFixture WithName(string value)
        => this with { Name = value };

    public CustomerFixture WithEmail(string value)
        => this with { Email = value };

    public CustomerFixture WithCountry(string value)
        => this with { Country = value };
}
```

With Fluentify, the definition becomes:

```csharp
namespace Examples;

[Fluentify]
public sealed record CustomerFixture(string Name, string Email, string Country)
{
    public static CustomerFixture Default => new(
        "Alex Murphy",
        "alex@example.com",
        "IE");
}
```

```csharp
var customer = CustomerFixture.Default
    .WithName("Sam Costa")
    .WithCountry("PT");
```

Add another property and its fluent method is generated on the next build. There is no corresponding method to write or keep in sync. You still own the fixture defaults, custom behaviour and any mapping to your application types.

## Requirements

Fluentify requires Roslyn 5.6 or later. Use Visual Studio 2026 version 18.6 or later, or build from the command line with .NET SDK 10.0.300 or later.

These requirements apply to the build tools. The generated code can target earlier frameworks and uses the language version selected by your project. Individual examples use collection expressions, which require C# 12.

When building this repository, the Fluentify generator compiles with C# 7.3. The code fix, sample and test projects use the latest C# version provided by the SDK.

## Install

```shell
dotnet add package Fluentify
```

## Where Fluentify fits

| Your use case | What Fluentify contributes |
| --- | --- |
| Test-data fixtures | Reuse meaningful defaults and express each scenario through the values that change. |
| Nested configuration | Compose object graphs with generated delegate overloads. |
| Public fluent APIs | Customize method names while generating repetitive property-update methods. |
| Dedicated builders | Generate the fluent surface and keep construction and validation in your own `Build()` method. |

For a one-off object initializer, ordinary C# may already be sufficient. For a small record update, a `with` expression is often enough. Fluentify becomes useful when you want a reusable fluent API and would otherwise maintain those methods yourself.

## Compose nested objects

```csharp
namespace Examples;

[Fluentify]
public sealed class OrderDraft
{
    public string Reference { get; init; } = string.Empty;

    public DeliveryAddress DeliveryAddress { get; init; } = new();

    public OrderLine[] Lines { get; init; } = [];
}

[Fluentify]
public sealed class DeliveryAddress
{
    public string City { get; init; } = string.Empty;

    public string Country { get; init; } = "IE";
}

[Fluentify]
public sealed class OrderLine
{
    public string ProductCode { get; init; } = string.Empty;

    public int Quantity { get; init; } = 1;
}
```

```csharp
var order = new OrderDraft()
    .WithReference("ORDER-1042")
    .WithDeliveryAddress(address => address
        .WithCity("Dundalk")
        .WithCountry("IE"))
    .WithLines(line => line
        .WithProductCode("BOOK-001")
        .WithQuantity(2));
```

## Behaviour at a glance

- **Updates return a new instance.** Keep the returned value or continue the chain.
- **Collection methods append by default.** Use `Descriptor` to opt into replacement and clearing.
- **Nullability influences assignment guards.** Non-nullable reference assignments reject null by default; supported nullability attributes can change that behaviour.
- **Construction rules still matter.** Supported classes need an accessible parameterless constructor. Partial records can receive a generated parameterless constructor.
- **Business rules remain yours.** For domain objects with invariants, use a separate builder and construct the valid object in your own `Build()` method.
- **Returning copies is not a deep-immutability guarantee.** Consider the mutability of referenced objects and collections. Measure allocations for performance-sensitive workloads.

## Reference

- [Classes and records](#classes-and-records)
- [Immutability](#immutability)
- [Null assignment behaviour](#null-assignment-behavior)
- [Auto initialization](#auto-initialization)
- [Collections](#collection-parameterization)
- [Replacing and clearing collections](#replacing-and-clearing-collections)
- [Dictionary updates](#dictionary-updates)
- [Collection shortcuts](#collection-shortcuts)
- [Named value shortcuts](#named-value-shortcuts)
- [Nullable property shortcuts](#nullable-property-shortcuts)
- [Custom method names](#custom-descriptors)
- [Excluding properties](#property-exclusion)
- [Internal methods](#property-hiding)
- [Diagnostics](#analyzers)
- [Building a service](#building-a-service)

## Classes and records

Fluentify automatically creates extension methods for each property on types that have the `Fluentify` attribute, supporting both `class` and `record` types.

### Record Type Usage

```csharp
[Fluentify]
public sealed record Actor(int Birthday, string FirstName, string Surname);

[Fluentify]
public sealed record Movie(Actor[] Actors, Genre Genre, DateOnly ReleasedOn, string Title);
```

Marking the `record` type as `partial` lets Fluentify generate a parameterless constructor. It passes each optional positional parameter its declared default and uses `default(T)` for each required parameter. For example, `new Settings()` preserves `RetryCount = 3` on `partial record Settings(int RetryCount = 3)`.

```csharp
[Fluentify]
public sealed partial record Actor(int Birthday, string FirstName, string Surname);

// Allows for instantiation without property initialization
var actor = new Actor();
...
```

### Class Type Usage

```csharp
[Fluentify]
public sealed class Actor
{
    public int Birthday { get; init; }
    public string FirstName { get; init; }
    public string Surname { get; init; }
}

[Fluentify]
public sealed class Movie
{
    public Actor[] Actors { get; init; }
    public Genre Genre { get; init; }
    public DateOnly ReleasedOn { get; init; }
    public string Title { get; init; }
}
```

A `class` type is supported as long as the type has an accessible default constructor (implicit or explicit).

## Immutability

Generated extension methods return a new instance with the requested changes. Records use a `with` expression. For classes, Fluentify calls the parameterless constructor and uses an object initializer to assign writable properties. Getter-only properties keep the values assigned during construction, so an identifier initialized with `Guid.NewGuid()` changes on each update.

```csharp
var original = new Actor { Birthday = 1942 };
var @new = original.WithBirthday(1975);

Console.WriteLine(original.Birthday); // Displays 1942
Console.WriteLine(@new.Birthday);     // Displays 1975
```

[FLTFY17](docs/rules/FLTFY17.md) warns when a statement drops the result of a generated update. A chain produces one warning on the last call. Use an explicit discard (`_ =`) when you intentionally ignore a result.

```csharp
original.WithBirthday(1975);            // FLTFY17
original = original.WithBirthday(1975); // Keeps the updated instance
```

## Null Assignment Behavior

Generated extensions guard non-nullable property assignments by calling `ThrowIfNull` before creating the updated instance. This means assigning `null` to a non-nullable reference property throws an `ArgumentNullException` by default.

```csharp
[Fluentify]
public sealed class Actor
{
    public string FirstName { get; init; }
}

_ = new Actor().WithFirstName(null); // Throws ArgumentNullException
```

Nullable properties accept `null` by default.

```csharp
[Fluentify]
public sealed class Actor
{
    public string? MiddleName { get; init; }
}

_ = new Actor().WithMiddleName(null); // Allowed
```

The behavior can be controlled with attributes from `System.Diagnostics.CodeAnalysis`. Apply `AllowNull` or `MaybeNull` to a non-nullable property when `null` should be accepted, and apply `DisallowNull` to a nullable property when generated extensions should reject `null`.

Fluentify reports suggestion diagnostics when these attributes are redundant for generated null-assignment behavior: `FLTFY14` for `AllowNull`, `FLTFY15` for `MaybeNull`, and `FLTFY16` for `DisallowNull`.

```csharp
using System.Diagnostics.CodeAnalysis;

[Fluentify]
public sealed class Actor
{
    [AllowNull]
    public string FirstName { get; init; }

    [DisallowNull]
    public string? Surname { get; init; }
}
```

For record primary constructors, apply the attribute to the generated property or to the constructor parameter as needed.

```csharp
using System.Diagnostics.CodeAnalysis;

[Fluentify]
public sealed record Actor([param: AllowNull] string FirstName, [param: DisallowNull] string? Surname);
```

## Auto Initialization

The value associated with a given property can be automatically instantiated, as long as that type associated with the property adheres to the `new()` constraint. For scalar properties, a second extension method is generated, accepting a `Func<T, T>` delegate as its parameter, which allows for the existing value to be configured before being applied. A third overload is also generated when delegate support is available, accepting both an explicit instance and a `Func<T, T>` delegate so callers can chain both behaviors in a single call. If the existing value is `null` and the type is buildable, a new instance is created. If the existing value is `null` and the type cannot be automatically instantiated, a `NotSupportedException` is thrown. Delegate overloads are not generated for value types or framework types such as `string`, and collection builder overloads continue to create a new element rather than reusing the current value.

In some scenarios it may be undesirable for a given property to allow for Auto Instantiation. This feature can be disabled by applying the `[SkipAutoInitialization]` attribute to the property, the corresponding primary constructor parameter, or the type referenced by the property to suppress generation of the builder overload.

```csharp
public sealed class Movie
{
    [SkipAutoInitialization]
    public Actor Lead { get; init; }
}
```

When multiple properties share the same type, it may be desirable to annotate the type to prevent the builder overload from being generated on any property that uses that type.

```csharp
[SkipAutoInitialization]
public sealed class Actor
{
    public string Name { get; init; }
}

public sealed class Movie
{
    public Actor Lead { get; init; }
    public Actor Supporting { get; init; }
}
```

In some cases, it may also be desirable that a specific instance be used instead of that provided by the default constructor, or when no default constructor exists. In these cases, use the `[AutoInitializeWith]` attribute to reference a static field, property or a parameterless static factory method that returns the target type.

```csharp
[AutoInitializeWith(nameof(Default))]
public sealed class Actor
{
    public Actor(string name)
    {
        Name = name;
    }

    public static Actor Default => new(string.Empty);

    public string Name { get; init; }
}

public sealed class Movie
{
    public Actor Lead { get; init; }
}
```

## Collection Parameterization 

Generated collection methods accept `params T[]`. Arrays, lists and sequence interfaces such as `IEnumerable<T>`, `IReadOnlyCollection<T>` and `IReadOnlyList<T>` preserve order and duplicates. Appending `[2, 2]` to `[1, 1]` produces `[1, 1, 2, 2]`. Sets keep their uniqueness rules. Concrete `ICollection<T>` implementations with an accessible parameterless constructor can expose `Add` directly or through the interface, as `LinkedList<T>` does.

For jagged arrays such as `int[][]`, each element is a row. Appending, replacing or clearing rows creates a new outer array and preserves the supplied rows. A rectangular array such as `int[,]` has a whole-value setter. Pass the complete matrix to that setter.

```csharp
var original = new Movie { Actors = [picard] };
var @new = original.WithActors(worf);

Console.WriteLine(original.Actors.Length); // Displays 1
Console.WriteLine(@new.Actors.Length);     // Displays 2
```

## Replacing and clearing collections

Use `Replace` and `Clear` on `[Descriptor]` to name either operation or both. The first argument still names the append method.

```csharp
using Fluentify;

var original = new Order { Lines = [1] };
var appended = original.Including(2);        // [1, 2]
var replaced = appended.ReplaceLines(3, 4);  // [3, 4]
var cleared = replaced.ClearLines();         // []

[Fluentify]
public sealed class Order
{
    [Descriptor("Including", Replace = "ReplaceLines", Clear = "ClearLines")]
    public int[] Lines { get; init; } = [];
}
```

Each call returns a copy. `ReplaceLines(params int[] values)` copies the supplied elements in place of the old ones. Calling `ReplaceLines()` or `ClearLines()` produces an empty collection, even when the original was null. Passing a null array to `ReplaceLines` throws `ArgumentNullException`.

| Declaration on `Lines` | Append | Replace | Clear |
|---|---|---|---|
| No attribute | `WithLines(...)` | — | — |
| `[Descriptor]` | `Lines(...)` | — | — |
| `[Descriptor(Clear = "ClearLines")]` | `WithLines(...)` | — | `ClearLines()` |
| `[Descriptor("Including", Replace = "ReplaceLines")]` | `Including(...)` | `ReplaceLines(...)` | — |
| `[Descriptor("Including", Replace = "ReplaceLines", Clear = "ClearLines")]` | `Including(...)` | `ReplaceLines(...)` | `ClearLines()` |

The same options work on positional record parameters. `[Hide]` keeps all three methods internal and `[Ignore]` suppresses them. Mutable concrete collections need an accessible parameterless constructor so each call can create a fresh instance. See [FLTFY20](docs/rules/FLTFY20.md) for invalid names and unsupported properties.

## Dictionary updates

Use `Set` and `Remove` on `[Descriptor]` to name key-based updates. Choose either option or both. The first argument names the method that accepts the whole dictionary. Omitting it keeps the default name, such as `WithHeaders`.

```csharp
using System;
using System.Collections.Immutable;
using Fluentify;

var original = new Request();
var updated = original
    .WithHeader("Accept", "text/plain")
    .WithHeader("accept", "application/json")
    .WithoutHeader("Authorization");

[Fluentify]
public sealed class Request
{
    [Descriptor("WithHeaders", Set = "WithHeader", Remove = "WithoutHeader")]
    public ImmutableDictionary<string, string> Headers { get; init; }
        = ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase);
}
```

Here, `updated.Headers` has one entry whose value is `"application/json"`. `original.Headers` stays empty.

- `WithHeader(key, value)` inserts a new key or replaces the value for an equivalent key. Immutable dictionaries store the supplied value even if their comparer considers both values equal. `WithoutHeader(key)` leaves the entries unchanged if the key is absent.
- A mutable dictionary without any collection options keeps its existing `params` overload for appending entries. Specifying `Set`, `Remove`, `Replace` or `Clear` also makes the whole-dictionary setter available. Use `value:` for the dictionary or `values:` for the entries when passing `default` or `null`.
- Both operations preserve the dictionary's comparers. Mutable dictionaries are copied before editing. A null dictionary starts empty with the default comparer.
- The key and value types come from the property. Passing a null key or passing null for a non-nullable value throws `ArgumentNullException`. These checks apply to each entry passed to append or replace. A nullable value such as `string?` accepts null. For an unconstrained `TValue`, Fluentify allows null so that `int?` and `string?` work. Use `where TValue : notnull` to require a non-null value.
- `Replace` accepts a `params` array of key/value pairs and `Clear` empties the dictionary. Both preserve its comparers.

Supported types are `Dictionary<TKey, TValue>`, `SortedDictionary<TKey, TValue>`, `SortedList<TKey, TValue>`, `ImmutableDictionary<TKey, TValue>`, `ImmutableSortedDictionary<TKey, TValue>` and `IImmutableDictionary<TKey, TValue>`. The interfaces `IDictionary<TKey, TValue>` and `IReadOnlyDictionary<TKey, TValue>` lack a comparer-preserving copy operation. [FLTFY20](docs/rules/FLTFY20.md) reports unsupported targets and conflicting names.

## Named value shortcuts

Use `[Shortcut]` to give a common value its own parameterless method. Apply it to a writable scalar property or a positional record parameter. Each shortcut calls the usual update method, so it follows the same copy and null-check rules.

```csharp
using System;
using Fluentify;

var original = new Reminder(false, DayOfWeek.Monday);
var scheduled = original.Enable().OnFriday();
var paused = scheduled.Disable();

[Fluentify]
public partial record Reminder(
    [Shortcut("Enable", true)]
    [Shortcut("Disable", false)] bool IsEnabled,
    [Shortcut("OnFriday", DayOfWeek.Friday)] DayOfWeek Day);
```

Use `nameof(...)` when the declared type supplies the value through a static field or property. Fluentify infers the type from the property declaration, checks the reference at compile time and generates direct member access. A static getter runs each time the shortcut is called.

```csharp
using System;
using Fluentify;

var appointment = new Appointment().StartingToday();

[Fluentify]
public sealed class Appointment
{
    [Descriptor("StartingAt")]
    [Hide]
    [Shortcut("StartingToday", nameof(DateTime.Today))]
    public DateTime Start { get; internal set; }
}
```

`[Hide]` keeps `StartingAt(DateTime)` internal while exposing `StartingToday()` publicly. Shortcuts on internal properties or internal types remain internal. `[Ignore]` suppresses both forms.

If another type supplies the value, keep the explicit `typeof(...)` argument. For example, these shortcuts set three different strings.

```csharp
[Shortcut("Clear", nameof(string.Empty))]
[Shortcut("LabelEmpty", "Empty")]
[Shortcut("UseNewLine", typeof(Environment), nameof(Environment.NewLine))]
public string Message { get; set; } = string.Empty;
```

`Clear()` assigns an empty string, `LabelEmpty()` assigns the text `"Empty"`, and `UseNewLine()` reads `Environment.NewLine`. Only a direct `nameof(...)` expression selects a member in the two-argument form. A string constant retains its literal value.

If a base type comes from another assembly, Fluentify carries over the shortcuts generated by that assembly for inherited writable properties. Literal strings and named values remain distinct across project references.

Use a method name beginning with an uppercase letter, followed by letters or digits. Supply a non-null constant or an accessible, readable static member whose value converts implicitly to the property type. See [FLTFY18](docs/rules/FLTFY18.md) for invalid declarations and [FLTFY19](docs/rules/FLTFY19.md) for naming conflicts.

### Configure a nested property with a shortcut

Use `Configure` when selecting a value also involves configuring a related object. For example, a delivery order needs a shipping address.

```csharp
using Fluentify;

var order = new Order()
    .ForDelivery(address => address.WithCity("Dundalk"));

[Fluentify]
public sealed class Order
{
    [Shortcut("ForDelivery", true, Configure = nameof(ShippingAddress))]
    public bool RequiresDelivery { get; init; }

    [Hide]
    public Address ShippingAddress { get; init; } = new();
}

[Fluentify]
public sealed record Address(string City = "", string Country = "IE");
```

`ForDelivery` first sets `RequiresDelivery` to `true`, then passes the current `ShippingAddress` to the builder. The returned order has the new city and keeps the existing country. The normal [auto-initialization rules](#auto-initialization) apply when the address is missing.

Name a different writable, scalar reference property that supports a builder. `[Hide]` keeps the underlying update internal while allowing a public shortcut. `[Ignore]` and `[SkipAutoInitialization]` exclude the target. You can use `Configure` with constants, inferred `nameof(...)` values and explicit `typeof(...)` providers.

A configured shortcut generates only the builder overload. Add `[Shortcut("ForDelivery", true)]` to the same property if you also want `ForDelivery()`.

## Nullable property shortcuts

Give `[Shortcut]` just a method name to clear a writable scalar property that accepts null. The shortcut calls the property's usual setter, including any custom name supplied by `[Descriptor]`.

```csharp
#nullable enable
using Fluentify;

var original = new WorkItem().DescribedAs("Check the release notes");
var cleared = original.WithoutDescription();

// original.Description is still "Check the release notes".
// cleared.Description is null.

[Fluentify]
public sealed class WorkItem
{
    [Descriptor("DescribedAs")]
    [Shortcut("WithoutDescription")]
    public string? Description { get; init; }
}
```

`WithoutDescription()` calls `DescribedAs` with `default(string)`. You can rename the setter without changing the shortcut. For a nullable value type such as `bool?`, clearing restores the unanswered state even when the previous value was `false`.

The usual [null assignment rules](#null-assignment-behavior) apply, including `AllowNull`, `MaybeNull` and `DisallowNull`. The type must be able to represent null. An unconstrained `T?` can represent a non-nullable value type, so Fluentify reports [FLTFY18](docs/rules/FLTFY18.md) for that declaration.

Omit the value, `Configure` and `Parameters` when clearing a scalar. Use [`Descriptor.Clear`](#replacing-and-clearing-collections) to empty a collection.

## Collection shortcuts

Use `Parameters` to append one element by supplying its property values directly. List the element's property names in the order you want them to appear in the generated method.

```csharp
using Fluentify;

var original = new PropertyGroup();
var updated = original
    .WithProperty("TargetFramework", "net10.0")
    .WithProperty("Nullable", "enable");

[Fluentify]
public sealed class PropertyGroup
{
    [Descriptor("Containing")]
    [Shortcut("WithProperty", Parameters = new[] { nameof(Property.Name), nameof(Property.Value) })]
    public Property[] Properties { get; init; } = [];
}

[Fluentify]
public sealed class Property
{
    [Descriptor("Named")]
    public string Name { get; init; } = string.Empty;

    [Descriptor("Assigned")]
    public string Value { get; init; } = string.Empty;
}
```

Fluentify generates `WithProperty(string name, string value)`. Each call has the same effect as `group.Containing(item => item.Named(name).Assigned(value))`. The original group stays empty and the updated group contains both properties in order. Changing a descriptor leaves the `nameof` references and the shortcut's signature intact.

The collection must support a builder that can create a new `[Fluentify]` element. Choose distinct, writable scalar properties on that element. Fluentify infers their types and null checks. Omitted properties keep their initial values. Use `Parameters` on its own, without a shortcut value or `Configure`.

You can reuse the collection update's name when the overloads keep existing calls unambiguous and bound to the same method. For example, an `int` shortcut could intercept a call that appends the literal `1` to a `byte[]`. See [FLTFY18](docs/rules/FLTFY18.md) for invalid declarations and [FLTFY19](docs/rules/FLTFY19.md) for conflicts.

## Custom Descriptors

By default, Fluentify will generate an extension method for each property using the `With{Property Name}` pattern for all types, with the exception of `bool`, which defaults to the declared name of the property.

The name used can be customized via the `Descriptor` attribute. When a descriptor is provided that is deemed acceptable as a method name to the compiler, it is applied to the extension method. A bare `[Descriptor]` uses the property name. Specifying only `Replace` or `Clear` keeps the default append name.

### Record Type Usage

```csharp
[Fluentify]
public sealed partial record Actor(
    [Descriptor("BornIn")] int Birthday,
    string FirstName,
    string Surname);

[Fluentify]
public sealed partial record Movie(
    Actor[] Actors,
    [Descriptor("OfGenre")] Genre Genre,
    [Descriptor] DateOnly ReleasedOn,
    string Title);
```

### Class Type Usage

```csharp
[Fluentify]
public sealed class Actor
{
    [Descriptor("BornIn")]
    public int Birthday { get; init; }
    
    public string FirstName { get; init; }

    public string Surname { get; init; }
}

[Fluentify]
public sealed class Movie
{
    public Actor[] Actors { get; init; }
    
    [Descriptor("OfGenre")] 
    public Genre Genre { get; init; }
    
    [Descriptor]
    public DateOnly ReleasedOn { get; init; }
    
    public string Title { get; init; }
}
```

This allows for greater alignment with domain semantics:

```csharp
var movie = new Movie()
   .OfGenre(Genre.SciFi)
   .WithTitle("Star Trek: First Contact")
   .ReleasedOn(new DateOnly(1996, 12, 13))
   .WithActors(actor => actor
       .WithFirstName("Patrick")
       .WithSurname("Stewart")
       .BornIn(1940));
```

## Property Exclusion

Specific properties can be excluded from generating Fluentify extension method(s) using the `Ignore` attribute:

### Record Type Usage

```csharp
[Fluentify]
public sealed record Actor([Ignore] int Birthday, string FirstName, string Surname);
```

### Class Type Usage

```csharp
[Fluentify]
public sealed class Actor
{
    [Ignore]
    public int Birthday { get; init; }
    public string FirstName { get; init; }
    public string Surname { get; init; }
}
```

This will result in an error if you try to use the ignored property in the chain:

```csharp
_ = actor
    .WithBirthday(1975) // IntelliSense Error: 'Actor' does not contain a definition for 'WithBirthday'
    .WithFirstName("Avery")
    .WithSurname("Brooks");
```

## Property Hiding

Specific properties can have their Fluentify extension method(s) scoped to `internal` by applying the `Hide` attribute:

### Record Type Usage

```csharp
[Fluentify]
public sealed record Actor([Hide] int Birthday, string FirstName, string Surname);
```

### Class Type Usage

```csharp
[Fluentify]
public sealed class Actor
{
    [Hide]
    public int Birthday { get; init; }
    public string FirstName { get; init; }
    public string Surname { get; init; }
}
```

When both `Hide` and `Ignore` are applied, `Ignore` takes precedence and no extension methods are generated for the property.

## Analyzers

### Code fixes

The Fluentify NuGet package includes code fixes for C# editors that support Roslyn. In Visual Studio, place the cursor on a diagnostic and press `Ctrl+.` to see the available actions. Use **Fix All** to apply the selected action to matching diagnostics.

Fluentify checks the proposed edit in the current project and dependent projects in the workspace. It withholds an action if the edit introduces a compiler error or redirects an existing statically bound C# method call. **Fix All** also checks the merged edit. Calls outside the workspace and runtime overload selection on `dynamic` values are outside this check.

| Diagnostic | Available action |
| --- | --- |
| [FLTFY17](docs/rules/FLTFY17.md) | Assign the returned instance back to a writable local or parameter, or explicitly discard it. |
| [FLTFY08](docs/rules/FLTFY08.md) | Make the record and any enclosing types that need it `partial`. |
| FLTFY03, FLTFY05, FLTFY11 | Add `[Fluentify]` to the containing class or record, or remove the unused attribute. |
| [FLTFY04](docs/rules/FLTFY04.md) | Capitalize the initial letter of a literal descriptor when the change preserves existing calls in the solution. Collection options are retained. |
| FLTFY02, FLTFY06, FLTFY07, FLTFY09, FLTFY10, FLTFY12, FLTFY14–16 | Remove the reported attribute and keep other attributes in the same list. |

For example, the assignment action changes `settings.WithRetryCount(3);` to `settings = settings.WithRetryCount(3);`. A property or a factory call can have side effects, so Fluentify offers no automatic assignment for those receivers. The discard action is available when `_` is unbound and the language version supports discards.

### Diagnostic reference

Rule ID                          | Category | Severity | Notes
:--------------------------------|:---------|:---------|:-------------------------------------------------------------------------
[FLTFY01](docs/rules/FLTFY01.md) | Design   | Warning  | Class must have an accessible parameterless constructor to use Fluentify
[FLTFY02](docs/rules/FLTFY02.md) | Usage    | Info     | Descriptor is disregarded from consideration by Fluentify
[FLTFY03](docs/rules/FLTFY03.md) | Usage    | Info     | Type does not utilize Fluentify (Descriptor)
[FLTFY04](docs/rules/FLTFY04.md) | Naming   | Warning  | Descriptor must adhere to the naming conventions for Methods
[FLTFY05](docs/rules/FLTFY05.md) | Usage    | Info     | Type does not utilize Fluentify (Ignore)
[FLTFY06](docs/rules/FLTFY06.md) | Usage    | Info     | Property is already disregarded from consideration by Fluentify
[FLTFY07](docs/rules/FLTFY07.md) | Usage    | Info     | Specified descriptor is already the default used by Fluentify
[FLTFY08](docs/rules/FLTFY08.md) | Design   | Info     | Record should be partial to allow Fluentify to generate a parameterless constructor
[FLTFY09](docs/rules/FLTFY09.md) | Usage    | Warning  | Auto initiate target is invalid
[FLTFY10](docs/rules/FLTFY10.md) | Usage    | Info     | AutoInitializeWith ignored when SkipAutoInitialization is present
[FLTFY11](docs/rules/FLTFY11.md) | Usage    | Info     | Type does not utilize Fluentify (Hide)
[FLTFY12](docs/rules/FLTFY12.md) | Usage    | Info     | Hide is disregarded when Ignore is applied
[FLTFY13](docs/rules/FLTFY13.md) | Usage    | Error    | Descriptor must be unique within a type
[FLTFY14](docs/rules/FLTFY14.md) | Usage    | Info     | AllowNull is redundant for nullable properties
[FLTFY15](docs/rules/FLTFY15.md) | Usage    | Info     | MaybeNull is redundant for nullable properties
[FLTFY16](docs/rules/FLTFY16.md) | Usage    | Info     | DisallowNull is redundant for non-nullable properties
[FLTFY17](docs/rules/FLTFY17.md) | Usage    | Warning  | Use the result of a fluent update
[FLTFY18](docs/rules/FLTFY18.md) | Usage    | Error    | Provide a valid shortcut
[FLTFY19](docs/rules/FLTFY19.md) | Usage    | Error    | Choose a unique shortcut name
[FLTFY20](docs/rules/FLTFY20.md) | Usage    | Error    | Provide a valid collection descriptor

## Building a Service

Combining Fluentify with additional, custom methods, can assist with the construction of complex types. For example:

```csharp
public sealed class MyService
{
    public MyService(string connectionString, TimeSpan timeout)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout.TotalSeconds, 1);

        ConnectionString = connectionString;
        Timeout = timeout;
    }

    public string ConnectionString { get; }

    public TimeSpan Timeout { get; }
}

[Fluentify]
public sealed partial record MyServiceBuilder(
    [Descriptor("ConnectsTo")] string ConnectionString,
    [Descriptor("Waits")] int Timeout)
{
    public static MyServiceBuilder Default => new();
    
    public MyService Build()
    {
        return new MyService(ConnectionString, TimeSpan.FromSeconds(Timeout));
    }
}
```

In this example, a new instance of `MyService` can be created as follows:

```csharp
MyService service = MyServiceBuilder
    .Default
    .ConnectsTo("Some Connection String")
    .Waits(30)
    .Build();
```

## Contributing

Contributions are welcome - see the [CONTRIBUTING.md](/.github/CONTRIBUTING.md) file for details.

## License

This project is licensed under the MIT License - see the [LICENSE.md](LICENSE.md) file for details.