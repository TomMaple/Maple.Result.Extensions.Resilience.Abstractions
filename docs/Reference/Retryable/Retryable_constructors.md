# Retryable Constructor
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs#L50" target="_blank">Retryable.cs</a>

Initializes a new instance of the [Retryable](Retryable.md) record with the answer.

```csharp
public Retryable(bool isRetryable);
```

### Parameters
#### `isRetryable` [Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)
`true` makes the error retryable (e.g., a `Validation` error of a service that is being deployed), unless another item says no; `false` forbids a retry, also for an `Unavailable` error and with a retry hint (e.g., a monthly quota that is used up).

## Examples
```csharp
var builder = ErrorBuilder.Validation(typeUri, "The schema is being updated.")
    .Set(new Retryable(true));
```

## See Also
* [Retryable](Retryable.md)
