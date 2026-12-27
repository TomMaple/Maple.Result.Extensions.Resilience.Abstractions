// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions.Tests.Aot.TestingInfrastructure;
using Maple.Results.Extensions.Resilience.Abstractions.Tests.Aot.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.Resilience.Abstractions.Tests.Aot.TestingInfrastructure.Helpers;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Aot;

/// <summary>
/// The uses of the public API that must work in a Native AOT application: the retry hint and the explicit answer in the process, sent to
/// another process and in a response, the rules of <c>IsRetryable</c>, and the errors of a resilience pipeline. The rules themselves are
/// tested by the unit tests.
/// </summary>
internal static class Scenarios
{
    #region consts

    private static readonly DateTimeOffset ReceivedAt = new(2026, 10, 21, 7, 26, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset RetryAt = new(2026, 10, 21, 7, 28, 0, TimeSpan.Zero);

    private static readonly ErrorUri TypeUri = ErrorUri.Tag("tag:example.com,2026:errors:aot");

    #endregion

    internal static IReadOnlyList<Scenario> GetAll()
    {
        return
        [
            new Scenario("Reflection-based System.Text.Json is off", CheckReflectionIsOff),
            new Scenario("Creates a hint with a delay that was received", CreateReceivedDelay),
            new Scenario("Creates a hint with a date", CreateDate),
            new Scenario("Creates a hint with a delay whose start is not known", CreateDelay),
            new Scenario("Throws ArgumentOutOfRangeException for a negative delay", CreateNegativeDelay),
            new Scenario("Reads the hint of a failed Result and Result<T>", ReadHintOfResult),
            new Scenario("Tells whether an error is retryable by its items and its category", TellIsRetryable),
            new Scenario("Asks an item of the application", AskApplicationItem),
            new Scenario("Reads both items of an error from another process", ReadItemsFromAnotherProcess),
            new Scenario("Does not read a damaged text from another process", ReadDamagedText),
            new Scenario("Reads both items from the JSON body of a response", ReadItemsFromResponse),
            new Scenario("Keeps the valid part of a hint in the JSON body of a response", ReadPartOfHintFromResponse),
            new Scenario("Gives the values of both items to a package that writes a response", WriteValuesToResponse),
            new Scenario("Has the types and titles of the errors of a resilience pipeline", CheckPipelineErrors)
        ];
    }

    #region scenarios

    private static void AskApplicationItem()
    {
        // Arrange
        var error = Error.Unavailable(TypeUri, "The account is suspended.")
            .With(new RetryAfter(RetryAt))
            .With(new AccountSuspendedFake("unpaid"));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        Expect.True(!isRetryable);
    }

    private static void CheckPipelineErrors()
    {
        // Arrange
        const string Scheme = "tag:mapledev.engineer,2026-03-03:errors:result/resilience/";

        // Act
        var error = Error.Unavailable(ResilienceErrorUris.CircuitOpen, ResilienceErrorTitles.CircuitOpen);

        // Assert
        Expect.Equal(ErrorUri.Tag(Scheme + "circuit-open"), error.TypeUri);
        Expect.Equal(ErrorUri.Tag(Scheme + "rate-limited"), ResilienceErrorUris.RateLimited);
        Expect.Equal(ErrorUri.Tag(Scheme + "timeout"), ResilienceErrorUris.Timeout);
        Expect.Equal("The circuit breaker is open.", error.Title);
        Expect.Equal("The rate limit was exceeded.", ResilienceErrorTitles.RateLimited);
        Expect.Equal("The operation timed out.", ResilienceErrorTitles.Timeout);
    }

    private static void CheckReflectionIsOff()
    {
        Expect.True(!JsonSerializer.IsReflectionEnabledByDefault);
    }

    private static void CreateDate()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(RetryAt.AddSeconds(-1.5));

        // Act
        var hint = new RetryAfter(RetryAt.ToOffset(TimeSpan.FromHours(2)));

        // Assert
        Expect.Equal(RetryAfterKind.Date, hint.Kind);
        Expect.Equal(null, hint.Delay);
        Expect.Equal(RetryAt, hint.RetryAt);
        Expect.Equal(TimeSpan.Zero, hint.RetryAt!.Value.Offset);
        Expect.Equal(TimeSpan.FromSeconds(1.5), hint.GetRemaining(timeProvider));
        Expect.Equal(2, hint.GetRemainingSeconds(timeProvider));
    }

    private static void CreateDelay()
    {
        // Act
        var hint = new RetryAfter(TimeSpan.FromSeconds(30));

        // Assert
        Expect.Equal(RetryAfterKind.Delay, hint.Kind);
        Expect.Equal(null, hint.RetryAt);
        Expect.Equal(TimeSpan.FromSeconds(30), hint.GetRemaining());
        Expect.Equal(30, hint.GetRemainingSeconds());
    }

    private static void CreateNegativeDelay()
    {
        // Act
        var exception = Expect.Throws<ArgumentOutOfRangeException>(() => _ = new RetryAfter(TimeSpan.FromSeconds(-1), ReceivedAt));

        // Assert
        Expect.Equal("delay", exception.ParamName);
    }

    private static void CreateReceivedDelay()
    {
        // Arrange
        var timeProvider = new FixedTimeProvider(ReceivedAt.AddSeconds(90));

        // Act
        var hint = new RetryAfter(TimeSpan.FromSeconds(120), ReceivedAt);

        // Assert
        Expect.Equal(RetryAfterKind.Delay, hint.Kind);
        Expect.Equal(TimeSpan.FromSeconds(120), hint.Delay);
        Expect.Equal(RetryAt, hint.RetryAt);
        Expect.Equal(TimeSpan.FromSeconds(30), hint.GetRemaining(timeProvider));
        Expect.Equal(30, hint.GetRemainingSeconds(timeProvider));
        Expect.True(hint.IsRetryable);
    }

    private static void ReadDamagedText()
    {
        // Arrange
        var error = ErrorBuilder.Validation(TypeUri, "The request is not valid.")
            .SetUnresolved(typeof(RetryAfter).FullName!, """{"seconds":120,"at":"soon"}""")
            .SetUnresolved(typeof(Retryable).FullName!, "yes")
            .Build();

        // Act
        var hasHint = error.TryGet<RetryAfter>(out _);
        var hasAnswer = error.TryGet<Retryable>(out _);

        // Assert
        Expect.True(!hasHint);
        Expect.True(!hasAnswer);
        Expect.True(!error.IsRetryable());
    }

    private static void ReadHintOfResult()
    {
        // Arrange
        var hint = new RetryAfter(TimeSpan.FromSeconds(120), ReceivedAt);
        var error = Error.LimitExceeded(TypeUri, "The rate limit was exceeded.")
            .With(hint);

        Result result = error;
        Result<int> valueResult = error;
        Result<int> success = 1;

        // Act & Assert
        Expect.Equal(hint, result.GetRetryAfter());
        Expect.Equal(hint, valueResult.GetRetryAfter());
        Expect.Equal(null, success.GetRetryAfter());
        Expect.True(result.IsRetryableError());
        Expect.True(valueResult.IsRetryableError());
        Expect.True(!success.IsRetryableError());
    }

    private static void ReadItemsFromAnotherProcess()
    {
        // Arrange
        var hint = new RetryAfter(TimeSpan.FromSeconds(120), ReceivedAt);
        var error = Error.LimitExceeded(TypeUri, "Monthly quota used up.")
            .With(hint)
            .With(new Retryable(false));

        // Act
        var receivedError = ErrorHelper.SendToAnotherProcess(error);

        // Assert
        Expect.True(receivedError.TryGet<RetryAfter>(out var receivedHint));
        Expect.Equal(hint, receivedHint);
        Expect.True(receivedError.TryGet<Retryable>(out var receivedAnswer));
        Expect.Equal(new Retryable(false), receivedAnswer);
        Expect.True(!receivedError.IsRetryable());
        Expect.Equal(error, receivedError);
    }

    private static void ReadItemsFromResponse()
    {
        // Arrange
        using var body = JsonDocument.Parse("""{ "retryAfter": { "seconds": 120, "at": "2026-10-21T07:28:00+00:00" }, "retryable": false }""");
        var builder = ErrorBuilder.LimitExceeded(TypeUri, "Monthly quota used up.");
        foreach (var member in body.RootElement.EnumerateObject())
            builder.SetRawMember(member.Name, member.Value);

        // Act
        var error = builder.Build();

        // Assert
        Expect.True(error.TryGet<RetryAfter>(out var hint));
        Expect.Equal(new RetryAfter(TimeSpan.FromSeconds(120), ReceivedAt), hint);
        Expect.True(error.TryGet<Retryable>(out var answer));
        Expect.Equal(new Retryable(false), answer);
        Expect.True(!error.IsRetryable());
    }

    private static void ReadPartOfHintFromResponse()
    {
        // Arrange
        using var body = JsonDocument.Parse("""{ "seconds": 1.5, "at": "Wed, 21 Oct 2026 07:28:00 GMT" }""");
        var error = ErrorBuilder.Conflict(TypeUri, "The resource is locked.")
            .SetRawMember(RetryAfter.MemberName, body.RootElement)
            .Build();

        // Act
        var hasHint = error.TryGet<RetryAfter>(out var hint);

        // Assert
        Expect.True(hasHint);
        Expect.Equal(new RetryAfter(TimeSpan.FromSeconds(1.5)), hint);
        Expect.True(error.IsRetryable());
    }

    private static void TellIsRetryable()
    {
        // Arrange
        var validation = Error.Validation(TypeUri, "The request is not valid.");
        var unavailable = Error.Unavailable(TypeUri, "The service is unavailable.");

        // Act & Assert
        Expect.True(!validation.IsRetryable());
        Expect.True(validation.With(new Retryable(true)).IsRetryable());
        Expect.True(validation.With(new RetryAfter(RetryAt)).IsRetryable());
        Expect.True(unavailable.IsRetryable());
        Expect.True(!unavailable.With(new Retryable(false)).IsRetryable());
    }

    private static void WriteValuesToResponse()
    {
        // Arrange
        IPublicErrorExtension hint = new RetryAfter(TimeSpan.FromSeconds(120), ReceivedAt);
        IPublicErrorExtension answer = new Retryable(true);

        // Act
        var hintJson = JsonSerializer.Serialize(hint.GetValue(), typeof(IReadOnlyDictionary<string, object?>), AotJsonContext.Default);
        var answerJson = JsonSerializer.Serialize(answer.GetValue(), typeof(bool), AotJsonContext.Default);

        // Assert
        using var hintDocument = JsonDocument.Parse(hintJson);
        Expect.Equal("retryAfter", hint.MemberName);
        Expect.Equal(120m, hintDocument.RootElement.GetProperty("seconds").GetDecimal());
        Expect.Equal(RetryAt, hintDocument.RootElement.GetProperty("at").GetDateTimeOffset());
        Expect.Equal("retryable", answer.MemberName);
        Expect.Equal("true", answerJson);
    }

    #endregion
}
