# Maple.Result.Extensions.Resilience.Abstractions
The contracts shared by the resilience packages of [Maple.Result](https://www.nuget.org/packages/Maple.Result): the **retry hint** of an `Error` (how long to wait before the operation is retried), whether the error **may be retried** at all, and the types and titles of the **errors of a resilience pipeline**.

**Pre-release of 3.0**, for `Maple.Result` 3.0: the API may still change before 3.0.0.

* One format for the hint, an extension item of an `Error`, which every package writes and reads the same way, also a client that is not written in .NET.
* A hint that keeps its meaning: a delay counts from the moment it was received (RFC 9110), so a service that reads the error later waits the time that is really left.
* One answer to “may I retry?”, from what the error says explicitly, its hint or its category.
* No dependencies but `Maple.Result`: no Polly, no `Microsoft.Extensions.*`.
* Native AOT and trimming compatible.

## Installation
```shellscript
dotnet add package Maple.Result.Extensions.Resilience.Abstractions --prerelease
```

```csharp
using Maple.Results;
using Maple.Results.Extensions.Resilience.Abstractions;
```

## Quick start
Add the hint to an error: a delay that was received, with the time it was received:
```csharp
// 429 Too Many Requests, Retry-After: 120
var error = Error.LimitExceeded(typeUri, "The rate limit was exceeded.")
    .With(new RetryAfter(TimeSpan.FromSeconds(120), receivedAt: timeProvider.GetUtcNow()));
```

Read it back from the error, or from a failed `Result` or `Result<T>`:
```csharp
if (result.IsRetryableError() && result.GetRetryAfter() is { } retryAfter)
{
    var remaining = retryAfter.GetRemaining();

    // Another service may have chosen the wait: give up when it is longer than you accept
    if (remaining > maxWait)
        return result;

    await Task.Delay(remaining, cancellationToken);
}
```

See [Limiting the wait](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/guides/retry-hint.md#limiting-the-wait).

Write it into a `Retry-After` header:
```csharp
if (result.GetRetryAfter() is { } retryAfter)
{
    response.Headers.RetryAfter = retryAfter.GetRemainingSeconds().ToString(CultureInfo.InvariantCulture);
}
```

## Documentation
* [Retry hint](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/guides/retry-hint.md) — adding and reading how long to wait before the operation is retried
* [Is the error retryable?](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/guides/retryable.md) — the rules of `IsRetryable`, the explicit answer, and items of your application
* [Errors of a resilience pipeline](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/guides/pipeline-errors.md) — the types and titles of a timeout, an open circuit and a rate limiter
* [Format of the extension items](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/metadata-format.md) — the members `retryAfter` and `retryable` of a response, and the form of their values
* [Design decisions](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/design-decisions.md) — what the package leaves out on purpose, and why
* [API reference](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/docs/Reference/namespace.md)
* [Release notes](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/releases)

## Related packages
* [Maple.Result](https://www.nuget.org/packages/Maple.Result) — the *Result* pattern for .NET, which this package extends.
* [Maple.Result.Extensions.Resilience](https://github.com/TomMaple/Maple.Result.Extensions.Resilience) — helpers for the retry pipeline of an application, with Polly behind them (coming soon).
* [Maple.Result.Extensions.HttpClient](https://www.nuget.org/packages/Maple.Result.Extensions.HttpClient) — maps an `HttpClient` response to a *Result*; its version for 3.0 adds the `Retry-After` header of a response as the hint.
* [Maple.Result.Extensions.AspNetCore](https://www.nuget.org/packages/Maple.Result.Extensions.AspNetCore), [Maple.Result.Extensions.MinimalApi](https://www.nuget.org/packages/Maple.Result.Extensions.MinimalApi), [Maple.Result.Extensions.Functions.Worker](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker), [Maple.Result.Extensions.Functions.Worker.AspNetCore](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker.AspNetCore) — map a *Result* to an HTTP response; their versions for 3.0 write the hint as the `Retry-After` header.
* [Maple.Result.Serialization.SystemTextJson](https://github.com/TomMaple/Maple.Result.Serialization.SystemTextJson), [Maple.Result.Serialization.NewtonsoftJson](https://github.com/TomMaple/Maple.Result.Serialization.NewtonsoftJson) — converters that write and read `Result`, `Result<T>` and `Error` as JSON (coming soon).

**Note:** this package needs `Maple.Result` 3.0. The HTTP packages on NuGet are still built for an earlier version of it: do not use them together with this package before their versions for 3.0 are released.

## License
[MIT](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/LICENSE)
