# ErrorResilienceExtensions Class
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/ErrorResilienceExtensions.cs" target="_blank">ErrorResilienceExtensions.cs</a>

Extension methods of [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) that tell whether the operation that failed may be retried.

```csharp
public static class ErrorResilienceExtensions
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → ErrorResilienceExtensions

## Remarks
The hint and the explicit answer are extension items, so they need no methods of their own: `error.With(new RetryAfter(…))`, `error.With(new Retryable(false))` and `error.TryGet<RetryAfter>(out var retryAfter)`. See [RetryAfter](../RetryAfter/RetryAfter.md) and [Retryable](../Retryable/Retryable.md).

The member is declared in a C# 14 extension block (`extension(Error error)`). It compiles to the static extension method shown on its page, which every C# version and other .NET languages can call.

## Methods
| Name | Description |
| ---- | ----------- |
| [IsRetryable(Error)](ErrorResilienceExtensions_IsRetryable.md) | Tells whether the error says that the operation may be retried. |

## See Also
* [OperationResultResilienceExtensions](../OperationResultResilienceExtensions/OperationResultResilienceExtensions.md)
* [RetryAfter](../RetryAfter/RetryAfter.md)
* [Retryable](../Retryable/Retryable.md)
