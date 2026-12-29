# Design decisions
What the package leaves out or does differently on purpose, why, and what to use instead. The [goals](goals.md) are the principles behind these decisions, and the [design decisions of the core](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md) apply here too (e.g., one error per result, and one error type).

A decision here can be revisited: open a discussion with the case that it does not cover. Adding a member later breaks nobody, while removing one, or changing the form of an item or what an existing call returns, is a breaking change, so the package starts without it when in doubt.

## Contents
* [Scope](#scope)
* [The items](#the-items)
* [Reading the items](#reading-the-items)
* [`RetryAfter`](#retryafter)
* [Is the error retryable?](#is-the-error-retryable)
* [Errors of a resilience pipeline](#errors-of-a-resilience-pipeline)
* [Platform and dependencies](#platform-and-dependencies)

## Scope
### No *Polly*: the pipeline helpers are another package
The HTTP packages of the family need the retry hint, and an application wants helpers for its retry pipeline, which need *Polly*. In one package, every HTTP package would bring *Polly* and `Microsoft.Extensions.Resilience` to its users, so there are two: this one, which references `Maple.Result` only, and `Maple.Result.Extensions.Resilience`, which builds a pipeline. Each has a repository, a version and releases of its own, so this package gets a new version only when it changes.

### The logic lives here, the adapter stays thin
The rules of the hint and of `IsRetryable` are plain functions of this package, with no type of *Polly* or of `Microsoft.Extensions.*`. The main package only connects them to a pipeline, so a replacement of *Polly* rewrites only the adapter, and a service without a pipeline (e.g., one that writes the `Retry-After` header of its response) applies the same rules.

## The items
### Typed items, not keys in the metadata
The hint and the explicit answer are [extension items](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#typed-extension-items-not-a-bag-of-values) of the error, `RetryAfter` and `Retryable`. The code reads an object with a delay and a date, and no caller looks up a key or converts a value. The package that writes a response needs to know neither type: each item gives its name and its value.

### No `WithRetryAfter` and no `TryGetRetryAfter`
The core has the methods for every item: `With`, `Set`, `TryGet`, `Has` and `Without`. The items of the core have extension methods of their own where these do more than that, e.g., add one entry to a list. Here they would only wrap `With(new RetryAfter(…))` and `TryGet<RetryAfter>(…)`, three overloads each for an error and a builder. They can be added later without breaking anyone. `GetRetryAfter` on a result stays: it answers for a success too.

### One object with plain values
The value of `RetryAfter` is an object with a number and a string, so every serializer writes it and any JSON client reads it, without a converter of this package. The delay and the date are one member of the response, not two, so one cannot be replaced or passed on without the other. See [`retryAfter`](metadata-format.md#retryafter).

### A delay that was received keeps its moment
A delay of `Retry-After` counts from the moment the response was received (*RFC 9110*, section 10.2.3). Alone, 120 seconds have lost that moment, and whoever reads them later (a second retry pipeline, an orchestrator, a service that passes the hint on) waits the full 120 seconds again. So `new RetryAfter(delay, receivedAt)` keeps the instant at which the wait ends next to the delay as it was given: no value is lost, and the time that is left is a subtraction. See [Which constructor?](guides/retry-hint.md#which-constructor)

### The time of receipt is a `DateTimeOffset`, not a `TimeProvider`
`new RetryAfter(delay, receivedAt)` takes the moment as a value. The caller decides which clock it reads and when (e.g., once per response, before the body is read), and an orchestrator passes the time of its context instead of reading the system clock.

### A plain delay gets no instant
`new RetryAfter(delay)` has the delay only, and a reader counts it from the moment it reads. An error of the application is often created once and reused (e.g., a static field): an instant calculated when it was created would pass, and the hint would soon say that the wait is over. Where a delay is received, use the constructor with `receivedAt`.

### The hint is kept as given, with its fraction of a second
Nothing is rounded: the delay and the instant keep their fraction of a second, both to the tick of a `TimeSpan`. Only `Retry-After` has whole seconds (`delay-seconds`, *RFC 9110*, section 10.2.3); a hint of a source that is more precise (`retry-after-ms` and `x-ms-retry-after-ms`, which exist because whole seconds are too coarse for a short wait, or a delay that a rate limiter computes) would lose it. Rounded up twice, once for the delay and once for the date, a `retry-after-ms: 200` became a wait of more than a second. Whole seconds are needed only where a hint becomes a `Retry-After` header again, and `GetRemainingSeconds` rounds up there. See [`seconds`](metadata-format.md#seconds).

### The seconds are written from a `decimal`, not a `double`
A `decimal` holds every delay of a `TimeSpan` exactly, up to `TimeSpan.MaxValue` (922,337,203,685.4775807 seconds, 19 digits). A `double` has 15 to 17 significant digits, so it loses ticks of a long delay, and a value such as 0.1 is not exact. A `decimal` has no NaN and no infinity, and a serializer writes its digits as they are (`1.5`, and `120` for whole seconds). In JSON it is a number that may have a fraction: a client that declares it as an integer fails on a fraction anyway, so whether a serializer writes `120` or `120.0` is left to it (*RFC 8259*, section 6).

### The date is written with `+00:00`, never `Z`
The end of the wait is written in UTC with a numeric offset, e.g., `2026-10-21T07:28:00+00:00`. By *RFC 9557*, section 2, `+00:00` says that UTC is the reference, while `Z` says that the local offset is unknown. Both are valid *RFC 3339*, and both are read.

### An end beyond `DateTimeOffset.MaxValue` leaves the delay only
When `receivedAt` plus the delay is beyond `DateTimeOffset.MaxValue`, the hint has the delay and no `RetryAt`, and the constructor does not throw. There is no instant to keep, and the hint is created while a failure is handled, where an exception would replace the error. A negative delay still throws: it is a mistake of the calling code.

### A hint is passed on as received now
A service that passes the hint of another service on creates one with the time that is left: `new RetryAfter(retryAfter.GetRemaining(timeProvider), receivedAt: timeProvider.GetUtcNow())`. The same instance can be added to the new error, but it is the wrong value for a delay without a date (e.g., from an error that the other service reuses): it has no moment, and the next reader would wait the full delay again, while the service knows when it received it (see [A delay that was received keeps its moment](#a-delay-that-was-received-keeps-its-moment)). See [Passing a hint on](guides/retry-hint.md#passing-a-hint-on).

### The time that is left is never more than the delay
`RetryAt` may come from the clock of another machine, e.g., in the body of a response. If that clock is one hour ahead, the time until `RetryAt` is one hour more than the source asked for, so `GetRemaining` returns at most the `Delay`. A clock that is behind ends the wait too early, and nothing in the hint tells it from time that has passed, so it is not corrected. Neither is `RetryAt`: it is kept as given, and a hint with a date only has no delay to compare it with. See [When the clocks differ](guides/retry-hint.md#when-the-clocks-differ).

## Reading the items
### The text of a process is read strictly, a response with tolerance
The formats are the same in both, but the source is not. The text of an item comes from this package in another .NET process: a part that is not valid means that the text is damaged, so `TryRead` reads all or nothing, and the core keeps the text as it was. The member of a response can come from any service: `TryReadValue` keeps the valid part, as half a hint is better than none for a caller that has to wait. The core makes the same difference for its error details. See [Reading the values](metadata-format.md#reading-the-values).

### An unknown member is ignored
A member of the object with another name is ignored by both readers, so a later version can add one without making the hint unreadable for an earlier one. It is ignored whatever it holds, also a text that is not valid Unicode: a value that is not read cannot make the wait less valid. The core rejects the whole text of its items for such a value; here that would mean checking every value that is not used, in order to throw away a usable hint.

### A number or an answer in a string is not read
`"120"` is not a delay, and `"true"` is not an answer. A value is read in the type in which this package writes it, not from a text that another producer wrote with another meaning. For the same reason, a number alone (`"retryAfter": 120`) is not a hint: some APIs mean seconds, others milliseconds.

### Seconds are read to the tick, except from a `double`
A JSON number, an integral number or a `decimal` is read exactly: a `decimal` has no rounding errors, so `120` is 120 seconds and not a few microseconds less. A reader that hands over .NET values may have made a `double` or a `float` of the number; it is read with `TimeSpan.FromSeconds`, and the delay may differ from it by a part of a millisecond. That does not matter for a delay: reading the value and acting on it takes longer. Reading a `double` to the tick would need more code for no gain.

### Only *RFC 3339* with an offset is read as a date
A text is matched against the shape of *RFC 3339* (section 5.6) before it is parsed, because `DateTimeOffset.TryParse` alone accepts the formats of a culture and other separators. It needs an upper-case `T` and `Z`, as *System.Text.Json* writes them, ASCII digits, and the seconds. A lower-case `t` or `z`, white space around the text, or a time without seconds is not read. A fraction longer than seven digits is cut to the ticks of a `DateTimeOffset`; `-00:00` is read as UTC; an offset beyond ±14 hours, a leap second (`:60`) and an instant outside the range of `DateTimeOffset` are not read.

Two forms are left out on purpose:
* **A date without an offset.** Taking it for UTC would be a guess, and a wrong guess ends the wait hours too early or too late. Without it, no reader needs a clock.
* **An HTTP-date.** It belongs to the `Retry-After` header, which the HTTP package parses with the `RetryConditionHeaderValue` of .NET before it creates the item. In the member of a JSON body, the format of this package has *RFC 3339* only.

### “Now” is given as a `TimeProvider`, not as a `DateTimeOffset`
`GetRemaining` and `GetRemainingSeconds` take “now” only as a `TimeProvider?`; there is no overload with a `DateTimeOffset now`. Code that has the time as a value (e.g., an orchestrator, which must not read the system clock, or a test with a fixed instant) cannot pass `null` instead, because `null` is the system clock: it wraps the value in a `TimeProvider` of three lines. An overload would save only that, and it would double the members that take “now”, make a call with `default` ambiguous, and leave the way of .NET, which gives a clock as a `TimeProvider` since .NET 8 (as *Polly* v8 does). An orchestrator that only waits needs neither: it uses `RetryAt` as the time of a durable timer. See [Clocks and tests](guides/retry-hint.md#clocks-and-tests).

## `RetryAfter`
### A sealed record class, not a struct
No hint is `null`, never an empty instance: an instance always holds a hint, `Delay` or `RetryAt` or both. A struct always has a `default` value that nobody created, which would be a hint without a value. .NET’s own type for the header, `RetryConditionHeaderValue`, is a class with a `Delta` and a `Date` too.

### No constructor for both values as they are
The public constructors take what a caller knows: a delay, a date, or a delay and when it was received. There is none that takes a delay and the end of the wait: it would have the same parameter types as the one with `receivedAt`, and a call that mixes them up would compile and give a wrong wait.

### No member for the form of the hint
Whether the source gave a delay or a date is not a member of its own (e.g., an enum): `Delay` has a value for a delay, and is `null` for a date, so `retryAfter.Delay is { } delay` gives the answer and the value. A second member would only repeat it. When a hint is read from a response and its `seconds` are not valid, only the date is kept, and nothing says that there was a delay too.

### `RetryAt` is always UTC
`RetryAt` has the offset `+00:00`, whatever offset the hint was created or read with. It is ready as the time of a durable timer, and two hints compare as instants: `07:28:00Z` equals `09:28:00+02:00`. Equal hints also have equal texts, which is how the core compares the items of two errors.

### An HTTP response gives the seconds that are left
`GetRemainingSeconds` is the time that is left in whole seconds, a fraction rounded up: the value of a `Retry-After` header. A package that writes a response does not write `RetryAt` as an HTTP-date: an instant by the clock of this machine would be compared with the clock of the client, and seconds do not depend on the two clocks agreeing (the reason of the IETF draft on the *RateLimit* header fields). The rounding is up, so the header never ends a wait early.

## Is the error retryable?
### `IsRetryable`, not `IsTransient`
The question is whether to retry, not whether the condition is temporary: a monthly quota that is used up is `LimitExceeded` and temporary, but retrying it this month does not help, so its error has a `Retryable(false)`. The items, the member of a response and the methods are named after the question (`IRetryability`, `Retryable`, `retryable`, `IsRetryable`, `IsRetryableError`).

### The answer describes the error, not the operation
`IsRetryable` answers from what the error says: its items and its category. Whether the operation is safe to repeat (idempotent, *RFC 9110*, section 9.2.2) is for the caller to know: a payment that timed out may have been made, and the error cannot tell. See [The error, not the operation](guides/retryable.md#the-error-not-the-operation).

### An error can hold several answers, and a “no” wins
An error holds one item of each type, so a `Retryable`, a `RetryAfter` and an item of an application can stand next to each other. They are not merged into one slot: that would need a rule in the core for one family of items. Whoever says no knows a reason why a retry does not help (a quota that is used up, an account that is suspended), and a hint does not take that reason away. The order in which the items were added does not matter, so two parts of an application can add them without knowing of each other. See [The rules](guides/retryable.md#the-rules).

### `IRetryability` has no time
The interface has one member, `IsRetryable`. An item of an application that knows how long to wait adds a `RetryAfter` next to itself, so the wait has one source, no rule is needed for several times, and the hint is found in another process, where the item of the application may not be. A member for the time can be added later with a default, which breaks nobody.

### An item of an application is not found by its interface in another process
There, an item is the name of its type and its text until its type is known, and the name does not say which interfaces the type implements. `IsRetryable` asks for `Retryable` and `RetryAfter` by their types; for any other item, the type has to be registered. Writing the answer of every item next to its text was not worth a change of the format of the core: an application adds a `Retryable(false)` where it matters. See [An item of your application](guides/retryable.md#an-item-of-your-application).

### No item for “retryable after a change”
A retry pipeline treats an error that needs a change first (e.g., of the request) as one that must not be retried, which is `Retryable(false)`. What has to change is for the detail of the error. An item for it can be added later without breaking anyone.

### A hint makes any error retryable
A hint says how long to wait, so the condition is temporary, whatever the category: *RFC 9110* defines `Retry-After` for any follow-up request (section 10.2.3), and a `Retry-After` on a `413 Content Too Large` says that the condition is temporary (section 15.5.14). A package that reads a response therefore reads the hint on every error status code, and leaves out what is no answer to a failed request, e.g., the `Retry-After` of a redirect (see the [design decisions of the HttpClient package](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient/blob/main/docs/design-decisions.md#the-headers-are-read-on-every-error-status-code)).

### `Critical` and `NotImplemented` are not retryable by their category
Only `Unavailable`, `Timeout` and `LimitExceeded` are retryable by their category. A `500` alone does not say whether its condition is temporary or permanent, and *RFC 9110* asks the server to say it (sections 15.5 and 15.6). Microsoft’s HTTP resilience retries every status of 500 or more, and ky and got retry 500; here, a server that knows that its error is temporary says so with a `Retryable(true)` or a hint, and an application that wants to retry anyway uses a predicate of its own in its pipeline.

## Errors of a resilience pipeline
### The types are here, the errors are created by the main package
`ResilienceErrorUris` and `ResilienceErrorTitles` live in this package, so a service or another package recognises an error of a timeout, an open circuit or a rate limiter by its type, without a reference to *Polly*. The main package creates the errors from the rejections of a pipeline. See [Errors of a resilience pipeline](guides/pipeline-errors.md).

### A type and a title, no detail and no template
Each error has a type, a title of the same name and a category. The title is the same for every occurrence of a type (*RFC 9457*, section 3.1.3), so it is a constant; the detail describes one occurrence, which only the code that creates the error knows, and that code adds it.

### The types do not answer whether to retry
All three categories are retryable by rule 3 of `IsRetryable`. Whether one error of a pipeline is retried is decided by the code that creates it, so the members tie a type to its category and title, and nothing else.

### The types are *URI Tags* of the scheme of the family
`tag:mapledev.engineer,2026-03-03:errors:result/resilience/<error-type>`: the [scheme of the Maple.Result packages](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#the-error-types-of-the-packages-are-uri-tags-of-one-scheme), with the aggregate `resilience`. A type is permanent once 3.0.0 is released: clients, also those that are not written in .NET, compare the text of a serialized error with it.

## Platform and dependencies
### .NET 10 only
The package targets `net10.0` only. Its members are declared in C# 14 extension blocks, which compile to static extension methods that every C# version and other .NET languages can call.

### The namespace is `Maple.Results.Extensions.Resilience.Abstractions`
The namespace follows the core’s `Maple.Results` (see [the reason there](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#the-namespace-is-mapleresults-not-maple)); the package ID and the assembly name stay `Maple.Result.Extensions.Resilience.Abstractions`.
