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
///     Extension methods of <see cref="IOperationResult" /> (<see cref="Result" /> and <see cref="Result{T}" />) that read how a failed operation can be
///     retried.
/// </summary>
public static class OperationResultResilienceExtensions
{
    /// <summary>
    ///     The members that read the retry hint of a failed <see cref="IOperationResult" />, and whether it may be retried.
    /// </summary>
    /// <param name="result">The result.</param>
    extension(IOperationResult result)
    {
        /// <summary>
        ///     Returns the retry hint of a failed result.
        /// </summary>
        /// <returns>The hint; <see langword="null" /> for a successful result, and for a failed one without a readable hint.</returns>
        /// <exception cref="ArgumentNullException">If the <paramref name="result" /> is <see langword="null" />.</exception>
        public RetryAfter? GetRetryAfter()
        {
            ArgumentNullException.ThrowIfNull(result);

            if (!result.TryGetError(out var error))
                return null;

            return error.TryGet<RetryAfter>(out var retryAfter)
                ? retryAfter
                : null;
        }

        /// <summary>
        ///     Tells whether the result failed with an error that may be retried.
        /// </summary>
        /// <returns>
        ///     <see langword="false" /> for a successful result; otherwise <see cref="ErrorResilienceExtensions.IsRetryable" /> of its error.
        /// </returns>
        /// <exception cref="ArgumentNullException">If the <paramref name="result" /> is <see langword="null" />.</exception>
        public bool IsRetryableError()
        {
            ArgumentNullException.ThrowIfNull(result);

            return result.TryGetError(out var error)
                && error.IsRetryable();
        }
    }
}
