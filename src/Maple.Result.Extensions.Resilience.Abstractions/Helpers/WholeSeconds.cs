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

namespace Maple.Results.Extensions.Resilience.Abstractions.Helpers;

/// <summary>
///     Rounds a duration up to whole seconds, for an output that has whole seconds only (e.g., a <c>Retry-After</c> header):
///     a retry hint is never earlier than asked.
/// </summary>
internal static class WholeSeconds
{
    #region consts

    /// <summary>
    ///     The largest number of whole seconds that a <see cref="TimeSpan" /> holds: 922,337,203,685.
    /// </summary>
    private const long MaxSeconds = long.MaxValue / TimeSpan.TicksPerSecond;

    #endregion

    /// <summary>
    ///     Returns the number of whole seconds of a duration that is not negative, a fraction rounded up, and at most <see cref="MaxSeconds" />.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Integer arithmetic: <see cref="TimeSpan.TotalSeconds" /> is a <see cref="double" />, which cannot hold every tick of a long duration.
    ///     </para>
    ///     <para>
    ///         The cap: rounded up, a duration in the last second before <see cref="TimeSpan.MaxValue" /> would be one second more than
    ///         a <see cref="TimeSpan" /> holds.
    ///     </para>
    /// </remarks>
    public static long RoundUp(TimeSpan duration)
    {
        var seconds = Math.DivRem(duration.Ticks, TimeSpan.TicksPerSecond, out var fractionTicks);

        return fractionTicks == 0
            ? seconds
            : Math.Min(seconds + 1, MaxSeconds);
    }
}
