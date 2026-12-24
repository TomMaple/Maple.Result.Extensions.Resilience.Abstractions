// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Diagnostics.CodeAnalysis;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Fakes;

/// <summary>
/// An item of an application that says that the operation may not be retried.
/// </summary>
internal sealed record NotRetryableFake : IErrorExtension<NotRetryableFake>, IRetryability
{
    public bool IsRetryable => false;

    public static bool TryRead(string? value, [NotNullWhen(true)] out NotRetryableFake? item)
    {
        item = new NotRetryableFake();

        return true;
    }

    public string? Write()
        => null;
}
