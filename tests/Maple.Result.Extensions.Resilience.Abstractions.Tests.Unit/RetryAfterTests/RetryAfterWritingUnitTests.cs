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
using System.Collections.Generic;
using System.Globalization;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.RetryAfterTests;

public sealed class RetryAfterWritingUnitTests
{
    #region consts

    private static readonly DateTimeOffset RetryAt = new(2026, 10, 21, 7, 28, 0, TimeSpan.Zero);

    #endregion

    #region contract

    [Fact]
    public void MemberName_Always_IsRetryAfter()
    {
        // Act
        var name = RetryAfter.MemberName;

        // Assert
        name.ShouldBe("retryAfter");
    }

    [Fact]
    public void TypeName_Always_IsNameOfContract()
    {
        // Act
        var typeName = ErrorExtensionCollection.GetTypeName<RetryAfter>();

        // Assert
        typeName.ShouldBe("Maple.Results.Extensions.Resilience.Abstractions.RetryAfter");
    }

    #endregion

    #region GetValue

    [Fact]
    public void GetValue_Delay_ReturnsSecondsOnly()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromMilliseconds(1_200));

        // Act
        var members = sut.GetValue();

        // Assert
        members.Keys.ShouldBe(["seconds"]);
        members["seconds"].ShouldBeOfType<decimal>().ShouldBe(1.2m);
    }

    [Fact]
    public void GetValue_RetryAt_ReturnsAtOnly()
    {
        // Arrange
        var sut = new RetryAfter(RetryAt);

        // Act
        var members = sut.GetValue();

        // Assert
        members.Keys.ShouldBe(["at"]);
        members["at"].ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Fact]
    public void GetValue_ReceivedDelay_ReturnsSecondsAndAt()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), RetryAt.AddSeconds(-120));

        // Act
        var members = sut.GetValue();

        // Assert
        members.Keys.ShouldBe(["seconds", "at"]);
        members["seconds"].ShouldBeOfType<decimal>().ShouldBe(120m);
        members["at"].ShouldBe("2026-10-21T07:28:00+00:00");
    }

    [Fact]
    public void GetValue_ItemOfUnknownType_ReturnsReadOnlyDictionary()
    {
        // Arrange (a library that writes a response does not know the type of the item)
        IPublicErrorExtension sut = new RetryAfter(TimeSpan.FromSeconds(120));

        // Act
        var value = sut.GetValue();

        // Assert
        value.ShouldBeAssignableTo<IReadOnlyDictionary<string, object?>>();
        value.ShouldBeAssignableTo<IDictionary<string, object?>>()!.IsReadOnly.ShouldBeTrue();
    }

    #endregion

    #region Write

    [Theory]
    [InlineData(1_200_000_000L, "120")]
    [InlineData(12_000_000L, "1.2")]
    [InlineData(30_000_001L, "3.0000001")]
    [InlineData(1L, "0.0000001")]
    [InlineData(0L, "0")]
    [InlineData(long.MaxValue, "922337203685.4775807")]
    public void Write_Delay_ReturnsSecondsToTheTick(long ticks, string expectedSeconds)
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromTicks(ticks));

        // Act
        var text = sut.Write();

        // Assert
        text.ShouldBe($"{{\"seconds\":{expectedSeconds}}}");
    }

    [Theory]
    [InlineData(0L, "2026-10-21T07:28:00+00:00")]
    [InlineData(4_000_000L, "2026-10-21T07:28:00.4+00:00")]
    [InlineData(1_200_000L, "2026-10-21T07:28:00.12+00:00")]
    [InlineData(1L, "2026-10-21T07:28:00.0000001+00:00")]
    public void Write_RetryAt_ReturnsUtcTextToTheTick(long fractionTicks, string expectedAt)
    {
        // Arrange
        var sut = new RetryAfter(RetryAt.AddTicks(fractionTicks));

        // Act
        var text = sut.Write();

        // Assert
        text.ShouldBe($"{{\"at\":\"{expectedAt}\"}}");
    }

    [Fact]
    public void Write_ReceivedDelay_ReturnsSecondsThenAt()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), RetryAt.AddSeconds(-120));

        // Act
        var text = sut.Write();

        // Assert
        text.ShouldBe("""{"seconds":120,"at":"2026-10-21T07:28:00+00:00"}""");
    }

    [Theory]
    [InlineData("fi-FI")]
    [InlineData("th-TH")]
    public void Write_OtherCulture_ReturnsSameText(string culture)
    {
        // Arrange (a decimal comma and a time separator of its own; a Buddhist calendar)
        var sut = new RetryAfter(TimeSpan.FromMilliseconds(1_200), RetryAt);
        var originalCulture = CultureInfo.CurrentCulture;
        string text;

        // Act
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            text = sut.Write();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        // Assert
        text.ShouldBe("""{"seconds":1.2,"at":"2026-10-21T07:28:01.2+00:00"}""");
    }

    #endregion
}
