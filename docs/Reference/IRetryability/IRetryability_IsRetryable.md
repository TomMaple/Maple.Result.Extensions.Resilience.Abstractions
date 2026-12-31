# IRetryability.IsRetryable Property
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/IRetryability.cs#L24" target="_blank">IRetryability.cs</a>

Whether the operation may be retried, as far as this item knows.

```csharp
public bool IsRetryable { get; }
```

### Property Value
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if the operation may be retried; `false` if it must not be.

## Remarks
One item alone does not decide: [ErrorResilienceExtensions.IsRetryable(Error)](../ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md) asks every item of the error, and a `false` wins.

## See Also
* [IRetryability](IRetryability.md)
