// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Helpers;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.RetryAfterTests;

public sealed class RetryAfterReadingUnitTests
{
    #region consts

    private static readonly DateTimeOffset RetryAt = new(2026, 10, 21, 7, 28, 0, TimeSpan.Zero);
    private static readonly ErrorUri TypeUri = ErrorUri.Tag("tag:example.com,2024:Test");

    #endregion

    #region TryRead

    public static TheoryData<string, TimeSpan?, DateTimeOffset?> ReadableTexts => new()
    {
        { """{"seconds":120}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":1.2}""", TimeSpan.FromMilliseconds(1_200), null },
        { """{"seconds":0}""", TimeSpan.Zero, null },
        { """{"at":"2026-10-21T07:28:00+00:00"}""", null, RetryAt },
        { """{"at":"2026-10-21T07:28:00Z"}""", null, RetryAt },
        { """{"seconds":120,"at":"2026-10-21T07:28:00+00:00"}""", TimeSpan.FromSeconds(120), RetryAt },
        { """{ "at": "2026-10-21T09:28:00+02:00", "seconds": 120.0 }""", TimeSpan.FromSeconds(120), RetryAt },
        // A member that a later version may add
        { """{"seconds":120,"reason":"maintenance"}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":120,"\ud800abcdefg":1}""", TimeSpan.FromSeconds(120), null },
        // A half that is null counts as missing
        { """{"seconds":120,"at":null}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":null,"at":"2026-10-21T07:28:00Z"}""", null, RetryAt }
    };

    public static TheoryData<string?> UnreadableTexts => new()
    {
        null!, // TheoryData does not take a null row without the operator
        "",
        " ",
        "tomorrow",
        "{",
        "120",
        "\"2026-10-21T07:28:00Z\"",
        "null",
        "[120]",
        "{}",
        """{"seconds":120}}""",
        """{"Seconds":120}""",
        """{"seconds":"120"}""",
        """{"seconds":-1}""",
        """{"seconds":922337203686}""",
        """{"seconds":1e400}""",
        """{"at":"2026-10-21T07:28:00"}""",
        """{"at":"Wed, 21 Oct 2026 07:28:00 GMT"}""",
        """{"at":1761031680}""",
        """{"at":"\ud800"}""",
        // JsonElement throws when it compares such a name
        """{"\ud800abcdefg":1}""",
        // One half that is not valid makes the whole text unreadable
        """{"seconds":120,"at":"2026-10-21T07:28:00"}""",
        """{"seconds":-1,"at":"2026-10-21T07:28:00Z"}""",
        // No half at all
        """{"seconds":null}""",
        """{"seconds":null,"at":null}"""
    };

    [Theory]
    [MemberData(nameof(ReadableTexts))]
    public void TryRead_ReadableText_ReturnsHint(string text, TimeSpan? expectedDelay, DateTimeOffset? expectedRetryAt)
    {
        // Act
        var isRead = RetryAfter.TryRead(text, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBe(expectedDelay);
        item.RetryAt.ShouldBe(expectedRetryAt);
    }

    [Theory]
    [MemberData(nameof(UnreadableTexts))]
    public void TryRead_UnreadableText_ReturnsFalseAndNull(string? text)
    {
        // Act
        var isRead = RetryAfter.TryRead(text, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    [Fact]
    public void TryRead_TextThatIsNotValidUtf16_ReturnsFalseAndNull()
    {
        // Arrange (a lone surrogate, which has no form in UTF-8)
        const string Text = "{\"at\":\"\ud800\"}";

        // Act
        var isRead = RetryAfter.TryRead(Text, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    [Theory]
    [InlineData(1_200_000_000L)]
    [InlineData(12_000_000L)]
    [InlineData(1L)]
    [InlineData(0L)]
    [InlineData(long.MaxValue)]
    public void TryRead_WrittenDelay_ReturnsEqualHint(long ticks)
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromTicks(ticks));
        var text = sut.Write();

        // Act
        var isRead = RetryAfter.TryRead(text, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    [Fact]
    public void TryRead_WrittenReceivedDelay_ReturnsEqualHint()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromMilliseconds(1_200), RetryAt.AddTicks(1));
        var text = sut.Write();

        // Act
        var isRead = RetryAfter.TryRead(text, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    #endregion

    #region TryReadValue: seconds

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
        { 922_337_203_685.4775807m, TimeSpan.MaxValue }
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
        { TimeSpan.MaxValue.TotalSeconds, TimeSpan.MaxValue }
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
        // Numeric types that are not read, whatever their value.
        (Half)120,
        (Int128)120,
        (UInt128)120,
        new BigInteger(120),
        (nint)120,
        (nuint)120,
        "120",
        null!, // TheoryData does not take a null row without the operator
        true,
        'x',
        TimeSpan.FromSeconds(120)
    };

    [Theory]
    [MemberData(nameof(ReadableExactSeconds))]
    public void TryReadValue_IntegralOrDecimalSeconds_ReturnsExactDelay(object seconds, TimeSpan expectedDelay)
    {
        // Arrange
        var value = new Dictionary<string, object?> { ["seconds"] = seconds };

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBe(expectedDelay);
        item.RetryAt.ShouldBeNull();
    }

    [Theory]
    [MemberData(nameof(ReadableDoubleSeconds))]
    public void TryReadValue_DoubleOrFloatSeconds_ReturnsDelayWithinOneMillisecond(object seconds, TimeSpan expectedDelay)
    {
        // Arrange
        var value = new Dictionary<string, object?> { ["seconds"] = seconds };

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldNotBeNull();
        item.Delay.Value.ShouldBe(expectedDelay, TimeSpan.FromMilliseconds(1));
    }

    [Theory]
    [MemberData(nameof(UnreadableSeconds))]
    public void TryReadValue_UnreadableSeconds_ReturnsFalseAndNull(object? seconds)
    {
        // Arrange
        var value = new Dictionary<string, object?> { ["seconds"] = seconds };

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    #endregion

    #region TryReadValue: at

    public static TheoryData<string, DateTimeOffset> ReadableDates => new()
    {
        { "2026-10-21T07:28:00+00:00", RetryAt },
        { "2026-10-21T07:28:00Z", RetryAt },
        { "2026-10-21T09:28:00+02:00", RetryAt },
        { "2026-10-21T02:28:00-05:00", RetryAt },
        { "2026-10-21T07:28:00-00:00", RetryAt },
        { "2026-10-21T21:28:00+14:00", RetryAt },
        { "2026-10-21T07:28:00.5Z", RetryAt.AddMilliseconds(500) },
        { "2026-10-21T09:28:00.123+02:00", RetryAt.AddMilliseconds(123) },
        { "2026-10-21T07:28:00.1234567Z", RetryAt.AddTicks(1_234_567) },
        // More digits than a DateTimeOffset holds are cut
        { "2026-10-21T07:28:00.123456789Z", RetryAt.AddTicks(1_234_567) },
        // In the past: the wait is over
        { "2000-01-01T00:00:00Z", new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero) }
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
        // Without an offset
        "2026-10-21T07:28:00",
        "2026-10-21T07:28:00.5",
        // HTTP-dates
        "Wed, 21 Oct 2026 07:28:00 GMT",
        // Not a text
        1_761_031_680L,
        new DateTimeOffset(2026, 10, 21, 7, 28, 0, TimeSpan.Zero),
        new DateTime(2026, 10, 21, 7, 28, 0, DateTimeKind.Utc),
        null!, // TheoryData does not take a null row without the operator
        true,
        TimeSpan.FromMinutes(28)
    };

    [Theory]
    [MemberData(nameof(ReadableDates))]
    public void TryReadValue_DateWithOffset_ReturnsRetryAtInUtc(string at, DateTimeOffset expectedRetryAt)
    {
        // Arrange
        var value = new Dictionary<string, object?> { ["at"] = at };

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBeNull();
        item.RetryAt.ShouldBe(expectedRetryAt);
        item.RetryAt!.Value.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Theory]
    [MemberData(nameof(UnreadableDates))]
    public void TryReadValue_UnreadableDate_ReturnsFalseAndNull(object? at)
    {
        // Arrange
        var value = new Dictionary<string, object?> { ["at"] = at };

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    #endregion

    #region TryReadValue: both halves

    public static TheoryData<string, TimeSpan?, DateTimeOffset?> ReadableJson => new()
    {
        { """{"seconds":120,"at":"2026-10-21T07:28:00+00:00"}""", TimeSpan.FromSeconds(120), RetryAt },
        { """{"seconds":120}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":120.0}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":1.2e2}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":0.1}""", TimeSpan.FromMilliseconds(100), null },
        { """{"at":"2026-10-21T07:28:00Z"}""", null, RetryAt },
        { """{"seconds":120,"reason":"maintenance"}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":120,"\ud800abcdefg":1}""", TimeSpan.FromSeconds(120), null },
        // The half that is not valid is left out
        { """{"seconds":120,"at":"2026-10-21T07:28:00"}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":120,"at":"tomorrow"}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":120,"at":"\ud800"}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":120,"at":null}""", TimeSpan.FromSeconds(120), null },
        { """{"seconds":-1,"at":"2026-10-21T07:28:00Z"}""", null, RetryAt },
        { """{"seconds":"120","at":"2026-10-21T07:28:00Z"}""", null, RetryAt },
        { """{"seconds":null,"at":"2026-10-21T07:28:00Z"}""", null, RetryAt },
        { """{"seconds":1e400,"at":"2026-10-21T07:28:00Z"}""", null, RetryAt }
    };

    public static TheoryData<object?> OtherValues => new()
    {
        null!, // TheoryData does not take a null row without the operator
        120,
        120L,
        120m,
        "120",
        "2026-10-21T07:28:00Z",
        true,
        new List<object?> { 120 },
        new Dictionary<string, object?>(),
        new Dictionary<string, int> { ["seconds"] = 120 },
        new Dictionary<string, JsonElement> { ["seconds"] = JsonHelper.ToElement("120") }
    };

    [Theory]
    [MemberData(nameof(ReadableJson))]
    public void TryReadValue_JsonObject_ReturnsValidHalves(string json, TimeSpan? expectedDelay, DateTimeOffset? expectedRetryAt)
    {
        // Arrange
        var value = JsonHelper.ToElement(json);

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBe(expectedDelay);
        item.RetryAt.ShouldBe(expectedRetryAt);
    }

    [Theory]
    [InlineData("120")]
    [InlineData("\"120\"")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("[120]")]
    [InlineData("{}")]
    [InlineData("{\"Seconds\":120}")]
    [InlineData("{\"\\ud800abcdefg\":1}")]
    [InlineData("{\"seconds\":-1,\"at\":\"tomorrow\"}")]
    public void TryReadValue_JsonWithoutValidHalf_ReturnsFalseAndNull(string json)
    {
        // Arrange
        var value = JsonHelper.ToElement(json);

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    // A name may be written with escapes: it is the same name.
    [Theory]
    [InlineData("""{"\u0073econds":120,"\u0061t":"2026-10-21T07:28:00Z"}""")]
    [InlineData("""{"\u0073\u0065\u0063\u006f\u006E\u0064\u0073":120,"\u0061\u0074":"2026-10-21T07:28:00Z"}""")]
    public void TryReadValue_NamesWithEscapes_ReturnsBothHalves(string json)
    {
        // Arrange
        var value = JsonHelper.ToElement(json);

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBe(TimeSpan.FromSeconds(120));
        item.RetryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public void TryReadValue_RepeatedNames_ReturnsLastValues()
    {
        // Arrange
        var value = JsonHelper.ToElement("""{"seconds":1,"at":"2000-01-01T00:00:00Z","seconds":120,"at":"2026-10-21T07:28:00Z"}""");

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBe(TimeSpan.FromSeconds(120));
        item.RetryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public void TryReadValue_RepeatedNameWithInvalidLastValue_ReturnsOtherHalf()
    {
        // Arrange
        var value = JsonHelper.ToElement("""{"seconds":120,"at":"2026-10-21T07:28:00Z","seconds":-1}""");

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBeNull();
        item.RetryAt.ShouldBe(RetryAt);
    }

    // Another service can send any number of such names, and an exception for each would make the reading slow.
    [Theory]
    [InlineData("""{"\ud800":1,"seconds":120}""")]
    [InlineData("""{"\uD800":1,"seconds":120}""")]
    [InlineData("""{"\uDC00abcdefg":1,"seconds":120}""")]
    [InlineData("""{"seconds\udfff":1,"seconds":120}""")]
    [InlineData("""{"\u0073econds\uDBFF":1,"seconds":120}""")]
    public void TryReadValue_NameThatIsNotValidUnicode_ThrowsAndCatchesNoException(string json)
    {
        // Arrange
        var value = JsonHelper.ToElement(json);
        RetryAfter? item = null;

        // Act
        var count = ExceptionHelper.CountThrown(() => RetryAfter.TryReadValue(value, out item));

        // Assert
        count.ShouldBe(0);
        item.ShouldNotBeNull();
        item.Delay.ShouldBe(TimeSpan.FromSeconds(120));
    }

    [Theory]
    [MemberData(nameof(OtherValues))]
    public void TryReadValue_OtherValue_ReturnsFalseAndNull(object? value)
    {
        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    [Fact]
    public void TryReadValue_UndefinedJsonElement_ReturnsFalseAndNull()
    {
        // Act
        var isRead = RetryAfter.TryReadValue(default(JsonElement), out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    [Fact]
    public void TryReadValue_ElementOfDisposedDocument_ThrowsObjectDisposedException()
    {
        // Arrange (a mistake of the calling code, which a result of false would hide)
        var document = JsonDocument.Parse("""{"seconds":120}""");
        var value = document.RootElement;
        document.Dispose();

        // Act
        var exception = Record.Exception(() => RetryAfter.TryReadValue(value, out _));

        // Assert
        exception.ShouldBeOfType<ObjectDisposedException>();
    }

    [Fact]
    public void TryReadValue_TextThatIsNotValidUtf8_ReturnsValidHalf()
    {
        // Arrange (0xFF is not valid in UTF-8: the parser accepts it, and reading the text throws)
        byte[] json = [.. "{\"seconds\":120,\"at\":\""u8, 0xFF, .. "\"}"u8];
        using var document = JsonDocument.Parse(json);

        // Act
        var isRead = RetryAfter.TryReadValue(document.RootElement, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldBe(new RetryAfter(TimeSpan.FromSeconds(120)));
    }

    [Fact]
    public void TryReadValue_NameThatIsNotValidUtf8_IgnoresMember()
    {
        // Arrange
        byte[] json = [.. "{\"seconds\":120,\""u8, 0xFF, .. "\":1}"u8];
        using var document = JsonDocument.Parse(json);

        // Act
        var isRead = RetryAfter.TryReadValue(document.RootElement, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldBe(new RetryAfter(TimeSpan.FromSeconds(120)));
    }

    [Fact]
    public void TryReadValue_DictionaryOfJsonElements_ReturnsHint()
    {
        // Arrange
        var value = new Dictionary<string, object?>
        {
            ["seconds"] = JsonHelper.ToElement("120"),
            ["at"] = JsonHelper.ToElement("\"2026-10-21T07:28:00Z\"")
        };

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.Delay.ShouldBe(TimeSpan.FromSeconds(120));
        item.RetryAt.ShouldBe(RetryAt);
    }

    [Fact]
    public void TryReadValue_ValueOfHint_ReturnsEqualHint()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromMilliseconds(1_200), RetryAt.AddTicks(1));
        var value = sut.GetValue();

        // Act
        var isRead = RetryAfter.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    #endregion

    #region item of an error

    [Fact]
    public void ErrorWith_DateAfterDelay_ReplacesWholeHint()
    {
        // Arrange
        var error = CreateError()
            .With(new RetryAfter(TimeSpan.FromSeconds(120)));

        // Act
        var changed = error.With(new RetryAfter(RetryAt));

        // Assert
        changed.TryGet<RetryAfter>(out var item).ShouldBeTrue();
        item.ShouldBe(new RetryAfter(RetryAt));
    }

    [Fact]
    public void ErrorTryGet_AfterProcessHop_ReturnsEqualHint()
    {
        // Arrange
        var sut = new RetryAfter(TimeSpan.FromSeconds(120), RetryAt);
        var sent = CreateError()
            .With(sut);

        var received = ErrorHelper.AfterProcessHop(sent);

        // Act
        var isFound = received.TryGet<RetryAfter>(out var item);

        // Assert
        isFound.ShouldBeTrue();
        item.ShouldBe(sut);
        received.ShouldBe(sent);
    }

    [Theory]
    [InlineData("retryAfter")]
    [InlineData("RetryAfter")]
    [InlineData("RETRYAFTER")]
    public void ErrorTryGet_RawMember_ReturnsHint(string name)
    {
        // Arrange
        var error = CreateError()
            .ToBuilder()
            .SetRawMember(name, JsonHelper.ToElement("""{"seconds":120}"""))
            .Build();

        // Act
        var isFound = error.TryGet<RetryAfter>(out var item);

        // Assert
        isFound.ShouldBeTrue();
        item.ShouldBe(new RetryAfter(TimeSpan.FromSeconds(120)));
    }

    [Fact]
    public void ErrorTryGet_ItemAndRawMember_ReturnsItem()
    {
        // Arrange (the header of a response became the item, and its body has a hint too)
        var sut = new RetryAfter(TimeSpan.FromSeconds(30));
        var error = CreateError()
            .ToBuilder()
            .SetRawMember("retryAfter", JsonHelper.ToElement("""{"seconds":120}"""))
            .Set(sut)
            .Build();

        // Act
        var isFound = error.TryGet<RetryAfter>(out var item);

        // Assert
        isFound.ShouldBeTrue();
        item.ShouldBe(sut);
    }

    #endregion

    #region helper methods

    private static Error CreateError()
        => Error.Unavailable(TypeUri, "The service is unavailable.");

    #endregion
}
