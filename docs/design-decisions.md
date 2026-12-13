# Design decisions
What the package leaves out or does differently on purpose, why, and what to use instead. The [goals](goals.md) are the principles behind these decisions, and the [design decisions of the core](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md) apply here too (e.g., one error per result, and one error type).

A decision here can be revisited: open a discussion with the case that it does not cover. Adding a member later breaks nobody, while removing one, or changing a key, a format or what an existing call returns, is a breaking change, so the package starts without it when in doubt.

## Contents
* [Scope](#scope)
* [Storing the hint](#storing-the-hint)
* [Reading the hint](#reading-the-hint)
* [`RetryAfter`](#retryafter)
* [Is the error retryable?](#is-the-error-retryable)
* [Errors of a resilience pipeline](#errors-of-a-resilience-pipeline)
* [Platform and dependencies](#platform-and-dependencies)

## Scope
### No *Polly*: the pipeline helpers are another package
The HTTP packages of the family need the retry hint (the keys, a writer, a reader), and an application wants helpers for its retry pipeline, which need *Polly*. In one package, every HTTP package would bring *Polly* and `Microsoft.Extensions.Resilience` to its users, so there are two: this one, which references `Maple.Result` only, and `Maple.Result.Extensions.Resilience`, which builds a pipeline. Each has a repository, a version and releases of its own, so this package gets a new version only when it changes.

### The logic lives here, the adapter stays thin
The rules of the hint and of `IsRetryable` are plain functions of this package, with no type of *Polly* or of `Microsoft.Extensions.*`. The main package only connects them to a pipeline, so a replacement of *Polly* rewrites only the adapter, and a service without a pipeline (e.g., one that writes the `Retry-After` header of its response) applies the same rules.

## Storing the hint
### Two plain values, not one object
The hint is stored as two scalars, `retryAfterSeconds` (a `decimal`) and `retryAfterDate` (a `string`), not as a `RetryAfter` in the metadata. Every serializer writes and reads a number and a string, also one that does not know this package; an object of a type of this package would need a converter in every service and client, and an orchestration serializes its errors. The reader turns the values into a `RetryAfter`. See [Metadata format](metadata-format.md#keys).

### A delay that was received keeps its moment
A delay of `Retry-After` counts from the moment the response was received (*RFC 9110*, section 10.2.3). Stored alone, `retryAfterSeconds: 120` has lost that moment, and whoever reads it later (a second retry pipeline, an orchestrator, a service that passes the hint on) waits the full 120 seconds again. So `WithRetryAfter(delay, receivedAt)` stores the instant at which the wait ends next to the delay as it was given: no value is lost, and the time that is left is a subtraction. See [Which overload?](guides/retry-hint.md#which-overload)

### The time of receipt is a `DateTimeOffset`, not a `TimeProvider`
`WithRetryAfter(delay, receivedAt)` takes the moment as a value. The caller decides which clock it reads and when (e.g., once per response, before the body is read), and an orchestrator passes the time of its context instead of reading the system clock.

### A plain delay gets no instant
`WithRetryAfter(TimeSpan)` stores the seconds only, and a reader counts them from the moment it reads. An error of the application is often created once and reused (e.g., a static field): an instant calculated when it was created would pass, and the hint would soon say that the wait is over. Where a delay is received, use the overload with `receivedAt`.

### The hint is stored as given, with its fraction of a second
The writers round nothing: `retryAfterSeconds` keeps the fraction of a second of the delay, and `retryAfterDate` the fraction of the instant, both to the tick of a `TimeSpan`. Only `Retry-After` has whole seconds (`delay-seconds`, *RFC 9110*, section 10.2.3); a hint of a source that is more precise (`retry-after-ms` and `x-ms-retry-after-ms`, which exist because whole seconds are too coarse for a short wait, or a delay that a rate limiter computes) would lose it. Rounded up twice, once for the seconds and once for the date, a `retry-after-ms: 200` became a wait of more than a second. Whole seconds are needed only where a hint becomes a `Retry-After` header again, and `GetRemainingSeconds` rounds up there. See [`retryAfterSeconds`](metadata-format.md#retryafterseconds).

### `retryAfterSeconds` is a `decimal`, not a `double`, and also for whole seconds
A `decimal` holds every delay of a `TimeSpan` exactly, up to `TimeSpan.MaxValue` (922,337,203,685.4775807 seconds, 19 digits). A `double` has 15 to 17 significant digits, so it loses ticks of a long delay, and a value such as 0.1 is not exact. A `decimal` has no NaN and no infinity, and a serializer writes its digits as they are stored (`1.5`, and `120` for whole seconds). It is a `decimal` also for whole seconds, so that a direct read with `TryGetMetadata<decimal>` needs one type, not two. In JSON it is a number that may have a fraction: a client that declares the key as an integer fails on a fraction anyway, so whether a serializer writes `120` or `120.0` is left to it (*RFC 8259*, section 6).

### The date is written with `+00:00`, never `Z`
`retryAfterDate` is UTC with a numeric offset, e.g., `2026-10-21T07:28:00+00:00`. By *RFC 9557*, section 2, `+00:00` says that UTC is the reference, while `Z` says that the local offset is unknown. Both are valid *RFC 3339*, and the readers accept both.

### A date beyond `DateTimeOffset.MaxValue` stores the seconds only
When `receivedAt` plus the delay is beyond `DateTimeOffset.MaxValue`, `WithRetryAfter(delay, receivedAt)` stores `retryAfterSeconds` and removes `retryAfterDate`, and does not throw. There is no instant to store, and the call runs while a failure is handled, where an exception would replace the error. A negative delay still throws, before the builder is changed.

### A hint is passed on as received, not copied
No writer takes a `RetryAfter`. A service that passes the hint of another service on stores the time that is left, received now: `WithRetryAfter(retryAfter.GetRemaining(timeProvider), receivedAt: timeProvider.GetUtcNow())`. An exact copy would be the wrong value for a delay without a date (e.g., from an error that the other service reuses): it has no moment, and the next reader would wait the full delay again, while the service knows when it received it (see [A delay that was received keeps its moment](#a-delay-that-was-received-keeps-its-moment)). The line above also cannot throw, which a copy that rebuilds the time of receipt (`retryAt - delay`) does near `DateTimeOffset.MinValue`. A writer for an exact copy can be added later without breaking anyone, if a case needs one. See [Passing a hint on](guides/retry-hint.md#passing-a-hint-on).

### Each writer replaces only its own keys
A writer of the hint replaces the hint: it stores its key or keys and removes the other one. It leaves the `retryable` flag, and `WithRetryable` leaves the hint, so the two can be set in any order. A key that differs only in case (e.g., `RetryAfterSeconds` taken from a response body) is replaced, and the keys are stored in the spelling of `ResilienceMetadataKeys`. See [Case of the keys](metadata-format.md#case-of-the-keys).

## Reading the hint
### Both keys are read and combined
`TryGetRetryAfter` reads both keys: `Delay` comes from `retryAfterSeconds` and `RetryAt` from `retryAfterDate`. It does not take the first readable one, as clients that choose between several headers do (e.g., the OpenAI SDK and ky): the two keys are one hint in two forms. When both are present, the date says when the wait ends and the seconds say what the source gave, also when another system wrote them and not as a pair. See [Both keys of the hint](metadata-format.md#both-keys-of-the-hint).

### A value that cannot be read counts as absent
A reader never throws for a stored value, as the values can come from another service: a value of the wrong type or form counts as absent, and the other key of the hint may still be readable. Only a `null` argument throws.

### A number or a flag in a string is not read
`"120"` is not a delay, and `"true"` is not a flag. The readers accept every type that a *JSON* deserializer may return for the value that the writer stores (a JSON `120` or `1.5` comes back as `int`, `long`, `decimal` or `double`), not text that another producer wrote with another meaning. See [Reading the values](metadata-format.md#reading-the-values).

### Seconds are read as a `decimal` where they can be, otherwise as a `double`
A number of `retryAfterSeconds` of an integral type or a `decimal`, which includes every value that the writers store, is read exactly, to the tick: a `decimal` has no rounding errors, so `120` is 120 seconds and not a few microseconds less. A `double` or a `float` is read with `TimeSpan.FromSeconds`, and the delay may differ from it by a part of a millisecond (e.g., a JSON `0.1` is a little more than 0.1 in binary). That does not matter for a delay: reading the value and acting on it takes longer. Reading a `double` to the tick would need more code for no gain.

### Only the date forms of the standards are read
A text of `retryAfterDate` is matched against two shapes before it is parsed, because `DateTimeOffset.TryParse` alone accepts the formats of a culture and other separators:
* *RFC 3339* (section 5.6) with an upper-case `T` and `Z`, as *System.Text.Json* writes them, ASCII digits, and the seconds. A lower-case `t` or `z`, white space around the text, or a time without seconds is not read. A fraction longer than seven digits is cut to the ticks of a `DateTimeOffset`; `-00:00` is read as UTC; an offset beyond ±14 hours, a leap second (`:60`) and an instant outside the range of `DateTimeOffset` are not read.
* The HTTP-date in the preferred format of *RFC 9110* (section 5.6.7), matched exactly: the case of the names, the padding, and a day of the week that agrees with the date. The obsolete formats of the header are not read.

The `Retry-After` header itself is parsed by the HTTP package, with the `RetryConditionHeaderValue` of .NET, and stored with the writers of this package. An HTTP-date in the metadata comes from the body of another service.

### A past date is read; a date without an offset only while it is in the future
A writer stores a date in the past as it is, and a date that names its offset (`Z`, `GMT`, a numeric offset, a `DateTimeOffset`, a `DateTime` of kind `Utc` or `Local`) is read also when it has passed: the wait is over, and `GetRemaining` gives zero, as the `RetryAfterHelper` of Microsoft does. A date without an offset (text without one, or a `DateTime` of kind `Unspecified`) is assumed to be UTC, which is a guess, so it is read only while that instant is in the future: a guess never ends a wait at once. Readable seconds next to it are still returned, without a `RetryAt`.

### The readers take an optional `TimeProvider`
The date without an offset is the only rule of the readers that needs a clock. `TryGetRetryAfter`, `GetRetryAfter`, `IsRetryable` and `IsRetryableError` take a `TimeProvider?` for it (`null` is the system clock), so a test or a pipeline sets “now”. See [Clocks and tests](guides/retry-hint.md#clocks-and-tests).

### “Now” is given as a `TimeProvider`, not as a `DateTimeOffset`
`GetRemaining`, `GetRemainingSeconds` and the readers take “now” only as a `TimeProvider?`; there is no overload with a `DateTimeOffset now`. Code that has the time as a value (e.g., an orchestrator, which must not read the system clock, or a test with a fixed instant) cannot pass `null` instead, because `null` is the system clock: it wraps the value in a `TimeProvider` of three lines. An overload would save only that, and it would double the members that take “now”, make a call with `default` ambiguous, and leave the way of .NET, which gives a clock as a `TimeProvider` since .NET 8 (as *Polly* v8 does). An orchestrator that only waits needs neither: it uses `RetryAt` as the time of a durable timer. See [Clocks and tests](guides/retry-hint.md#clocks-and-tests).

## `RetryAfter`
### One reader, and it returns an object
`TryGetRetryAfter(out RetryAfter? retryAfter)` is the only reader of the hint; there is no `TryGetRetryAfter(out TimeSpan delay)`. Two overloads that differ only in the type of the `out` parameter make `error.TryGetRetryAfter(out var hint)` ambiguous, and a `TimeSpan` cannot say when the wait ends, or which form the source gave.

### A sealed record class, not a struct
No hint is `null`, never an empty instance: an instance always holds a hint, `Delay` or `RetryAt` or both. A struct always has a `default` value that nobody created, and `RetryAfterKind` would need a third member for it. .NET’s own type for the header, `RetryConditionHeaderValue`, is a class with a `Delta` and a `Date` too.

### No public constructor
An instance comes from `TryGetRetryAfter` or `GetRetryAfter`, so it always holds a hint read with the rules above, and `Delay` is never negative. To store a hint, use the writers.

### `Kind` is calculated
`Kind` is `Delay` when `Delay` has a value, otherwise `Date`. It is calculated from the values and not stored, so it cannot disagree with them, and no caller looks at the keys to tell the two forms apart.

### `RetryAt` is always UTC
`RetryAt` has the offset `+00:00`, whatever form the stored value had (a `+02:00` text, a `DateTimeOffset` with an offset, a `DateTime` of kind `Local`). It is ready as the time of a durable timer, and two hints compare as instants: `07:28:00Z` equals `09:28:00+02:00`, as the equality of the record compares `DateTimeOffset` values.

### An HTTP response gives the seconds that are left
`GetRemainingSeconds` is the time that is left in whole seconds, a fraction rounded up: the value of a `Retry-After` header. A package that writes a response does not write `RetryAt` as an HTTP-date: an instant by the clock of this machine would be compared with the clock of the client, and seconds do not depend on the two clocks agreeing (the reason of the IETF draft on the *RateLimit* header fields). The rounding is up, so the header never ends a wait early.

## Is the error retryable?
### `IsRetryable`, not `IsTransient`
The question is whether to retry, not whether the condition is temporary: a monthly quota that is used up is `LimitExceeded` and temporary, but retrying it this month does not help, so its error says `WithRetryable(false)`. The flag, the key and the methods are named after the question (`retryable`, `IsRetryable`, `IsRetryableError`).

### The answer describes the error, not the operation
`IsRetryable` answers from what the error says: its flag, its hint and its category. Whether the operation is safe to repeat (idempotent, *RFC 9110*, section 9.2.2) is for the caller to know: a payment that timed out may have been made, and the error cannot tell. See [The error, not the operation](guides/retryable.md#the-error-not-the-operation).

### The flag wins, in both directions
The `retryable` flag is the only explicit answer, so it is rule 1: `true` makes any error retryable, and `false` forbids a retry, also with a retry hint and for a temporary category, as the `Stripe-Should-Retry` and `x-should-retry` headers of other APIs do. A value that is not a `bool` counts as absent. See [The rules](guides/retryable.md#the-rules).

### A hint makes any error retryable
A readable hint says how long to wait, so the condition is temporary, whatever the category: *RFC 9110* defines `Retry-After` for any follow-up request (section 10.2.3), and a `Retry-After` on a `413 Content Too Large` says that the condition is temporary (section 15.5.14). A package that reads a response therefore reads the hint only on the status codes where it means a wait (see the [design decisions of the HttpClient package](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/design-decisions.md#by-default-only-on-408-413-429-502-503-and-504)).

### `Critical` and `NotImplemented` are not retryable by their category
Only `Unavailable`, `Timeout` and `LimitExceeded` are retryable by their category. A `500` alone does not say whether its condition is temporary or permanent, and *RFC 9110* asks the server to say it (sections 15.5 and 15.6). Microsoft’s HTTP resilience retries every status of 500 or more, and ky and got retry 500; here, a server that knows that its error is temporary says so with the flag or a hint, and an application that wants to retry anyway uses a predicate of its own in its pipeline.

## Errors of a resilience pipeline
### The types are here, the errors are created by the main package
`ResilienceErrorUris` and `ResilienceErrorTitles` live in this package, so a service or another package recognises an error of a timeout, an open circuit or a rate limiter by its type, without a reference to *Polly*. The main package creates the errors from the rejections of a pipeline. See [Errors of a resilience pipeline](guides/pipeline-errors.md).

### A type and a title, no detail and no template
Each error has a type, a title of the same name and a category. The title is the same for every occurrence of a type (*RFC 9457*, section 3.1.3), so it is a constant; the detail describes one occurrence, which only the code that creates the error knows, and that code adds it.

### The types do not set the `retryable` flag
All three categories are retryable by rule 3 of `IsRetryable`. Whether one error of a pipeline is retried is decided by the code that creates it, so the members tie a type to its category and title, and nothing else.

### The types are *URI Tags* of the scheme of the family
`tag:mapledev.engineer,2026-03-03:errors:result/resilience/<error-type>`: the [scheme of the Maple.Result packages](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#the-error-types-of-the-packages-are-uri-tags-of-one-scheme), with the aggregate `resilience`. A type is permanent once 3.0.0 is released: clients, also those that are not written in .NET, compare the text of a serialized error with it.

## Platform and dependencies
### .NET 10 only
The package targets `net10.0` only. Its members are declared in C# 14 extension blocks, which compile to static extension methods that every C# version and other .NET languages can call; the core does not use extension blocks yet.

### The namespace is `Maple.Results.Extensions.Resilience.Abstractions`
The namespace follows the core’s `Maple.Results` (see [the reason there](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#the-namespace-is-mapleresults-not-maple)); the package ID and the assembly name stay `Maple.Result.Extensions.Resilience.Abstractions`.
