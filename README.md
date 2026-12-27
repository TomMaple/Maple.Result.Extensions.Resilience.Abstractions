[![NuGet Version](https://img.shields.io/nuget/vpre/Maple.Result.Extensions.Resilience.Abstractions?label=Maple.Result.Extensions.Resilience.Abstractions%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.Resilience.Abstractions/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Maple.Result.Extensions.Resilience.Abstractions)](https://www.nuget.org/packages/Maple.Result.Extensions.Resilience.Abstractions/)
[![CI](https://img.shields.io/github/actions/workflow/status/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/ci.yml?branch=main&label=CI)](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/actions/workflows/ci.yml?query=branch%3Amain)
[![GitHub last commit](https://img.shields.io/github/last-commit/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/main)](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/commits/main/)
[![License: MIT](https://img.shields.io/github/license/TomMaple/Maple.Result.Extensions.Resilience.Abstractions)](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/LICENSE)
[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/badge)](https://scorecard.dev/viewer/?uri=github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/18128/badge)](https://www.bestpractices.dev/projects/18128)

# Maple.Result.Extensions.Resilience.Abstractions
The contracts shared by the resilience packages of [Maple.Result](https://github.com/TomMaple/Maple.Result): the **retry hint** of an `Error` (how long to wait before the operation is retried), whether the error **may be retried** at all, and the types and titles of the **errors of a resilience pipeline**.

Check also:
* [![Maple.Result](https://img.shields.io/nuget/vpre/Maple.Result?label=Maple.Result%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result/)
* [![Maple.Result.Extensions.AspNetCore](https://img.shields.io/nuget/v/Maple.Result.Extensions.AspNetCore?label=Maple.Result.Extensions.AspNetCore%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.AspNetCore/)
* [![Maple.Result.Extensions.MinimalApi](https://img.shields.io/nuget/v/Maple.Result.Extensions.MinimalApi?label=Maple.Result.Extensions.MinimalApi%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.MinimalApi/)
* [![Maple.Result.Extensions.Functions.Worker](https://img.shields.io/nuget/v/Maple.Result.Extensions.Functions.Worker?label=Maple.Result.Extensions.Functions.Worker%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker/)
* [![Maple.Result.Extensions.Functions.Worker.AspNetCore](https://img.shields.io/nuget/v/Maple.Result.Extensions.Functions.Worker.AspNetCore?label=Maple.Result.Extensions.Functions.Worker.AspNetCore%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.Functions.Worker.AspNetCore/)
* [![Maple.Result.Extensions.HttpClient](https://img.shields.io/nuget/v/Maple.Result.Extensions.HttpClient?label=Maple.Result.Extensions.HttpClient%20%E2%80%94%20nuget)](https://www.nuget.org/packages/Maple.Result.Extensions.HttpClient/)
* [![Maple.Result.Extensions.Resilience](https://img.shields.io/badge/Maple.Result.Extensions.Resilience%20%E2%80%94%20nuget-coming%20soon-lightgrey)](https://github.com/TomMaple/Maple.Result.Extensions.Resilience)
* [![Maple.Result.Serialization.SystemTextJson](https://img.shields.io/badge/Maple.Result.Serialization.SystemTextJson%20%E2%80%94%20nuget-coming%20soon-lightgrey)](https://github.com/TomMaple/Maple.Result.Serialization.SystemTextJson)
* [![Maple.Result.Serialization.NewtonsoftJson](https://img.shields.io/badge/Maple.Result.Serialization.NewtonsoftJson%20%E2%80%94%20nuget-coming%20soon-lightgrey)](https://github.com/TomMaple/Maple.Result.Serialization.NewtonsoftJson)

> [!IMPORTANT]
> The package is a **pre-release of 3.0**, for `Maple.Result` 3.0. Its API may still change before 3.0.0; a release candidate lists its changes in the [releases](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/releases).

## Contents
* [Why this package?](#why-this-package)
* [Installation](#installation)
* [Quick start](#quick-start)
* [Features](#features)
* [Related packages](#related-packages)
* [FAQ](#faq)
* [Documentation](#documentation)
* [Give it a star ⭐](#give-it-a-star-)
* [Contributing](#contributing)
* [License](#license)

## Why this package?
A failed operation often says when to try again: a `429 Too Many Requests` or a `503 Service Unavailable` with a `Retry-After` header, a rate limiter that rejects a call. The packages of Maple.Result turn such a response into an `Error` and back, so they have to agree on how the error carries the hint. This package is that agreement:
* **one format** for the hint, an extension item of an `Error`, which every package writes and reads the same way, also a client that is not written in .NET ([Format of the extension items](docs/metadata-format.md)),
* **a hint that keeps its meaning**: a delay counts from the moment it was received (*RFC 9110*), so a service that reads the error later waits the time that is really left, not the full delay again,
* **one answer to “may I retry?”**, from what the error says explicitly, its hint or its category,
* **the errors of a resilience pipeline** (a timeout, an open circuit, a rate limiter), recognisable without a reference to *Polly*,
* **no dependencies** but `Maple.Result`: no *Polly*, no `Microsoft.Extensions.*`, so an HTTP package can reference it without bringing a resilience library along,
* Native AOT and trimming compatibility.

## Installation
Add the `Maple.Result.Extensions.Resilience.Abstractions` package to your project using the Package Manager in your IDE or the *dotnet* tool in the console:

```shellscript
dotnet add package Maple.Result.Extensions.Resilience.Abstractions --prerelease
```

The types and the extension methods are in one namespace:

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

See [Limiting the wait](docs/guides/retry-hint.md#limiting-the-wait).

Write it into a `Retry-After` header:
```csharp
if (result.GetRetryAfter() is { } retryAfter)
{
    response.Headers.RetryAfter = retryAfter.GetRemainingSeconds().ToString(CultureInfo.InvariantCulture);
}
```

## Features
* **[Retry hint](docs/guides/retry-hint.md)** — `RetryAfter`, an item for a delay that was received, a date, or a delay whose start is not known, with the time that is left (`GetRemaining`), the value for a header (`GetRemainingSeconds`) and when the wait ends (`RetryAt`); `GetRetryAfter` reads it from a failed result.
* **[Is the error retryable?](docs/guides/retryable.md)** — `IsRetryable` and `IsRetryableError`: the items of the error, or its category; `Retryable` to say it explicitly, and `IRetryability` for an item of your application.
* **[Errors of a resilience pipeline](docs/guides/pipeline-errors.md)** — `ResilienceErrorUris` and `ResilienceErrorTitles` for a timeout, an open circuit and a rate limiter.
* **[Format of the extension items](docs/metadata-format.md)** — the members `retryAfter` and `retryable` of a response, the form of their values, and what is read.

## Related packages
| Package | Purpose |
| ------- | ------- |
| [Maple.Result](https://github.com/TomMaple/Maple.Result) | The *Result* pattern for .NET: `Result`, `Result<T>` and `Error`, which this package extends. |
| [Maple.Result.Extensions.Resilience](https://github.com/TomMaple/Maple.Result.Extensions.Resilience) | Helpers for the retry pipeline of an application, with *Polly* behind them; it builds on this package. **Coming soon** (not on NuGet yet). |
| [Maple.Result.Extensions.HttpClient](https://github.com/TomMaple/Maple.Result.Extensions.HttpClient) | Maps an `HttpClient` response to a *Result*; its version for 3.0 adds the `Retry-After` header of a response as the hint. |
| [Maple.Result.Extensions.AspNetCore](https://github.com/TomMaple/Maple.Result.Extensions.AspNetCore), [MinimalApi](https://github.com/TomMaple/Maple.Result.Extensions.MinimalApi), [Functions.Worker](https://github.com/TomMaple/Maple.Result.Extensions.Functions.Worker), [Functions.Worker.AspNetCore](https://github.com/TomMaple/Maple.Result.Extensions.AspNetCore) | Map a *Result* to an HTTP response; their versions for 3.0 write the hint as the `Retry-After` header. |
| [Maple.Result.Serialization.SystemTextJson](https://github.com/TomMaple/Maple.Result.Serialization.SystemTextJson), [NewtonsoftJson](https://github.com/TomMaple/Maple.Result.Serialization.NewtonsoftJson) | Converters that write and read `Result`, `Result<T>` and `Error` as JSON. **Coming soon** (not on NuGet yet). |

> [!WARNING]
> This package needs `Maple.Result` 3.0. The HTTP packages on NuGet are still built for an earlier version of it: do not use them together with this package before their versions for 3.0 are released.

## FAQ
The [design decisions](docs/design-decisions.md) list everything that the package leaves out or does differently, why, and what to use instead.

### Why is this a package of its own?
The HTTP packages need the hint, and an application wants helpers for its retry pipeline, which need *Polly*. One package would push *Polly* into every HTTP package, so there are two: this one with the contracts and the logic, and [Maple.Result.Extensions.Resilience](https://github.com/TomMaple/Maple.Result.Extensions.Resilience), a thin adapter to *Polly*.

### Why does the hint have two values?
A delay counts from the moment it was received. The seconds keep what the source gave, and the date keeps when the wait ends, so a reader that comes later knows the time that is left. A plain delay, e.g., of an error in a static field, has no moment, so it has no date. See [`retryAfter`](docs/metadata-format.md#retryafter).

### Why is there no `WithRetryAfter` method?
The hint is an extension item, and the core has the methods for every item: `error.With(new RetryAfter(…))`, `builder.Set(new RetryAfter(…))` and `error.TryGet<RetryAfter>(…)`. A method for each item would only repeat them.

### Why `+00:00` and not `Z`?
By *RFC 9557*, `+00:00` says that UTC is the reference, while `Z` says that the local offset is unknown. Both are valid *RFC 3339*, and both are read.

### Does `IsRetryable` tell me that I can repeat the request?
No. It describes the **error**: whether the condition is temporary. Whether the operation is safe to repeat (idempotent, *RFC 9110*, section 9.2.2) is for the caller to know: e.g., a payment that timed out may have been made. See [The error, not the operation](docs/guides/retryable.md#the-error-not-the-operation).

## Documentation
### Guides
* [Retry hint](docs/guides/retry-hint.md) — adding and reading how long to wait before the operation is retried
* [Is the error retryable?](docs/guides/retryable.md) — the rules of `IsRetryable`, the explicit answer, and items of your application
* [Errors of a resilience pipeline](docs/guides/pipeline-errors.md) — the types and titles of a timeout, an open circuit and a rate limiter
* [Format of the extension items](docs/metadata-format.md) — the members, the form of their values, and what is read
* [Goals](docs/goals.md) — what this package aims for
* [Design decisions](docs/design-decisions.md) — what the package leaves out on purpose, and why
* [Security review](docs/security-review.md) — the package against the CWE Top 25, the OWASP Top 10 and other lists of weaknesses

### Reference
* [Maple.Results.Extensions.Resilience.Abstractions](docs/Reference/namespace.md) — the items `RetryAfter` and `Retryable`, the extension methods and the error types

### Standards
| Standard | What it defines here |
| --- | --- |
| [RFC 9110, section 10.2.3](https://www.rfc-editor.org/rfc/rfc9110#section-10.2.3) | The `Retry-After` header: a delay in whole seconds (`delay-seconds`) or an HTTP-date, for any follow-up request. |
| [RFC 9110, section 5.6.7](https://www.rfc-editor.org/rfc/rfc9110#section-5.6.7) | The HTTP-date of the header, e.g., `Wed, 21 Oct 2026 07:28:00 GMT`. |
| [RFC 9110, section 15.6.4](https://www.rfc-editor.org/rfc/rfc9110#section-15.6.4) and [section 15.5.14](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.14) | `503 Service Unavailable` and `413 Content Too Large`, which may carry the header to say how long the condition lasts. |
| [RFC 6585, section 4](https://www.rfc-editor.org/rfc/rfc6585#section-4) | `429 Too Many Requests`, which may carry the header to say how long to wait. |
| [RFC 3339, section 5.6](https://www.rfc-editor.org/rfc/rfc3339#section-5.6) | The date and time format of the end of the wait (`at`). |
| [RFC 9557, section 2](https://www.rfc-editor.org/rfc/rfc9557#section-2) | Why the offset is `+00:00`: it says that UTC is the reference, while `Z` says that the local offset is unknown. |
| [RFC 4151](https://www.rfc-editor.org/rfc/rfc4151) | The *tag* URIs of the error types, in the [scheme of the Maple.Result packages](https://github.com/TomMaple/Maple.Result/blob/main/docs/design-decisions.md#the-error-types-of-the-packages-are-uri-tags-of-one-scheme): `tag:mapledev.engineer,2026-03-03:errors:result/resilience/<error-type>`. |
| [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) | Problem Details for HTTP APIs, which `Error` follows; its public items, the retry hint included, are extension members of a problem details object. |

## Give it a star ⭐
Do you like it? Show your support by giving this project a star!

## Contributing
Questions, ideas and contributions are welcome:
* [Discussions](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/discussions) — questions and ideas,
* [Issues](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/issues/new/choose) — bug reports and feature requests,
* [Contributing guide](https://github.com/TomMaple/.github/blob/main/CONTRIBUTING.md) — how to propose a change, and the [conventions](docs/conventions.md) of this repository, which win over it,
* [Releasing](docs/releasing.md) — how a version is prepared and published,
* [Code of Conduct](https://github.com/TomMaple/.github/blob/main/CODE_OF_CONDUCT.md),
* [Security policy](https://github.com/TomMaple/.github/blob/main/SECURITY.md) — report vulnerabilities privately, never in a public issue.

## License
Maple.Result.Extensions.Resilience.Abstractions is licensed under the [MIT License](LICENSE).
