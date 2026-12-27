// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.Text.Json;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Helpers;

internal static class JsonHelper
{
    /// <summary>
    /// Parses a JSON text as a reader of problem details keeps a member that it does not know.
    /// </summary>
    public static JsonElement ToElement(string json)
    {
        using var document = JsonDocument.Parse(json);

        return document.RootElement.Clone();
    }
}
