// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Fakes;
using System;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit;

public class ErrorResilienceExtensionsUnitTests
{
    #region consts

    private const string Title = "The service is unavailable.";

    /// <summary>How close a delay that is read from a <see cref="double" /> or a <see cref="float" /> is to the value.</summary>
    private static readonly TimeSpan DoublePrecision = TimeSpan.FromMilliseconds(1);

    private static readonly DateTimeOffset InTwentyEightMinutes = new(2026, 10, 21, 7, 28, 0, TimeSpan.Zero);

    // "Now" of every test that reads a date: the stored dates are 28 minutes later (07:28:00 UTC), unless a test says otherwise.
    private static readonly DateTimeOffset Now = new(2026, 10, 21, 7, 0, 0, TimeSpan.Zero);

    private static readonly TimeProvider Clock = new FixedTimeProvider(Now);
    private static readonly ErrorUri TypeUri = ErrorUri.Tag("tag:example.com,2024:Test");

    #endregion

    #region WithRetryAfter

    [Fact]
    public void WithRetryAfterDelay_AnyError_StoresSameValueAsBuilder()
    {
        // Arrange
        var error = CreateError();
        var expected = error.ToBuilder()
            .WithRetryAfter(TimeSpan.FromMilliseconds(1_200))
            .Build();

        // Act
        var result = error.WithRetryAfter(TimeSpan.FromMilliseconds(1_200));

        // Assert
        result.ShouldBe(expected);
        result.Metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(1.2m);
    }

    [Fact]
    public void WithRetryAfterDate_AnyError_StoresSameValueAsBuilder()
    {
        // Arrange
        var error = CreateError();
        var retryAt = new DateTimeOffset(2026, 10, 21, 9, 28, 0, 400, TimeSpan.FromHours(2));
        var expected = error.ToBuilder()
            .WithRetryAfter(retryAt)
            .Build();

        // Act
        var result = error.WithRetryAfter(retryAt);

        // Assert
        result.ShouldBe(expected);
        result.Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:00.4+00:00");
    }

    [Fact]
    public void WithRetryAfterReceived_AnyError_StoresSameValuesAsBuilder()
    {
        // Arrange
        var error = CreateError();
        var receivedAt = new DateTimeOffset(2026, 10, 21, 9, 28, 0, 400, TimeSpan.FromHours(2));
        var expected = error.ToBuilder()
            .WithRetryAfter(TimeSpan.FromMilliseconds(1_200), receivedAt)
            .Build();

        // Act
        var result = error.WithRetryAfter(TimeSpan.FromMilliseconds(1_200), receivedAt);

        // Assert
        result.ShouldBe(expected);
        result.Metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(1.2m);
        result.Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:01.6+00:00");
    }

    [Fact]
    public void WithRetryAfterDelay_ErrorWithDate_ReplacesDateAndLeavesOriginalUnchanged()
    {
        // Arrange
        var error = CreateError()
            .WithMetadata("RetryAfterDate", "2026-10-21T07:28:00+00:00");

        // Act
        var result = error.WithRetryAfter(TimeSpan.FromSeconds(120));

        // Assert
        result.ShouldNotBeSameAs(error);
        result.Metadata.Count.ShouldBe(1);
        result.Metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120L);
        error.Metadata.Count.ShouldBe(1);
        error.Metadata["RetryAfterDate"].ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Fact]
    public void WithRetryAfterDate_ErrorWithSeconds_ReplacesSecondsAndLeavesOriginalUnchanged()
    {
        // Arrange
        var error = CreateError()
            .WithRetryAfter(TimeSpan.FromSeconds(120));

        // Act
        var result = error.WithRetryAfter(InTwentyEightMinutes);

        // Assert
        result.Metadata.Count.ShouldBe(1);
        result.Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:28:00+00:00");
        error.Metadata.Count.ShouldBe(1);
        error.Metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120L);
    }

    [Fact]
    public void WithRetryAfterReceived_ErrorWithDate_StoresBothAndLeavesOriginalUnchanged()
    {
        // Arrange
        var error = CreateError()
            .WithRetryAfter(new DateTimeOffset(2026, 10, 21, 8, 0, 0, TimeSpan.Zero));

        // Act
        var result = error.WithRetryAfter(TimeSpan.FromSeconds(120), InTwentyEightMinutes);

        // Assert
        result.ShouldNotBeSameAs(error);
        result.Metadata.Count.ShouldBe(2);
        result.Metadata[ResilienceMetadataKeys.RetryAfterSeconds].ShouldBe(120L);
        result.Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T07:30:00+00:00");
        error.Metadata.Count.ShouldBe(1);
        error.Metadata[ResilienceMetadataKeys.RetryAfterDate].ShouldBe("2026-10-21T08:00:00+00:00");
    }

    [Fact]
    public void WithRetryAfterDelay_NegativeDelay_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var error = CreateError();

        // Act
        var exception = Record.Exception(() => error.WithRetryAfter(TimeSpan.FromSeconds(-1)));

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("delay");
    }

    [Fact]
    public void WithRetryAfterReceived_NegativeDelay_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var error = CreateError();

        // Act
        var exception = Record.Exception(() => error.WithRetryAfter(TimeSpan.FromSeconds(-1), Now));

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("delay");
    }

    [Fact]
    public void WithRetryAfterDelay_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.WithRetryAfter(TimeSpan.FromSeconds(1)));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("error");
    }

    [Fact]
    public void WithRetryAfterDate_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.WithRetryAfter(Now));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("error");
    }

    [Fact]
    public void WithRetryAfterReceived_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.WithRetryAfter(TimeSpan.FromSeconds(1), Now));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("error");
    }

    #endregion

    #region TryGetRetryAfter: seconds

    public static TheoryData<object, TimeSpan> ReadableExactSeconds => new()
    {
        { (sbyte)120, TimeSpan.FromSeconds(120) },
        { (byte)120, TimeSpan.FromSeconds(120) },
        { (short)120, TimeSpan.FromSeconds(120) },
        { (ushort)120, TimeSpan.FromSeconds(120) },
        { 120, TimeSpan.FromSeconds(120) },
        { 120u, TimeSpan.FromSeconds(120) },
        { 120L, TimeSpan.FromSeconds(120) },
        { 120UL, TimeSpan.FromSeconds(120) },
        { 120m, TimeSpan.FromSeconds(120) },
        { 120.0m, TimeSpan.FromSeconds(120) },
        { 0, TimeSpan.Zero },
        { 0L, TimeSpan.Zero },
        { 0m, TimeSpan.Zero },
        { 1.5m, TimeSpan.FromMilliseconds(1_500) },
        { 0.1m, TimeSpan.FromMilliseconds(100) },
        { 1.2345678m, TimeSpan.FromTicks(12_345_678) },
        { 0.0000001m, TimeSpan.FromTicks(1) },
        // A part of a tick is dropped.
        { 0.00000019m, TimeSpan.FromTicks(1) },
        { 922_337_203_685L, TimeSpan.FromSeconds(922_337_203_685) },
        { 922_337_203_685UL, TimeSpan.FromSeconds(922_337_203_685) },
        { 922_337_203_685m, TimeSpan.FromSeconds(922_337_203_685) },
        { 922_337_203_685.4775807m, TimeSpan.MaxValue },
    };

    public static TheoryData<object, TimeSpan> ReadableDoubleSeconds => new()
    {
        { 120.0, TimeSpan.FromSeconds(120) },
        { 120f, TimeSpan.FromSeconds(120) },
        { 0.0, TimeSpan.Zero },
        { -0.0, TimeSpan.Zero },
        { -0.0f, TimeSpan.Zero },
        { 1.5, TimeSpan.FromMilliseconds(1_500) },
        { 1.5f, TimeSpan.FromMilliseconds(1_500) },
        { 0.1, TimeSpan.FromMilliseconds(100) },
        { 0.2, TimeSpan.FromMilliseconds(200) },
        { 1.2f, TimeSpan.FromMilliseconds(1_200) },
        { 1E-300, TimeSpan.Zero },
        { 922_337_203_685.0, TimeSpan.FromSeconds(922_337_203_685) },
        { TimeSpan.MaxValue.TotalSeconds, TimeSpan.MaxValue },
    };

    public static TheoryData<object?> UnreadableSeconds => new()
    {
        -0.0000001m,
        -1E-300,
        -float.Epsilon,
        -1.5,
        -5,
        -5L,
        (sbyte)-5,
        (short)-5,
        -5m,
        -5.0,
        -5f,
        double.NaN,
        double.PositiveInfinity,
        double.NegativeInfinity,
        float.NaN,
        float.PositiveInfinity,
        922_337_203_686L,
        922_337_203_686UL,
        922_337_203_686m,
        922_337_203_685.47758071m,
        922_337_203_685.4775808m,
        922_337_203_686.0,
        922_337_203_685.4777,
        1E+300,
        long.MaxValue,
        ulong.MaxValue,
        decimal.MaxValue,
        double.MaxValue,
        float.MaxValue,
        "120",
        null!, // TheoryData does not take a null row without the operator
        true,
        'x',
        TimeSpan.FromSeconds(120),
    };

    [Theory]
    [MemberData(nameof(ReadableExactSeconds))]
    public void TryGetRetryAfter_IntegralOrDecimalSeconds_ReturnsExactDelay(object value, TimeSpan expectedDelay)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, value);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(expectedDelay);
        retryAfter.RetryAt.ShouldBeNull();
        retryAfter.GetRemaining(Clock).ShouldBe(expectedDelay);
    }

    [Theory]
    [MemberData(nameof(ReadableDoubleSeconds))]
    public void TryGetRetryAfter_DoubleOrFloatSeconds_ReturnsDelayWithinOneMillisecond(object value, TimeSpan expectedDelay)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, value);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        var delay = retryAfter.Delay.ShouldNotBeNull();
        delay.ShouldBe(expectedDelay, DoublePrecision);
        retryAfter.RetryAt.ShouldBeNull();
        retryAfter.GetRemaining(Clock).ShouldBe(delay);
    }

    [Theory]
    [MemberData(nameof(UnreadableSeconds))]
    public void TryGetRetryAfter_UnreadableSeconds_ReturnsFalseAndNull(object? value)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, value);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeFalse();
        retryAfter.ShouldBeNull();
    }

    [Theory]
    [InlineData("RetryAfterSeconds")]
    [InlineData("RETRYAFTERSECONDS")]
    [InlineData("retryafterseconds")]
    public void TryGetRetryAfter_SecondsKeyInOtherCase_ReadsDelay(string key)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(key, 120L);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Delay.ShouldBe(TimeSpan.FromSeconds(120));
    }

    #endregion

    #region TryGetRetryAfter: date

    public static TheoryData<object, DateTimeOffset> ReadableDates => new()
    {
        // RFC 3339 with an offset
        { "2026-10-21T07:28:00+00:00", InTwentyEightMinutes },
        { "2026-10-21T07:28:00Z", InTwentyEightMinutes },
        { "2026-10-21T09:28:00+02:00", InTwentyEightMinutes },
        { "2026-10-21T02:28:00-05:00", InTwentyEightMinutes },
        { "2026-10-21T07:28:00-00:00", InTwentyEightMinutes },
        { "2026-10-21T21:28:00+14:00", InTwentyEightMinutes },
        { "2026-10-21T07:28:00.5Z", InTwentyEightMinutes.AddMilliseconds(500) },
        { "2026-10-21T09:28:00.123+02:00", InTwentyEightMinutes.AddMilliseconds(123) },
        { "2026-10-21T07:28:00.1234567Z", InTwentyEightMinutes.AddTicks(1_234_567) },
        { "2026-10-21T07:28:00.123456789Z", InTwentyEightMinutes.AddTicks(1_234_567) },
        // RFC 3339 without an offset, in the future
        { "2026-10-21T07:28:00", InTwentyEightMinutes },
        { "2026-10-21T07:28:00.5", InTwentyEightMinutes.AddMilliseconds(500) },
        // HTTP-date
        { "Wed, 21 Oct 2026 07:28:00 GMT", InTwentyEightMinutes },
        // Typed values
        { new DateTimeOffset(2026, 10, 21, 9, 28, 0, TimeSpan.FromHours(2)), InTwentyEightMinutes },
        { new DateTime(2026, 10, 21, 7, 28, 0, DateTimeKind.Utc), InTwentyEightMinutes },
        { new DateTime(2026, 10, 21, 7, 28, 0, DateTimeKind.Utc).ToLocalTime(), InTwentyEightMinutes },
        { new DateTime(2026, 10, 21, 7, 28, 0, DateTimeKind.Unspecified), InTwentyEightMinutes },
    };

    public static TheoryData<object?> UnreadableDates => new()
    {
        "10/21/2026",
        "tomorrow",
        "",
        "2026-10-21",
        "2026-10-21T07:28Z",
        "2026-10-21 07:28:00Z",
        "2026-10-21t07:28:00z",
        "2026-10-21T07:28:00z",
        " 2026-10-21T07:28:00Z",
        "2026-10-21T07:28:00Z ",
        "2026-10-21T07:28:00Z\n",
        "2026-10-21T07:28:00.Z",
        "2026-10-21T07:28:00+0200",
        "2026-10-21T07:28:00+02",
        "2026-10-21T07:28:00*02:00",
        "2026-10-21T07:28:00+02-00",
        "2026-10-21T07:28:00+15:00",
        "2026-13-21T07:28:00Z",
        "2026-02-30T07:28:00Z",
        "2026-10-21T24:00:00Z",
        "2026-10-21T07:60:00Z",
        "2026-10-21T07:28:60Z",
        "0000-10-21T07:28:00Z",
        "9999-12-31T23:59:59-01:00",
        "２０２６-10-21T07:28:00Z",
        "Thu, 21 Oct 2026 07:28:00 GMT",
        "wed, 21 oct 2026 07:28:00 gmt",
        "Wed, 21 Oct 2026 07:28:00 UTC",
        "Wed, 21 Oct 2026 07:28:00 +0000",
        "Wed, 21 Oct 2026 07:28 GMT",
        "Wednesday, 21-Oct-26 07:28:00 GMT",
        "Wed Oct 21 07:28:00 2026",
        1_761_031_680L,
        null!, // TheoryData does not take a null row without the operator
        true,
        TimeSpan.FromMinutes(28),
    };

    [Theory]
    [MemberData(nameof(ReadableDates))]
    public void TryGetRetryAfter_ReadableDate_ReturnsRetryAt(object value, DateTimeOffset expectedRetryAt)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, value);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Date);
        retryAfter.Delay.ShouldBeNull();
        retryAfter.RetryAt.ShouldBe(expectedRetryAt);
        retryAfter.GetRemaining(Clock).ShouldBe(expectedRetryAt - Now);
    }

    [Theory]
    [MemberData(nameof(UnreadableDates))]
    public void TryGetRetryAfter_UnreadableDate_ReturnsFalseAndNull(object? value)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, value);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeFalse();
        retryAfter.ShouldBeNull();
    }

    public static TheoryData<object> PastDatesWithOffset => new()
    {
        "2026-10-21T06:00:00Z",
        "2026-10-21T06:00:00+00:00",
        "2026-10-21T08:00:00+02:00",
        "Wed, 21 Oct 2026 06:00:00 GMT",
        "2026-10-21T07:00:00Z",
        "0001-01-01T00:00:00Z",
        new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero),
        new DateTime(2026, 10, 21, 6, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 10, 21, 6, 0, 0, DateTimeKind.Utc).ToLocalTime(),
        DateTimeOffset.MinValue,
    };

    public static TheoryData<object> PastDatesWithoutOffset => new()
    {
        "2026-10-21T06:00:00",
        "2026-10-21T07:00:00",
        new DateTime(2026, 10, 21, 6, 0, 0, DateTimeKind.Unspecified),
        DateTime.MinValue,
    };

    [Theory]
    [MemberData(nameof(PastDatesWithOffset))]
    public void TryGetRetryAfter_PastDateWithOffset_ReturnsTrueAndNoTimeRemains(object value)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, value);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.RetryAt.ShouldNotBeNull();
        retryAfter.GetRemaining(Clock).ShouldBe(TimeSpan.Zero);
    }

    [Theory]
    [MemberData(nameof(PastDatesWithoutOffset))]
    public void TryGetRetryAfter_PastDateWithoutOffset_ReturnsFalse(object value)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, value);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeFalse();
        retryAfter.ShouldBeNull();
    }

    [Theory]
    [InlineData("2026-10-21T09:28:00+02:00")]
    [InlineData("2026-10-21T02:28:00-05:00")]
    public void TryGetRetryAfter_DateWithOffset_ReturnsSameRetryAtAsItsUtcText(string text)
    {
        // Arrange
        var withOffset = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, text);

        var utc = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2026-10-21T07:28:00+00:00");

        // Act
        withOffset.TryGetRetryAfter(out var fromOffset, Clock);
        utc.TryGetRetryAfter(out var fromUtc, Clock);

        // Assert
        fromOffset.ShouldBe(fromUtc);
    }

    [Theory]
    [InlineData("2026-10-21T09:28:00+02:00")]
    [InlineData("2026-10-21T07:28:00")]
    public void TryGetRetryAfter_ReadableDate_ReturnsRetryAtInUtc(string text)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, text);

        // Act
        error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        retryAfter.ShouldNotBeNull();
        retryAfter.RetryAt.ShouldNotBeNull();
        retryAfter.RetryAt.Value.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void TryGetRetryAfter_FutureDateWithoutOffsetAndNoTimeProvider_UsesSystemClock()
    {
        // Arrange
        var inOneHour = DateTime.UtcNow.AddHours(1).ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, inOneHour);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Date);
    }

    [Fact]
    public void TryGetRetryAfter_PastDateWithoutOffsetAndNoTimeProvider_UsesSystemClock()
    {
        // Arrange
        var oneHourAgo = DateTime.UtcNow.AddHours(-1).ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, oneHourAgo);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter);

        // Assert
        found.ShouldBeFalse();
        retryAfter.ShouldBeNull();
    }

    [Theory]
    [InlineData("RetryAfterDate")]
    [InlineData("RETRYAFTERDATE")]
    [InlineData("retryafterdate")]
    public void TryGetRetryAfter_DateKeyInOtherCase_ReadsDate(string key)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(key, "2026-10-21T07:28:00+00:00");

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.RetryAt.ShouldBe(InTwentyEightMinutes);
    }

    #endregion

    #region TryGetRetryAfter: values of the writers

    [Fact]
    public void TryGetRetryAfter_WrittenWithDelayAndReceivedAt_ReturnsBoth()
    {
        // Arrange
        var error = CreateError()
            .WithRetryAfter(TimeSpan.FromSeconds(120), new DateTimeOffset(2026, 10, 21, 7, 26, 0, TimeSpan.Zero));

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(TimeSpan.FromSeconds(120));
        retryAfter.RetryAt.ShouldBe(InTwentyEightMinutes);
    }

    [Fact]
    public void TryGetRetryAfter_WrittenWithDate_ReturnsDate()
    {
        // Arrange
        var error = CreateError()
            .WithRetryAfter(new DateTimeOffset(2026, 10, 21, 9, 28, 0, 400, TimeSpan.FromHours(2)));

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Date);
        retryAfter.Delay.ShouldBeNull();
        retryAfter.RetryAt.ShouldBe(InTwentyEightMinutes.AddMilliseconds(400));
    }

    [Fact]
    public void TryGetRetryAfter_WrittenWithDelay_ReturnsDelay()
    {
        // Arrange
        var error = CreateError()
            .WithRetryAfter(TimeSpan.FromMilliseconds(119_500));

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(TimeSpan.FromMilliseconds(119_500));
        retryAfter.RetryAt.ShouldBeNull();
    }

    [Fact]
    public void TryGetRetryAfter_WrittenWithFractionAndReceivedAt_ReturnsExactValues()
    {
        // Arrange
        var receivedAt = Now.AddTicks(1_234_567);
        var error = CreateError()
            .WithRetryAfter(TimeSpan.FromTicks(2_000_001), receivedAt);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Delay.ShouldBe(TimeSpan.FromTicks(2_000_001));
        retryAfter.RetryAt.ShouldBe(receivedAt.AddTicks(2_000_001));
    }

    #endregion

    #region TryGetRetryAfter: both keys

    [Fact]
    public void TryGetRetryAfter_BothReadable_ReturnsSecondsAndDate()
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, 30L)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2026-10-21T07:28:00Z");

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(TimeSpan.FromSeconds(30));
        retryAfter.RetryAt.ShouldBe(InTwentyEightMinutes);
        retryAfter.GetRemaining(Clock).ShouldBe(TimeSpan.FromMinutes(28));
    }

    [Fact]
    public void TryGetRetryAfter_BothReadableWithPastDate_ReturnsBothAndNoTimeRemains()
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, 3_600L)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2026-10-21T06:59:00Z");

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Delay.ShouldBe(TimeSpan.FromHours(1));
        retryAfter.GetRemaining(Clock).ShouldBe(TimeSpan.Zero);
    }

    [Theory]
    [InlineData(-1.5)]
    [InlineData("30")]
    [InlineData(null)]
    public void TryGetRetryAfter_UnreadableSecondsAndReadableDate_ReturnsDate(object? seconds)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, seconds)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2026-10-21T07:28:00+00:00");

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Date);
        retryAfter.Delay.ShouldBeNull();
        retryAfter.RetryAt.ShouldBe(InTwentyEightMinutes);
    }

    [Theory]
    [InlineData("tomorrow")]
    [InlineData(42)]
    [InlineData(null)]
    public void TryGetRetryAfter_ReadableSecondsAndUnreadableDate_ReturnsSecondsWithoutRetryAt(object? date)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, 30)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, date);

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Kind.ShouldBe(RetryAfterKind.Delay);
        retryAfter.Delay.ShouldBe(TimeSpan.FromSeconds(30));
        retryAfter.RetryAt.ShouldBeNull();
    }

    [Fact]
    public void TryGetRetryAfter_ReadableSecondsAndPastDateWithoutOffset_ReturnsSecondsWithoutRetryAt()
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, 30L)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2026-10-21T06:00:00");

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeTrue();
        retryAfter.ShouldNotBeNull();
        retryAfter.Delay.ShouldBe(TimeSpan.FromSeconds(30));
        retryAfter.RetryAt.ShouldBeNull();
    }

    [Fact]
    public void TryGetRetryAfter_NeitherReadable_ReturnsFalseAndNull()
    {
        // Arrange
        var error = CreateError()
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, -1)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2026-10-21T06:00:00");

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeFalse();
        retryAfter.ShouldBeNull();
    }

    [Fact]
    public void TryGetRetryAfter_NoHint_ReturnsFalseAndNull()
    {
        // Arrange
        var error = CreateError()
            .WithMetadata("traceId", "abc");

        // Act
        var found = error.TryGetRetryAfter(out var retryAfter, Clock);

        // Assert
        found.ShouldBeFalse();
        retryAfter.ShouldBeNull();
    }

    [Fact]
    public void TryGetRetryAfter_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.TryGetRetryAfter(out _, Clock));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("error");
    }

    #endregion

    #region WithRetryable

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithRetryable_AnyError_StoresSameValueAsBuilderAndLeavesOriginalUnchanged(bool retryable)
    {
        // Arrange
        var error = CreateError()
            .WithMetadata("Retryable", "yes");

        var expected = error.ToBuilder()
            .WithRetryable(retryable)
            .Build();

        // Act
        var result = error.WithRetryable(retryable);

        // Assert
        result.ShouldBe(expected);
        result.Metadata.Count.ShouldBe(1);
        result.Metadata[ResilienceMetadataKeys.Retryable].ShouldBe(retryable);
        error.Metadata.Count.ShouldBe(1);
        error.Metadata["Retryable"].ShouldBe("yes");
    }

    [Fact]
    public void WithRetryable_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.WithRetryable(true));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("error");
    }

    #endregion

    #region IsRetryable

    // One row per ErrorCategory: IsRetryable_EveryCategory_HasRow fails when the core adds a category.
    public static TheoryData<ErrorCategory, bool> RetryableByCategory => new()
    {
        { ErrorCategory.Validation, false },
        { ErrorCategory.Unauthenticated, false },
        { ErrorCategory.PermissionDenied, false },
        { ErrorCategory.NotFound, false },
        { ErrorCategory.Timeout, true },
        { ErrorCategory.Conflict, false },
        { ErrorCategory.Failure, false },
        { ErrorCategory.Critical, false },
        { ErrorCategory.NotImplemented, false },
        { ErrorCategory.Unavailable, true },
        { ErrorCategory.LimitExceeded, true },
    };

    [Theory]
    [MemberData(nameof(RetryableByCategory))]
    public void IsRetryable_CategoryWithoutFlagOrHint_ReturnsByCategory(ErrorCategory category, bool expected)
    {
        // Arrange
        var error = CreateError(category);

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBe(expected);
    }

    [Fact]
    public void IsRetryable_EveryCategory_HasRow()
    {
        // Arrange
        var categories = Enum.GetValues<ErrorCategory>();

        // Act
        var rows = RetryableByCategory.Count;

        // Assert
        rows.ShouldBe(categories.Length);
    }

    [Theory]
    [InlineData(ErrorCategory.Validation)]
    [InlineData(ErrorCategory.Conflict)]
    [InlineData(ErrorCategory.Critical)]
    public void IsRetryable_ReadableHint_ReturnsTrueWhateverCategory(ErrorCategory category)
    {
        // Arrange
        var error = CreateError(category)
            .WithRetryAfter(TimeSpan.FromSeconds(30));

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Fact]
    public void IsRetryable_PastDateWithOffset_ReturnsTrue()
    {
        // Arrange (a readable hint whose wait is over)
        var error = CreateError(ErrorCategory.Validation)
            .WithRetryAfter(Now.AddHours(-1));

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Theory]
    [InlineData(ErrorCategory.Validation)]
    [InlineData(ErrorCategory.Conflict)]
    [InlineData(ErrorCategory.Critical)]
    public void IsRetryable_UnreadableHint_ReturnsFalseForCategoryThatIsNotRetryable(ErrorCategory category)
    {
        // Arrange
        var error = CreateError(category)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, "30")
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "tomorrow");

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Theory]
    [InlineData(ErrorCategory.Validation)]
    [InlineData(ErrorCategory.Critical)]
    [InlineData(ErrorCategory.NotImplemented)]
    public void IsRetryable_FlagTrue_ReturnsTrueWhateverCategory(ErrorCategory category)
    {
        // Arrange
        var error = CreateError(category)
            .WithRetryable(true);

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Theory]
    [InlineData(ErrorCategory.Unavailable)]
    [InlineData(ErrorCategory.Timeout)]
    [InlineData(ErrorCategory.LimitExceeded)]
    public void IsRetryable_FlagFalse_ReturnsFalseForRetryableCategory(ErrorCategory category)
    {
        // Arrange
        var error = CreateError(category)
            .WithRetryable(false);

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_FlagFalseWithHint_ReturnsFalse()
    {
        // Arrange
        var error = CreateError(ErrorCategory.LimitExceeded)
            .WithRetryAfter(TimeSpan.FromSeconds(30), Now)
            .WithRetryable(false);

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeFalse();
    }

    public static TheoryData<object?> NotBoolFlags => new()
    {
        "true",
        "false",
        1,
        0,
        null!, // TheoryData does not take a null row without the operator
    };

    [Theory]
    [MemberData(nameof(NotBoolFlags))]
    public void IsRetryable_FlagThatIsNotBoolOnRetryableCategory_ReturnsTrue(object? flag)
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .WithMetadata(ResilienceMetadataKeys.Retryable, flag);

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(NotBoolFlags))]
    public void IsRetryable_FlagThatIsNotBoolOnOtherCategory_ReturnsFalse(object? flag)
    {
        // Arrange
        var error = CreateError(ErrorCategory.Validation)
            .WithMetadata(ResilienceMetadataKeys.Retryable, flag);

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(NotBoolFlags))]
    public void IsRetryable_FlagThatIsNotBoolWithHint_ReturnsTrue(object? flag)
    {
        // Arrange
        var error = CreateError(ErrorCategory.Validation)
            .WithMetadata(ResilienceMetadataKeys.Retryable, flag)
            .WithRetryAfter(TimeSpan.FromSeconds(30));

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Retryable")]
    [InlineData("RETRYABLE")]
    public void IsRetryable_FlagKeyInOtherCase_ReturnsItsValue(string key)
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .WithMetadata(key, false);

        // Act
        var isRetryable = error.IsRetryable(Clock);

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Theory]
    [InlineData(1999, true)]
    [InlineData(2026, false)]
    public void IsRetryable_DateWithoutOffset_UsesTimeProvider(int year, bool expected)
    {
        // Arrange (2000-01-01 without an offset is readable only while it is in the future)
        var error = CreateError(ErrorCategory.Validation)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2000-01-01T00:00:00");

        var clock = new FixedTimeProvider(new DateTimeOffset(year, 6, 1, 0, 0, 0, TimeSpan.Zero));

        // Act
        var isRetryable = error.IsRetryable(clock);

        // Assert
        isRetryable.ShouldBe(expected);
    }

    [Fact]
    public void IsRetryable_NoTimeProvider_UsesSystemClock()
    {
        // Arrange (in the past for the system clock)
        var error = CreateError(ErrorCategory.Validation)
            .WithMetadata(ResilienceMetadataKeys.RetryAfterDate, "2000-01-01T00:00:00");

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.IsRetryable(Clock));

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("error");
    }

    #endregion

    #region helper methods

    private static Error CreateError()
        => Error.Unavailable(TypeUri, Title);

    private static Error CreateError(ErrorCategory category)
        => new ErrorBuilder(category, TypeUri, Title).Build();

    #endregion
}
