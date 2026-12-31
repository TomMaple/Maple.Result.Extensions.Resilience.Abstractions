# Retryable.Write() Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs#L133" target="_blank">Retryable.cs</a>

Writes the item as a text: the JSON `true` or `false`.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public string Write();
```

### Returns
[String](https://learn.microsoft.com/dotnet/api/system.string)

The text, which [TryRead(String, Retryable)](Retryable_TryRead.md) reads back.

## Remarks
It is the method of [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md) that a serializer calls to write the item for another .NET process, and that the equality of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) compares.

The text is the JSON of the value that [GetValue()](Retryable_GetValue.md) returns.

## See Also
* [Retryable](Retryable.md)
* [TryRead(String, Retryable)](Retryable_TryRead.md)
