# FLTFY19 Choose a unique shortcut name

<table>
  <tr>
    <td>Type Name</td>
    <td>FLTFY19_Members</td>
  </tr>
  <tr>
    <td>CheckId</td>
    <td>FLTFY19</td>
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

The shortcut conflicts with another shortcut or callable member on the same subject. A name can have one parameterless shortcut and one shortcut with a builder. Changing the assigned value or target property does not distinguish two shortcuts of the same form.

## How to Fix Violations

Avoid names used by generic type parameters, the generated extension class and the class update method `With`. Check for instance methods, delegate members and generated updates that already accept the same call. For a shortcut with `Configure`, choose a name that is free for a builder overload.

Collection shortcuts can share a method name when their ordered parameter types differ. Changing only the parameter names leaves the signature unchanged. Choose a separate name if an existing update already accepts those arguments, including through implicit conversions or a `params` parameter. For example, a shortcut accepting `string` could redirect a call that previously appended to `params object[]`.

Consider the types callers can substitute for a generic parameter. For example, when `T` is `int`, `Append(params T[] items)` accepts a `short` and a `char` together. A shortcut named `Append(short quantity, char grade)` would take over that call. Give the shortcut a distinct name such as `AddLine`.

User-defined conversions can have the same effect. If `Cell<string>` accepts implicit conversions from both `int` and `bool`, a call to `Append(1, true)` on `Settings<Cell<string>>` can already append two cells. Fluentify checks type arguments used together in the current compilation, including types from referenced assemblies. In a generic method, `Settings<Cell<T>>` also qualifies if both conversions are available for the same `T`. This also covers calls through a derived type or a factory that returns `Settings<Cell<string>>`. If `settings` comes from a factory, the check follows generated calls such as `settings.WithCount(3).Append(1, true)`, intermediate locals and static calls such as `SettingsExtensions.Append(settings, 1, true)`. A conversion to `Cell<int>` for the first argument and `Cell<bool>` for the second alone does not make the call valid for a single element type. When other projects choose the type argument later, use a distinct name to avoid redirecting their calls.

Check literal arguments as well. A shortcut taking `int` can intercept `Append(1)` when `Append` already accepts `params byte[]`. A shortcut taking `int?` can make `Append(null)` ambiguous when the existing setter accepts `string`.

A delegate with the same signature as a generated builder can make lambda calls ambiguous. Use a distinct shortcut name in this case and when multiple applicable instance overloads prevent C# from considering the extension method.

## Example

Using `Reset` for both properties would leave the meaning of `settings.Reset()` unclear. Give each update its own name.

```csharp
using Fluentify;

[Fluentify]
public sealed class Settings
{
    [Shortcut("ResetRetries", 0)]
    public int Retries { get; set; }

    [Shortcut("ResetTimeout", 30)]
    public int Timeout { get; set; }
}
```

Call `settings.ResetRetries().ResetTimeout()` to apply both changes and keep the returned instance.