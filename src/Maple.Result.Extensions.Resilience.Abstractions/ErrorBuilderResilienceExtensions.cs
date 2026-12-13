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

namespace Maple.Results.Extensions.Resilience.Abstractions;

/// <summary>
///     Extension methods of <see cref="ErrorBuilder" /> that store how an operation that failed can be retried, and whether it may be.
/// </summary>
/// <remarks>
///     <list type="table">
///         <listheader>
///             <term>Written with</term>
///             <description>Stored</description>
///         </listheader>
///         <item>
///             <term>
///                 <see cref="WithRetryAfter(ErrorBuilder, TimeSpan, DateTimeOffset)" />
///             </term>
///             <description>
///                 <see cref="ResilienceMetadataKeys.RetryAfterSeconds" /> (the delay) and <see cref="ResilienceMetadataKeys.RetryAfterDate" />
///                 (when the wait ends): a delay that was received, e.g., in a response.
///             </description>
///         </item>
///         <item>
///             <term>
///                 <see cref="WithRetryAfter(ErrorBuilder, DateTimeOffset)" />
///             </term>
///             <description><see cref="ResilienceMetadataKeys.RetryAfterDate" /> only: a date.</description>
///         </item>
///         <item>
///             <term>
///                 <see cref="WithRetryAfter(ErrorBuilder, TimeSpan)" />
///             </term>
///             <description><see cref="ResilienceMetadataKeys.RetryAfterSeconds" /> only: a delay whose start is not known.</description>
///         </item>
///     </list>
/// </remarks>
public static class ErrorBuilderResilienceExtensions
{
    #region consts

    /// <summary>
    ///     The format of <see cref="ResilienceMetadataKeys.RetryAfterDate" />: <c>F</c> writes the fraction of a second without its trailing zeros, and
    ///     no fraction and no decimal point for a whole second.
    /// </summary>
    private const string RetryAfterDateFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz";

    #endregion

    /// <summary>
    ///     The members that store the retry hint and the <see cref="ResilienceMetadataKeys.Retryable" /> flag on an <see cref="ErrorBuilder" />.
    /// </summary>
    /// <param name="builder">The builder of the error.</param>
    extension(ErrorBuilder builder)
    {
        /// <summary>
        ///     Stores the delay before the operation is retried, in seconds, under <see cref="ResilienceMetadataKeys.RetryAfterSeconds" />,
        ///     and removes the date of <see cref="ResilienceMetadataKeys.RetryAfterDate" />.
        /// </summary>
        /// <param name="delay">
        ///     The delay; zero or more. It is stored as given, to the tick, with its fraction of a second (e.g., 1.2 seconds are stored as <c>1.2m</c>,
        ///     and 120 seconds as <c>120m</c>).
        /// </param>
        /// <returns>The same <see cref="ErrorBuilder" /> instance.</returns>
        /// <remarks>
        ///     <para>
        ///         This stores a delay whose start is not known, so a reader counts it from the moment it reads; it is the right overload for an error
        ///         that is created once and used many times (e.g., a static field). Where a delay is received (e.g., in a response),
        ///         use <see cref="WithRetryAfter(ErrorBuilder, TimeSpan, DateTimeOffset)" />, which also stores when the wait ends.
        ///     </para>
        ///     <para>
        ///         The value is a <see cref="decimal" />, which holds every <see cref="TimeSpan" /> exactly, up to <see cref="TimeSpan.MaxValue" />
        ///         (<c>922337203685.4775807m</c>); whole seconds have no fraction digits, so a serializer writes them as a whole number (e.g., <c>120</c>).
        ///         It replaces an entry of <see cref="ResilienceMetadataKeys.RetryAfterSeconds" /> whatever the case
        ///         of its key (e.g., <c>RetryAfterSeconds</c> taken from a response body), and an entry of <see cref="ResilienceMetadataKeys.RetryAfterDate" />
        ///         in any case is removed.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="builder" /> is <see langword="null" />.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the <paramref name="delay" /> is negative; the builder is unchanged.</exception>
        public ErrorBuilder WithRetryAfter(TimeSpan delay)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

            var seconds = ToSeconds(delay);

            builder.WithoutMetadata(ResilienceMetadataKeys.RetryAfterDate);

            return builder.WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, seconds);
        }

        /// <summary>
        ///     Stores the earliest time to retry the operation under <see cref="ResilienceMetadataKeys.RetryAfterDate" />, and removes
        ///     the delay of <see cref="ResilienceMetadataKeys.RetryAfterSeconds" />.
        /// </summary>
        /// <param name="retryAt">
        ///     The time; it may be in the past and have any offset. It is converted to UTC and stored as given, to the tick, with its fraction of a second.
        /// </param>
        /// <returns>The same <see cref="ErrorBuilder" /> instance.</returns>
        /// <remarks>
        ///     The value is a <see cref="string" /> in the format <c>yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz</c> (invariant culture) with the offset
        ///     <c>+00:00</c>: the fraction of a second without its trailing zeros, and none for a whole second, e.g., <c>2026-10-21T07:28:00+00:00</c>
        ///     or <c>2026-10-21T07:28:01.5+00:00</c>. It replaces an entry of <see cref="ResilienceMetadataKeys.RetryAfterDate" /> whatever the case of its key
        ///     (e.g., <c>RetryAfterDate</c> taken from a response body), and an entry of <see cref="ResilienceMetadataKeys.RetryAfterSeconds" /> in any case
        ///     is removed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="builder" /> is <see langword="null" />.</exception>
        public ErrorBuilder WithRetryAfter(DateTimeOffset retryAt)
        {
            ArgumentNullException.ThrowIfNull(builder);

            var text = FormatRetryAfterDate(retryAt);

            builder.WithoutMetadata(ResilienceMetadataKeys.RetryAfterSeconds);

            return builder.WithMetadata(ResilienceMetadataKeys.RetryAfterDate, text);
        }

        /// <summary>
        ///     Stores a delay that was received, with the time it was received: the delay under <see cref="ResilienceMetadataKeys.RetryAfterSeconds" />, and
        ///     when the wait ends under <see cref="ResilienceMetadataKeys.RetryAfterDate" />.
        /// </summary>
        /// <param name="delay">
        ///     The delay as it was received (e.g., <c>Retry-After: 120</c> or <c>retry-after-ms: 200</c>); zero or more. It is stored as given, with its
        ///     fraction of a second, as by <see cref="WithRetryAfter(ErrorBuilder, TimeSpan)" />.
        /// </param>
        /// <param name="receivedAt">
        ///     When the delay was received (e.g., the time of the response); it may be in the past and have any offset. A delay counts from this moment
        ///     (RFC 9110, section 10.2.3).
        /// </param>
        /// <returns>The same <see cref="ErrorBuilder" /> instance.</returns>
        /// <remarks>
        ///     <para>
        ///         The seconds are stored as <see cref="WithRetryAfter(ErrorBuilder, TimeSpan)" /> stores them,
        ///         and the date as <see cref="WithRetryAfter(ErrorBuilder, DateTimeOffset)" /> stores it:
        ///         <paramref name="receivedAt" /> plus the delay, to the tick.
        ///         A reader that comes later gets the time that is really left, not the full delay again; the delay as it was received stays.
        ///     </para>
        ///     <para>
        ///         Where a delay is received (a response, a rejection), this is the right overload. It is wrong for an error that is reused
        ///         (e.g., a static field): its instant passes; use <see cref="WithRetryAfter(ErrorBuilder, TimeSpan)" /> there.
        ///     </para>
        ///     <para>
        ///         When the sum is beyond <see cref="DateTimeOffset.MaxValue" />, only the seconds are stored: there is no instant to store, and this method
        ///         does not throw for it, because it runs while a failure is handled; an entry of <see cref="ResilienceMetadataKeys.RetryAfterDate" />
        ///         in any case is removed then.
        ///     </para>
        ///     <para>
        ///         Each key that is stored replaces an entry whatever the case of its key (e.g., <c>RetryAfterSeconds</c> taken from a response body).
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="builder" /> is <see langword="null" />.</exception>
        /// <exception cref="ArgumentOutOfRangeException">If the <paramref name="delay" /> is negative; the builder is unchanged.</exception>
        public ErrorBuilder WithRetryAfter(TimeSpan delay, DateTimeOffset receivedAt)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

            var seconds = ToSeconds(delay);

            builder.WithMetadata(ResilienceMetadataKeys.RetryAfterSeconds, seconds);

            // Compared in ticks, so that the sum is calculated only when it is in range.
            var ticksToMaxValue = DateTimeOffset.MaxValue.UtcTicks - receivedAt.UtcTicks;
            if (delay.Ticks > ticksToMaxValue)
                return builder.WithoutMetadata(ResilienceMetadataKeys.RetryAfterDate);

            // In UTC: with a positive offset, the clock time of receivedAt could pass DateTimeOffset.MaxValue before the instant does.
            var receivedAtUtc = receivedAt.ToUniversalTime();
            var retryAt = receivedAtUtc + delay;
            var text = FormatRetryAfterDate(retryAt);

            return builder.WithMetadata(ResilienceMetadataKeys.RetryAfterDate, text);
        }

        /// <summary>
        ///     Stores under <see cref="ResilienceMetadataKeys.Retryable" /> whether the operation may be retried,
        ///     whatever the category and the retry hint say.
        /// </summary>
        /// <param name="retryable">
        ///     <see langword="true" /> makes the error retryable (e.g., a <see cref="ErrorCategory.Validation" /> error of a service
        ///     that is being deployed); <see langword="false" /> forbids a retry, also for an <see cref="ErrorCategory.Unavailable" /> error and
        ///     with a retry hint (e.g., a monthly quota that is used up).
        /// </param>
        /// <returns>The same <see cref="ErrorBuilder" /> instance.</returns>
        /// <remarks>
        ///     The value is a <see cref="bool" />. It replaces an entry of <see cref="ResilienceMetadataKeys.Retryable" /> whatever the case of its key
        ///     (e.g., <c>Retryable</c> taken from a response body). The retry hint is not changed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="builder" /> is <see langword="null" />.</exception>
        public ErrorBuilder WithRetryable(bool retryable)
        {
            ArgumentNullException.ThrowIfNull(builder);

            return builder.WithMetadata(ResilienceMetadataKeys.Retryable, retryable);
        }
    }

    #region helper methods

    /// <summary>
    ///     Formats a time as the value of <see cref="ResilienceMetadataKeys.RetryAfterDate" />: in UTC, to the tick.
    /// </summary>
    private static string FormatRetryAfterDate(DateTimeOffset value)
    {
        var utc = value.ToUniversalTime();

        return utc.ToString(RetryAfterDateFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Converts a delay to the value of <see cref="ResilienceMetadataKeys.RetryAfterSeconds" />: its seconds, to the tick, without trailing zeros
    ///     (e.g., <c>1.2m</c>, or <c>120m</c> for whole seconds).
    /// </summary>
    /// <remarks>
    ///     A <see cref="decimal" /> holds every number of ticks divided by 10^7 exactly; the quotient of two integers has the fewest fraction digits
    ///     that hold it.
    /// </remarks>
    private static decimal ToSeconds(TimeSpan delay)
        => delay.Ticks / (decimal)TimeSpan.TicksPerSecond;

    #endregion
}
