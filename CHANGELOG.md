# Changelog
All notable changes to Fluentify will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

# [Unreleased]

## Added

- `[Descriptor(Set = "WithHeader", Remove = "WithoutHeader")]` generates typed dictionary updates. Setting an equivalent key replaces its value. Both methods preserve the source dictionary and its comparers.
- Roslyn code fixes and Fix All support for ignored update results, missing `[Fluentify]` annotations, partial records, descriptor capitalization and redundant or ineffective attributes.
- Collection shortcuts such as `[Shortcut("WithLine", Parameters = new[] { nameof(Line.Code), nameof(Line.Quantity) })]` append one element using typed arguments. They respect custom descriptors on the collection and its elements.
- `[Descriptor("Including", Replace = "ReplaceLines", Clear = "ClearLines")]` adds optional replacement and clearing methods alongside the existing append method. [FLTFY20](docs/rules/FLTFY20.md) reports invalid collection descriptors.
- `[Shortcut("WithoutDescription")]` clears a nullable scalar property on a copy. The shortcut uses the setter named by `[Descriptor]` and respects null-assignment guards.

## Changed

- Update `MooVC.Syntax.CSharp` to `11.1.1` so generated shortcut constructors use fully qualified parameter types even when a consumer declares its own `Type`.

## Fixed

- Collection shortcuts report `FLTFY19` when they would redirect an existing call or make it ambiguous. The checks cover integer literals, null and multiple arguments that convert to a common generic element type, including closed generic structs and structs from referenced assemblies used in the project.
- Generated extensions preserve `unmanaged` constraints and escape type parameters named after reserved keywords, such as `@class`. The generated `With` method avoids collisions between type parameters, property arguments and local variables.
- Records with `dynamic` properties compile when Fluentify generates a parameterless constructor and builder methods. Builders retain runtime overload selection for user-defined instance setters. Inherited properties and dictionaries distinguish `dynamic` from a type parameter named `@dynamic`.
- Shortcut conflict checks use the actual type arguments together, including on derived types and values returned by factories. Calls in generic methods are protected when both arguments convert to the same element type, even if a type parameter remains open.
- Fluentify generates extensions once per partial type and skips writable base properties hidden by accessible members. Private and protected members, property accessors and nested generic types no longer suppress accessible base setters.
- Inherited record parameters honor nullability and `[SkipAutoInitialization]`. A custom `Deconstruct` overload no longer causes Fluentify to inherit a secondary constructor's descriptor from a referenced record. Positional descriptors survive hidden fields, nonpublic properties and changes to tuple element names in `Deconstruct`. Fluentify records the exact primary constructor when several overloads share its parameter names.
- Dictionary append and replacement validate the keys and values of each entry. Immutable dictionary setters retain the supplied value even when it compares equal to the old one. Dictionary updates accept nullable generic values and distinguish `dynamic` keys and values from type parameters named `@dynamic`.
- Appending to a `HashSet<T>` or `SortedSet<T>` preserves its comparer.
- Derived records honor positional descriptors across assemblies. Descriptor checks now include inherited and default names, and preserve explicit overrides during code fixes.
- Mutable dictionaries without collection options keep the existing append overload for calls with `default` or `null`. Dictionary updates and typed collection shortcuts avoid collisions between generated argument names and generic parameters.
- Code fixes preserve existing record constructors, avoid conflicting descriptor names and produce a valid discard assignment in the IDE. The capitalization fix is withheld when renaming a generated setter would affect existing callers in the solution. `FLTFY07` preserves property overrides and names that depend on generic type arguments. It still offers to remove redundant descriptors when constraints rule out `bool`.

# [4.1.0] - 2026-12-29

## Added

- `[Shortcut("ForDelivery", true, Configure = nameof(ShippingAddress))]` generates a typed builder overload that sets a value and configures a nested property in one call. A separate parameterless shortcut can share the same name.
- `FLTFY18` reports invalid configuration targets. `FLTFY19` detects builder conflicts with existing members, including generic methods and compatible custom delegates.

## Changed

- The generator project now compiles with C# 7.3. The minimum compiler for consumers remains Roslyn 5.6.

# [4.0.0] - 2026-12-28

## Added

- `FLTFY17` warns when a statement ignores the instance returned by a generated fluent update. An explicit discard is allowed.
- Repeatable `[Shortcut]` attributes generate parameterless updates for constants and named static fields or properties. `nameof(...)` infers the declaring type from the property, and `typeof(...)` selects a different provider. `FLTFY18` and `FLTFY19` report invalid declarations and naming conflicts.

## Changed

- **Breaking change** The minimum compiler is now Roslyn 5.6 (Visual Studio 2026 version 18.6 or .NET SDK 10.0.300). Generated code can still target earlier frameworks.
- Lock build dependencies and test the packed generator with the minimum supported .NET SDK.
- Update `MooVC.Syntax.CSharp` to `11.0.3` and use its support for generic `where` clauses, type names ending in `Attribute`, constructor delegation, conditional attributes and scoped warning suppression.

## Fixed

- Preserve nullable value types in generated signatures when targeting C# versions before 8.0.
- Preserve order and duplicate values when appending to list and sequence interfaces. Sets retain their uniqueness rules.
- Use declared optional parameter defaults in generated record constructors and exclude properties declared in the record body from the argument list.

# [3.1.2] - 2026-12-10

## Changed

- Update the build-time Graphify bootstrap to `1.3.2` and Valuify to `1.11.2`.
- Raise the `System.Collections.Immutable` minimum to `10.0.16`, retaining the exclusive `11.0.0` upper bound.
- Update `MooVC.Syntax.CSharp` to `10.1.1`, `SonarAnalyzer.CSharp` to `10.38.0.16364`, and `TUnit` to `1.91.0`.

# [3.1.1] - 2026-11-24

## Fixed

- Reverted and pinned `System.Collections.Immutable` to `10.0.15`.

# [3.1.0] - 2026-11-23

## Changed

- Generated source now uses fully qualified types to avoid build failures when consumers declare types that can potentially be ambiguous.
- Updated `System.Collections.Immutable` from `10.0.15` to `11.0.0`.

# [3.0.0] - [2026-06-17]

## Added

- `FLTFY14`, `FLTFY15`, and `FLTFY16` now suggest removing redundant `AllowNull`, `MaybeNull`, and `DisallowNull` annotations on properties considered by Fluentify.

## Changed

- Generated extensions now throw `ArgumentNullException` when assigning `null` to non-nullable properties, unless the property allows null assignment through `AllowNull` or `MaybeNull`; nullable properties only throw when annotated with `DisallowNull`. **Breaking Change**

## Fixed

- Builder extensions are no longer generated for properties whose type only exposes non-generic collection interfaces such as `ICollection`, `IEnumerable`, or `IList`, because Fluentify cannot infer the intended element type. **Breaking Change**
- Extensions for collection properties no longer attempt to initialize the collection if the type has no nominated initializer via `AutoInitializeWith` and the type has no accessible default constructor.
- Extensions for collection properties now throw `ArgumentNullException` when a `null` value is passed opposed to `NullReferenceException`.
- Immutable collection contracts are no longer treated as mutable collections when generating member-appending extensions.

# [2.3.1] - 2026-05-31

## Fixed

- Extension class names for nested annotated types now include the containing type names to avoid clashes with types of the same name in the namespace.

# [2.3.0] - 2026-05-18

## Changed

- `FLTFY03`, `FLTFY05`, and `FLTFY11` now only report when `Descriptor`, `Ignore`, or `Hide` are used on types that are `sealed` and not annotated with `Fluentify`.

# [2.2.2] - 2026-05-15

## Fixed

- Properties with explicit interface implementations are now excluded.
- Properties with type ICollection or IList are now correctly identified as collection types, and have builder-based extensions generated accordingly.
- Nullability is now determined by language version instead of framework version.

# [2.2.1] - 2026-05-14

## Fixed

- Mutable derived properties no longer produce duplicate fluent extension methods.

# [2.2.0] - 2026-04-15

## Added

- Added a new generated overload for fluent property extensions that accepts both an explicit instance and a `Func<T, T>` builder delegate, enabling single-call chaining of instance assignment plus builder mutation.

# [2.1.0] - 2026-03-30

## Added

- `FLTFY13` now raises an error when multiple properties on the same type use the same `Descriptor` value.

## Changed

- Improved package and repository discoverability for engineers researching fluent builder implementations by expanding README positioning content and NuGet metadata keywords.

# [2.0.0] - 2026-02-15

## Added

- `AutoInitializeWith` attribute to instruct `Fluentify` to initialize a type using a static property or method defined within a given type.
  - `FLTFY09` to inform engineers when the target for initialization is not valid for use with the `AutoInitializeWith` attribute.
  - `FLTFY10` to inform engineers when the target for initialization has been annotated with the `AutoInitializeWith` attribute, which will be ignored by `Fluentify` in the presence of the `SkipAutoInitialization`.
- `Hide` attribute to instruct `Fluentify` to generate an extension methods with internal scope for the annotated property.
  - `FLTFY11` to inform engineers when `Hide` has been placed on a property of a type that is not annotated with `Fluentify`.
  - `FLTFY12` to inform engineers when `Hide` has been placed on a property that is `Ignored` by `Fluentify`.
- `With` extension for all classes, enabling engineers to construct copies using optional property factories.
  - The `With` extension is intended to simplify the process of authoring manual extension methods.

## Changed

- Builder extensions are now created for most reference types which will use the current instance assigned to the property as a starting point. When no instance is assigned, and the type adheres to the `new()` constraint, a new instance will be created, as was the case in the previous version. If, however, the type does not adhere to the `new()` constraint, a `NotSupportedException` will be thrown. **Breaking Change**

# [1.9.1] - 2026-01-16

## Fixed

- `IsMutable` now excludes indexer properties from being reported as mutable.

# [1.9.0] - 2025-11-29

## Added

- Introduced analyzer `FLTFY08` to suggest when records annotated with `Fluentify` are not partial and need a generated parameterless constructor.

## Changed

- Builder-based overloads for scalar properties now start from the existing property value, creating a new instance only when necessary and throwing a `NotSupportedException` when no value exists for non-buildable types (#103).
- Collection builder overloads retain their original behaviour, and delegate overloads are no longer generated for value types or non-buildable framework types such as `string` (#103).

# [1.8.2] - 2025-11-22

## Fixed

- Types annotated with `SkipAutoInitialization` no longer have auto instantiation overloads generated when the type serves as a argument to a collection property (#96).

# [1.8.1] - 2025-11-21

## Fixed

- Metadata associated with `FLTFY03` are now correctly added to the description (#89).
- `ImmutableArray`, `ImmutableHashSet`, `ImmutableList` and `ImmutableSortedSet` are now correctly identified as collection types (#93).

# [1.8.0] - 2025-11-14

## Added

- Introduced the `SkipAutoInitialization` attribute, allowing consumers to opt out of generating builder-based overloads when a type, or a specific property, should not be automatically instantiated.

# [1.7.0] - 2025-10-17

## Changed

- Reverted **Microsoft.CodeAnalysis.Analyzers** to Version **3.11.0** to maximize compatibility with Visual Studio 2022.
- Reverted **Microsoft.CodeAnalysis.CSharp** to Version **4.0.1** to maximize compatibility with Visual Studio 2022.
- Reverted **Microsoft.CodeAnalysis.CSharp.Workspaces** Version **4.0.1** to maximize compatibility with Visual Studio 2022.
- Reverted **Microsoft.CodeAnalysis.Workspaces.Common** Version **4.0.1** to maximize compatibility with Visual Studio 2022.

# [1.6.0] - 2025-06-29

## Changed

- Updated **Microsoft.CodeAnalysis.Analyzers** to Version **4.14.0**.
- Updated **Microsoft.CodeAnalysis.CSharp** to Version **4.14.0**.
- Updated **Microsoft.CodeAnalysis.CSharp.Workspaces** to Version **4.14.0**.
- Updated **Microsoft.CodeAnalysis.Workspaces.Common** to Version **4.14.0**.

# [1.5.1] - 2025-04-17

## Fixed

- Generic constraints associated with nested types are now reflected on generated extension methods (#50).

# [1.5.0] - 2025-03-01

## Changed

- Updated **Microsoft.CodeAnalysis.CSharp** to Version **4.13.0** (#43).
- Updated **Microsoft.CodeAnalysis.CSharp.Workspaces** Version **4.13.0** (#43).
- Updated **Microsoft.CodeAnalysis.Workspaces.Common** Version **4.13.0** (#43).

# [1.4.0] - 2024-12-12

## Changed

- Updated **Microsoft.CodeAnalysis.CSharp** to Version **4.12.0** (#26).
- Updated **Microsoft.CodeAnalysis.CSharp.Workspaces** Version **4.12.0** (#26).
- Updated **Microsoft.CodeAnalysis.Workspaces.Common** Version **4.12.0** (#26).

# [1.3.0] - 2024-12-03

## Added

- Support for Fluentify on nested classes and records (#3).

## Fixed

- Corrected typo in documentation for analyzers relating to disabling custom rules.

# [1.2.0] - 2024-09-10

## Added

- `FLTFY07` is now raised if the usage of the `Descriptor` attribute results in the same value that Fluentify would selected by default.

## Changed

- The Descriptor attribute can now direct Fluentify to use the delcared name as the Descriptor without having to repeat the declared name (#9).

# [1.1.1] - 2024-08-15

## Fixed

- The default constructor, generated for record types when marked as partial, now applies the fully qualified type when propagating the default value, thereby removing the potential for ambiguity with the projection constructor (#8).

# [1.1.0] - 2024-08-05

## Changed

- The fully qualified type information for the subject upon which Fluentify has been placed is now captured and utilized when generating extensions, thereby enabling support for nested classes (#3).
- Utilized **Microsoft.CodeAnalysis.CSharp.SourceGenerators.Testing** to improve the quality of the Generator tests.

## Fixed

- The generated code files no longer include the namespace if the containing namespace is global (#6).
- The generated code files for classes now apply a conditional preprocessor directive to #nullable calls to prevent compilation failure in .NET Standard 2.0 projects.
- The generated extensions no longer call `ArgumentNullException.ThrowIfNull` to prevent compilation failure in .NET Standard 2.0 projects.
- The generated extensions no longer use pattern matching to prevent compilation failure in .NET Standard 2.0 projects.
- The generated constructor for records now applies a preprocessor directive to the SetRequiredMembers attribute to prevent compilation failure in .NET 6 projects (#5).

# [1.0.0] - 2024-07-22

Initial Release

# [1.0.0-rc.3] - 2024-07-18

## Fixed

- Diagnostic Id documentation for `FLTFY01`.
- HelpUrl for diagnostics.

# [1.0.0-rc.2] - 2024-07-17

## Changed

- Nuget metadata to include DevelopmentDependency, instructing consumers to set PrivateAssets to all.
- Nuget metadata to include PackageReadmeFile and PackageTags.

# [1.0.0-rc.1] - 2024-07-16

## Changed

- Auto Instantiation extension overloads to use the `Func<T, T>` delegae in place of `Builder<T>`, addressing a warning relating to ambigious types when an assembly referencing Fluentify is referenced by another assembly that also uses Fluentify.
- Nuget package metadata.

## Removed

- The BuilderDelegateGenerator, used to generate the Builder<T> delegate, formally used by Fluentify to support Auto Instantiation and onward configuration.

# [1.0.0-alpha0007] - 2024-07-15

## Added

- Analyzer FLTFY01 that issues a Warning whenever the Fluentify attribute is attached to a class that does not have an accessible default constructor.
- Analyzer FLTFY02 that issues a Suggestion whenever the Descriptor attribute is attached to a property that is disregarded by Fluentify.
- Analyzer FLTFY03 that issues a Suggestion whenever the Descriptor attribute is attached to a property on a type that is not annotated with Fluentify.
- Analyzer FLTFY04 that issues a Warning whenever the value provided for the Descriptor attribute is deemed unsuitable for use as a method name.
- Analyzer FLTFY05 that issues a Suggestion whenever the Ignore attribute is attached to a property on a type that is not annotated with Fluentify.
- Analyzer FLTFY06 that issues a Suggestion whenever the Ignore attribute is attached to a property that is already disregarded by Fluentify.
- README.md to Nuget package.
- Security Policy.

## Changed

- The Builder<T> delegate is now public, enabling generated extensions to be called from outside the scope of the current assembly.

# [1.0.0-alpha0006] - 2024-06-20

## Changed

- The default descriptor for properties of type ``bool`` or ``bool?`` will now be the same name as the property, instead of ``With{PropertyName}``.

## Fixed

- An extension accepting a ``Builder<T>`` parameter is no longer generated for value types.

# [1.0.0-alpha0005] - 2024-06-15

## Added

- Params based extension generation for **IEnumerable<T>**, **IReadOnlyCollection<T>** and **IReadOnlyList<T>**, supporting additive operations.

# [1.0.0-alpha0004] - 2024-06-13

## Added

- Params based extension generation for types deriving from **ICollection<T>** that adhere to the **new()** constraint, supporting additive operations.

## Fixed

- **Class** instance **initialization** now correctly sets each member, including properties annotated with **Ignore**.
- The **generated constructor** for **partial record** types now correctly accounts for generic type parameters.

# [1.0.0-alpha0003] - 2024-06-11

## Added

- Params based extension generation for **Array** types, supporting additive operations.

## Fixed

- **Builder<T>** is now correctly invoked by the generated extension, applying the returned instance to the subject.

# [1.0.0-alpha0002] - 2024-06-08

## Added

- Extension generation on **class** type using the **Fluentify** attribute.

# [1.0.0-alpha0001] - 2024-05-30

## Added

- Extension generation per property on a **record** type using the **Fluentify** attribute.
- Custom descriptors for generated extensions on a per property basis using the **Descriptor** attribute.
- The ability to opt-out of extension generation via the **Ignore** attribute.