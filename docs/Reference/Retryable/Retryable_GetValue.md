# Retryable.GetValue() Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs#L69" target="_blank">Retryable.cs</a>

Returns the answer as a plain value.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public bool GetValue();
```

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

[IsRetryable](Retryable_IsRetryable.md).

## Remarks
It is the value for a library that writes a response without knowing the type of the item, which calls [IPublicErrorExtension.GetValue()](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtension/IPublicErrorExtension_GetValue.md) and gets the same value as an `Object`.

## See Also
* [Retryable](Retryable.md)
* [TryReadValue(Object, Retryable)](Retryable_TryReadValue.md)
