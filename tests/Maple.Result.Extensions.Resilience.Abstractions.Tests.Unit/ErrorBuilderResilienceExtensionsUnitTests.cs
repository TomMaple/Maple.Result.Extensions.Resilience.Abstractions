// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System;
using System.Globalization;
using System.Linq;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit;

public class ErrorBuilderResilienceExtensionsUnitTests
{
    private const string Title = "The service is unavailable.";
    private static readonly ErrorUri TypeUri = ErrorUri.Tag("tag:example.com,2024:Test");

    /// <summary>How close a delay that is read from seconds is to the stored value: they are read as a <see cref="double" />.</summary>
    private static readonly TimeSpan SecondsPrecision = TimeSpan.FromMilliseconds(1);

    #region WithRetryAfter(TimeSpan)

    [Fact]
    public void WithRetryAfterDelay_WholeSeconds_StoresSecondsAsDecimal()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120));

        // Assert
        var error = builder.Build();
        error.TryGetMetadata<decimal>(ResilienceMetadataKeys.RetryAfterSeconds, out var seconds).ShouldBeTrue();
        seconds.ShouldBe(120m);
    }

    // The text of the decimal is what a serializer writes (e.g., System.Text.Json): the digits as stored, no trailing zeros.
    [Theory]
    [InlineData(1_200_000_000L, "120")]
    [InlineData(12_000_000L, "1.2")]
    [InlineData(2_000_000L, "0.2")]
    [InlineData(30_000_001L, "3.0000001")]
    [InlineData(1L, "0.0000001")]
    [InlineData(0L, "0")]
    [InlineData(long.MaxValue, "922337203685.4775807")]
    public void WithRetryAfterDelay_AnyDelay_StoresSecondsAsGiven(long ticks, string expectedSeconds)
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromTicks(ticks));

        // Assert
        var seconds = builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBeOfType<decimal>();
        seconds.ToString(CultureInfo.InvariantCulture).ShouldBe(expectedSeconds);
    }

    [Theory]
    [InlineData(1_200_000_000L)]
    [InlineData(12_000_000L)]
    [InlineData(30_000_001L)]
    [InlineData(1L)]
    [InlineData(0L)]
    [InlineData(long.MaxValue)]
    public void WithRetryAfterDelay_AnyDelay_IsReadBackWithinOneMillisecond(long ticks)
    {
        // Arrange
        var delay = TimeSpan.FromTicks(ticks);
        var error = CreateBuilder()
            .WithRetryAfter(delay)
            .Build();

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Delay.ShouldNotBeNull().ShouldBe(delay, SecondsPrecision);
    }

    [Fact]
    public void WithRetryAfterDelay_NegativeDelay_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromTicks(-1)));

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("delay");
    }

    [Fact]
    public void WithRetryAfterDelay_NegativeDelay_LeavesBuilderUnchanged()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2026-10-21T07:28:00+00:00")
            .WithMetadata("RetryAfterSeconds", 5);

        // Act
        Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromSeconds(-1)));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(2);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:00+00:00");
        metadata["RetryAfterSeconds"].ShouldBe(5);
    }

    [Fact]
    public void WithRetryAfterDelay_DateSetBefore_RemovesDate()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.ContainsKey(ResilienceMetadataKeys.RetryAfterDate).ShouldBeFalse();
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120m);
    }

    [Fact]
    public void WithRetryAfterDelay_SecondsSetBefore_ReplacesSeconds()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryAfter(TimeSpan.FromSeconds(30));

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120m);
    }

    [Theory]
    [InlineData("RetryAfterSeconds")]
    [InlineData("RETRYAFTERSECONDS")]
    [InlineData("RetryAfterDate")]
    [InlineData("RETRYAFTERDATE")]
    public void WithRetryAfterDelay_CaseVariantOfKey_RemovesVariantWithoutThrowing(string caseVariant)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(caseVariant, 30);

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromSeconds(120)));

        // Assert
        exception.ShouldBeNull();
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120m);
    }

    [Theory]
    [InlineData("RetryAfterSeconds", "RetryAfterDate")]
    [InlineData("RETRYAFTERSECONDS", "RETRYAFTERDATE")]
    public void WithRetryAfterDelay_CaseVariantsOfKeys_StoresKeysSpelledAsConstants(string secondsKey, string dateKey)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(secondsKey, 30)
            .WithMetadata(dateKey, "2026-10-21T07:28:00+00:00")
            .WithMetadata("traceId", "abc");

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120));

        // Assert
        GetStoredKeys(builder).ShouldBe(new[] { ResilienceMetadataKeys.RetryAfterSeconds, "traceId" });
    }

    [Fact]
    public void WithRetryAfterDelay_ValidDelay_ReturnsSameBuilder()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var result = builder.WithRetryAfter(TimeSpan.FromSeconds(1));

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact]
    public void WithRetryAfterDelay_NullBuilder_ThrowsArgumentNullException()
    {
        // Arrange
        ErrorBuilder builder = null!;

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromSeconds(1)));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("builder");
    }

    #endregion

    #region WithRetryAfter(DateTimeOffset)

    [Fact]
    public void WithRetryAfterDate_UtcDate_StoresTextWithZeroOffset()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        var error = builder.Build();
        error.TryGetMetadata<string>(ResilienceMetadataKeys.RetryAfterDate, out var date).ShouldBeTrue();
        date.ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Fact]
    public void WithRetryAfterDate_DateWithOffset_StoresUtcText()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 9, 28, 0, TimeSpan.FromHours(2)));

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Theory]
    [InlineData(4_000_000L, "2026-10-21T07:28:00.4+00:00")]
    [InlineData(1_200_000L, "2026-10-21T07:28:00.12+00:00")]
    [InlineData(1L, "2026-10-21T07:28:00.0000001+00:00")]
    [InlineData(9_999_999L, "2026-10-21T07:28:00.9999999+00:00")]
    public void WithRetryAfterDate_FractionOfSecond_StoresFractionWithoutTrailingZeros(long fractionTicks, string expectedText)
    {
        // Arrange
        var builder = CreateBuilder();
        var retryAt = new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero).AddTicks(fractionTicks);

        // Act
        builder.WithRetryAfter(retryAt);

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe(expectedText);
    }

    [Fact]
    public void WithRetryAfterDate_FractionOfSecond_IsReadBackExactly()
    {
        // Arrange
        var retryAt = new DateTimeOffset(2026, 10, 21, 9, 28, 0, TimeSpan.FromHours(2)).AddTicks(1_234_567);
        var error = CreateBuilder()
            .WithRetryAfter(retryAt)
            .Build();

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.RetryAt.ShouldBe(retryAt);
    }

    [Fact]
    public void WithRetryAfterDate_PastDate_StoresDate()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2000-01-01T00:00:00+00:00");
    }

    [Fact]
    public void WithRetryAfterDate_MaxValue_StoresItsLastTick()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(DateTimeOffset.MaxValue));

        // Assert
        exception.ShouldBeNull();
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("9999-12-31T23:59:59.9999999+00:00");
    }

    [Fact]
    public void WithRetryAfterDate_MinValue_StoresDate()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(DateTimeOffset.MinValue);

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("0001-01-01T00:00:00+00:00");
    }

    [Fact]
    public void WithRetryAfterDate_SecondsSetBefore_RemovesSeconds()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryAfter(TimeSpan.FromSeconds(120));

        // Act
        builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.ContainsKey(ResilienceMetadataKeys.RetryAfterSeconds).ShouldBeFalse();
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Theory]
    [InlineData("RetryAfterSeconds")]
    [InlineData("RETRYAFTERSECONDS")]
    [InlineData("RetryAfterDate")]
    [InlineData("RETRYAFTERDATE")]
    public void WithRetryAfterDate_CaseVariantOfKey_RemovesVariantWithoutThrowing(string caseVariant)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(caseVariant, "Wed, 21 Oct 2026 07:28:00 GMT");

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero)));

        // Assert
        exception.ShouldBeNull();
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Theory]
    [InlineData("RetryAfterSeconds", "RetryAfterDate")]
    [InlineData("RETRYAFTERSECONDS", "RETRYAFTERDATE")]
    public void WithRetryAfterDate_CaseVariantsOfKeys_StoresKeysSpelledAsConstants(string secondsKey, string dateKey)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(secondsKey, 30)
            .WithMetadata(dateKey, "2026-10-21T07:28:00+00:00")
            .WithMetadata("traceId", "abc");

        // Act
        builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        GetStoredKeys(builder).ShouldBe(new[] { ResilienceMetadataKeys.RetryAfterDate, "traceId" });
    }

    [Fact]
    public void WithRetryAfterDate_AnyDate_ReturnsSameBuilder()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var result = builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact]
    public void WithRetryAfterDate_NullBuilder_ThrowsArgumentNullException()
    {
        // Arrange
        ErrorBuilder builder = null!;

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero)));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("builder");
    }

    #endregion

    #region WithRetryAfter(TimeSpan, DateTimeOffset)

    [Fact]
    public void WithRetryAfterReceived_WholeSeconds_StoresSecondsAndEndOfWait()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(2);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120m);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:30:00+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_FractionOfDelay_StoresDelayAndExactEndOfWait()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromMilliseconds(1_200), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(1.2m);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:01.2+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_FractionOfReceivedAt_KeepsFraction()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 7, 28, 0, 400, TimeSpan.Zero));

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:30:00.4+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_DelayInMilliseconds_EndsWaitAfterThatDelay()
    {
        // Arrange (retry-after-ms: 200, received at 07:26:00.700)
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromMilliseconds(200), new DateTimeOffset(2026, 10, 21, 7, 26, 0, 700, TimeSpan.Zero));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(0.2m);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:26:00.9+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_ReceivedAtWithOffset_StoresUtcDate()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 9, 28, 0, TimeSpan.FromHours(2)));

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:30:00+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_ZeroDelay_StoresZeroAndReceivedAt()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.Zero, new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(0m);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_PastReceivedAt_StoresPastDate()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(30), new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2000-01-01T00:00:30+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_SumBeyondMaxValue_StoresSecondsOnly()
    {
        // Arrange
        var builder = CreateBuilder();
        var receivedAt = DateTimeOffset.MaxValue.AddSeconds(-10);

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromMinutes(1), receivedAt));

        // Assert
        exception.ShouldBeNull();
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(60m);
    }

    [Fact]
    public void WithRetryAfterReceived_SumOneTickBeyondMaxValue_StoresSecondsOnly()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromTicks(1), DateTimeOffset.MaxValue));

        // Assert
        exception.ShouldBeNull();
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(0.0000001m);
    }

    [Fact]
    public void WithRetryAfterReceived_MaxDelay_StoresSecondsOnly()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.MaxValue, new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero)));

        // Assert
        exception.ShouldBeNull();
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(922_337_203_685.4775807m);
    }

    [Fact]
    public void WithRetryAfterReceived_PositiveOffsetNearMaxValue_StoresUtcDate()
    {
        // Arrange (the instant is in range, the clock time of the offset would not be)
        var builder = CreateBuilder();
        var receivedAt = new DateTimeOffset(9999, 12, 31, 23, 0, 0, TimeSpan.FromHours(14));

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromHours(10), receivedAt));

        // Assert
        exception.ShouldBeNull();
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("9999-12-31T19:00:00+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_SumEqualToMaxValue_StoresDate()
    {
        // Arrange
        var builder = CreateBuilder();
        var receivedAt = new DateTimeOffset(9999, 12, 31, 23, 59, 0, TimeSpan.Zero);

        // Act
        builder.WithRetryAfter(DateTimeOffset.MaxValue - receivedAt, receivedAt);

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("9999-12-31T23:59:59.9999999+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_NegativeDelay_ThrowsAndLeavesBuilderUnchanged()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, 5L);

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromSeconds(-1), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero)));

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("delay");
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(5L);
    }

    [Theory]
    [InlineData("RetryAfterSeconds")]
    [InlineData("RETRYAFTERSECONDS")]
    [InlineData("retryAfterSeconds")]
    [InlineData("RetryAfterDate")]
    [InlineData("RETRYAFTERDATE")]
    [InlineData("retryAfterDate")]
    public void WithRetryAfterReceived_ExistingKey_ReplacesItWithoutThrowing(string existingKey)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(existingKey, 30)
            .WithMetadata("traceId", "abc");

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero)));

        // Assert
        exception.ShouldBeNull();
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(3);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120m);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:30:00+00:00");
        metadata["traceId"].ShouldBe("abc");
    }

    [Theory]
    [InlineData("RetryAfterSeconds", "RetryAfterDate")]
    [InlineData("RETRYAFTERSECONDS", "RETRYAFTERDATE")]
    public void WithRetryAfterReceived_CaseVariantsOfKeys_StoresKeysSpelledAsConstants(string secondsKey, string dateKey)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(secondsKey, 30)
            .WithMetadata(dateKey, "2026-10-21T07:28:00+00:00")
            .WithMetadata("traceId", "abc");

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        GetStoredKeys(builder).ShouldBe(new[] { ResilienceMetadataKeys.RetryAfterDate, ResilienceMetadataKeys.RetryAfterSeconds, "traceId" });
    }

    [Theory]
    [InlineData("retryAfterDate")]
    [InlineData("RetryAfterDate")]
    [InlineData("RETRYAFTERDATE")]
    public void WithRetryAfterReceived_SumBeyondMaxValueWithDateSetBefore_RemovesDate(string dateKey)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(dateKey, "2026-10-21T07:28:00+00:00")
            .WithMetadata("traceId", "abc");

        var receivedAt = DateTimeOffset.MaxValue.AddSeconds(-10);

        // Act
        builder.WithRetryAfter(TimeSpan.FromMinutes(1), receivedAt);

        // Assert
        GetStoredKeys(builder).ShouldBe(new[] { ResilienceMetadataKeys.RetryAfterSeconds, "traceId" });
        builder.Build().Metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(60m);
    }

    [Fact]
    public void WithRetryAfterReceived_AnyDelay_ReturnsSameBuilder()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var result = builder.WithRetryAfter(TimeSpan.FromSeconds(1), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact]
    public void WithRetryAfterReceived_NullBuilder_ThrowsArgumentNullException()
    {
        // Arrange
        ErrorBuilder builder = null!;

        // Act
        var exception = Record.Exception(() => builder.WithRetryAfter(TimeSpan.FromSeconds(1), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero)));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("builder");
    }

    [Fact]
    public void WithRetryAfterDelay_AfterReceived_LeavesSecondsOnly()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(30));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(30m);
    }

    [Fact]
    public void WithRetryAfterDate_AfterReceived_LeavesDateOnly()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Act
        builder.WithRetryAfter(new DateTimeOffset(2026, 10, 21, 8, 0, 0, TimeSpan.Zero));

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T08:00:00+00:00");
    }

    #endregion

    #region all overloads

    [Fact]
    public void WithRetryAfter_OtherMembers_LeavesThemUntouched()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithDetail("Try again later.")
            .WithDetailTemplated("errors.unavailable", ("service", "orders"))
            .WithMetadata("traceId", "abc")
            .WithMetadata("limit", 100);

        var expected = builder.Build();

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120))
            .WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        var error = builder.Build();
        error.Category.ShouldBe(expected.Category);
        error.TypeUri.ShouldBe(expected.TypeUri);
        error.Title.ShouldBe(expected.Title);
        error.Detail.ShouldBe(expected.Detail);
        error.DetailTemplated.ShouldBe(expected.DetailTemplated);
        error.Metadata.Count.ShouldBe(3);
        error.Metadata["traceId"].ShouldBe("abc");
        error.Metadata["limit"].ShouldBe(100);
    }

    [Fact]
    public void WithRetryAfter_ErrorBuiltBefore_DoesNotChangeIt()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata("RetryAfterSeconds", 30);

        var builtBefore = builder.Build();

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(120))
            .WithRetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));

        // Assert
        builtBefore.Metadata.Count.ShouldBe(1);
        builtBefore.Metadata["RetryAfterSeconds"].ShouldBe(30);
    }

    #endregion

    #region WithRetryable

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithRetryable_AnyFlag_StoresBool(bool retryable)
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.WithRetryable(retryable);

        // Assert
        var error = builder.Build();
        error.TryGetMetadata<bool>(ResilienceMetadataKeys.Retryable, out var stored).ShouldBeTrue();
        stored.ShouldBe(retryable);
    }

    [Fact]
    public void WithRetryable_SecondCall_ReplacesValue()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryable(true);

        // Act
        builder.WithRetryable(false);

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.Retryable].ShouldBe(false);
    }

    [Theory]
    [InlineData("Retryable")]
    [InlineData("RETRYABLE")]
    [InlineData("retryable")]
    public void WithRetryable_KeyInOtherCase_ReplacesItWithoutThrowing(string existingKey)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(existingKey, "yes");

        // Act
        var exception = Record.Exception(() => builder.WithRetryable(true));

        // Assert
        exception.ShouldBeNull();
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(1);
        metadata[ResilienceMetadataKeys.Retryable].ShouldBe(true);
    }

    [Theory]
    [InlineData("Retryable")]
    [InlineData("RETRYABLE")]
    public void WithRetryable_CaseVariantsOfKeys_StoresKeysSpelledAsConstants(string flagKey)
    {
        // Arrange
        var builder = CreateBuilder()
            .WithMetadata(flagKey, "yes")
            .WithMetadata("traceId", "abc");

        // Act
        builder.WithRetryable(true);

        // Assert
        GetStoredKeys(builder).ShouldBe(new[] { ResilienceMetadataKeys.Retryable, "traceId" });
    }

    [Fact]
    public void WithRetryable_OtherMetadata_LeavesItUntouched()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryAfter(TimeSpan.FromSeconds(120))
            .WithMetadata("traceId", "abc");

        // Act
        builder.WithRetryable(false);

        // Assert
        var metadata = builder.Build().Metadata;
        metadata.Count.ShouldBe(3);
        metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120m);
        metadata["traceId"].ShouldBe("abc");
        metadata[ResilienceMetadataKeys.Retryable].ShouldBe(false);
    }

    [Fact]
    public void WithRetryAfter_AfterWithRetryable_KeepsFlag()
    {
        // Arrange
        var builder = CreateBuilder()
            .WithRetryable(true);

        // Act
        builder.WithRetryAfter(TimeSpan.FromSeconds(30));

        // Assert
        builder.Build().Metadata[ResilienceMetadataKeys.Retryable].ShouldBe(true);
    }

    [Fact]
    public void WithRetryable_AnyFlag_ReturnsSameBuilder()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var result = builder.WithRetryable(true);

        // Assert
        result.ShouldBeSameAs(builder);
    }

    [Fact]
    public void WithRetryable_NullBuilder_ThrowsArgumentNullException()
    {
        // Arrange
        ErrorBuilder builder = null!;

        // Act
        var exception = Record.Exception(() => builder.WithRetryable(true));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("builder");
    }

    #endregion

    #region helper methods

    private static ErrorBuilder CreateBuilder()
        => ErrorBuilder.Unavailable(TypeUri, Title);

    // The keys as they are stored, in ordinal order: the lookups of the metadata ignore the case, so they do not show the spelling.
    private static string[] GetStoredKeys(ErrorBuilder builder)
        => [.. builder.Build().Metadata.Keys.Order(StringComparer.Ordinal)];

    #endregion
}
