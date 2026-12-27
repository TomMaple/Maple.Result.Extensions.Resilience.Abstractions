# Maple.Results.Extensions.Resilience.Abstractions Namespace
Provides the contracts shared by the resilience packages of [Maple.Result](https://github.com/TomMaple/Maple.Result): the retry hint of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) (how long to wait before the operation is retried), whether the error may be retried at all, and the types and titles of the errors that a resilience pipeline creates.

```csharp
using Maple.Results.Extensions.Resilience.Abstractions;
```

## Records
| Name | Description |
| ---- | ----------- |
| [Retryable](Retryable/Retryable.md) | The explicit answer of an error to whether the operation may be retried, whatever its category and its retry hint say. |
| [RetryAfter](RetryAfter/RetryAfter.md) | The retry hint of an error: how long to wait before the operation is retried, as the source gave it, and when the wait ends. |

## Classes
| Name | Description |
| ---- | ----------- |
| [ErrorResilienceExtensions](ErrorResilienceExtensions/ErrorResilienceExtensions.md) | Extension methods of [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) that tell whether the operation that failed may be retried. |
| [OperationResultResilienceExtensions](OperationResultResilienceExtensions/OperationResultResilienceExtensions.md) | Extension methods of [IOperationResult](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IOperationResult/IOperationResult.md) (`Result` and `Result<T>`) that read how a failed operation can be retried. |
| [ResilienceErrorTitles](ResilienceErrorTitles.md) | The titles of the errors that a resilience pipeline creates when it rejects an operation. |
| [ResilienceErrorUris](ResilienceErrorUris.md) | The type URIs of the errors that a resilience pipeline creates when it rejects an operation: *URI Tags* (*RFC 4151*). |

## Interfaces
| Name | Description |
| ---- | ----------- |
| [IRetryability](IRetryability/IRetryability.md) | An extension item of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) that says whether the operation that failed may be retried. |

## Enums
| Name | Description |
| ---- | ----------- |
| [RetryAfterKind](RetryAfterKind.md) | The form in which the source gave a retry hint. |

## See Also
* [Format of the extension items](../metadata-format.md)
* [Retry hint](../guides/retry-hint.md)
* [Is the error retryable?](../guides/retryable.md)
* [Errors of a resilience pipeline](../guides/pipeline-errors.md)
* [Maple.Results namespace](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/namespace.md), in the core package
