# Retryable.IsRetryable Property
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs#L60" target="_blank">Retryable.cs</a>

Whether the operation may be retried.

```csharp
public bool IsRetryable { get; }
```

### Property Value
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` makes the error retryable, unless another item says no; `false` forbids a retry, also with a retry hint.

## See Also
* [Retryable](Retryable.md)
* [ErrorResilienceExtensions.IsRetryable(Error)](../ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md)
