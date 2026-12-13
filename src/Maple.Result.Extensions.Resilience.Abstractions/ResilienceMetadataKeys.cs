// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.Resilience.Abstractions;

/// <summary>
///     The keys of the <see cref="Error.Metadata" /> entries that describe how an operation that failed can be retried.
/// </summary>
/// <remarks>
///     <para>
///         The keys and the types and formats of their values are a contract with other packages (e.g., the HTTP packages of Maple.Result,
///         which write the <c>Retry-After</c> header of a response) and with non-.NET clients that read a serialized error, so they never change.
///     </para>
///     <para>
///         An error carries one key or both. <see cref="ErrorBuilderResilienceExtensions" /> writes the seconds for a delay whose start is not known,
///         the date for a date, and both for a delay that was received: the delay as it was given, and the instant at which the wait ends.
///         When both are present, the date says when the wait ends.
///     </para>
///     <para>
///         Read the hint with <see cref="ErrorResilienceExtensions.TryGetRetryAfter" />, which accepts more forms of the values and combines the keys.
///         <see cref="Error.TryGetMetadata{T}" /> does not convert a value: to read a key directly, use the type that its documentation names.
///     </para>
/// </remarks>
public static class ResilienceMetadataKeys
{
    /// <summary>
    ///     The key of the time when the wait ends: a <see cref="string" /> with a UTC date and time, to the tick,
    ///     in the format <c>yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz</c> (invariant culture), e.g., <c>2026-10-21T07:28:00+00:00</c> or
    ///     <c>2026-10-21T07:28:01.5+00:00</c>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The fraction of a second is written only when there is one, without its trailing zeros (up to seven digits, ticks of 100 ns).
    ///     </para>
    ///     <para>
    ///         The offset is always <c>+00:00</c>, never <c>Z</c>: by RFC 9557, <c>+00:00</c> says that UTC is the reference,
    ///         while <c>Z</c> says that the local offset is unknown. The date may be in the past.
    ///     </para>
    /// </remarks>
    public const string RetryAfterDate = "retryAfterDate";

    /// <summary>
    ///     The key of the delay before the operation is retried, as the source gave it: a <see cref="decimal" /> with the number of seconds and their
    ///     fraction, to the tick, from <c>0</c> to <c>922337203685.4775807</c> (<see cref="System.TimeSpan.MaxValue" /> in seconds), e.g., <c>120</c>
    ///     or <c>1.5</c>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Whole seconds have no fraction digits, so a serializer writes them as a whole number (e.g., <c>120</c>). In JSON the value is a number that
    ///         may have a fraction: a client reads it as one, not as an integer.
    ///     </para>
    ///     <para>
    ///         A delay counts from the moment it was received. When <see cref="RetryAfterDate" /> is present too, it holds that moment plus the delay.
    ///     </para>
    /// </remarks>
    public const string RetryAfterSeconds = "retryAfterSeconds";

    /// <summary>
    ///     The key of the explicit answer whether the operation may be retried: a <see cref="bool" />. <see langword="true" /> makes any error
    ///     retryable, <see langword="false" /> forbids a retry, also with a retry hint; see <see cref="ErrorResilienceExtensions.IsRetryable" />.
    /// </summary>
    /// <remarks>
    ///     A value that is not a <see cref="bool" /> (e.g., the text <c>"true"</c>) counts as absent.
    /// </remarks>
    public const string Retryable = "retryable";
}
