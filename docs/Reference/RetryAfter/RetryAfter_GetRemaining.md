# RetryAfter.GetRemaining(TimeProvider) Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L151" target="_blank">RetryAfter.cs</a>

Returns the time that is left until the operation can be retried.

```csharp
public TimeSpan GetRemaining(TimeProvider? timeProvider = null);
```

### Parameters
#### `timeProvider` [TimeProvider](https://learn.microsoft.com/dotnet/api/system.timeprovider)
The clock that gives “now” ([TimeProvider.GetUtcNow](https://learn.microsoft.com/dotnet/api/system.timeprovider.getutcnow)); `null` means [TimeProvider.System](https://learn.microsoft.com/dotnet/api/system.timeprovider.system).

### Returns
#### [TimeSpan](https://learn.microsoft.com/dotnet/api/system.timespan)
With a [RetryAt](RetryAfter_RetryAt.md): the time from now until then, at most the [Delay](RetryAfter_Delay.md) if there is one, and `TimeSpan.Zero` once it has passed. Without one: [Delay](RetryAfter_Delay.md), whatever the clock says.

## Remarks
Pass a `TimeProvider` to set “now”, e.g., a fake clock in a test, or the clock of the retry pipeline.

`RetryAt` can come from the clock of another machine. When that clock is ahead, the wait is never longer than the delay that the source gave. When it is behind, the wait ends too early, as this cannot be told from time that has passed. See [When the clocks differ](../../guides/retry-hint.md#when-the-clocks-differ).

The source of the hint chooses the wait, and it can be of any length: compare it with a limit of your own before you wait. See [Limiting the wait](../../guides/retry-hint.md#limiting-the-wait).

## Examples
```csharp
var remaining = retryAfter.GetRemaining(timeProvider);

if (remaining > maxWait)
    return result;

await Task.Delay(remaining, timeProvider, cancellationToken);
```

## See Also
* [GetRemainingSeconds(TimeProvider)](RetryAfter_GetRemainingSeconds.md)
* [RetryAfter](RetryAfter.md)
