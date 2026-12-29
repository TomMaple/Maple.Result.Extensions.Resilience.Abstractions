// SPDX-License-Identifier: MIT
/*
 * This code is a part of a Maple.Result.Extensions.Resilience.Abstractions library project.
 * https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/
 * Copyright (c) Tom Maple
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Maple.Results.Extensions.Resilience.Abstractions;

/// <summary>
///     The explicit answer of an error to whether the operation may be retried, whatever its category and its retry hint say.
/// </summary>
/// <remarks>
///     <para>
///         This is an extension item (see <see cref="IErrorExtension" />): an error has at most one. Add it with
///         <c>error.With(new Retryable(false))</c>, and ask the error with <see cref="ErrorResilienceExtensions.IsRetryable" />, which also
///         considers the other items and the category.
///     </para>
///     <para>
///         It is a public item (<see cref="IPublicErrorExtension" />): a response carries it as <c>"retryable": true</c> or
///         <c>"retryable": false</c>.
///     </para>
/// </remarks>
public sealed record Retryable : IPublicErrorExtension<Retryable>, IRetryability
{
    #region consts

    private const string FalseText = "false";
    private const string TrueText = "true";

    #endregion

    #region constructors

    /// <summary>
    ///     Creates the answer.
    /// </summary>
    /// <param name="isRetryable">
    ///     <see langword="true" /> makes the error retryable (e.g., a <see cref="ErrorCategory.Validation" /> error of a service that is being
    ///     deployed), unless another item says no; <see langword="false" /> forbids a retry, also for an <see cref="ErrorCategory.Unavailable" />
    ///     error and with a retry hint (e.g., a monthly quota that is used up).
    /// </param>
    public Retryable(bool isRetryable)
    {
        IsRetryable = isRetryable;
    }

    #endregion

    /// <summary>
    ///     Whether the operation may be retried.
    /// </summary>
    public bool IsRetryable { get; }

    #region serialization

    /// <summary>
    ///     Returns the answer as a plain value.
    /// </summary>
    /// <returns><see cref="IsRetryable" />.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool GetValue()
        => IsRetryable;

    /// <inheritdoc />
    object IPublicErrorExtension.GetValue()
        => GetValue();

    /// <summary>
    ///     The name that the item suggests for its value: <c>retryable</c>.
    /// </summary>
    public static string MemberName => "retryable";

    /// <summary>
    ///     Reads an item from the text that <see cref="Write" /> returned.
    /// </summary>
    /// <param name="value">The written text: the JSON <c>true</c> or <c>false</c>, in lower case; white space around it is ignored.</param>
    /// <param name="item">The item, or <see langword="null" /> if the <paramref name="value" /> is any other text.</param>
    /// <returns><see langword="true" /> if the item was read; otherwise, <see langword="false" />. This method never throws.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool TryRead(string? value, [NotNullWhen(true)] out Retryable? item)
    {
        // The white space of JSON (RFC 8259, section 2).
        var text = value?.Trim(' ', '\t', '\r', '\n');

        item = text switch
        {
            TrueText => new Retryable(true),
            FalseText => new Retryable(false),
            _ => null
        };

        return item is not null;
    }

    /// <summary>
    ///     Reads an item from the value that <see cref="GetValue" /> returned, e.g., the member <c>retryable</c> of a response.
    /// </summary>
    /// <param name="value">A <see cref="bool" />, or a <see cref="JsonElement" /> that is <c>true</c> or <c>false</c>.</param>
    /// <param name="item">
    ///     The item, or <see langword="null" /> if the <paramref name="value" /> is anything else, e.g., the text <c>"true"</c>.
    /// </param>
    /// <returns><see langword="true" /> if the item was read; otherwise, <see langword="false" />.</returns>
    /// <exception cref="System.ObjectDisposedException">
    ///     If the <paramref name="value" /> is an element of a <see cref="JsonDocument" /> that was disposed. No other value makes this method throw.
    /// </exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool TryReadValue(object? value, [NotNullWhen(true)] out Retryable? item)
    {
        item = value switch
        {
            bool isRetryable => new Retryable(isRetryable),
            JsonElement { ValueKind: JsonValueKind.True } => new Retryable(true),
            JsonElement { ValueKind: JsonValueKind.False } => new Retryable(false),
            _ => null
        };

        return item is not null;
    }

    /// <summary>
    ///     Writes the item as a text: the JSON <c>true</c> or <c>false</c>.
    /// </summary>
    /// <returns>The text, which <see cref="TryRead" /> reads back.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public string Write()
        => IsRetryable
            ? TrueText
            : FalseText;

    #endregion
}
