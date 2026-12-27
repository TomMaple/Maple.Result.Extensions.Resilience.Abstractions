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
using System.Runtime.ExceptionServices;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Helpers;

internal static class ExceptionHelper
{
    /// <summary>
    /// Returns how many exceptions the action throws on this thread, including those that it catches itself.
    /// </summary>
    public static int CountThrown(Action action)
    {
        var threadId = Environment.CurrentManagedThreadId;
        var count = 0;

        AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;

        try
        {
            action();
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= OnFirstChanceException;
        }

        return count;

        // The tests of other classes run at the same time, on other threads.
        void OnFirstChanceException(object? sender, FirstChanceExceptionEventArgs e)
        {
            if (Environment.CurrentManagedThreadId == threadId)
                count++;
        }
    }
}
