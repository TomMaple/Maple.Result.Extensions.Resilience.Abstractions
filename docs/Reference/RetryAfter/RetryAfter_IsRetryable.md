# RetryAfter.IsRetryable Property
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L126" target="_blank">RetryAfter.cs</a>

Always `true`: a hint says how long to wait, so the operation may be retried, also when the wait is over.

```csharp
public bool IsRetryable { get; }
```

### Property Value
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true`.

## Remarks
It is the property of [IRetryability](../IRetryability/IRetryability.md). Another item of the error can still forbid a retry (e.g., `new Retryable(false)`): ask the error with [ErrorResilienceExtensions.IsRetryable(Error)](../ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md), not the hint.

## See Also
* [RetryAfter](RetryAfter.md)
