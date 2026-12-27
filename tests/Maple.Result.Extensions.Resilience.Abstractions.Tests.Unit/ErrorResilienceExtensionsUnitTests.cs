// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Fakes;
using Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Helpers;
using System;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit;

public sealed class ErrorResilienceExtensionsUnitTests
{
    #region consts

    private static readonly ErrorUri TypeUri = ErrorUri.Tag("tag:example.com,2024:Test");

    #endregion

    #region IsRetryable: category

    // One row per ErrorCategory: IsRetryable_EveryCategory_HasRow fails when the core adds a category.
    public static TheoryData<ErrorCategory, bool> RetryableByCategory => new()
    {
        { ErrorCategory.Validation, false },
        { ErrorCategory.Unauthenticated, false },
        { ErrorCategory.PermissionDenied, false },
        { ErrorCategory.NotFound, false },
        { ErrorCategory.Timeout, true },
        { ErrorCategory.Conflict, false },
        { ErrorCategory.Failure, false },
        { ErrorCategory.Critical, false },
        { ErrorCategory.NotImplemented, false },
        { ErrorCategory.Unavailable, true },
        { ErrorCategory.LimitExceeded, true },
    };

    [Theory]
    [MemberData(nameof(RetryableByCategory))]
    public void IsRetryable_NoItem_ReturnsByCategory(ErrorCategory category, bool expected)
    {
        // Arrange
        var error = CreateError(category);

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBe(expected);
    }

    [Fact]
    public void IsRetryable_EveryCategory_HasRow()
    {
        // Arrange
        var categories = Enum.GetValues<ErrorCategory>();

        // Act
        var rows = RetryableByCategory.Count;

        // Assert
        rows.ShouldBe(categories.Length);
    }

    #endregion

    #region IsRetryable: one item

    [Theory]
    [InlineData(ErrorCategory.Validation)]
    [InlineData(ErrorCategory.Conflict)]
    [InlineData(ErrorCategory.Critical)]
    public void IsRetryable_Hint_ReturnsTrueWhateverCategory(ErrorCategory category)
    {
        // Arrange
        var error = CreateError(category)
            .With(new RetryAfter(TimeSpan.FromSeconds(120)));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Fact]
    public void IsRetryable_HintInPast_ReturnsTrue()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Validation)
            .With(new RetryAfter(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero)));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Theory]
    [InlineData(ErrorCategory.Validation)]
    [InlineData(ErrorCategory.Critical)]
    [InlineData(ErrorCategory.NotImplemented)]
    public void IsRetryable_RetryableTrue_ReturnsTrueWhateverCategory(ErrorCategory category)
    {
        // Arrange
        var error = CreateError(category)
            .With(new Retryable(true));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Theory]
    [InlineData(ErrorCategory.Unavailable)]
    [InlineData(ErrorCategory.Timeout)]
    [InlineData(ErrorCategory.LimitExceeded)]
    public void IsRetryable_RetryableFalse_ReturnsFalseForRetryableCategory(ErrorCategory category)
    {
        // Arrange
        var error = CreateError(category)
            .With(new Retryable(false));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_ApplicationItemSaysYes_ReturnsTrueForOtherCategory()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Validation)
            .With(new RetryableFake());

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Fact]
    public void IsRetryable_ApplicationItemSaysNo_ReturnsFalseForRetryableCategory()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .With(new NotRetryableFake());

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    #endregion

    #region IsRetryable: several items, a “no” wins

    [Fact]
    public void IsRetryable_HintThenRetryableFalse_ReturnsFalse()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .With(new RetryAfter(TimeSpan.FromSeconds(120)))
            .With(new Retryable(false));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_RetryableFalseThenHint_ReturnsFalse()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .With(new Retryable(false))
            .With(new RetryAfter(TimeSpan.FromSeconds(120)));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_RetryableTrueThenApplicationItemSaysNo_ReturnsFalse()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .With(new Retryable(true))
            .With(new NotRetryableFake());

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_ApplicationItemSaysNoThenRetryableTrue_ReturnsFalse()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .With(new NotRetryableFake())
            .With(new Retryable(true));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_ApplicationItemSaysYesThenRetryableFalse_ReturnsFalse()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .With(new RetryableFake())
            .With(new Retryable(false));

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_HintThenApplicationItemSaysNo_ReturnsFalse()
    {
        // Arrange
        var error = CreateError(ErrorCategory.Unavailable)
            .With(new RetryAfter(TimeSpan.FromSeconds(120)))
            .With(new NotRetryableFake());

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    #endregion

    #region IsRetryable: after a process hop

    [Fact]
    public void IsRetryable_HintAfterProcessHop_ReturnsTrue()
    {
        // Arrange
        var sent = CreateError(ErrorCategory.Validation)
            .With(new RetryAfter(TimeSpan.FromSeconds(120)));

        var received = ErrorHelper.AfterProcessHop(sent);

        // Act
        var isRetryable = received.IsRetryable();

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Fact]
    public void IsRetryable_RetryableTrueAfterProcessHop_ReturnsTrue()
    {
        // Arrange
        var sent = CreateError(ErrorCategory.Validation)
            .With(new Retryable(true));

        var received = ErrorHelper.AfterProcessHop(sent);

        // Act
        var isRetryable = received.IsRetryable();

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Fact]
    public void IsRetryable_HintAndRetryableFalseAfterProcessHop_ReturnsFalse()
    {
        // Arrange
        var sent = CreateError(ErrorCategory.Unavailable)
            .With(new RetryAfter(TimeSpan.FromSeconds(120)))
            .With(new Retryable(false));

        var received = ErrorHelper.AfterProcessHop(sent);

        // Act
        var isRetryable = received.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Fact]
    public void IsRetryable_ApplicationItemThatIsNotRegisteredAfterProcessHop_ReturnsByCategory()
    {
        // Arrange (the item says no, but only its type name and text arrive)
        var sent = CreateError(ErrorCategory.Unavailable)
            .With(new NotRetryableFake());

        var received = ErrorHelper.AfterProcessHop(sent);

        // Act
        var isRetryable = received.IsRetryable();

        // Assert
        isRetryable.ShouldBeTrue();
    }

    [Fact]
    public void IsRetryable_ApplicationItemWithRetryableFalseAfterProcessHop_ReturnsFalse()
    {
        // Arrange
        var sent = CreateError(ErrorCategory.Unavailable)
            .With(new NotRetryableFake())
            .With(new Retryable(false));

        var received = ErrorHelper.AfterProcessHop(sent);

        // Act
        var isRetryable = received.IsRetryable();

        // Assert
        isRetryable.ShouldBeFalse();
    }

    [Theory]
    [InlineData(ErrorCategory.Unavailable, true)]
    [InlineData(ErrorCategory.Validation, false)]
    public void IsRetryable_UnreadableTexts_ReturnsByCategory(ErrorCategory category, bool expected)
    {
        // Arrange
        var error = CreateError(category)
            .ToBuilder()
            .SetUnresolved(ErrorExtensionCollection.GetTypeName<RetryAfter>(), "damaged")
            .SetUnresolved(ErrorExtensionCollection.GetTypeName<Retryable>(), "damaged")
            .Build();

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBe(expected);
    }

    #endregion

    #region IsRetryable: members of a response body

    [Theory]
    [InlineData(ErrorCategory.Validation, "retryable", "true", true)]
    [InlineData(ErrorCategory.Unavailable, "retryable", "false", false)]
    [InlineData(ErrorCategory.Unavailable, "RETRYABLE", "false", false)]
    [InlineData(ErrorCategory.Validation, "retryAfter", "{\"seconds\":120}", true)]
    // Not readable: the category decides
    [InlineData(ErrorCategory.Unavailable, "retryable", "\"false\"", true)]
    [InlineData(ErrorCategory.Validation, "retryable", "\"true\"", false)]
    [InlineData(ErrorCategory.Validation, "retryAfter", "120", false)]
    public void IsRetryable_RawMember_ReturnsItsAnswerIfReadable(ErrorCategory category, string name, string json, bool expected)
    {
        // Arrange
        var error = CreateError(category)
            .ToBuilder()
            .SetRawMember(name, JsonHelper.ToElement(json))
            .Build();

        // Act
        var isRetryable = error.IsRetryable();

        // Assert
        isRetryable.ShouldBe(expected);
    }

    #endregion

    #region IsRetryable: arguments

    [Fact]
    public void IsRetryable_NullError_ThrowsArgumentNullException()
    {
        // Arrange
        Error error = null!;

        // Act
        var exception = Record.Exception(() => error.IsRetryable());

        // Assert
        exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("error");
    }

    #endregion

    #region helper methods

    private static Error CreateError(ErrorCategory category)
        => new ErrorBuilder(category, TypeUri, "The operation failed.").Build();

    #endregion
}
