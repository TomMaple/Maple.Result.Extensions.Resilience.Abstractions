// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Helpers;

internal static class ErrorHelper
{
    /// <summary>
    /// Returns the error as another .NET process reads it when no type is registered: every item is an unresolved entry.
    /// </summary>
    public static Error AfterProcessHop(Error error)
    {
        var builder = new ErrorBuilder(error.Category, error.TypeUri, error.Title);

        foreach (var entry in error.Extensions.Entries)
            builder.SetUnresolved(entry.TypeName, entry.Value);

        return builder.Build();
    }
}
