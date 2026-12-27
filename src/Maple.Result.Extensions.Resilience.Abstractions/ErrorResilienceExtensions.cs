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

namespace Maple.Results.Extensions.Resilience.Abstractions;

/// <summary>
///     Extension methods of <see cref="Error" /> that tell whether the operation that failed may be retried.
/// </summary>
public static class ErrorResilienceExtensions
{
    /// <summary>
    ///     The members that tell whether the operation of an <see cref="Error" /> may be retried.
    /// </summary>
    /// <param name="error">The error.</param>
    extension(Error error)
    {
        /// <summary>
        ///     Tells whether the error says that the operation may be retried.
        /// </summary>
        /// <returns><see langword="true" /> if the error may be retried; otherwise <see langword="false" />.</returns>
        /// <remarks>
        ///     <para>
        ///         The items that answer are those that implement <see cref="IRetryability" />: <see cref="Retryable" />, <see cref="RetryAfter" /> and
        ///         the ones of an application. The first rule that matches gives the answer, whatever the order in which the items were added:
        ///     </para>
        ///     <list type="number">
        ///         <item>
        ///             <description><b>An item says no:</b> <see langword="false" />, also with a retry hint.</description>
        ///         </item>
        ///         <item>
        ///             <description>
        ///                 <b>An item says yes:</b> <see langword="true" />, whatever the category (e.g., a <see cref="ErrorCategory.Validation" /> error
        ///                 of a <c>413</c> response with <c>Retry-After</c>).
        ///             </description>
        ///         </item>
        ///         <item>
        ///             <description>
        ///                 <b>The category:</b> <see langword="true" /> for <see cref="ErrorCategory.Unavailable" />,
        ///                 <see cref="ErrorCategory.Timeout" /> and <see cref="ErrorCategory.LimitExceeded" />; otherwise <see langword="false" />, also
        ///                 for <see cref="ErrorCategory.Critical" /> and <see cref="ErrorCategory.NotImplemented" />.
        ///             </description>
        ///         </item>
        ///     </list>
        ///     <para>
        ///         In an error that came from another process or from a response, <see cref="Retryable" /> and <see cref="RetryAfter" /> are always
        ///         found; one that cannot be read counts as absent. An item of an application is found only when the reader of the error knows its
        ///         type: register the type there, or add <c>new Retryable(false)</c> next to an item that says no.
        ///     </para>
        ///     <para>
        ///         The answer describes the <b>error</b>. Whether the operation is safe to repeat (idempotent, RFC 9110, section 9.2.2) is for the
        ///         caller to know: e.g., a payment that timed out may have been made.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">If the <paramref name="error" /> is <see langword="null" />.</exception>
        public bool IsRetryable()
        {
            ArgumentNullException.ThrowIfNull(error);

            var hasYes = false;

            foreach (var item in error.Extensions)
            {
                if (item is not IRetryability retryability)
                    continue;

                if (!retryability.IsRetryable)
                    return false;

                hasYes = true;
            }

            // The loop does not see an item that is still in its written form (e.g., from another process): it has to be asked for by its type.
            if (error.TryGet<Retryable>(out var retryable))
                return retryable.IsRetryable;

            return hasYes
                || error.Has<RetryAfter>()
                || error.Category is ErrorCategory.Unavailable or ErrorCategory.Timeout or ErrorCategory.LimitExceeded;
        }
    }
}
