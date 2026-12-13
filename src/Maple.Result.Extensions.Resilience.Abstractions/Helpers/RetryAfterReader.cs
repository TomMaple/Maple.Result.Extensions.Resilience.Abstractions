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
using System.Text.RegularExpressions;

namespace Maple.Results.Extensions.Resilience.Abstractions.Helpers;

/// <summary>
///     Reads the stored values of the retry hint. No value makes it throw: the values can come from another service.
/// </summary>
internal static class RetryAfterReader
{
    #region consts

    /// <summary>The number of fraction digits that a <see cref="DateTimeOffset" /> holds (ticks of 100 ns).</summary>
    private const int FractionDigits = 7;

    /// <summary>The preferred format of an HTTP-date (RFC 9110, section 5.6.7), e.g., <c>Wed, 21 Oct 2026 07:28:00 GMT</c>.</summary>
    private const string HttpDateFormat = "r";

    /// <summary>The largest number of seconds that a <see cref="TimeSpan" /> holds: <see cref="TimeSpan.MaxValue" /> in seconds.</summary>
    private const decimal MaxSeconds = 922_337_203_685.4775807m;

    /// <summary><see cref="MaxSeconds" /> as a <see cref="double" />: <see cref="TimeSpan.TotalSeconds" /> of <see cref="TimeSpan.MaxValue" />.</summary>
    private const double MaxSecondsAsDouble = 922_337_203_685.4775807;

    /// <summary>The format of a normalized RFC 3339 text without an offset.</summary>
    private const string Rfc3339Format = "yyyy-MM-dd'T'HH:mm:ss.fffffff";

    /// <summary>
    ///     The shape of an RFC 3339 date and time (section 5.6): an upper-case <c>T</c>, any fraction of a second, and <c>Z</c>, a numeric offset or
    ///     no offset.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <c>[0-9]</c> rather than <c>\d</c>, which matches the digits of other scripts too; <c>\A</c> and <c>\z</c> rather than <c>^</c> and
    ///         <c>$</c>, which matches before a final line break too.
    ///     </para>
    ///     <para>
    ///         A plain field rather than <c>[GeneratedRegex]</c>: the code coverage of CI counts the generated code, which the tests of this package
    ///         do not exercise. Under Native AOT the pattern runs on the interpreter, which is fast enough for one short text per call.
    ///     </para>
    /// </remarks>
    private static readonly Regex Rfc3339Shape = new(
        @"\A(?<dateTime>[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2})(?:\.(?<fraction>[0-9]+))?(?<offset>Z|[+-][0-9]{2}:[0-9]{2})?\z",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    /// <summary>The format of a normalized RFC 3339 text with a numeric offset.</summary>
    private const string Rfc3339WithOffsetFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffffzzz";

    #endregion

    /// <summary>
    ///     Reads a stored <see cref="ResilienceMetadataKeys.RetryAfterDate" /> value.
    /// </summary>
    /// <param name="value">The stored value.</param>
    /// <param name="instant">The instant of the value.</param>
    /// <param name="hasOffset">
    ///     Whether the value names its offset (<c>Z</c>, <c>GMT</c>, a numeric offset, a <see cref="DateTimeOffset" />,
    ///     a <see cref="DateTime" /> of kind <see cref="DateTimeKind.Utc" /> or <see cref="DateTimeKind.Local" />); otherwise, the instant assumes UTC.
    /// </param>
    /// <returns><see langword="true" /> if the value has one of the accepted forms.</returns>
    public static bool TryReadDate(object? value, out DateTimeOffset instant, out bool hasOffset)
    {
        switch (value)
        {
            case string text:
                return TryParseRfc3339(text, out instant, out hasOffset) || TryParseHttpDate(text, out instant, out hasOffset);

            case DateTimeOffset dateTimeOffset:
                instant = dateTimeOffset;
                hasOffset = true;

                return true;

            case DateTime { Kind: DateTimeKind.Unspecified } dateTime:
                var assumedUtc = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
                instant = new DateTimeOffset(assumedUtc);
                hasOffset = false;

                return true;

            case DateTime dateTime:
                // ToUniversalTime clamps instead of throwing at the ends of the range.
                var utc = dateTime.ToUniversalTime();
                instant = new DateTimeOffset(utc);
                hasOffset = true;

                return true;

            default:
                instant = default;
                hasOffset = false;

                return false;
        }
    }

    /// <summary>
    ///     Reads a stored <see cref="ResilienceMetadataKeys.RetryAfterSeconds" /> value: a number of seconds, with or without a fraction, that is not
    ///     negative and fits a <see cref="TimeSpan" />, of any integral type or a <see cref="decimal" />, <see cref="double" /> or <see cref="float" />.
    /// </summary>
    /// <param name="value">The stored value.</param>
    /// <param name="delay">The delay; <see cref="TimeSpan.Zero" /> if the value is not readable.</param>
    /// <returns><see langword="true" /> if the value is readable.</returns>
    /// <remarks>
    ///     An integral number or a <see cref="decimal" /> is read exactly, to the tick. A <see cref="double" /> or a <see cref="float" /> is read with
    ///     <see cref="TimeSpan.FromSeconds(double)" />, so the delay may differ from it by a part of a millisecond, which does not matter for a delay.
    /// </remarks>
    public static bool TryReadSeconds(object? value, out TimeSpan delay)
    {
        TimeSpan? seconds = value switch
        {
            sbyte number => FromDecimal(number),
            byte number => FromDecimal(number),
            short number => FromDecimal(number),
            ushort number => FromDecimal(number),
            int number => FromDecimal(number),
            uint number => FromDecimal(number),
            long number => FromDecimal(number),
            ulong number => FromDecimal(number),
            decimal number => FromDecimal(number),
            double number => FromDouble(number),
            float number => FromDouble(number),
            _ => null
        };

        delay = seconds ?? TimeSpan.Zero;
        return seconds.HasValue;
    }

    #region helper methods

    /// <summary>
    ///     Converts seconds to a delay exactly; a part of a tick is dropped. <see langword="null" /> for seconds that are negative or too large.
    /// </summary>
    private static TimeSpan? FromDecimal(decimal seconds)
        => seconds is >= 0 and <= MaxSeconds
            ? TimeSpan.FromTicks((long)(seconds * TimeSpan.TicksPerSecond))
            : null;

    /// <summary>
    ///     Converts seconds to a delay, to a part of a millisecond. <see langword="null" /> for seconds that are negative, too large or NaN.
    /// </summary>
    private static TimeSpan? FromDouble(double seconds)
        => seconds is >= 0 and <= MaxSecondsAsDouble
            ? TimeSpan.FromSeconds(seconds)
            : null;

    /// <summary>
    ///     Parses an HTTP-date in the preferred format of RFC 9110; the obsolete formats are not accepted.
    /// </summary>
    /// <remarks>
    ///     The parse alone ignores the case of the names; formatting the instant back and comparing the texts makes the match exact
    ///     (the case, the padding and the day of the week).
    /// </remarks>
    private static bool TryParseHttpDate(string text, out DateTimeOffset instant, out bool hasOffset)
    {
        hasOffset = true;
        if (!DateTimeOffset.TryParseExact(text, HttpDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out instant))
            return false;

        var formatted = instant.ToString(HttpDateFormat, CultureInfo.InvariantCulture);

        return string.Equals(formatted, text, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Parses an RFC 3339 date and time (section 5.6) with an upper-case <c>T</c> and <c>Z</c>, any fraction of a second, and an optional offset.
    /// </summary>
    /// <remarks>
    ///     The text is matched against <see cref="Rfc3339Shape" /> first, because the parse methods of .NET alone accept too much
    ///     (e.g., other separators, a missing time or a culture-specific format). The parse then checks the ranges
    ///     (e.g., the 30th of February, an offset beyond ±14 hours, or an instant outside the range of <see cref="DateTimeOffset" />) without throwing.
    /// </remarks>
    private static bool TryParseRfc3339(string text, out DateTimeOffset instant, out bool hasOffset)
    {
        var match = Rfc3339Shape.Match(text);
        if (!match.Success)
        {
            instant = default;
            hasOffset = false;

            return false;
        }

        var dateTime = match.Groups["dateTime"].Value;
        var fraction = match.Groups["fraction"].Value;
        var offset = match.Groups["offset"];

        // DateTimeOffset holds seven fraction digits: a longer fraction is truncated, a shorter one is padded.
        var fractionText = fraction.Length > FractionDigits
            ? fraction[..FractionDigits]
            : fraction.PadRight(FractionDigits, '0');

        hasOffset = offset.Success;
        if (!hasOffset)
        {
            var normalized = $"{dateTime}.{fractionText}";
            return DateTimeOffset.TryParseExact(normalized, Rfc3339Format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out instant);
        }

        var offsetText = offset.Value == "Z"
            ? "+00:00"
            : offset.Value;

        var normalizedWithOffset = $"{dateTime}.{fractionText}{offsetText}";

        return DateTimeOffset.TryParseExact(normalizedWithOffset, Rfc3339WithOffsetFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out instant);
    }

    #endregion
}
