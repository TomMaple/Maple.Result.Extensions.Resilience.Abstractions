# RetryAfter.Write() Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L284" target="_blank">RetryAfter.cs</a>

Writes the item as a text: the JSON of the value that [GetValue()](RetryAfter_GetValue.md) returns.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public string Write();
```

### Returns
[String](https://learn.microsoft.com/dotnet/api/system.string)

The text, which [TryRead(String, RetryAfter)](RetryAfter_TryRead.md) reads back.

## Remarks
It is the method of [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md) that a serializer calls to write the item for another .NET process, and that the equality of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) compares.

The text has no white space, and `seconds` comes before `at`, so equal hints have equal texts.

## Examples
```csharp
var receivedAt = new DateTimeOffset(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);
var hint = new RetryAfter(TimeSpan.FromSeconds(120), receivedAt);

Console.WriteLine(hint.Write()); // {"seconds":120,"at":"2026-10-21T07:28:00+00:00"}
```

## See Also
* [RetryAfter](RetryAfter.md)
* [TryRead(String, RetryAfter)](RetryAfter_TryRead.md)
