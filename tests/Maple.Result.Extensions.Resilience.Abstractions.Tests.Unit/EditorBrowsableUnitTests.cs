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
using System.ComponentModel;
using System.Reflection;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit;

/// <summary>
/// The methods that write and read an item are for libraries, which call them through the interfaces: an editor does not offer them.
/// </summary>
public sealed class EditorBrowsableUnitTests
{
    [Theory]
    [InlineData(typeof(RetryAfter), nameof(RetryAfter.GetValue))]
    [InlineData(typeof(RetryAfter), nameof(RetryAfter.TryRead))]
    [InlineData(typeof(RetryAfter), nameof(RetryAfter.TryReadValue))]
    [InlineData(typeof(RetryAfter), nameof(RetryAfter.Write))]
    [InlineData(typeof(Retryable), nameof(Retryable.GetValue))]
    [InlineData(typeof(Retryable), nameof(Retryable.TryRead))]
    [InlineData(typeof(Retryable), nameof(Retryable.TryReadValue))]
    [InlineData(typeof(Retryable), nameof(Retryable.Write))]
    public void Method_ThatWritesOrReadsTheItem_IsHiddenInEditors(Type itemType, string methodName)
    {
        // Arrange
        var method = itemType.GetMethod(methodName)!;

        // Act
        var attribute = method.GetCustomAttribute<EditorBrowsableAttribute>();

        // Assert
        attribute.ShouldNotBeNull();
        attribute.State.ShouldBe(EditorBrowsableState.Never);
    }

    [Theory]
    [InlineData(typeof(RetryAfter), nameof(RetryAfter.MemberName))]
    [InlineData(typeof(Retryable), nameof(Retryable.MemberName))]
    public void MemberName_OfItem_IsVisibleInEditors(Type itemType, string propertyName)
    {
        // Arrange
        var property = itemType.GetProperty(propertyName)!;

        // Act
        var attribute = property.GetCustomAttribute<EditorBrowsableAttribute>();

        // Assert
        attribute.ShouldBeNull();
    }
}
