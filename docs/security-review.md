# Security review
The review of this package against the common lists of weaknesses, before version 3.0.0 (December 2026). To report a vulnerability, follow the [security policy](https://github.com/TomMaple/.github/blob/main/SECURITY.md).

Each entry is **not applicable** (why), **covered** (how) or a **finding**.

## Contents
* [What the package does with input](#what-the-package-does-with-input)
* [Findings](#findings)
* [CWE Top 25](#cwe-top-25)
* [Weaknesses in the use of resources](#weaknesses-in-the-use-of-resources)
* [OWASP Top 10](#owasp-top-10)
* [OWASP API Security Top 10](#owasp-api-security-top-10)
* [OWASP Top 10 CI/CD Security Risks](#owasp-top-10-cicd-security-risks)
* [The standards](#the-standards)
* [System.Text.Json](#systemtextjson)
* [.NET rules and guidelines](#net-rules-and-guidelines)
* [Accepted risks](#accepted-risks)

## What the package does with input
The package has no network, file, process, database or native code, and keeps no state. Input from outside the process reaches it in two places only:

| Input | Read by | Trust |
| --- | --- | --- |
| The members `retryAfter` and `retryable` of a response | `TryReadValue` | None: any service can send them |
| The text of an item from another .NET process | `TryRead` | Written by this package, but it may be damaged |

Both have one contract: a value that is not valid counts as absent and makes nothing throw. What is read becomes a `TimeSpan`, a `DateTimeOffset` or a `bool`, never a text. See [Reading the values](metadata-format.md#reading-the-values).

## Findings
| # | Finding | Severity | Status |
| --- | --- | --- | --- |
| 1 | [A hostile object was slow to read](#1-a-hostile-object-was-slow-to-read) | Low | Fixed in [#81](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/pull/81) |
| 2 | [No advice to limit the wait](#2-no-advice-to-limit-the-wait) | Low | Fixed in [#82](https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/pull/82) |

No stable version had either of them: both were fixed before 3.0.0.

### 1. A hostile object was slow to read
`JsonProperty.NameEquals` throws for a name with the escape of a lone surrogate (e.g., `"\ud800"`). The reader of `retryAfter` caught the exception, so the result was right, but each such name cost two exceptions ([CWE-400](https://cwe.mitre.org/data/definitions/400.html)). 1 MB of them took 140–170 ms to read instead of 2–4 ms, at each read. Only a service that the application calls could send them, and `Maple.Result.Extensions.HttpClient` reads at most 1 MiB of the body of an error by default.

Now such a name is recognised before it is compared, and nothing is thrown: 1 MB takes about 5 ms. The tests count the exceptions of a read.

### 2. No advice to limit the wait
A hint may ask for any wait that a `TimeSpan` holds, more than 29,000 years. This is right for the format, as the package cannot know which wait an application accepts. But an application that waits `GetRemaining()` as it is lets the other service decide how long its operation hangs, and `Task.Delay` throws for more than about 49 days. No guide said so, and the examples waited without a limit.

Now the guide has the section [Limiting the wait](guides/retry-hint.md#limiting-the-wait), and every example checks a limit first.

## CWE Top 25
The [2026 edition](https://cwe.mitre.org/top25/archive/2026/2026_cwe_top25.html).

| Weakness | Result |
| --- | --- |
| [CWE-20](https://cwe.mitre.org/data/definitions/20.html) Improper input validation | **Covered:** the type, the range and the form of every value are checked before it is used; the date is matched against the shape of *RFC 3339* and then parsed without throwing. |
| [CWE-502](https://cwe.mitre.org/data/definitions/502.html) Deserialization of untrusted data | **Covered:** `JsonDocument` reads the JSON, with its depth limit of 64. No type is created from a name in the input, and there is no reflection. |
| [CWE-79](https://cwe.mitre.org/data/definitions/79.html) Cross-site scripting | **Covered:** the package writes no HTML. It writes numbers, dates and Booleans that it formats itself, so no text of the input comes out again. |
| [CWE-200](https://cwe.mitre.org/data/definitions/200.html) Exposure of sensitive information | **Covered:** both items are public by design, and hold only a wait and a yes or no. |
| [CWE-77](https://cwe.mitre.org/data/definitions/77.html), [CWE-78](https://cwe.mitre.org/data/definitions/78.html), [CWE-89](https://cwe.mitre.org/data/definitions/89.html), [CWE-94](https://cwe.mitre.org/data/definitions/94.html) Injection of commands, SQL or code | **Not applicable** to the library, which builds none of them. For the workflows, see [CICD-SEC-4](#owasp-top-10-cicd-security-risks). |
| [CWE-121](https://cwe.mitre.org/data/definitions/121.html), [CWE-122](https://cwe.mitre.org/data/definitions/122.html), [CWE-125](https://cwe.mitre.org/data/definitions/125.html), [CWE-416](https://cwe.mitre.org/data/definitions/416.html), [CWE-787](https://cwe.mitre.org/data/definitions/787.html) Memory safety | **Not applicable:** managed code, without `unsafe` and without native calls. |
| [CWE-22](https://cwe.mitre.org/data/definitions/22.html), [CWE-98](https://cwe.mitre.org/data/definitions/98.html), [CWE-434](https://cwe.mitre.org/data/definitions/434.html), [CWE-918](https://cwe.mitre.org/data/definitions/918.html) Paths, file inclusion, uploads, server-side requests | **Not applicable:** no files and no requests. |
| [CWE-269](https://cwe.mitre.org/data/definitions/269.html), [CWE-284](https://cwe.mitre.org/data/definitions/284.html), [CWE-287](https://cwe.mitre.org/data/definitions/287.html), [CWE-288](https://cwe.mitre.org/data/definitions/288.html), [CWE-306](https://cwe.mitre.org/data/definitions/306.html), [CWE-693](https://cwe.mitre.org/data/definitions/693.html), [CWE-862](https://cwe.mitre.org/data/definitions/862.html), [CWE-863](https://cwe.mitre.org/data/definitions/863.html) Authentication, authorization and protection mechanisms | **Not applicable:** the package knows no users, permissions or protected resources. |

## Weaknesses in the use of resources
These are not in the Top 25, but they are the usual ones of a library that reads input. Measured with objects, dates and numbers of 1, 4 and 16 MB: the time grows in step with the size, by up to about 2.5 ms per MB.

| Weakness | Result |
| --- | --- |
| [CWE-400](https://cwe.mitre.org/data/definitions/400.html) Uncontrolled resource consumption | **Finding 1** and **finding 2**, fixed. |
| [CWE-407](https://cwe.mitre.org/data/definitions/407.html) Inefficient algorithmic complexity | **Covered:** a reader goes through the members of an object once for each of its two names. There is no loop inside a loop over the input. |
| [CWE-674](https://cwe.mitre.org/data/definitions/674.html) Uncontrolled recursion | **Covered:** no reader calls itself, and `JsonDocument` refuses a text that is nested deeper than 64 levels. |
| [CWE-770](https://cwe.mitre.org/data/definitions/770.html) Allocation of resources without limits | **Covered:** the memory is at most in proportion to one text of the input, never to a number in it. The size of the input itself is limited by the code that receives it (e.g., `MaxErrorContentSize` of `Maple.Result.Extensions.HttpClient`). |
| [CWE-1333](https://cwe.mitre.org/data/definitions/1333.html) Inefficient regular expression complexity | **Covered:** the only expression is bound to both ends of the text, and what follows a repetition cannot be part of it. A date of 16 MB takes about 20 ms. |

## OWASP Top 10
The [2025 edition](https://owasp.org/Top10/2025/).

| Risk | Result |
| --- | --- |
| A01 Broken Access Control | **Not applicable:** no access decisions. |
| A02 Security Misconfiguration | **Not applicable:** no configuration. For the repository, see [CICD-SEC-7](#owasp-top-10-cicd-security-risks). |
| A03 Software Supply Chain Failures | **Covered:** one dependency, `Maple.Result`, which CI enforces; see [CICD-SEC-3](#owasp-top-10-cicd-security-risks). |
| A04 Cryptographic Failures | **Not applicable:** no cryptography and no secrets. |
| A05 Injection | **Covered:** see CWE-79 and CWE-94 above. |
| A06 Insecure Design | **Finding 2**, fixed. Also considered: a retry of an operation that is not idempotent, which the guide [Is the error retryable?](guides/retryable.md#the-error-not-the-operation) leaves to the caller. |
| A07 Authentication Failures | **Not applicable:** no authentication. |
| A08 Software or Data Integrity Failures | **Covered:** see CWE-502 above and [CICD-SEC-9](#owasp-top-10-cicd-security-risks). |
| A09 Security Logging and Alerting Failures | **Not applicable:** the package does not log. The text of an item (`ToString`) holds nothing secret. |
| A10 Mishandling of Exceptional Conditions | **Finding 1**, fixed. Otherwise covered: every range is checked before a calculation, so no value overflows, and only the expected exceptions are caught. |

## OWASP API Security Top 10
The [2023 edition](https://owasp.org/API-Security/editions/2023/en/0x11-t10/). The package sends and receives nothing itself, but it reads members of the responses of other services.

| Risk | Result |
| --- | --- |
| API4 Unrestricted Resource Consumption | **Finding 1**, fixed. Otherwise covered: 1 MB of digits, of nested arrays or of a malformed date is answered in less than 3 ms. The regular expression has no ambiguous repetition, so it does not backtrack. |
| API10 Unsafe Consumption of APIs | **Finding 2**, fixed. Otherwise covered by the validation above. |
| API1, API2, API3, API5 Authorization and authentication | **Not applicable:** no users and no objects of users. |
| API6, API7, API8, API9 Business flows, server-side requests, configuration, inventory | **Not applicable:** the package has no endpoint. |

## OWASP Top 10 CI/CD Security Risks
The [list](https://owasp.org/www-project-top-10-ci-cd-security-risks/), checked against the workflows and the settings of the repository. OpenSSF Scorecard and *zizmor* check the workflows continuously.

| Risk | Result |
| --- | --- |
| CICD-SEC-1 Insufficient flow control | **Covered:** `main` takes only pull requests with signed commits and the required checks, without a bypass; only an administrator creates a `v*` tag. See the [accepted risks](#accepted-risks) for the approvals. |
| CICD-SEC-2 Identity and access management | **Covered:** one maintainer, no other collaborator, no deploy key and no webhook. |
| CICD-SEC-3 Dependency chain abuse | **Covered:** actions are pinned to a commit SHA, which the repository enforces; packages are restored in locked mode with their hashes; Dependabot waits 7 days before it proposes a version. The library has no lock file, but the one of the unit tests has the hash of `Maple.Result`. |
| CICD-SEC-4 Poisoned pipeline execution | **Covered:** no `pull_request_target`; a pull request of a fork gets a read-only token and no secret; values from outside reach a script as environment variables, never as part of its text. |
| CICD-SEC-5 Pipeline-based access controls | **Covered:** no permission by default, and each job names its own. Only the job `publish` can publish, in an environment that is limited to `v*` tags, and it builds nothing. |
| CICD-SEC-6 Credential hygiene | **Covered:** NuGet trusted publishing, so no API key is stored; the token is not left in the checkout; push protection for secrets is on. |
| CICD-SEC-7 System configuration | **Covered:** the default token is read-only, and only the listed actions may run. |
| CICD-SEC-8 Third-party services | **Covered:** five third-party actions are allowed, none of them in a job that can publish the package, except the login of NuGet itself. |
| CICD-SEC-9 Artifact integrity | **Covered:** the package has a signed provenance attestation, and a run that is repeated never replaces a published package. |
| CICD-SEC-10 Logging and visibility | **Covered** by the logs of GitHub Actions and the audit log of GitHub. |

## The standards
The *Security Considerations* of the standards that the package follows, where they apply to it.

| Standard | Result |
| --- | --- |
| [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110#section-17) (HTTP, `Retry-After`) | **Covered:** it warns of protocol elements of any length (section 17.5); see the resources above. It sets no upper limit for the wait of `Retry-After` (section 10.2.3), which is finding 2. |
| [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457#section-5) (problem details) | **Covered:** it warns of details that help an attacker. The two items and the titles of the pipeline errors name no pipeline, host or configuration. |
| [RFC 8259](https://www.rfc-editor.org/rfc/rfc8259) (JSON) | **Covered:** no text is evaluated (section 12). It leaves two cases to each reader: for a repeated name (section 4), the last value counts, as in the core; a text that is not valid Unicode (section 8.2) is not read, and throws nothing. |
| [RFC 3339](https://www.rfc-editor.org/rfc/rfc3339#section-7) and [RFC 9557](https://www.rfc-editor.org/rfc/rfc9557#section-7) (dates) | **Covered:** a local time zone can tell when a system is less watched. The date is always written in UTC, whatever the offset that it was created with. |
| [RFC 4151](https://www.rfc-editor.org/rfc/rfc4151#section-3) (*tag* URIs) | **Covered:** the types are constants. Any service can send any type, so a type says what an error means, not who created it. |
| [RFC 6585](https://www.rfc-editor.org/rfc/rfc6585#section-7) (`429`) | **Not applicable:** the package sends no responses. |

## System.Text.Json
The [threat model](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Text.Json/docs/ThreatModel.md) of the library that reads and writes the JSON says what it leaves to its callers.

* **Reading:** the package uses `JsonDocument` with its default options, so comments and trailing commas are refused. It creates no types from the input, and the exceptions, whose messages can hold a part of the input, are caught and not passed on.
* **Writing:** the package uses the encoder `UnsafeRelaxedJsonEscaping`, so that the `+` of an offset is written as it is. The threat model warns of it for output that goes into HTML. Here nothing needs an escape: the text has only the fixed names, digits and the characters of a number and a date.

## .NET rules and guidelines
* **Analyzers:** the build with every rule of the categories *Security*, *Reliability* and *Usage* (`CA2xxx`, `CA3xxx`, `CA5xxx`) reports nothing on the library. CodeQL runs its `security-and-quality` queries on every change of the code.
* **[Secure coding guidelines](https://learn.microsoft.com/dotnet/standard/security/secure-coding-guidelines):** numbers and dates are read and written with the invariant culture, texts are compared ordinally, and the items are immutable, so they are safe to share between threads.
* **Packages:** neither the library nor the tests use a package with a known vulnerability.

## Accepted risks
* **No required approval of a pull request:** there is one maintainer; see the [shared conventions](https://github.com/TomMaple/.github/blob/main/conventions.md).
* **Minor and patch updates of Dependabot merge automatically**, also of `Maple.Result`, after the required checks. Nothing is published by a merge: a release is a manual step.
* **ReportGenerator** is installed by version, without a hash, in a job with a read-only token whose package is not published.
