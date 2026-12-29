# Retryable Record
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs" target="_blank">Retryable.cs</a>

The explicit answer of an error to whether the operation may be retried, whatever its category and its retry hint say.

```csharp
public sealed record Retryable : IPublicErrorExtension<Retryable>, IRetryability
```

Inheritance [Object](https://learn.microsoft.com/dotnet/api/system.object) → Retryable<br>
Implements [IPublicErrorExtension&lt;Retryable&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT.md), [IRetryability](../IRetryability/IRetryability.md), [IEquatable](https://learn.microsoft.com/dotnet/api/system.iequatable-1)&lt;Retryable&gt;

## Examples
```csharp
// A quota that is used up: retrying this month does not help, whatever the category says
var error = Error.LimitExceeded(typeUri, "Monthly quota used up.")
    .With(new Retryable(false));

var isRetryable = error.IsRetryable(); // false
```

## Remarks
This is an extension item (see [IErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtension/IErrorExtension.md)): an error has at most one, and a second one replaces the first. Add it with [Error.With&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_With.md) or [ErrorBuilder.Set&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder_Set.md), and ask the error with [ErrorResilienceExtensions.IsRetryable(Error)](../ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md), which also considers the other items and the category.

It is a public item ([IPublicErrorExtension](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtension/IPublicErrorExtension.md)): a response can carry it in its body, as the member `"retryable": true` or `"retryable": false`. No standard HTTP header says it; `Retry-After` carries only a [RetryAfter](../RetryAfter/RetryAfter.md). See [Format of the extension items](../../metadata-format.md#in-an-http-response).

It is not a positional record and has no `Deconstruct` method; use a property pattern instead, e.g., `item is Retryable { IsRetryable: false }`.

## Constructors
| Name | Description |
| ---- | ----------- |
| [Retryable(Boolean)](Retryable_constructors.md) | Creates the answer. |

## Properties
| Name | Description |
| ---- | ----------- |
| [IsRetryable](Retryable_IsRetryable.md) | Whether the operation may be retried. |
| [MemberName](Retryable_MemberName.md) | The name that the item suggests for its value: `retryable`. |

## Methods
| Name | Description |
| ---- | ----------- |
| [GetValue()](Retryable_GetValue.md) | Returns the answer as a plain value. |
| [TryRead(String, Retryable)](Retryable_TryRead.md) | Reads an item from its written text. |
| [TryReadValue(Object, Retryable)](Retryable_TryReadValue.md) | Reads an item from its value, e.g., the member `retryable` of a response. |
| [Write()](Retryable_Write.md) | Writes the item as a text. |

## See Also
* [IRetryability](../IRetryability/IRetryability.md)
* [RetryAfter](../RetryAfter/RetryAfter.md)
* [Is the error retryable?](../../guides/retryable.md)
