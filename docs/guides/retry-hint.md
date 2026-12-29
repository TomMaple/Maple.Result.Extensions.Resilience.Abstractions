# Retry Hint

How to add to an `Error` how long to wait before the operation is retried, and how to read it back. The hint follows the `Retry-After` header of HTTP (*RFC 9110*, section 10.2.3). It is a [RetryAfter](../Reference/RetryAfter/RetryAfter.md), an [extension item](https://github.com/TomMaple/Maple.Result/blob/main/docs/guides/errors.md#extension-items) of the error, so it travels with the error: through a `Result`, into a problem details response, and back. See [Format of the extension items](../metadata-format.md) for its written form.

## Contents
* [Adding the hint](#adding-the-hint)
* [Which constructor?](#which-constructor)
* [Reading the hint](#reading-the-hint)
* [Limiting the wait](#limiting-the-wait)
* [RetryAfter](#retryafter)
* [What is read from a response](#what-is-read-from-a-response)
* [Passing a hint on](#passing-a-hint-on)
* [When the clocks differ](#when-the-clocks-differ)
* [Clocks and tests](#clocks-and-tests)

## Adding the hint
`With` returns a copy of an `Error`, which is immutable, with the hint; `Set` changes an `ErrorBuilder` in place:
```csharp
using Maple.Results;
using Maple.Results.Extensions.Resilience.Abstractions;

// Retry-After: 120, received now: the wait ends 120 s after the response
var rateLimited = ErrorBuilder.LimitExceeded(typeUri, "The rate limit was exceeded.")
    .Set(new RetryAfter(TimeSpan.FromSeconds(120), receivedAt: timeProvider.GetUtcNow()))
    .Build();

// Retry-After: Wed, 21 Oct 2026 07:28:00 GMT
var unavailable = Error.Unavailable(typeUri, "The service is unavailable.")
    .With(new RetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero)));
```

An error has at most one hint: a second one replaces the first as a whole. The other items of the error stay, e.g., its metadata and a [Retryable](retryable.md#answering-explicitly).

See more: [RetryAfter constructors](../Reference/RetryAfter/RetryAfter_constructors.md)

## Which constructor?
It depends on what the code knows:

| Created with | When | `Delay` | `RetryAt` |
| --- | --- | --- | --- |
| `new RetryAfter(delay, receivedAt)` | a delay was **received** (a response, a rejection) | the delay | `receivedAt` + the delay |
| `new RetryAfter(retryAt)` | a date | `null` | the date |
| `new RetryAfter(delay)` | a delay whose start is not known, e.g., an error that is created once and reused | the delay | `null` |

A delay counts from the moment it was received (*RFC 9110*). Created with `receivedAt`, the hint keeps that moment, so whoever reads the error later (a second retry pipeline, an orchestrator, a service that passes the hint on) gets the time that is really left, not the full delay again.

Don’t use `receivedAt` for an error that is reused, e.g., one in a static field: its time passes, and the hint would soon say that the wait is over. Use the plain delay there:
```csharp
// An error of the application, reused: a reader counts the delay from the moment it reads
private static readonly Error Busy = Error.Unavailable(typeUri, "The service is busy.")
    .With(new RetryAfter(TimeSpan.FromSeconds(30)));
```

The hint is kept as given, with its fraction of a second, to the tick: a delay of a header in milliseconds (e.g., `retry-after-ms: 200`) or one that a rate limiter computed keeps its precision, and the date of a received delay is the exact end of the wait. Only `GetRemainingSeconds` rounds up, for a `Retry-After` header, which has whole seconds. A negative delay throws an `ArgumentOutOfRangeException`.

## Reading the hint
`TryGet<RetryAfter>` on an `Error`, or `GetRetryAfter` on a `Result` or `Result<T>`, returns the hint:
```csharp
if (error.TryGet<RetryAfter>(out var retryAfter))
{
    var remaining = retryAfter.GetRemaining();  // limit it before you wait, see below
}

RetryAfter? hint = result.GetRetryAfter();  // null for a success, or without a readable hint
```

It is found in the same way in an error that another .NET process sent, and in one that was read from a response. When the hint has both a `Delay` and a `RetryAt`, the date says when the wait ends, and the wait is never longer than the delay (see [When the clocks differ](#when-the-clocks-differ)).

See more: [OperationResultResilienceExtensions.GetRetryAfter](../Reference/OperationResultResilienceExtensions/OperationResultResilienceExtensions_GetRetryAfter.md)

## Limiting the wait
The source of the error chooses the wait, and that can be another service. A hint can ask for any time that a `TimeSpan` holds, more than 29,000 years, and this package doesn’t shorten it, as it cannot know how long your application may wait. Compare the time that is left with a limit of your own before you wait:
```csharp
if (result.IsRetryableError() && result.GetRetryAfter() is { } retryAfter)
{
    var remaining = retryAfter.GetRemaining(timeProvider);

    if (remaining > maxWait)
        return result;  // give up: the caller gets the error, with its hint

    await Task.Delay(remaining, timeProvider, cancellationToken);
}
```

* **Without a limit**, a mistake of the other service, or a hostile one, keeps your operation waiting as long as it likes. `Task.Delay` also throws an `ArgumentOutOfRangeException` for more than about 49 days.
* **Give up rather than wait less:** the other service asked not to be called earlier, so a retry before that is likely to fail again. The caller can decide what to do with the hint, e.g., schedule the operation for later.
* **Which limit** depends on who waits: a few seconds for a request that a user waits for, much more for a background job. Limit the number of retries too, as every response can bring a new hint.

## RetryAfter
| Member | What it is | Who uses it |
| --- | --- | --- |
| `GetRemaining()` | The time that is left: until `RetryAt`, at most the `Delay` if there is one, and zero once it has passed; without a `RetryAt`, the `Delay` | a retry pipeline |
| `GetRemainingSeconds()` | The same in whole seconds, rounded up | a package that writes a `Retry-After` header |
| `RetryAt` | When the wait ends (UTC); `null` for a delay whose start is not known | code that must not read the system clock, e.g., an orchestrator (a durable timer) |
| `Delay` | The delay as the source gave it; `null` for a date | logging, diagnostics |
| `Kind` | `Delay` or `Date`: which form the source gave | anything that has to tell them apart |

A package that writes an HTTP response puts the hint back into the header:
```csharp
if (result.GetRetryAfter() is { } retryAfter)
{
    response.Headers.RetryAfter = retryAfter.GetRemainingSeconds().ToString(CultureInfo.InvariantCulture);
}
```

See more: [RetryAfter](../Reference/RetryAfter/RetryAfter.md)

## What is read from a response
The member `retryAfter` of a response body can come from any service, so a part that is not valid is left out and the other one is kept:
* `seconds` is a number that is not negative, with or without a fraction. A negative number and a text (`"120"`) are not read.
* `at` is an *RFC 3339* text with `Z` or a numeric offset (`2026-10-21T07:28:00+00:00`, `2026-10-21T07:28:00.5Z`), also when it has passed. A date without an offset (`2026-10-21T07:28:00`) and an HTTP-date (`Wed, 21 Oct 2026 07:28:00 GMT`) are not read.
* The name `retryAfter` is found whatever its case (e.g., `RetryAfter`); `seconds` and `at` are written exactly so.
* A number alone (`"retryAfter": 120`) is not read, as its unit is not known.
* Without a valid part, the error has no hint. No member makes the reading throw.

The `Retry-After` **header** of a response is not read here: the package that reads the response parses it, with its whole seconds or its HTTP-date, and creates the item.

See more: [Reading the values](../metadata-format.md#reading-the-values)

## Passing a hint on
A service that passes the hint of another service on to its own caller, in an error of its own, creates a hint with the time that is left, received now:
```csharp
var builder = ErrorBuilder.Unavailable(typeUri, "The payment service is unavailable.");

if (upstreamError.TryGet<RetryAfter>(out var retryAfter))
    builder.Set(new RetryAfter(retryAfter.GetRemaining(timeProvider), receivedAt: timeProvider.GetUtcNow()));
```

This works for every form of the hint:
* **A delay without a date** (e.g., from an error that the other service reuses) gets its moment: the service received it now, so the wait ends at now plus the delay, and a reader after it does not wait the full delay again.
* **A date**, with or without a delay, keeps its end of the wait. Only an end that is further away than the delay is moved: it becomes now plus the delay.
* **A date that has passed** gives zero: the wait is over.

It never throws: the time that is left is zero or more, and for an end beyond `DateTimeOffset.MaxValue` the hint has the delay only. The caller then gets, as `Delay`, the time that was left when the hint was passed on, not the delay as the other service gave it.

The same instance can be added too (`builder.Set(retryAfter)`), and it is right for a hint with a `RetryAt`. Without one, the next reader waits the full delay again.

## When the clocks differ
A hint that another machine wrote (e.g., the member `retryAfter` of a response body) has a `RetryAt` by the clock of that machine, and `GetRemaining` compares it with the clock of yours. For a delay of 120 seconds that is read at once:

| The other clock | `GetRemaining()` |
| --- | --- |
| is one hour ahead | 120 seconds: never more than the `Delay` |
| is one hour behind | zero: this cannot be told from a wait that is over |

* **A date without a `Delay`** has no such limit, as the source gave no delay to compare it with.
* **`RetryAt` itself is not corrected**: code that uses it as the time of a timer waits until that time by its own clock.

So keep the clocks synchronized where the wait matters, and [limit the wait](#limiting-the-wait) and the number of retries.

## Clocks and tests
`GetRemaining` and `GetRemainingSeconds` read the system clock. Pass a `TimeProvider` to set “now”, e.g., a fake clock in a test (`FakeTimeProvider` of `Microsoft.Extensions.TimeProvider.Testing`), or the clock of the retry pipeline:
```csharp
var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 10, 21, 7, 27, 30, TimeSpan.Zero));

var remaining = result.GetRetryAfter()?.GetRemaining(timeProvider);  // 30 seconds before 07:28:00
```

Code that must not read a clock at all, e.g., an orchestrator, which is replayed, uses `RetryAt` as it is, as the time of a durable timer. Where it needs the time that is left, it gives the time of its context as a `TimeProvider`; `null` would read the system clock:
```csharp
sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

var remaining = retryAfter.GetRemaining(new FixedTime(context.CurrentUtcDateTime));
```
