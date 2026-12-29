// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit.TestingInfrastructure.Helpers;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Maple.Results.Extensions.Resilience.Abstractions.Tests.Unit;

public sealed class RetryableUnitTests
{
    #region consts

    private static readonly ErrorUri TypeUri = ErrorUri.Tag("tag:example.com,2024:Test");

    #endregion

    #region ctor

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ctor_AnyAnswer_KeepsIt(bool isRetryable)
    {
        // Act
        var sut = new Retryable(isRetryable);

        // Assert
        sut.IsRetryable.ShouldBe(isRetryable);
    }

    #endregion

    #region contract

    [Fact]
    public void Deconstruct_Always_IsNotGenerated()
    {
        // Act (a positional record would have the method as a part of its public API)
        var method = typeof(Retryable).GetMethod("Deconstruct");

        // Assert
        method.ShouldBeNull();
    }

    [Fact]
    public void MemberName_Always_IsRetryable()
    {
        // Act
        var name = Retryable.MemberName;

        // Assert
        name.ShouldBe("retryable");
    }

    [Fact]
    public void TypeName_Always_IsNameOfContract()
    {
        // Act
        var typeName = ErrorExtensionCollection.GetTypeName<Retryable>();

        // Assert
        typeName.ShouldBe("Maple.Results.Extensions.Resilience.Abstractions.Retryable");
    }

    #endregion

    #region GetValue

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GetValue_AnyAnswer_ReturnsBoolean(bool isRetryable)
    {
        // Arrange
        var sut = new Retryable(isRetryable);

        // Act
        var value = sut.GetValue();

        // Assert
        value.ShouldBe(isRetryable);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GetValue_ItemOfUnknownType_ReturnsBoolean(bool isRetryable)
    {
        // Arrange (a library that writes a response does not know the type of the item)
        IPublicErrorExtension sut = new Retryable(isRetryable);

        // Act
        var value = sut.GetValue();

        // Assert
        value.ShouldBeOfType<bool>().ShouldBe(isRetryable);
    }

    #endregion

    #region Write

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public void Write_AnyAnswer_ReturnsJsonBoolean(bool isRetryable, string expectedText)
    {
        // Arrange
        var sut = new Retryable(isRetryable);

        // Act
        var text = sut.Write();

        // Assert
        text.ShouldBe(expectedText);
    }

    #endregion

    #region TryRead

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    // White space around a JSON value
    [InlineData(" true", true)]
    [InlineData("false\r\n", false)]
    public void TryRead_JsonBoolean_ReturnsAnswer(string text, bool expected)
    {
        // Act
        var isRead = Retryable.TryRead(text, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.IsRetryable.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("True")]
    [InlineData("FALSE")]
    [InlineData(" ")]
    [InlineData("true false")]
    [InlineData("1")]
    [InlineData("yes")]
    [InlineData("null")]
    [InlineData("\"true\"")]
    [InlineData("{}")]
    public void TryRead_OtherText_ReturnsFalseAndNull(string? text)
    {
        // Act
        var isRead = Retryable.TryRead(text, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    #endregion

    #region TryReadValue

    public static TheoryData<object?> UnreadableValues => new()
    {
        null!, // TheoryData does not take a null row without the operator
        "true",
        "false",
        1,
        0L,
        1m,
        new List<object?> { true }
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TryReadValue_Boolean_ReturnsAnswer(bool value)
    {
        // Act
        var isRead = Retryable.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.IsRetryable.ShouldBe(value);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void TryReadValue_JsonBoolean_ReturnsAnswer(string json, bool expected)
    {
        // Arrange
        var value = JsonHelper.ToElement(json);

        // Act
        var isRead = Retryable.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeTrue();
        item.ShouldNotBeNull();
        item.IsRetryable.ShouldBe(expected);
    }

    [Fact]
    public void TryReadValue_ElementOfDisposedDocument_ThrowsObjectDisposedException()
    {
        // Arrange (a mistake of the calling code, which a result of false would hide)
        var document = JsonDocument.Parse("true");
        var value = document.RootElement;
        document.Dispose();

        // Act
        var exception = Record.Exception(() => Retryable.TryReadValue(value, out _));

        // Assert
        exception.ShouldBeOfType<ObjectDisposedException>();
    }

    [Theory]
    [MemberData(nameof(UnreadableValues))]
    public void TryReadValue_OtherValue_ReturnsFalseAndNull(object? value)
    {
        // Act
        var isRead = Retryable.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[true]")]
    public void TryReadValue_OtherJson_ReturnsFalseAndNull(string json)
    {
        // Arrange
        var value = JsonHelper.ToElement(json);

        // Act
        var isRead = Retryable.TryReadValue(value, out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    [Fact]
    public void TryReadValue_UndefinedJsonElement_ReturnsFalseAndNull()
    {
        // Act
        var isRead = Retryable.TryReadValue(default(JsonElement), out var item);

        // Assert
        isRead.ShouldBeFalse();
        item.ShouldBeNull();
    }

    #endregion

    #region item of an error

    [Fact]
    public void ErrorWith_SecondAnswer_ReplacesFirst()
    {
        // Arrange
        var error = Error.Unavailable(TypeUri, "The service is unavailable.")
            .With(new Retryable(true));

        // Act
        var changed = error.With(new Retryable(false));

        // Assert
        changed.TryGet<Retryable>(out var item).ShouldBeTrue();
        item.ShouldBe(new Retryable(false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ErrorTryGet_AfterProcessHop_ReturnsEqualItem(bool isRetryable)
    {
        // Arrange
        var sut = new Retryable(isRetryable);
        var sent = Error.Unavailable(TypeUri, "The service is unavailable.")
            .With(sut);

        var received = ErrorHelper.AfterProcessHop(sent);

        // Act
        var isFound = received.TryGet<Retryable>(out var item);

        // Assert
        isFound.ShouldBeTrue();
        item.ShouldBe(sut);
        received.ShouldBe(sent);
    }

    #endregion
}
