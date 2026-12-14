# ErrorBuilderResilienceExtensions.WithRetryAfter Methods
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>

Stores the retry hint of the error: how long to wait before the operation is retried, or until when.

## Overloads
| Name | Description |
| ---- | ----------- |
| [WithRetryAfter(ErrorBuilder, DateTimeOffset)](#withretryaftererrorbuilder-datetimeoffset) | Stores the earliest time to retry the operation, and removes the delay. |
| [WithRetryAfter(ErrorBuilder, TimeSpan, DateTimeOffset)](#withretryaftererrorbuilder-timespan-datetimeoffset) | Stores a delay that was received, with the time it was received: the delay, and when the wait ends. |
| [WithRetryAfter(ErrorBuilder, TimeSpan)](#withretryaftererrorbuilder-timespan) | Stores the delay before the operation is retried, in seconds, and removes the date. |

## Remarks
Every overload replaces the hint: it stores its key or keys, and removes the other one. A stored key replaces an entry whatever the case of its key (e.g., `RetryAfterSeconds` taken from a response body), and the keys are stored in the spelling of [ResilienceMetadataKeys](../ResilienceMetadataKeys.md). The other metadata, and the [Retryable](../ResilienceMetadataKeys.md) flag, are not changed.

The arguments are checked before the builder is changed: a call that throws leaves the builder as it was.


## WithRetryAfter(ErrorBuilder, DateTimeOffset)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.3/src/Maple.Result.Extensions.Resilience.Abstractions/ErrorBuilderResilienceExtensions.cs#L119" target="_blank">ErrorBuilderResilienceExtensions.cs</a>

Stores the earliest time to retry the operation under [RetryAfterDate](../ResilienceMetadataKeys.md), and removes the delay of [RetryAfterSeconds](../ResilienceMetadataKeys.md).

```csharp
public static ErrorBuilder WithRetryAfter(this ErrorBuilder builder, DateTimeOffset retryAt);
```

### Parameters
#### `builder` [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)
The builder of the error.

#### `retryAt` [DateTimeOffset](https://learn.microsoft.com/dotnet/api/system.datetimeoffset)
The time; it may be in the past and have any offset. It is converted to UTC and stored as given, to the tick, with its fraction of a second.

### Returns
#### [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)
The same `builder` instance.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` is `null`.

### Remarks
The value is a `String` in the format `yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz` (invariant culture) with the offset `+00:00`: the fraction of a second without its trailing zeros, and none for a whole second, e.g., `2026-10-21T07:28:00+00:00` or `2026-10-21T07:28:01.5+00:00`. See [Metadata format](../../metadata-format.md#retryafterdate).

### Examples
```csharp
// Retry-After: Wed, 21 Oct 2026 07:28:00 GMT
var error = ErrorBuilder.Unavailable(typeUri, "The service is unavailable.")
    .WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero))
    .Build();
```


## WithRetryAfter(ErrorBuilder, TimeSpan, DateTimeOffset)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.3/src/Maple.Result.Extensions.Resilience.Abstractions/ErrorBuilderResilienceExtensions.cs#L165" target="_blank">ErrorBuilderResilienceExtensions.cs</a>

Stores a delay that was received, with the time it was received: the delay under [RetryAfterSeconds](../ResilienceMetadataKeys.md), and when the wait ends under [RetryAfterDate](../ResilienceMetadataKeys.md).

```csharp
public static ErrorBuilder WithRetryAfter(this ErrorBuilder builder, TimeSpan delay, DateTimeOffset receivedAt);
```

### Parameters
#### `builder` [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)
The builder of the error.

#### `delay` [TimeSpan](https://learn.microsoft.com/dotnet/api/system.timespan)
The delay as it was received (e.g., `Retry-After: 120` or `retry-after-ms: 200`); zero or more. It is stored as given, with its fraction of a second, as by [WithRetryAfter(ErrorBuilder, TimeSpan)](#withretryaftererrorbuilder-timespan).

#### `receivedAt` [DateTimeOffset](https://learn.microsoft.com/dotnet/api/system.datetimeoffset)
When the delay was received (e.g., the time of the response); it may be in the past and have any offset. A delay counts from this moment (*RFC 9110*, section 10.2.3).

### Returns
#### [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)
The same `builder` instance.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` is `null`.

#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The `delay` is negative; the builder is unchanged.

### Remarks
The seconds are stored as [WithRetryAfter(ErrorBuilder, TimeSpan)](#withretryaftererrorbuilder-timespan) stores them, and the date as [WithRetryAfter(ErrorBuilder, DateTimeOffset)](#withretryaftererrorbuilder-datetimeoffset) stores it: `receivedAt` plus the delay, to the tick. A reader that comes later (e.g., a second retry pipeline, an orchestrator, or a service that passes the hint on) gets the time that is really left, not the full delay again; the delay as it was received stays.

Where a delay is received (a response, a rejection), this is the right overload. It is wrong for an error that is reused (e.g., a static field): its instant passes; use [WithRetryAfter(ErrorBuilder, TimeSpan)](#withretryaftererrorbuilder-timespan) there.

When the sum is beyond [DateTimeOffset.MaxValue](https://learn.microsoft.com/dotnet/api/system.datetimeoffset.maxvalue), only the seconds are stored, and an existing date is removed: there is no instant to store. The method does not throw for it, because it runs while a failure is handled.

### Examples
```csharp
// Retry-After: 120, received now: the wait ends 120 s after the response
var error = ErrorBuilder.LimitExceeded(typeUri, "The rate limit was exceeded.")
    .WithRetryAfter(TimeSpan.FromSeconds(120), receivedAt: timeProvider.GetUtcNow())
    .Build();
```


## WithRetryAfter(ErrorBuilder, TimeSpan)
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.3/src/Maple.Result.Extensions.Resilience.Abstractions/ErrorBuilderResilienceExtensions.cs#L91" target="_blank">ErrorBuilderResilienceExtensions.cs</a>

Stores the delay before the operation is retried, in seconds, under [RetryAfterSeconds](../ResilienceMetadataKeys.md), and removes the date of [RetryAfterDate](../ResilienceMetadataKeys.md).

```csharp
public static ErrorBuilder WithRetryAfter(this ErrorBuilder builder, TimeSpan delay);
```

### Parameters
#### `builder` [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)
The builder of the error.

#### `delay` [TimeSpan](https://learn.microsoft.com/dotnet/api/system.timespan)
The delay; zero or more. It is stored as given, to the tick, with its fraction of a second (e.g., 1.2 seconds are stored as `1.2m`, and 120 seconds as `120m`).

### Returns
#### [ErrorBuilder](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorBuilder/ErrorBuilder.md)
The same `builder` instance.

### Exceptions
#### [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)
The `builder` is `null`.

#### [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)
The `delay` is negative; the builder is unchanged.

### Remarks
This stores a delay whose start is not known, so a reader counts it from the moment it reads: it is the right overload for an error that is created once and used many times (e.g., a static field). Where a delay is received (e.g., in a response), use [WithRetryAfter(ErrorBuilder, TimeSpan, DateTimeOffset)](#withretryaftererrorbuilder-timespan-datetimeoffset), which also stores when the wait ends.

The value is a `Decimal`, which holds every `TimeSpan` exactly, up to [TimeSpan.MaxValue](https://learn.microsoft.com/dotnet/api/system.timespan.maxvalue) (`922337203685.4775807m`); whole seconds have no fraction digits, so a serializer writes them as a whole number (e.g., `120`). See [Metadata format](../../metadata-format.md#retryafterseconds).

### Examples
```csharp
// An error of the application, reused: a reader counts the delay from the moment it reads
private static readonly Error Busy = ErrorBuilder.Unavailable(typeUri, "The service is busy.")
    .WithRetryAfter(TimeSpan.FromSeconds(30))
    .Build();
```


## See Also
* [ErrorBuilderResilienceExtensions](ErrorBuilderResilienceExtensions.md)
* [ErrorResilienceExtensions.WithRetryAfter](../ErrorResilienceExtensions/ErrorResilienceExtensions_WithRetryAfter.md), the same on an `Error`
* [ErrorResilienceExtensions.TryGetRetryAfter(Error, RetryAfter, TimeProvider)](../ErrorResilienceExtensions/ErrorResilienceExtensions_TryGetRetryAfter.md)
* [Retry hint](../../guides/retry-hint.md)
* [RFC 9110, section 10.2.3: Retry-After](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.3)
