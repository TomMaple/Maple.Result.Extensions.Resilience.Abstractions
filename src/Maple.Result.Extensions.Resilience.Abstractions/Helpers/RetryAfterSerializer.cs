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
using System.Buffers;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Maple.Results.Extensions.Resilience.Abstractions.Helpers;

/// <summary>
///     Writes and reads a <see cref="RetryAfter" /> as an object with the delay (<c>seconds</c>) and the time when the wait ends (<c>at</c>),
///     each only when the hint has it. No value makes a reader throw: it can come from another service.
/// </summary>
internal static class RetryAfterSerializer
{
    #region consts

    /// <summary>The name of the time when the wait ends.</summary>
    private const string AtName = "at";

    /// <summary>The number of fraction digits that a <see cref="DateTimeOffset" /> holds (ticks of 100 ns).</summary>
    private const int FractionDigits = 7;

    /// <summary>The largest number of seconds that a <see cref="TimeSpan" /> holds: <see cref="TimeSpan.MaxValue" /> in seconds.</summary>
    private const decimal MaxSeconds = 922_337_203_685.4775807m;

    /// <summary><see cref="MaxSeconds" /> as a <see cref="double" />: <see cref="TimeSpan.TotalSeconds" /> of <see cref="TimeSpan.MaxValue" />.</summary>
    private const double MaxSecondsAsDouble = 922_337_203_685.4775807;

    /// <summary>The format of a normalized RFC 3339 text.</summary>
    private const string Rfc3339Format = "yyyy-MM-dd'T'HH:mm:ss.fffffffzzz";

    /// <summary>The name of the delay.</summary>
    private const string SecondsName = "seconds";

    /// <summary>
    ///     The format in which the time is written: <c>F</c> writes the fraction of a second without its trailing zeros, and no fraction and no
    ///     decimal point for a whole second.
    /// </summary>
    private const string WrittenAtFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz";

    /// <summary>
    ///     The shape of an RFC 3339 date and time (section 5.6): an upper-case <c>T</c>, any fraction of a second, and <c>Z</c> or a numeric offset.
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
        @"\A(?<dateTime>[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2})(?:\.(?<fraction>[0-9]+))?(?<offset>Z|[+-][0-9]{2}:[0-9]{2})\z",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    // The relaxed encoder writes the + of an offset as it is. The text is a value of its own, which is never put into HTML as it is.
    private static readonly JsonWriterOptions WriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    #endregion

    /// <summary>
    ///     Returns the halves of a hint as plain values: the seconds as a <see cref="decimal" />, which holds every <see cref="TimeSpan" /> exactly,
    ///     and the time as an RFC 3339 text.
    /// </summary>
    public static ReadOnlyDictionary<string, object?> ToMembers(TimeSpan? delay, DateTimeOffset? retryAt)
    {
        var members = new Dictionary<string, object?>(2, StringComparer.Ordinal);

        if (delay.HasValue)
            members[SecondsName] = ToSeconds(delay.Value);

        if (retryAt.HasValue)
            members[AtName] = ToText(retryAt.Value);

        return new ReadOnlyDictionary<string, object?>(members);
    }

    /// <summary>
    ///     Reads the text that <see cref="Write" /> returned, all or nothing: a half that is there and not valid makes the text unreadable.
    /// </summary>
    /// <returns><see langword="true" /> if at least one half was read, and none is damaged.</returns>
    public static bool TryRead(string? text, out TimeSpan? delay, out DateTimeOffset? retryAt)
    {
        delay = null;
        retryAt = null;

        // A text of white space only is never JSON: it is answered here, so that no exception is thrown and caught for it.
        if (string.IsNullOrWhiteSpace(text))
            return false;

        try
        {
            using var document = JsonDocument.Parse(text);
            return TryReadHalves(document.RootElement, true, out delay, out retryAt);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            // Not JSON, or (ArgumentException) not valid UTF-16.
            return false;
        }
    }

    /// <summary>
    ///     Reads the value that <see cref="ToMembers" /> returned, or what another service wrote in its place: a half that is not valid is left out.
    /// </summary>
    /// <returns><see langword="true" /> if at least one half was read.</returns>
    public static bool TryReadValue(object? value, out TimeSpan? delay, out DateTimeOffset? retryAt)
    {
        return TryReadHalves(value, false, out delay, out retryAt);
    }

    /// <summary>
    ///     Writes the halves of a hint as JSON, without white space: the delay, then the time.
    /// </summary>
    public static string Write(TimeSpan? delay, DateTimeOffset? retryAt)
    {
        var buffer = new ArrayBufferWriter<byte>();

        using (var writer = new Utf8JsonWriter(buffer, WriterOptions))
        {
            writer.WriteStartObject();

            if (delay.HasValue)
            {
                var seconds = ToSeconds(delay.Value);
                writer.WriteNumber(SecondsName, seconds);
            }

            if (retryAt.HasValue)
            {
                var at = ToText(retryAt.Value);
                writer.WriteString(AtName, at);
            }

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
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
    ///     Returns the value of a member of a JSON object or of a dictionary; <see langword="null" /> if there is none, or for a JSON object if
    ///     it is <c>null</c>.
    /// </summary>
    private static object? GetMember(object? value, string name)
    {
        if (value is JsonElement { ValueKind: JsonValueKind.Object } element)
            return GetMember(element, name);

        if (value is not IReadOnlyDictionary<string, object?> members)
            return null;

        members.TryGetValue(name, out var member);

        return member;
    }

    // Not JsonElement.TryGetProperty: it throws for an object with a name that is not valid Unicode.
    private static JsonElement? GetMember(JsonElement element, string name)
    {
        JsonElement? member = null;

        // The last value of a name that is repeated, as in the core.
        foreach (var property in element.EnumerateObject())
        {
            if (HasName(property, name))
                member = property.Value;
        }

        return member is { ValueKind: not JsonValueKind.Null }
            ? member
            : null;
    }

    private static string? GetText(JsonElement element)
    {
        try
        {
            return element.GetString();
        }
        catch (InvalidOperationException)
        {
            // The text has a lone surrogate (e.g., "\ud800").
            return null;
        }
    }

    // JsonProperty.NameEquals throws for a name with the escape of a lone surrogate (e.g., "\ud800"), and an object can have any number of them.
    // The names of the format are ASCII, so a name with the escape of any surrogate is another name, and is not compared.
    private static bool HasName(JsonProperty property, string name)
    {
        var rawName = JsonMarshal.GetRawUtf8PropertyName(property);

        var hasSurrogateEscape = rawName.IndexOf("\\ud"u8) >= 0
            || rawName.IndexOf("\\uD"u8) >= 0;

        return !hasSurrogateEscape
            && property.NameEquals(name);
    }

    /// <summary>
    ///     Parses an RFC 3339 date and time (section 5.6) with an upper-case <c>T</c> and <c>Z</c>, any fraction of a second, and an offset.
    /// </summary>
    /// <remarks>
    ///     The text is matched against <see cref="Rfc3339Shape" /> first, because the parse methods of .NET alone accept too much
    ///     (e.g., other separators, a missing time or a culture-specific format). The parse then checks the ranges
    ///     (e.g., the 30th of February, an offset beyond ±14 hours, or an instant outside the range of <see cref="DateTimeOffset" />) without throwing.
    /// </remarks>
    private static DateTimeOffset? ParseRfc3339(string text)
    {
        var match = Rfc3339Shape.Match(text);

        if (!match.Success)
            return null;

        var dateTime = match.Groups["dateTime"].Value;
        var fraction = match.Groups["fraction"].Value;
        var offset = match.Groups["offset"].Value;

        // DateTimeOffset holds seven fraction digits: a longer fraction is truncated, a shorter one is padded.
        var fractionText = fraction.Length > FractionDigits
            ? fraction[..FractionDigits]
            : fraction.PadRight(FractionDigits, '0');

        var offsetText = offset == "Z"
            ? "+00:00"
            : offset;

        var normalized = $"{dateTime}.{fractionText}{offsetText}";
        var isParsed = DateTimeOffset.TryParseExact(normalized, Rfc3339Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var instant);

        return isParsed
            ? instant
            : null;
    }

    /// <summary>
    ///     Reads the delay: a number of seconds, with or without a fraction, that is not negative and fits a <see cref="TimeSpan" />.
    /// </summary>
    /// <remarks>
    ///     An integral number, a <see cref="decimal" /> or a JSON number is read exactly, to the tick. A <see cref="double" /> or
    ///     a <see cref="float" /> is read with <see cref="TimeSpan.FromSeconds(double)" />, so the delay may differ from it by a part of
    ///     a millisecond, which does not matter for a delay.
    /// </remarks>
    private static TimeSpan? ReadDelay(object? seconds)
    {
        return seconds switch
        {
            JsonElement { ValueKind: JsonValueKind.Number } element when element.TryGetDecimal(out var number) => FromDecimal(number),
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
    }

    /// <summary>
    ///     Reads the time when the wait ends: an RFC 3339 text with an offset.
    /// </summary>
    private static DateTimeOffset? ReadRetryAt(object? at)
    {
        var text = at is JsonElement { ValueKind: JsonValueKind.String } element
            ? GetText(element)
            : at as string;

        return text is null
            ? null
            : ParseRfc3339(text);
    }

    private static decimal ToSeconds(TimeSpan delay)
        => delay.Ticks / (decimal)TimeSpan.TicksPerSecond;

    private static string ToText(DateTimeOffset retryAt)
        => retryAt.ToString(WrittenAtFormat, CultureInfo.InvariantCulture);

    private static bool TryReadHalves(object? value, bool isStrict, out TimeSpan? delay, out DateTimeOffset? retryAt)
    {
        var seconds = GetMember(value, SecondsName);
        var at = GetMember(value, AtName);

        delay = ReadDelay(seconds);
        retryAt = ReadRetryAt(at);

        var hasDamagedHalf = (seconds is not null && delay is null)
            || (at is not null && retryAt is null);

        var isRejected = isStrict
            && hasDamagedHalf;

        if (isRejected)
            return false;

        return delay.HasValue
            || retryAt.HasValue;
    }

    #endregion
}
