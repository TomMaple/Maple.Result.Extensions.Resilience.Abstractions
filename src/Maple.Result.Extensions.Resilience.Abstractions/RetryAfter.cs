// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Maple.Results.Extensions.Resilience.Abstractions;

/// <summary>
///     The retry hint of an error: how long to wait before the operation is retried, as the source gave it, and when the wait ends.
/// </summary>
/// <remarks>
///     <para>
///         This is an extension item (see <see cref="IErrorExtension" />): an error has at most one. Add it with
///         <c>error.With(new RetryAfter(TimeSpan.FromSeconds(120)))</c>, which replaces the whole hint that the error had, and read it with
///         <c>error.TryGet&lt;RetryAfter&gt;(out var retryAfter)</c>. An error with a hint is retryable, unless another item says no (see
///         <see cref="ErrorResilienceExtensions.IsRetryable" />).
///     </para>
///     <para>
///         It is a public item (<see cref="IPublicErrorExtension" />): a response carries it as
///         <c>"retryAfter": { "seconds": 120, "at": "2026-10-21T07:28:00+00:00" }</c>, where a value that the hint does not have is left out.
///     </para>
///     <para>
///         An instance always holds a hint: <see cref="Delay" /> or <see cref="RetryAt" /> has a value, or both.
///     </para>
///     <para>
///         Which member to use: a retry pipeline waits <see cref="GetRemaining" />; a package that writes a <c>Retry-After</c> header writes
///         <see cref="GetRemainingSeconds" />. Code that must not read the system clock (e.g., an orchestrator, which is replayed)
///         uses <see cref="RetryAt" /> as it is (e.g., as the time of a durable timer), or passes a <see cref="TimeProvider" /> of its own.
///     </para>
///     <para>Two instances are equal when their <see cref="Delay" /> and <see cref="RetryAt" /> are equal (<see cref="RetryAt" /> as an instant).</para>
/// </remarks>
public sealed record RetryAfter : IPublicErrorExtension<RetryAfter>, IRetryability
{
    #region constructors

    /// <summary>
    ///     Creates a hint with a delay whose start is not known.
    /// </summary>
    /// <param name="delay">The delay; zero or more. It is kept as given, to the tick.</param>
    /// <remarks>
    ///     The delay counts from the moment the hint is read, so this constructor is the right one for an error that is created once and used
    ///     many times (e.g., a static field). Where a delay is received (e.g., in a response), use
    ///     <see cref="RetryAfter(TimeSpan, DateTimeOffset)" />, which also keeps when the wait ends.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">If the <paramref name="delay" /> is negative.</exception>
    public RetryAfter(TimeSpan delay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

        Delay = delay;
    }

    /// <summary>
    ///     Creates a hint with the earliest time to retry the operation.
    /// </summary>
    /// <param name="retryAt">The time; it may be in the past and have any offset. It is converted to UTC and kept to the tick.</param>
    public RetryAfter(DateTimeOffset retryAt)
    {
        RetryAt = retryAt.ToUniversalTime();
    }

    /// <summary>
    ///     Creates a hint with a delay that was received, and the time when the wait ends: <paramref name="receivedAt" /> plus the delay.
    /// </summary>
    /// <param name="delay">The delay as it was received (e.g., <c>Retry-After: 120</c>); zero or more. It is kept as given, to the tick.</param>
    /// <param name="receivedAt">
    ///     When the delay was received (e.g., the time of the response); it may be in the past and have any offset. A delay counts from this
    ///     moment (<i>RFC 9110</i>, section 10.2.3).
    /// </param>
    /// <remarks>
    ///     <para>
    ///         Code that reads the hint later gets the time that is really left, not the full delay again. This constructor is wrong for an error
    ///         that is reused (e.g., a static field), as its time passes: use <see cref="RetryAfter(TimeSpan)" /> there.
    ///     </para>
    ///     <para>
    ///         When the wait would end after <see cref="DateTimeOffset.MaxValue" />, the hint has only the delay. This does not throw, because
    ///         a hint is created while a failure is handled.
    ///     </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">If the <paramref name="delay" /> is negative.</exception>
    public RetryAfter(TimeSpan delay, DateTimeOffset receivedAt)
        : this(delay)
    {
        // Compared in ticks, so that the sum is calculated only when it is in range.
        var ticksToMaxValue = DateTimeOffset.MaxValue.UtcTicks - receivedAt.UtcTicks;

        if (delay.Ticks > ticksToMaxValue)
            return;

        // In UTC: with a positive offset, the clock time of receivedAt could pass DateTimeOffset.MaxValue before the instant does.
        var receivedAtUtc = receivedAt.ToUniversalTime();
        RetryAt = receivedAtUtc + delay;
    }

    // For the readers, which have checked the values. The time comes first, so that a call is not mistaken for one with the time when the
    // delay was received.
    private RetryAfter(DateTimeOffset? retryAt, TimeSpan? delay)
    {
        Delay = delay;
        RetryAt = retryAt?.ToUniversalTime();
    }

    #endregion

    /// <summary>
    ///     The delay as the source gave it (e.g., <c>Retry-After: 120</c>), zero or more; <see langword="null" /> if the source gave a date.
    /// </summary>
    /// <remarks>
    ///     It does not get shorter while time passes: use <see cref="GetRemaining" /> for the time that is left.
    /// </remarks>
    public TimeSpan? Delay { get; }

    /// <summary>
    ///     Always <see langword="true" />: a hint says how long to wait, so the operation may be retried, also when the wait is over.
    /// </summary>
    public bool IsRetryable => true;

    /// <summary>
    ///     The form in which the source gave the hint: <see cref="RetryAfterKind.Delay" /> when <see cref="Delay" /> has a value, otherwise
    ///     <see cref="RetryAfterKind.Date" />.
    /// </summary>
    /// <remarks>
    ///     It is calculated from <see cref="Delay" />, so it cannot disagree with the values.
    /// </remarks>
    public RetryAfterKind Kind
        => Delay.HasValue
            ? RetryAfterKind.Delay
            : RetryAfterKind.Date;

    /// <summary>
    ///     When the wait ends, in UTC; <see langword="null" /> for a delay whose start is not known.
    /// </summary>
    /// <remarks>
    ///     It may be in the past: the wait is over. It does not depend on a clock, so it suits code that must not read the system clock.
    /// </remarks>
    public DateTimeOffset? RetryAt { get; }

    /// <summary>
    ///     Returns the time that is left until the operation can be retried.
    /// </summary>
    /// <param name="timeProvider">
    ///     The clock that gives “now” (<see cref="TimeProvider.GetUtcNow" />); <see langword="null" /> means <see cref="TimeProvider.System" />.
    /// </param>
    /// <returns>
    ///     With a <see cref="RetryAt" />: the time from now until then, at most the <see cref="Delay" /> if there is one, and
    ///     <see cref="TimeSpan.Zero" /> once it has passed. Without one: <see cref="Delay" />, whatever the clock says.
    /// </returns>
    /// <remarks>
    ///     <see cref="RetryAt" /> can come from the clock of another machine. When that clock is ahead, the wait is never longer than the delay
    ///     that the source gave. When it is behind, the wait ends too early, as this cannot be told from time that has passed.
    /// </remarks>
    public TimeSpan GetRemaining(TimeProvider? timeProvider = null)
    {
        if (RetryAt is not { } retryAt)
            return Delay.GetValueOrDefault();

        var clock = timeProvider ?? TimeProvider.System;
        var remaining = retryAt - clock.GetUtcNow();

        if (remaining <= TimeSpan.Zero)
            return TimeSpan.Zero;

        // More than the whole delay cannot be left: the clock that received the delay is ahead of this one.
        return remaining > Delay
            ? Delay.Value
            : remaining;
    }

    /// <summary>
    ///     Returns the time that is left in whole seconds, a fraction rounded up: the value for a <c>Retry-After</c> header.
    /// </summary>
    /// <param name="timeProvider">
    ///     The clock that gives “now” (<see cref="TimeProvider.GetUtcNow" />); <see langword="null" /> means <see cref="TimeProvider.System" />.
    /// </param>
    /// <returns>
    ///     <see cref="GetRemaining" /> in whole seconds, rounded up; zero or more, and at most <c>922337203685</c>,
    ///     the largest number of whole seconds of a <see cref="TimeSpan" />.
    /// </returns>
    public long GetRemainingSeconds(TimeProvider? timeProvider = null)
    {
        var remaining = GetRemaining(timeProvider);
        return WholeSeconds.RoundUp(remaining);
    }

    #region serialization

    /// <summary>
    ///     Returns the hint as plain values.
    /// </summary>
    /// <returns>
    ///     A read-only dictionary with <c>seconds</c>, <see cref="Delay" /> as a <see cref="decimal" /> with the seconds and their fraction, and
    ///     <c>at</c>, <see cref="RetryAt" /> as an <i>RFC 3339</i> text in UTC (e.g., <c>2026-10-21T07:28:00+00:00</c>), each only when it has
    ///     a value.
    /// </returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public IReadOnlyDictionary<string, object?> GetValue()
        => RetryAfterSerializer.ToMembers(Delay, RetryAt);

    /// <inheritdoc />
    object IPublicErrorExtension.GetValue()
        => GetValue();

    /// <summary>
    ///     The name that the item suggests for its value: <c>retryAfter</c>.
    /// </summary>
    public static string MemberName => "retryAfter";

    /// <summary>
    ///     Reads an item from the text that <see cref="Write" /> returned, all or nothing: a value that is there and not valid makes the text
    ///     unreadable.
    /// </summary>
    /// <remarks>
    ///     The values are those of <see cref="TryReadValue" />. One that is <c>null</c> counts as missing, and one with a text that is not valid
    ///     Unicode (e.g., a lone surrogate) is not valid. A member with another name is ignored, whatever it holds.
    /// </remarks>
    /// <param name="value">The written text: a JSON object.</param>
    /// <param name="item">The item, or <see langword="null" /> if the <paramref name="value" /> cannot be read.</param>
    /// <returns><see langword="true" /> if the item was read; otherwise, <see langword="false" />. This method never throws.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool TryRead(string? value, [NotNullWhen(true)] out RetryAfter? item)
    {
        item = RetryAfterSerializer.TryRead(value, out var delay, out var retryAt)
            ? new RetryAfter(retryAt, delay)
            : null;

        return item is not null;
    }

    /// <summary>
    ///     Reads an item from the value that <see cref="GetValue" /> returned, e.g., the member <c>retryAfter</c> of a response.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The response of another service is not trusted to follow the format: a value that is not valid is left out, and the other one is
    ///         kept.
    ///     </para>
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <c>seconds</c>: a number, with or without a fraction, that is not negative and fits a <see cref="TimeSpan" />. From
    ///                 a <see cref="double" /> or a <see cref="float" />, the delay may differ by a part of a millisecond; any other number is
    ///                 read to the tick.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <c>at</c>: an <i>RFC 3339</i> text with an upper-case <c>T</c>, any fraction of a second, and <c>Z</c> or a numeric offset. It
    ///                 may be in the past. A date without an offset, an HTTP-date and a text that is not valid Unicode (e.g., a lone surrogate) are
    ///                 not read.
    ///             </description>
    ///         </item>
    ///     </list>
    ///     <para>
    ///         The names are compared with their case. A number alone (e.g., <c>"retryAfter": 120</c>) is not read, as its unit is not known.
    ///     </para>
    /// </remarks>
    /// <param name="value">
    ///     A dictionary with text keys of plain values or JSON elements, or a <see cref="System.Text.Json.JsonElement" /> that is an object.
    /// </param>
    /// <param name="item">The item, or <see langword="null" /> if neither value was read.</param>
    /// <returns><see langword="true" /> if at least one of the values was read; otherwise, <see langword="false" />.</returns>
    /// <exception cref="ObjectDisposedException">
    ///     If the <paramref name="value" /> is or holds an element of a <see cref="System.Text.Json.JsonDocument" /> that was disposed. No other
    ///     value makes this method throw.
    /// </exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool TryReadValue(object? value, [NotNullWhen(true)] out RetryAfter? item)
    {
        item = RetryAfterSerializer.TryReadValue(value, out var delay, out var retryAt)
            ? new RetryAfter(retryAt, delay)
            : null;

        return item is not null;
    }

    /// <summary>
    ///     Writes the item as a text: the JSON of the value that <see cref="GetValue" /> returns, e.g.,
    ///     <c>{"seconds":120,"at":"2026-10-21T07:28:00+00:00"}</c>.
    /// </summary>
    /// <returns>The text, which <see cref="TryRead" /> reads back.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public string Write()
        => RetryAfterSerializer.Write(Delay, RetryAt);

    #endregion
}
