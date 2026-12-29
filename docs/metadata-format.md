# Format of the Extension Items

How the two items of this package are written: the retry hint of an `Error` ([RetryAfter](Reference/RetryAfter/RetryAfter.md)) and the explicit answer to whether the operation may be retried ([Retryable](Reference/Retryable/Retryable.md)). Every package that writes or reads them follows this format, so a hint written by one service is read the same way by another, also by a client that is not written in .NET.

## Contents
* [Example](#example)
* [In an HTTP response](#in-an-http-response)
* [Members](#members)
* [`retryAfter`](#retryafter)
* [`retryable`](#retryable)
* [Between .NET processes](#between-net-processes)
* [Reading the values](#reading-the-values)
* [Standards](#standards)

## Example
A rate limiter answered `429 Too Many Requests` with `Retry-After: 120` at 07:26:00 UTC:
```csharp
var receivedAt = new DateTimeOffset(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);

var error = ErrorBuilder.LimitExceeded(ResilienceErrorUris.RateLimited, ResilienceErrorTitles.RateLimited)
    .Set(new RetryAfter(TimeSpan.FromSeconds(120), receivedAt))
    .Build();
```

In a response, the hint can be an extension member of a problem details object, the `Retry-After` header, or both (see [In an HTTP response](#in-an-http-response)). The extension member:
```json
{
  "type": "tag:mapledev.engineer,2026-03-03:errors:result/resilience/rate-limited",
  "title": "The rate limit was exceeded.",
  "status": 429,
  "retryAfter": {
    "seconds": 120,
    "at": "2026-10-21T07:28:00+00:00"
  }
}
```

A service that reads this member later, e.g., at 07:27:30, waits the 30 seconds that are left, not 120 seconds again.

## In an HTTP response
The package that writes the response decides which of these it writes, and documents it:

| Item | Extension member of a problem details object (*RFC 9457*) | HTTP header |
| --- | --- | --- |
| `RetryAfter` | `retryAfter`: the delay, the end of the wait or both, as given | `Retry-After` (*RFC 9110*): the time that is left when the response is written, in whole seconds |
| `Retryable` | `retryable` | none: no standard header says it |

* **The header** is what any HTTP client, proxy or library knows, also one that does not read the body. It has less than the member: neither the fraction of a second nor the end of the wait, so its reader has to keep when it received the response.
* **The extension member** has the whole hint, and stays with the error when the body is stored or passed on without its headers.

The rest of this page describes the extension members and the text between .NET processes. The header has the format of *RFC 9110*: `GetRemainingSeconds` gives its value, and the package that reads a response parses it and creates the item (see [Retry hint](guides/retry-hint.md)). For the extension members in general, see [Extension items](https://github.com/TomMaple/Maple.Result/blob/main/docs/problem-details.md#extension-items-extension-members) in the problem details format of the core.

## Members
| Item | Suggested name | Value |
| --- | --- | --- |
| `RetryAfter` | `retryAfter` | An object with `seconds`, `at` or both |
| `Retryable` | `retryable` | `true` or `false` |

The names of the members and the form of the values are a contract, so they never change; a new member of the object is an addition, and a reader ignores one that it does not know. The package that writes a response may put a value under another name, and documents it then.

## `retryAfter`
An object with one of these members, or both:

| Member | JSON | Value | Written for |
| --- | --- | --- | --- |
| `seconds` | number, may have a fraction | The delay as the source gave it, from `0` to `922337203685.4775807` (`TimeSpan.MaxValue` in seconds) | `new RetryAfter(delay)`, `new RetryAfter(delay, receivedAt)` |
| `at` | string | When the wait ends: a UTC date and time, `yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz` | `new RetryAfter(retryAt)`, `new RetryAfter(delay, receivedAt)` |

A member without a value is left out; it is never written as `null`. When both are there, `at` says when the wait ends, and `seconds` says what the source gave. The time that is left is never more than `seconds`, so a client whose clock is behind the one that wrote `at` waits the `seconds`, not longer.

### `seconds`
* The seconds have their fraction, to the tick of a `TimeSpan` (100 ns), as given: 1.5 seconds are written as `1.5`, and whole seconds as a whole number, e.g., `120`. A client reads the value as a number, not as an integer.
* A serializer may write a whole number with a fraction of zeros (`120.0`): both are the same JSON number (*RFC 8259*, section 6), and both are read.
* A delay counts from the moment it was received (*RFC 9110*, section 10.2.3). Alone, it says nothing about that moment, so a reader counts it from the moment it reads: this is right for an error that is created once and reused (e.g., a static field), and wrong for a delay that was received, which also has `at`.

Only the `Retry-After` header has whole seconds; where a hint becomes that header again, `GetRemainingSeconds` rounds the time that is left up to whole seconds.

### `at`
E.g., `2026-10-21T07:28:00+00:00` or `2026-10-21T07:28:01.5+00:00`:
* the time is in UTC, to the tick, as given: the fraction of a second is written only when there is one, without its trailing zeros (up to seven digits);
* the offset is always `+00:00`, never `Z`: by *RFC 9557*, section 2, `+00:00` says that UTC is the reference, while `Z` says that the local offset is unknown;
* it is an *RFC 3339* date and time (section 5.6), which any JSON client can parse;
* it may be in the past: the wait is over.

When the end of the wait would be beyond `DateTimeOffset.MaxValue`, only `seconds` is written.

## `retryable`
The explicit answer to whether the operation may be retried. `false` forbids a retry, also with a retry hint; `true` makes the error retryable, unless another item says no (see [Is the error retryable?](guides/retryable.md#the-rules)).

## Between .NET processes
A serializer of the family writes an item with the full name of its type and its text, which is the JSON of the same value without white space:

| Type | Text, e.g. |
| --- | --- |
| `Maple.Results.Extensions.Resilience.Abstractions.RetryAfter` | `{"seconds":120,"at":"2026-10-21T07:28:00+00:00"}` |
| `Maple.Results.Extensions.Resilience.Abstractions.Retryable` | `false` |

The names of the types are a contract too. The two items are found by them without being registered.

## Reading the values
The formats are the same in both places. They differ in what happens to a value that is not valid:
* **The text of another .NET process** is read all or nothing (`TryRead`): one part that is not valid makes the item unreadable. The item then counts as absent, and it stays in the error as it was.
* **A member of a response**, which any service can have written, keeps its valid part (`TryReadValue`): `{"seconds": 120, "at": "2026-10-21T07:28:00"}` is 120 seconds without a date. Without a valid part, there is no hint.

| Value | Read | Not read |
| --- | --- | --- |
| `seconds` | A number that is not negative and fits a `TimeSpan`, with or without a fraction | A negative number, one that is too large, a string (`"120"`) |
| `at` | An *RFC 3339* text with an upper-case `T`, any fraction of a second, and `Z` or a numeric offset, also when it has passed | A date without an offset, an HTTP-date, a number, any other text |
| `retryable` | `true` or `false` | Anything else, e.g., the text `"true"`, `1` or `null` |

* The names `retryAfter` and `retryable` are found whatever their case in a response (e.g., `RetryAfter`), as the core reads every member. The names `seconds` and `at` are written exactly so.
* `null` for `seconds` or `at` counts as missing.
* When a name is repeated, the last value counts, also when it is not valid.
* A member of the object with another name is ignored, whatever it holds.
* A number alone (`"retryAfter": 120`) is not read, as its unit is not known.
* A text that is not valid Unicode (e.g., the escape of a lone surrogate, `\ud800`) is a value that is not valid.
* When a reader hands over .NET values instead of JSON, `seconds` is read from a `decimal`, a `double`, a `float` and the integer types from `sbyte` to `ulong`, and from no other numeric type (e.g., `Half`, `Int128`, `BigInteger` or `nint`). From a `double` or a `float`, the delay may differ from the value by a part of a millisecond, which does not matter for a delay.

No value makes the reading throw, because it can come from another service.

## Standards
| Standard | What it defines here |
| --- | --- |
| [RFC 9110, section 10.2.3](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.3) | The `Retry-After` header: a delay in whole seconds (`delay-seconds`) or an HTTP-date, for any follow-up request. |
| [RFC 9110, section 5.6.7](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.7) | The HTTP-date of the header, e.g., `Wed, 21 Oct 2026 07:28:00 GMT`. |
| [RFC 9110, section 15.6.4](https://www.rfc-editor.org/rfc/rfc9110#section-15.6.4) and [section 15.5.14](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.14) | `503 Service Unavailable` and `413 Content Too Large`, which may carry the header to say how long the condition lasts. |
| [RFC 6585, section 4](https://www.rfc-editor.org/rfc/rfc6585#section-4) | `429 Too Many Requests`, which may carry the header to say how long to wait. |
| [RFC 3339, section 5.6](https://www.rfc-editor.org/rfc/rfc3339#section-5.6) | The date and time format of `at`, with its fraction of a second. |
| [RFC 8259, section 6](https://www.rfc-editor.org/rfc/rfc8259#section-6) | JSON numbers: `120` and `120.0` are the same number, so a serializer may write whole `seconds` either way. |
| [RFC 9557, section 2](https://www.rfc-editor.org/rfc/rfc9557#section-2) | Why the offset is `+00:00`: it says that UTC is the reference, while `Z` says that the local offset is unknown. |
| [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) | Problem Details for HTTP APIs, which `Error` follows; the public items of an error, the retry hint included, are extension members of a problem details object. |
