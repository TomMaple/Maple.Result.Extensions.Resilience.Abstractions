# ErrorResilienceExtensions.IsRetryable(Error) Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/ErrorResilienceExtensions.cs#L64" target="_blank">ErrorResilienceExtensions.cs</a>

Tells whether the error says that the operation may be retried.

```csharp
public static bool IsRetryable(this Error error);
```

### Parameters
#### `error` [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md)
The error.

### Returns
#### [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` if the error may be retried; otherwise, `false`.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `error` is `null`.

## Remarks
The items that answer are those that implement [IRetryability](../IRetryability/IRetryability.md): [Retryable](../Retryable/Retryable.md), [RetryAfter](../RetryAfter/RetryAfter.md) and the ones of an application. The first rule that matches gives the answer, whatever the order in which the items were added:

| # | Rule | Result |
| --- | --- | --- |
| 1 | **An item says no**, e.g., `new Retryable(false)` | `false`, also with a retry hint |
| 2 | **An item says yes**: a retry hint, or `new Retryable(true)` | `true`, whatever the category (e.g., a `Validation` error of a `413` response with `Retry-After`) |
| 3 | **The category** is `Unavailable`, `Timeout` or `LimitExceeded` | `true` |
| 4 | Otherwise | `false`, also for `Critical` and `NotImplemented` |

In an error that came from another process or from a response, `Retryable` and `RetryAfter` are always found; one that cannot be read counts as absent. An item of an application is found only when its type is registered there; see [An item of your application](../../guides/retryable.md#an-item-of-your-application).

> [!IMPORTANT]
> The answer describes the **error**. Whether the operation is safe to repeat (idempotent, *RFC 9110*, section 9.2.2) is for the caller to know: e.g., a payment that timed out may have been made.

## Examples
```csharp
if (error.IsRetryable() && request.IsIdempotent)
{
    // retry
}
```

## See Also
* [Retryable](../Retryable/Retryable.md)
* [OperationResultResilienceExtensions.IsRetryableError(IOperationResult)](../OperationResultResilienceExtensions/OperationResultResilienceExtensions_IsRetryableError.md)
* [Is the error retryable?](../../guides/retryable.md)
* [RFC 9110, section 9.2.2: Idempotent Methods](https://www.rfc-editor.org/rfc/rfc9110#section-9.2.2)
