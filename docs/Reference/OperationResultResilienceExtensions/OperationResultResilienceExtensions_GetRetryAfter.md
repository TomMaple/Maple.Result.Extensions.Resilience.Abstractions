# OperationResultResilienceExtensions.GetRetryAfter(IOperationResult) Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/OperationResultResilienceExtensions.cs#L32" target="_blank">OperationResultResilienceExtensions.cs</a>

Returns the retry hint of a failed result.

```csharp
public static RetryAfter? GetRetryAfter(this IOperationResult result);
```

### Parameters
#### `result` [IOperationResult](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IOperationResult/IOperationResult.md)
The result: a `Result` or a `Result<T>`.

### Returns
#### [RetryAfter](../RetryAfter/RetryAfter.md)
The hint; `null` for a successful result, and for a failed one without a readable hint. The time that is left is [GetRemaining(TimeProvider)](../RetryAfter/RetryAfter_GetRemaining.md).

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `result` is `null`.

## Remarks
It is the [RetryAfter](../RetryAfter/RetryAfter.md) item of the error, as [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) finds it, also in an error that came from another process or from a response.

## Examples
```csharp
Result<Order> result = await client.GetOrderAsync(id, cancellationToken);

if (result.GetRetryAfter() is { } retryAfter)
{
    logger.LogInformation("Retry in {Seconds} s.", retryAfter.GetRemainingSeconds());
}
```

## See Also
* [RetryAfter](../RetryAfter/RetryAfter.md)
* [Retry hint](../../guides/retry-hint.md)
