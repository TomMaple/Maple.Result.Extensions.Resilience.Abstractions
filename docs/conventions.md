# Conventions
This repository follows the shared [conventions](https://github.com/TomMaple/.github/blob/main/conventions.md) of the `Maple.*`
repositories and the [contributing guide](https://github.com/TomMaple/.github/blob/main/CONTRIBUTING.md). This file has only what is specific to this repository,
and wins over both; a shared rule is changed there, not here.

## Git
1. Required checks: `newer-sdk` too. On a pull request without code changes (e.g., only `docs/`) it is skipped, which
   counts as passed. The job `reference` checks the reference pages on every pull request, also on one that changes only
   the documentation.
1. `newer-sdk` builds and tests with the .NET SDK after the one of `build` (now .NET 11), because consumers may compile
   against the package with a newer compiler than ours.
1. `build` also fails when the library references a package other than `Maple.Result`, directly or transitively
   (`ALLOWED_PACKAGES` in `ci.yml`): the package must not bring *Polly* or `Microsoft.Extensions.*` to the packages that
   reference it.
1. `build` also publishes the Native AOT test application (`tests/Maple.Result.Extensions.Resilience.Abstractions.Tests.Aot`)
   and runs it: a trim or AOT warning, or a scenario that fails, fails the job.

## C#
1. Source code
	* A regular expression is a `static readonly Regex` field, not a `[GeneratedRegex]`: the generated code is counted by
	  the coverage and cannot be covered by the tests.
	* The constructor of an item rejects invalid input. `TryRead` and `TryReadValue` never throw for a value, because it
	  can come from another service: a value that is not readable counts as absent.
	* Formatting: the rules are in `.editorconfig` and in the shared conventions. The job `build` checks them in three steps,
	  which also run before opening a pull request:

	  | Command | Checks |
	  | --- | --- |
	  | `dotnet format --verify-no-changes` | Indentation, spaces, `using` directives and the code style rules of .NET |
	  | `python .github/scripts/check_formatting.py` | What no tool knows: lines up to 160 characters; `&&`, `\|\|`, a `??` chain and `?? throw` at the start of a line; the `=>` of a method on a new line; no empty line before the `return` of a block of two one-line statements; no `(await …).Member`; in `src`, simple arguments and initializer values |
	  | `dotnet jb cleanupcode` (see below) | What ReSharper applies: the wrapping (e.g., one operand of `?:` per line), and the empty line after a statement that spans several lines |

	  ReSharper reformats the files, so commit first and look at the difference. Its version is in `.config/dotnet-tools.json`;
	  `dotnet tool restore` installs it:

	  ```shell
	  dotnet jb cleanupcode Maple.Result.Extensions.Resilience.Abstractions.slnx --profile="Built-in: Reformat Code" --include="**/*.cs"
	  ```

	  The profile is *Reformat Code*, not *Full Cleanup*, which reorders the members against the shared conventions.
	* Left to the review, as no step checks them: the chained calls in `src`, the empty line before the control-flow statement
	  of a longer block and after the guards, and the regions with the order of the members.
1. Tests
	* One unit test project, `tests/Maple.Result.Extensions.Resilience.Abstractions.Tests.Unit`, and the Native AOT test
	  application, `tests/Maple.Result.Extensions.Resilience.Abstractions.Tests.Aot`: a console application without a test
	  framework that runs the public API as a published Native AOT binary (CI runs it; `dotnet run` runs it without AOT).
	  A new public member that reads or writes a value gets a scenario there.
	* A `null` row of a `TheoryData` is written `null!`.
	* The `TimeProvider` of a test that depends on the time is `FixedTimeProvider`, with a fixed “now”.

## Compatibility
1. The full names of the item types, their member names, the form of their values, and the error types and titles are a
   contract with other packages and with non-.NET clients that read a serialized error
   ([Format of the extension items](metadata-format.md)): they never change. A new member of a value is an addition, and
   the items keep reading what an earlier version wrote.
1. `dotnet pack` validates the public API against the baseline version (see [Releasing](releasing.md#package-validation)).

## Documentation
1. The written form of the items is in [Format of the extension items](metadata-format.md).
1. What the package itself leaves out is in the [design decisions](design-decisions.md).

## Not used, and why
1. A lock file for the Native AOT test application, for the same reason as for the library (see the shared conventions):
   `PublishAot` adds packages in the version of the installed runtime.
