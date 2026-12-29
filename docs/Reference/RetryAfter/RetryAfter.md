# RetryAfter Record
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs" target="_blank">RetryAfter.cs</a>

The retry hint of an error: how long to wait before the operation is retried, as the source gave it, and when the wait ends.

```csharp
public sealed record RetryAfter : IPublicErrorExtension<RetryAfter>, IRetryability
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → RetryAfter<br>
Implements [IPublicErrorExtension&lt;RetryAfter&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT.md), [IRetryability](../IRetryability/IRetryability.md), [IEquatable](https://learn.microsoft.com/dotnet/api/system.iequatable-1)&lt;RetryAfter&gt;

## Examples
```csharp
// 429 Too Many Requests, Retry-After: 120
var error = Error.LimitExceeded(typeUri, "The rate limit was exceeded.")
    .With(new RetryAfter(TimeSpan.FromSeconds(120), receivedAt: timeProvider.GetUtcNow()));

if (error.TryGet<RetryAfter>(out var retryAfter))
{
    var remaining = retryAfter.GetRemaining(timeProvider);

    if (remaining > maxWait)
        return error;

    await Task.Delay(remaining, timeProvider, cancellationToken);
}
```

## Remarks
This is an extension item (see [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md)): an error has at most one, and a second one replaces the whole hint. Add it with [Error.With&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_With.md) or [ErrorBuilder.Set&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder_Set.md), and read it with [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md), or with [GetRetryAfter(IOperationResult)](../OperationResultResilienceExtensions/OperationResultResilienceExtensions_GetRetryAfter.md) from a result. An error with a hint is retryable, unless another item says no; see [ErrorResilienceExtensions.IsRetryable(Error)](../ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md).

It is a public item ([IPublicErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtension/IPublicErrorExtension.md)): a response can carry it as the member `retryAfter`, next to the `Retry-After` header or without it. See [Format of the extension items](../../metadata-format.md#retryafter).

An instance always holds a hint: [Delay](RetryAfter_Delay.md) or [RetryAt](RetryAfter_RetryAt.md) has a value, or both.

Which member to use:

| Member | What it is | Who uses it |
| --- | --- | --- |
| [GetRemaining(TimeProvider)](RetryAfter_GetRemaining.md) | The time that is left: until `RetryAt`, at most the `Delay` if there is one, and zero once it has passed; without a `RetryAt`, the `Delay` | a retry pipeline |
| [GetRemainingSeconds(TimeProvider)](RetryAfter_GetRemainingSeconds.md) | The same in whole seconds, rounded up | a package that writes a `Retry-After` header |
| [RetryAt](RetryAfter_RetryAt.md) | When the wait ends (UTC); `null` for a delay whose start is not known | code that must not read the system clock, e.g., an orchestrator (a durable timer) |
| [Delay](RetryAfter_Delay.md) | The delay as the source gave it; `null` for a date | logging, diagnostics |
| [Kind](RetryAfter_Kind.md) | `Delay` or `Date`: which form the source gave | anything that has to tell them apart |

Two instances are equal when their `Delay` and `RetryAt` are equal (`RetryAt` as an instant). `ToString()` is the one that the compiler generates for a record: it writes the properties in the current culture, for logs and the debugger, not for parsing.

## Constructors
| Name | Description |
| ---- | ----------- |
| [RetryAfter(DateTimeOffset)](RetryAfter_constructors.md#retryafterdatetimeoffset) | Creates a hint with the earliest time to retry the operation. |
| [RetryAfter(TimeSpan, DateTimeOffset)](RetryAfter_constructors.md#retryaftertimespan-datetimeoffset) | Creates a hint with a delay that was received, and the time when the wait ends. |
| [RetryAfter(TimeSpan)](RetryAfter_constructors.md#retryaftertimespan) | Creates a hint with a delay whose start is not known. |

## Properties
| Name | Description |
| ---- | ----------- |
| [Delay](RetryAfter_Delay.md) | The delay as the source gave it (e.g., `Retry-After: 120`), zero or more; `null` if the source gave a date. |
| [IsRetryable](RetryAfter_IsRetryable.md) | Always `true`: a hint says how long to wait, so the operation may be retried. |
| [Kind](RetryAfter_Kind.md) | The form in which the source gave the hint. |
| [MemberName](RetryAfter_MemberName.md) | The name that the item suggests for its value: `retryAfter`. |
| [RetryAt](RetryAfter_RetryAt.md) | When the wait ends, in UTC; `null` for a delay whose start is not known. |

## Methods
| Name | Description |
| ---- | ----------- |
| [GetRemaining(TimeProvider)](RetryAfter_GetRemaining.md) | Returns the time that is left until the operation can be retried. |
| [GetRemainingSeconds(TimeProvider)](RetryAfter_GetRemainingSeconds.md) | Returns the time that is left in whole seconds, a fraction rounded up: the value for a `Retry-After` header. |
| [GetValue()](RetryAfter_GetValue.md) | Returns the hint as plain values. |
| [TryRead(String, RetryAfter)](RetryAfter_TryRead.md) | Reads an item from its written text. |
| [TryReadValue(Object, RetryAfter)](RetryAfter_TryReadValue.md) | Reads an item from its value, e.g., the member `retryAfter` of a response. |
| [Write()](RetryAfter_Write.md) | Writes the item as a text. |

## See Also
* [RetryAfterKind](../RetryAfterKind.md)
* [Retryable](../Retryable/Retryable.md)
* [Retry hint](../../guides/retry-hint.md)
