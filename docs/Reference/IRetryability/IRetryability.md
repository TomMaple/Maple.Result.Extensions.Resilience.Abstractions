# IRetryability Interface
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/IRetryability.cs" target="_blank">IRetryability.cs</a>

An extension item of an [Error](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error.md) that says whether the operation that failed may be retried.

```csharp
public interface IRetryability : IErrorExtension
```

Implements [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md)<br>
Derived [Retryable](../Retryable/Retryable.md), [RetryAfter](../RetryAfter/RetryAfter.md)

## Remarks
An error can hold several of them, one of each type, and one that says no wins: see [ErrorResilienceExtensions.IsRetryable(Error)](../ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md).

An application implements it for an item of its own that answers the question, next to [IErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md) or [IPublicErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT.md). The interface has no time: an item that knows how long to wait is added together with a [RetryAfter](../RetryAfter/RetryAfter.md).

After the error was sent to another process, an item of an application is found only when its type is registered there; see [An item of your application](../../guides/retryable.md#an-item-of-your-application).

## Properties
| Name | Description |
| ---- | ----------- |
| [IsRetryable](IRetryability_IsRetryable.md) | Whether the operation may be retried, as far as this item knows. |

## Examples
```csharp
// An internal item: the account is suspended, so no retry helps
public sealed record AccountSuspended(string Reason) : IErrorExtension<AccountSuspended>, IRetryability
{
    public bool IsRetryable => false;

    public string Write()
    {
        return Reason;
    }

    public static bool TryRead(string? value, [NotNullWhen(true)] out AccountSuspended? item)
    {
        item = value is null
            ? null
            : new AccountSuspended(value);

        return item is not null;
    }
}
```

## See Also
* [Retryable](../Retryable/Retryable.md)
* [RetryAfter](../RetryAfter/RetryAfter.md)
* [Is the error retryable?](../../guides/retryable.md)
