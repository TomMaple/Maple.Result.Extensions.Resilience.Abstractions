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

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Aot.TestingInfrastructure.Fakes;

/// <summary>
/// An item of an application that says that the operation may not be retried.
/// </summary>
internal sealed record AccountSuspendedFake(string Reason) : IErrorExtension<AccountSuspendedFake>, IRetryability
{
    public bool IsRetryable => false;

    public static bool TryRead(string? value, [NotNullWhen(true)] out AccountSuspendedFake? item)
    {
        item = value is null
            ? null
            : new AccountSuspendedFake(value);

        return item is not null;
    }

    public string Write()
        => Reason;
}
