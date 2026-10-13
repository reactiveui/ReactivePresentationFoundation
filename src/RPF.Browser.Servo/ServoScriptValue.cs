// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>An immutable JavaScript primitive value.</summary>
public readonly struct ServoScriptValue : IEquatable<ServoScriptValue>
{
    /// <summary>Stores the Boolean payload.</summary>
    private readonly bool _boolean;

    /// <summary>Stores the numeric payload.</summary>
    private readonly double _number;

    /// <summary>Stores the string payload.</summary>
    private readonly string? _text;

    /// <summary>Initializes a new instance of the <see cref="ServoScriptValue"/> struct.</summary>
    /// <param name="kind">The primitive kind.</param>
    /// <param name="boolean">The Boolean payload.</param>
    /// <param name="number">The numeric payload.</param>
    /// <param name="text">The string payload.</param>
    internal ServoScriptValue(ServoScriptValueKind kind, bool boolean, double number, string text)
    {
        Kind = kind;
        _boolean = boolean;
        _number = number;
        _text = text;
    }

    /// <summary>Gets the primitive kind; the default value is undefined.</summary>
    public ServoScriptValueKind Kind { get; }

    /// <summary>Gets the Boolean payload.</summary>
    /// <exception cref="InvalidOperationException">The kind is not Boolean.</exception>
    public bool Boolean => Kind == ServoScriptValueKind.Boolean ? _boolean : throw new InvalidOperationException("The script value is not Boolean.");

    /// <summary>Gets the numeric payload, including NaN, infinity and negative zero.</summary>
    /// <exception cref="InvalidOperationException">The kind is not Number.</exception>
    public double Number => Kind == ServoScriptValueKind.Number ? _number : throw new InvalidOperationException("The script value is not Number.");

    /// <summary>Gets the string payload, preserving embedded NUL characters.</summary>
    /// <exception cref="InvalidOperationException">The kind is not String.</exception>
    public string Text => Kind == ServoScriptValueKind.Text && _text is not null ? _text : throw new InvalidOperationException("The script value is not String.");

    /// <summary>Compares two primitive values.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether the values are equal.</returns>
    public static bool operator ==(ServoScriptValue left, ServoScriptValue right) => left.Equals(right);

    /// <summary>Compares two primitive values for inequality.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether the values differ.</returns>
    public static bool operator !=(ServoScriptValue left, ServoScriptValue right) => !left.Equals(right);

    /// <summary>Compares this primitive with another value.</summary>
    /// <param name="other">The value to compare.</param>
    /// <returns>Whether their kinds and payloads match.</returns>
    public bool Equals(ServoScriptValue other) => Kind == other.Kind && (Kind switch
    {
        ServoScriptValueKind.Boolean => _boolean == other._boolean,
        ServoScriptValueKind.Number => EqualityComparer<double>.Default.Equals(_number, other._number),
        ServoScriptValueKind.Text => string.Equals(_text, other._text, StringComparison.Ordinal),
        _ => true,
    });

    /// <summary>Compares this primitive with an object.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object contains an equal primitive.</returns>
    public override bool Equals(object? obj) => obj is ServoScriptValue other && Equals(other);

    /// <summary>Hashes the kind and its active payload.</summary>
    /// <returns>The value hash.</returns>
    public override int GetHashCode() => Kind switch
    {
        ServoScriptValueKind.Boolean => HashCode.Combine(Kind, _boolean),
        ServoScriptValueKind.Number => HashCode.Combine(Kind, _number),
        ServoScriptValueKind.Text => HashCode.Combine(Kind, _text),
        _ => Kind.GetHashCode(),
    };
}
