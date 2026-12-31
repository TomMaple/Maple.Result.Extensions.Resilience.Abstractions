# RetryAfter.GetValue() Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L195" target="_blank">RetryAfter.cs</a>

Returns the hint as plain values.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public IReadOnlyDictionary<string, object?> GetValue();
```

### Returns
[IReadOnlyDictionary](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary-2)&lt;[String](https://learn.microsoft.com/dotnet/api/system.string), [Object](https://learn.microsoft.com/dotnet/api/system.object)&gt;

A read-only dictionary with these entries, each only when it has a value:
* `seconds`: [Delay](RetryAfter_Delay.md) as a `Decimal`, the seconds with their fraction;
* `at`: [RetryAt](RetryAfter_RetryAt.md) as an *RFC 3339* text in UTC, e.g., `2026-10-21T07:28:00+00:00`.

## Remarks
It is the value for a library that writes a response without knowing the type of the item, which calls [IPublicErrorExtension.GetValue()](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtension/IPublicErrorExtension_GetValue.md) and gets the same dictionary as an `Object`. Code that knows the type reads the properties instead.

## Examples
```csharp
var hint = new RetryAfter(TimeSpan.FromSeconds(1.5));

Console.WriteLine(hint.GetValue()["seconds"]); // 1.5
```

## See Also
* [RetryAfter](RetryAfter.md)
* [TryReadValue(Object, RetryAfter)](RetryAfter_TryReadValue.md)
* [Format of the extension items](../../metadata-format.md#retryafter)
