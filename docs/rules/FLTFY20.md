# FLTFY20 Provide a valid collection descriptor

<table>
  <tr>
    <td>Type Name</td>
    <td>FLTFY20_DescriptorAttributeAnalyzer</td>
  </tr>
  <tr>
    <td>CheckId</td>
    <td>FLTFY20</td>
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

The descriptor analyzer reports this error when Fluentify cannot generate a requested `Set`, `Remove`, `Replace` or `Clear` method. It checks all properties on the type, including inherited properties and properties declared in other parts of a partial type.

For example, `[Descriptor("Pie", Replace = "Pie", Clear = "Pie")]` gives all three methods the same name. The analyzer reports one error on the attribute. Fluentify keeps the primary method and omits the invalid descriptor’s optional methods. [FLTFY13](FLTFY13.md) covers duplicate primary descriptors.

## How to Fix Violations

- Use `Set` and `Remove` on a writable [supported dictionary](../../README.md#dictionary-updates). For example, `[Descriptor(Set = "WithHeader", Remove = "WithoutHeader")]` works on an `ImmutableDictionary<string, string>` property.
- Use `Replace` and `Clear` on a supported dictionary or a writable collection that accepts appended elements.
- For a nullable scalar, use `[Shortcut("WithoutDescription")]` to clear the property. Keep a custom setter name in `[Descriptor("DescribedAs")]`.
- Give concrete mutable collections an accessible parameterless constructor. A factory can return a shared instance, so replacement and clearing construct a fresh collection.
- Give each requested method a distinct name that starts with an uppercase letter and contains only letters and digits. Omit an unwanted option instead of assigning an empty string or null.
- Avoid conflicts with append methods, other collection updates, shortcuts, callable members, type parameters and the generated extension class. For classes, Fluentify also reserves `With`.

## Example

Using `Including` for both append and replacement would give both methods the same signature. Give replacement its own name.

```csharp
using Fluentify;

[Fluentify]
public sealed class Order
{
    [Descriptor("Including", Replace = "ReplaceLines", Clear = "ClearLines")]
    public int[] Lines { get; init; } = [];
}
```

For the default append method `WithLines(...)`, omit the first argument and use `[Descriptor(Replace = "ReplaceLines", Clear = "ClearLines")]`.