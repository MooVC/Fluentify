# FLTFY19 Choose a unique shortcut name

<table>
  <tr>
    <td>Type Name</td>
    <td>FLTFY19_ShortcutResolver</td>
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

The shortcut name conflicts with another shortcut or member on the same subject. All shortcuts take just the receiver, so changing the assigned value or property cannot distinguish two shortcuts with the same name.

## How to Fix Violations

Give each shortcut its own name across all properties and positional parameters of a type. Avoid names used by generic type parameters, the generated extension class and the class update method `With`. Instance methods, delegate members and generated collection updates can also accept zero arguments. Choose a different name so existing calls keep their meaning.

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