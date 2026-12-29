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

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.RetryAfterTests;

public sealed class RetryAfterUnitTests
{
    #region consts

    private static readonly DateTimeOffset Now = new(2026, 10, 21, 7, 0, 0, TimeSpan.Zero);
    private static readonly TimeProvider Clock = new FixedTimeProvider(Now);

    #endregion

    #region ctor(TimeSpan)

    [Theory]
    [InlineData(1_200_000_000L)]
    [InlineData(12_000_000L)]
    [InlineData(1L)]
    [InlineData(0L)]
    [InlineData(long.MaxValue)]
    public void Ctor_Delay_KeepsItWithoutRetryAt(long ticks)
    {
        // Arrange
        var delay = TimeSpan.FromTicks(ticks);

        // Act
        var sut = new RetryAfter(delay);

        // Assert
        sut.Delay.ShouldBe(delay);
        sut.RetryAt.ShouldBeNull();
    }

    [Fact]
    public void Ctor_NegativeDelay_ThrowsArgumentOutOfRangeException()
    {
        // Act
        var exception = Record.Exception(() => new RetryAfter(TimeSpan.FromTicks(-1)));

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("delay");
    }

    #endregion

    #region ctor(DateTimeOffset)

    public static TheoryData<DateTimeOffset> RetryTimes => new()
    {
        Now.AddMinutes(28),
        Now.AddMinutes(28).AddTicks(1),
        Now.AddYears(-1),
        DateTimeOffset.MinValue,
        DateTimeOffset.MaxValue
    };

    [Theory]
    [MemberData(nameof(RetryTimes))]
    public void Ctor_RetryAt_KeepsItWithoutDelay(DateTimeOffset retryAt)
    {
        // Act
        var sut = new RetryAfter(retryAt);

        // Assert
        sut.RetryAt.ShouldBe(retryAt);
        sut.Delay.ShouldBeNull();
    }

    [Fact]
    public void Ctor_RetryAtWithOffset_ConvertsItToUtc()
    {
        // Arrange
        var retryAt = new DateTimeOffset(2026, 10, 21, 9, 28, 0, TimeSpan.FromHours(2));

        // Act
        var sut = new RetryAfter(retryAt);

        // Assert
        sut.RetryAt.ShouldNotBeNull();
        sut.RetryAt.Value.Offset.ShouldBe(TimeSpan.Zero);
        sut.RetryAt.Value.DateTime.ShouldBe(new DateTime(2026, 10, 21, 7, 28, 0));
    }

    #endregion

    #region ctor(TimeSpan, DateTimeOffset)

    [Theory]
    [InlineData(1_200_000_000L)]
    [InlineData(12_000_000L)]
    [InlineData(1L)]
    [InlineData(0L)]
    public void Ctor_ReceivedDelay_KeepsDelayAndEndOfWait(long ticks)
    {
        // Arrange
        var delay = TimeSpan.FromTicks(ticks);

        // Act
        var sut = new RetryAfter(delay, Now);

        // Assert
        sut.Delay.ShouldBe(delay);
        sut.RetryAt.ShouldBe(Now.AddTicks(ticks));
    }

    [Fact]
    public void Ctor_ReceivedAtWithOffset_ConvertsEndOfWaitToUtc()
    {
        // Arrange
        var receivedAt = new DateTimeOffset(2026, 10, 21, 9, 26, 0, TimeSpan.FromHours(2));

        // Act
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), receivedAt);

        // Assert
        sut.RetryAt.ShouldNotBeNull();
        sut.RetryAt.Value.Offset.ShouldBe(TimeSpan.Zero);
        sut.RetryAt.Value.DateTime.ShouldBe(new DateTime(2026, 10, 21, 7, 28, 0));
    }

    [Fact]
    public void Ctor_EndOfWaitEqualToMaxValue_KeepsIt()
    {
        // Arrange
        var delay = TimeSpan.FromSeconds(120);

        // Act
        var sut = new RetryAfter(delay, DateTimeOffset.MaxValue - delay);

        // Assert
        sut.RetryAt.ShouldBe(DateTimeOffset.MaxValue);
    }

    [Fact]
    public void Ctor_EndOfWaitOneTickBeyondMaxValue_KeepsDelayOnly()
    {
        // Arrange
        var delay = TimeSpan.FromSeconds(120);
        var receivedAt = DateTimeOffset.MaxValue - delay + TimeSpan.FromTicks(1);

        // Act
        var sut = new RetryAfter(delay, receivedAt);

        // Assert
        sut.Delay.ShouldBe(delay);
        sut.RetryAt.ShouldBeNull();
    }

    [Fact]
    public void Ctor_ReceivedMaxDelay_KeepsDelayOnly()
    {
        // Act
        var sut = new RetryAfter(TimeSpan.MaxValue, Now);

        // Assert
        sut.Delay.ShouldBe(TimeSpan.MaxValue);
        sut.RetryAt.ShouldBeNull();
    }

    [Fact]
    public void Ctor_PositiveOffsetNearMaxValue_KeepsEndOfWait()
    {
        // Arrange (the clock time of the offset would pass the maximum, the instant does not)
        var receivedAt = new DateTimeOffset(9999, 12, 31, 23, 59, 0, TimeSpan.FromHours(2));

        // Act
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), receivedAt);

        // Assert
        sut.RetryAt.ShouldBe(new DateTimeOffset(9999, 12, 31, 22, 1, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Ctor_NegativeReceivedDelay_ThrowsArgumentOutOfRangeException()
    {
        // Act
        var exception = Record.Exception(() => new RetryAfter(TimeSpan.FromTicks(-1), Now));

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("delay");
    }

    #endregion

    #region IsRetryable

    [Fact]
    public void IsRetryable_Delay_IsTrue()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120));

        // Act
        var isRetryable = sut.IsRetryable;

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Fact]
    public void IsRetryable_PastRetryAt_IsTrue()
    {
        // Arrange
        var sut = new RetryAfter(Now.AddYears(-1));

        // Act
        var isRetryable = sut.IsRetryable;

        // Assert
        isRetryable.ShouldBeTrue();
    }

    #endregion

    #region Kind

    [Fact]
    public void Kind_DelayOnly_IsDelay()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120));

        // Act
        var kind = sut.Kind;

        // Assert
        kind.ShouldBe(RetryAfterKind.Delay);
    }

    [Fact]
    public void Kind_RetryAtOnly_IsDate()
    {
        // Arrange
        var sut = new RetryAfter(Now.AddMinutes(28));

        // Act
        var kind = sut.Kind;

        // Assert
        kind.ShouldBe(RetryAfterKind.Date);
    }

    [Fact]
    public void Kind_DelayAndRetryAt_IsDelay()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), Now);

        // Act
        var kind = sut.Kind;

        // Assert
        kind.ShouldBe(RetryAfterKind.Delay);
    }

    #endregion

    #region GetRemaining

    [Fact]
    public void GetRemaining_RetryAtInFuture_ReturnsTimeUntilRetryAt()
    {
        // Arrange
        var sut = new RetryAfter(Now.AddMinutes(28));

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.FromMinutes(28));
    }

    [Fact]
    public void GetRemaining_RetryAtEqualToNow_ReturnsZero()
    {
        // Arrange
        var sut = new RetryAfter(Now);

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void GetRemaining_RetryAtInPast_ReturnsZero()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(30), Now.AddMinutes(-5));

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.Zero);
    }

    [Theory]
    [InlineData(2000)]
    [InlineData(2026)]
    [InlineData(9000)]
    public void GetRemaining_DelayOnly_ReturnsDelayWhateverClock(int year)
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120));
        var clock = new FixedTimeProvider(new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero));

        // Act
        var remaining = sut.GetRemaining(clock);

        // Assert
        remaining.ShouldBe(TimeSpan.FromSeconds(120));
    }

    [Fact]
    public void GetRemaining_DelayAndRetryAt_CountsFromRetryAt()
    {
        // Arrange (a delay of 30 s, received 20 s ago)
        var sut = new RetryAfter(TimeSpan.FromSeconds(30), Now.AddSeconds(-20));

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void GetRemaining_DelayWithFractionAndRetryAt_CountsExactly()
    {
        // Arrange (retry-after-ms: 200, received 50 ms ago)
        var sut = new RetryAfter(TimeSpan.FromMilliseconds(200), Now.AddMilliseconds(-50));

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.FromMilliseconds(150));
        sut.GetRemainingSeconds(Clock).ShouldBe(1L);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3_600)]
    public void GetRemaining_DelayReceivedAfterNow_ReturnsDelay(int secondsFromNow)
    {
        // Arrange (a delay of 120 s, received by a clock that is ahead of this one)
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), Now.AddSeconds(secondsFromNow));

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.FromSeconds(120));
    }

    [Fact]
    public void GetRemaining_DelayReceivedNow_ReturnsDelay()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), Now);

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.FromSeconds(120));
    }

    [Fact]
    public void GetRemaining_ZeroDelayReceivedAfterNow_ReturnsZero()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.Zero, Now.AddHours(1));

        // Act
        var remaining = sut.GetRemaining(Clock);

        // Assert
        remaining.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void GetRemaining_NoTimeProvider_UsesSystemClock()
    {
        // Arrange
        var sut = new RetryAfter(DateTimeOffset.UtcNow.AddYears(1));

        // Act
        var remaining = sut.GetRemaining();

        // Assert
        remaining.ShouldBeGreaterThan(TimeSpan.FromDays(300));
    }

    #endregion

    #region GetRemainingSeconds

    [Theory]
    [InlineData(10_000, 10L)]
    [InlineData(9_200, 10L)]
    [InlineData(9_999, 10L)]
    [InlineData(1, 1L)]
    [InlineData(0, 0L)]
    [InlineData(-5_000, 0L)]
    public void GetRemainingSeconds_RetryAt_ReturnsWholeSecondsRoundedUp(int millisecondsFromNow, long expectedSeconds)
    {
        // Arrange
        var sut = new RetryAfter(Now.AddMilliseconds(millisecondsFromNow));

        // Act
        var seconds = sut.GetRemainingSeconds(Clock);

        // Assert
        seconds.ShouldBe(expectedSeconds);
    }

    [Fact]
    public void GetRemainingSeconds_DelayWithFraction_RoundsUp()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromMilliseconds(9_200));

        // Act
        var seconds = sut.GetRemainingSeconds(Clock);

        // Assert
        seconds.ShouldBe(10L);
    }

    [Fact]
    public void GetRemainingSeconds_DelayReceivedAfterNow_ReturnsDelayRoundedUp()
    {
        // Arrange (a delay of 1.5 s, received by a clock that is one hour ahead of this one)
        var sut = new RetryAfter(TimeSpan.FromMilliseconds(1_500), Now.AddHours(1));

        // Act
        var seconds = sut.GetRemainingSeconds(Clock);

        // Assert
        seconds.ShouldBe(2L);
    }

    [Fact]
    public void GetRemainingSeconds_MaxDelay_ReturnsLargestWholeSecondsOfTimeSpan()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.MaxValue);

        // Act
        var seconds = sut.GetRemainingSeconds(Clock);

        // Assert
        seconds.ShouldBe(922_337_203_685L);
    }

    [Fact]
    public void GetRemainingSeconds_NoTimeProvider_UsesSystemClock()
    {
        // Arrange
        var sut = new RetryAfter(DateTimeOffset.UtcNow.AddYears(1));

        // Act
        var seconds = sut.GetRemainingSeconds();

        // Assert
        seconds.ShouldBeGreaterThan(300L * 24 * 60 * 60);
    }

    #endregion

    #region equality

    [Fact]
    public void Equals_SameDelayAndRetryAt_IsTrue()
    {
        // Arrange
        var first = new RetryAfter(TimeSpan.FromSeconds(120), Now);
        var second = new RetryAfter(TimeSpan.FromSeconds(120), Now);

        // Act
        var areEqual = first.Equals(second);

        // Assert
        areEqual.ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void Equals_SameInstantWithOtherOffset_IsTrue()
    {
        // Arrange
        var first = new RetryAfter(new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero));
        var second = new RetryAfter(new DateTimeOffset(2026, 10, 21, 9, 28, 0, TimeSpan.FromHours(2)));

        // Act
        var areEqual = first.Equals(second);

        // Assert
        areEqual.ShouldBeTrue();
    }

    [Fact]
    public void Equals_OtherDelay_IsFalse()
    {
        // Arrange
        var first = new RetryAfter(TimeSpan.FromSeconds(120), Now);
        var second = new RetryAfter(TimeSpan.FromSeconds(60), Now.AddSeconds(60));

        // Act
        var areEqual = first.Equals(second);

        // Assert
        areEqual.ShouldBeFalse();
    }

    [Fact]
    public void Equals_OtherRetryAt_IsFalse()
    {
        // Arrange
        var first = new RetryAfter(TimeSpan.FromSeconds(120), Now);
        var second = new RetryAfter(TimeSpan.FromSeconds(120));

        // Act
        var areEqual = first.Equals(second);

        // Assert
        areEqual.ShouldBeFalse();
    }

    #endregion
}
