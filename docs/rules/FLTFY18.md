# FLTFY18 Provide a valid shortcut

<table>
  <tr>
    <td>Type Name</td>
    <td>FLTFY18_Resolver</td>
  </tr>
  <tr>
    <td>CheckId</td>
    <td>FLTFY18</td>
  </tr>
  <tr>
    <td>Category</td>
    <td>Usage</td>
  </tr>
  <tr>
    <td>Default severity</td>
    <td>Error</td>
  </tr>
</table>

## Cause

Fluentify cannot generate the named update requested by a `[Shortcut]` attribute. The diagnostic points to the attribute and explains which part of the declaration failed.

## How to Fix Violations

- For a named value, apply the attribute to a writable scalar property or a corresponding positional record parameter.
- To clear a scalar property, supply only the shortcut name, for example `[Shortcut("WithoutDescription")]` on `string? Description`. Omit the value, `Configure` and `Parameters`. Passing `null` explicitly selects the constant overload and is invalid.
- Choose a property that accepts null and whose type can represent it. For a generic `T?`, use a constraint such as `where T : class` or `where T : struct` that guarantees a nullable property.
- To append one element to a writable collection, use the name-only constructor with `Parameters`, for example `[Shortcut("WithLine", Parameters = new[] { nameof(Line.Code), nameof(Line.Quantity) })]`. Omit the shortcut value and `Configure`.
- Choose a `[Fluentify]` element type that supports automatic initialization and has generated update methods. List one or more distinct, accessible, writable scalar properties. Use their property names even when they have custom descriptors.
- Begin the method name with an uppercase letter and use only ASCII letters and digits.
- For a constant shortcut, supply a non-null primitive or enum constant that can be assigned to the property.
- Use `nameof(...)` for an accessible static field or readable static property on the destination type. For nullable value types, Fluentify uses the underlying type. The member's value must convert implicitly to the property type.
- If the member belongs to another type, include that type explicitly, as in `[Shortcut("UseNewLine", typeof(Environment), nameof(Environment.NewLine))]` on a string property. To assign literal text, use a quoted string or a string constant.
- For `Configure`, name a different readable and writable scalar reference property with a nested builder, for example `[Shortcut("ForDelivery", true, Configure = nameof(ShippingAddress))]`. Use the property name even if it has a custom descriptor. The target may be hidden, but it cannot be ignored or marked with `[SkipAutoInitialization]`.

## Example

A string such as `"Friday"` cannot be assigned to `DayOfWeek`. Pass the enum value directly. For a value like today's date, reference the static property.

```csharp
using System;
using Fluentify;

[Fluentify]
public partial record Schedule(
    [Shortcut("OnFriday", DayOfWeek.Friday)] DayOfWeek Day,
    [Shortcut("StartToday", nameof(DateTime.Today))] DateTime Start);
```

The generated `StartToday()` method reads `DateTime.Today` when called.