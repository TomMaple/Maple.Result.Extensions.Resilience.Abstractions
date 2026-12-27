// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Aot.TestingInfrastructure.Helpers;

/// <summary>
/// Creates the errors of the scenarios as another process or a response gives them.
/// </summary>
internal static class ErrorHelper
{
    /// <summary>
    /// The error as another .NET process reads it: each item is the name of its type and its written text.
    /// </summary>
    internal static Error SendToAnotherProcess(Error error)
    {
        var builder = new ErrorBuilder(error.Category, error.TypeUri, error.Title);
        foreach (var entry in error.Extensions.Entries)
            builder.SetUnresolved(entry.TypeName, entry.Value);

        return builder.Build();
    }
}
