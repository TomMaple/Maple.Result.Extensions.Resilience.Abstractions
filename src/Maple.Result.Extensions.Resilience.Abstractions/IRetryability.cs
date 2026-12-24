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
///     An extension item of an <see cref="Error" /> that says whether the operation that failed may be retried.
/// </summary>
/// <remarks>
///     An error can hold several of them: one that says no wins (see <see cref="ErrorResilienceExtensions.IsRetryable" />).
/// </remarks>
public interface IRetryability : IErrorExtension
{
    /// <summary>
    ///     Whether the operation may be retried, as far as this item knows.
    /// </summary>
    public bool IsRetryable { get; }
}
