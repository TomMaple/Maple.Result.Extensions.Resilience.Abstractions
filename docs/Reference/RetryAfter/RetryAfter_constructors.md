# RetryAfter Constructors
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll

Initializes a new instance of the [RetryAfter](RetryAfter.md) record.

## Overloads
| Name | Description |
| ---- | ----------- |
| [RetryAfter(TimeSpan)](#retryaftertimespan) | Creates a hint with a delay whose start is not known. |
| [RetryAfter(DateTimeOffset)](#retryafterdatetimeoffset) | Creates a hint with the earliest time to retry the operation. |
| [RetryAfter(TimeSpan, DateTimeOffset)](#retryaftertimespan-datetimeoffset) | Creates a hint with a delay that was received, and the time when the wait ends. |

## RetryAfter(TimeSpan)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L56" target="_blank">RetryAfter.cs</a>

Creates a hint with a delay whose start is not known.

```csharp
public RetryAfter(TimeSpan delay);
```

### Parameters
#### `delay` [TimeSpan](https://learn.microsoft.com/dotnet/api/system.timespan)
The delay; zero or more. It is kept as given, to the tick.

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The `delay` is negative.

### Remarks
The delay counts from the moment the hint is read, so this constructor is the right one for an error that is created once and used many times (e.g., a static field). Where a delay is received (e.g., in a response), use [RetryAfter(TimeSpan, DateTimeOffset)](#retryaftertimespan-datetimeoffset), which also keeps when the wait ends.

### Examples
```csharp
private static readonly Error Busy = Error.Unavailable(typeUri, "The service is busy.")
    .With(new RetryAfter(TimeSpan.FromSeconds(30)));
```

## RetryAfter(DateTimeOffset)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L67" target="_blank">RetryAfter.cs</a>

Creates a hint with the earliest time to retry the operation.

```csharp
public RetryAfter(DateTimeOffset retryAt);
```

### Parameters
#### `retryAt` [DateTimeOffset](https://learn.microsoft.com/dotnet/api/system.datetimeoffset)
The time; it may be in the past and have any offset. It is converted to UTC and kept to the tick.

### Examples
```csharp
// Retry-After: Wed, 21 Oct 2026 07:28:00 GMT
var hint = new RetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));
```

## RetryAfter(TimeSpan, DateTimeOffset)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.4/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L91" target="_blank">RetryAfter.cs</a>

Creates a hint with a delay that was received, and the time when the wait ends: `receivedAt` plus the delay.

```csharp
public RetryAfter(TimeSpan delay, DateTimeOffset receivedAt);
```

### Parameters
#### `delay` [TimeSpan](https://learn.microsoft.com/dotnet/api/system.timespan)
The delay as it was received (e.g., `Retry-After: 120`); zero or more. It is kept as given, to the tick.

#### `receivedAt` [DateTimeOffset](https://learn.microsoft.com/dotnet/api/system.datetimeoffset)
When the delay was received (e.g., the time of the response); it may be in the past and have any offset. A delay counts from this moment (*RFC 9110*, section 10.2.3).

### Exceptions
#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The `delay` is negative.

### Remarks
Code that reads the hint later gets the time that is really left, not the full delay again. This constructor is wrong for an error that is reused (e.g., a static field), as its time passes: use [RetryAfter(TimeSpan)](#retryaftertimespan) there.

When the wait would end after `DateTimeOffset.MaxValue`, the hint has only the delay. This does not throw, because a hint is created while a failure is handled.

### Examples
```csharp
// Retry-After: 120, received now
var hint = new RetryAfter(TimeSpan.FromSeconds(120), receivedAt: timeProvider.GetUtcNow());
```

## See Also
* [RetryAfter](RetryAfter.md)
* [Which constructor?](../../guides/retry-hint.md#which-constructor)
