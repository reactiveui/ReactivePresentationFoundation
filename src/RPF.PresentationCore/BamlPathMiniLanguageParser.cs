// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/ParsersCommon.cs
// (Parsers.PathMinilanguageToBinary and AbbreviatedGeometryParser).
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Windows;

namespace MS.Internal.Media;

/// <summary>
/// Parses the path mini-language (such as <c>M 0,0 L 1,2 Z</c>) and writes it as the compact binary form that the BAML writer stores for
/// path data, with the same calls in the same order as WPF's <c>AbbreviatedGeometryParser</c> makes on its geometry context.
/// </summary>
internal sealed class BamlPathMiniLanguageParser
{
    /// <summary>Whether a sign may start the digits that are skipped.</summary>
    private const bool AllowSign = true;

    /// <summary>Whether a comma may precede what is read.</summary>
    private const bool AllowComma = true;

    /// <summary>Whether a figure is filled.</summary>
    private const bool IsFilled = true;

    /// <summary>Whether a figure is closed.</summary>
    private const bool IsClosed = true;

    /// <summary>Whether a segment is stroked.</summary>
    private const bool IsStroked = true;

    /// <summary>Whether a join is smooth.</summary>
    private const bool IsSmoothJoin = true;

    /// <summary>The length of the word "Infinity".</summary>
    private const int InfinityLength = 8;

    /// <summary>The length of the word "NaN".</summary>
    private const int NanLength = 3;

    /// <summary>The letters of the commands, upper case and lower case.</summary>
    private const string CommandLetters = "MmLlHhVvCcSsQqTtAaZz";

    /// <summary>The kind of command of each letter in <see cref="CommandLetters"/>: the command that the last point belongs to.</summary>
    private const string CommandKinds = "MMLLLLLLCCCCQQQQAAZZ";

    /// <summary>The longest text of an integer that is read without the number parser: eight characters including a sign.</summary>
    private const int SimpleIntegerLength = 8;

    /// <summary>The base of the digits of an integer.</summary>
    private const int DecimalBase = 10;

    /// <summary>The factor of the reflection of a point over another one.</summary>
    private const double ReflectionFactor = 2;

    /// <summary>The path text that is parsed.</summary>
    private readonly string _pathString;

    /// <summary>The writer that receives the figures.</summary>
    private readonly BamlGeometryWriter _context;

    /// <summary>The length of the path text.</summary>
    private readonly int _pathLength;

    /// <summary>The position of the next character.</summary>
    private int _curIndex;

    /// <summary>Whether the figure has been started.</summary>
    private bool _figureStarted;

    /// <summary>The start point of the last figure.</summary>
    private Point _lastStart;

    /// <summary>The last point.</summary>
    private Point _lastPoint;

    /// <summary>The point before the last point.</summary>
    private Point _secondLastPoint;

    /// <summary>The last non white space character that was read.</summary>
    private char _token;

    /// <summary>Initializes a new instance of the <see cref="BamlPathMiniLanguageParser"/> class.</summary>
    /// <param name="context">The writer that receives the figures.</param>
    /// <param name="pathString">The path text.</param>
    /// <param name="startIndex">The position where the figures start.</param>
    private BamlPathMiniLanguageParser(BamlGeometryWriter context, string pathString, int startIndex)
    {
        _context = context;
        _pathString = pathString;
        _pathLength = pathString.Length;
        _curIndex = startIndex;
    }

    /// <summary>Writes path data in the binary form of the path serializer.</summary>
    /// <param name="writer">The writer, over a stream that supports seeking.</param>
    /// <param name="pathString">The path data, which may start with the fill rule "F0" or "F1".</param>
    /// <exception cref="FormatException">The text is not path data.</exception>
    internal static void Write(BinaryWriter writer, string pathString)
    {
        BamlGeometryWriter context = new(writer);
        var nonzero = false;
        if (pathString is not null)
        {
            var index = ParseFillRule(pathString, out nonzero);
            new BamlPathMiniLanguageParser(context, pathString, index).ParseToContext();
        }

        context.SetFillRule(nonzero);
        context.MarkEndOfGeometry();
    }

    /// <summary>Reads the fill rule that may start the path data.</summary>
    /// <param name="pathString">The path data.</param>
    /// <param name="nonzero">Receives whether the fill rule is nonzero.</param>
    /// <returns>The position where the figures start.</returns>
    /// <exception cref="FormatException">The text starts with F but not with a valid fill rule.</exception>
    private static int ParseFillRule(string pathString, out bool nonzero)
    {
        nonzero = false;
        var index = SkipSpaces(pathString, 0);

        // Only a first non white space character that is F starts a fill rule, which must be 0 or 1.
        if (index >= pathString.Length || pathString[index] != 'F')
        {
            return index;
        }

        index = SkipSpaces(pathString, index + 1);
        if (index == pathString.Length || pathString[index] is not ('0' or '1'))
        {
            throw new FormatException("Token is not valid.");
        }

        nonzero = pathString[index] != '0';
        return index + 1;
    }

    /// <summary>Skips white space.</summary>
    /// <param name="pathString">The text.</param>
    /// <param name="index">The position where to start.</param>
    /// <returns>The position of the first character that is not white space.</returns>
    private static int SkipSpaces(string pathString, int index)
    {
        while (index < pathString.Length && char.IsWhiteSpace(pathString, index))
        {
            index++;
        }

        return index;
    }

    /// <summary>Gets the kind of a command.</summary>
    /// <param name="cmd">The command.</param>
    /// <returns>The command that its last point belongs to, or a space when it is not a command.</returns>
    private static char KindOf(char cmd)
    {
        var position = CommandLetters.IndexOf(cmd);
        return position < 0 ? ' ' : CommandKinds[position];
    }

    /// <summary>Throws the exception for a token that does not belong where it is.</summary>
    /// <exception cref="FormatException">Always.</exception>
    [DoesNotReturn]
    private void ThrowBadToken() =>
        throw new FormatException($"Unexpected token '{_pathString}' encountered at position '{_curIndex - 1}'.");

    /// <summary>Determines whether there are more characters.</summary>
    /// <returns>Whether the position is inside the text.</returns>
    private bool More() => _curIndex < _pathLength;

    /// <summary>Skips white space and at most one comma.</summary>
    /// <param name="allowComma">Whether a comma may be skipped.</param>
    /// <returns>Whether a comma was skipped.</returns>
    private bool SkipWhiteSpace(bool allowComma)
    {
        var commaMet = false;
        while (More())
        {
            var ch = _pathString[_curIndex];
            if (ch == ',')
            {
                if (!allowComma)
                {
                    ThrowBadToken();
                }

                commaMet = true;
                allowComma = false;
            }
            else if (ch is (> ' ' and <= 'z') || !char.IsWhiteSpace(ch))
            {
                // The characters between the space and z are not white space, so the call is skipped for them.
                return commaMet;
            }

            _curIndex++;
        }

        return commaMet;
    }

    /// <summary>Reads the next character that is not white space.</summary>
    /// <returns>Whether there was one.</returns>
    private bool ReadToken()
    {
        _ = SkipWhiteSpace(!AllowComma);
        if (!More())
        {
            return false;
        }

        _token = _pathString[_curIndex];
        _curIndex++;
        return true;
    }

    /// <summary>Determines whether a number starts at the next character that is not white space.</summary>
    /// <param name="allowComma">Whether a comma may precede the number.</param>
    /// <returns>Whether a number starts there.</returns>
    private bool IsNumber(bool allowComma)
    {
        var commaMet = SkipWhiteSpace(allowComma);
        if (More())
        {
            _token = _pathString[_curIndex];
            if (_token is '.' or '-' or '+' or (>= '0' and <= '9') or 'I' or 'N')
            {
                return true;
            }
        }

        // A comma is only allowed between numbers.
        if (commaMet)
        {
            ThrowBadToken();
        }

        return false;
    }

    /// <summary>Skips the digits of a number, and a sign before them when one is allowed.</summary>
    /// <param name="signAllowed">Whether a sign may start the digits.</param>
    private void SkipDigits(bool signAllowed)
    {
        if (signAllowed && More() && _pathString[_curIndex] is '-' or '+')
        {
            _curIndex++;
        }

        while (More() && _pathString[_curIndex] is >= '0' and <= '9')
        {
            _curIndex++;
        }
    }

    /// <summary>Reads a floating point number.</summary>
    /// <param name="allowComma">Whether a comma may precede the number.</param>
    /// <returns>The number.</returns>
    private double ReadNumber(bool allowComma)
    {
        if (!IsNumber(allowComma))
        {
            ThrowBadToken();
        }

        var start = _curIndex;
        var simple = SkipNumberText();
        if (simple && _curIndex <= start + SimpleIntegerLength)
        {
            return ReadSimpleInteger(start);
        }

        try
        {
            return double.Parse(_pathString.AsSpan(start, _curIndex - start), provider: CultureInfo.InvariantCulture);
        }
        catch (FormatException except)
        {
            throw new FormatException($"Unexpected token '{_pathString}' encountered at position '{start}'.", except);
        }
    }

    /// <summary>Skips the characters of a floating point number.</summary>
    /// <returns>Whether the number is an integer of plain digits.</returns>
    private bool SkipNumberText()
    {
        // A sign may precede the number; the number parser rejects the combinations that are not valid.
        if (More() && _pathString[_curIndex] is '-' or '+')
        {
            _curIndex++;
        }

        // The number parser reads the characters of a word.
        if (SkipWord('I', InfinityLength) || SkipWord('N', NanLength))
        {
            return false;
        }

        SkipDigits(!AllowSign);
        var fraction = SkipMarked('.', !AllowSign);
        var exponent = SkipMarked('e', AllowSign);
        return !fraction && !exponent;
    }

    /// <summary>Skips a word that starts with a letter, when the next character is that letter.</summary>
    /// <param name="first">The first letter.</param>
    /// <param name="length">The length of the word.</param>
    /// <returns>Whether the word was skipped.</returns>
    private bool SkipWord(char first, int length)
    {
        if (!More() || _pathString[_curIndex] != first)
        {
            return false;
        }

        _curIndex = Math.Min(_curIndex + length, _pathLength);
        return true;
    }

    /// <summary>Skips a mark and the digits after it, when the next character is the mark.</summary>
    /// <param name="mark">The mark: a period, or the letter of an exponent in either case.</param>
    /// <param name="signAllowed">Whether a sign may start the digits.</param>
    /// <returns>Whether the mark was skipped.</returns>
    private bool SkipMarked(char mark, bool signAllowed)
    {
        if (!More() || char.ToLowerInvariant(_pathString[_curIndex]) != mark)
        {
            return false;
        }

        _curIndex++;
        SkipDigits(signAllowed);
        return true;
    }

    /// <summary>Reads the digits of an integer that is short enough not to overflow.</summary>
    /// <param name="start">The position of the sign or the first digit.</param>
    /// <returns>The integer.</returns>
    private double ReadSimpleInteger(int start)
    {
        var sign = 1;
        if (_pathString[start] == '+')
        {
            start++;
        }
        else if (_pathString[start] == '-')
        {
            start++;
            sign = -1;
        }

        var value = 0;
        while (start < _curIndex)
        {
            value = (value * DecimalBase) + (_pathString[start] - '0');
            start++;
        }

        return value * sign;
    }

    /// <summary>Reads a boolean written as 1 or 0.</summary>
    /// <returns>The boolean.</returns>
    private bool ReadBool()
    {
        _ = SkipWhiteSpace(AllowComma);
        if (More())
        {
            _token = _pathString[_curIndex];
            _curIndex++;
            if (_token == '0')
            {
                return false;
            }

            if (_token == '1')
            {
                return true;
            }
        }

        ThrowBadToken();
        return false;
    }

    /// <summary>Reads a point.</summary>
    /// <param name="cmd">The command, whose case tells whether the point is relative to the last point.</param>
    /// <param name="allowComma">Whether a comma may precede the point.</param>
    /// <returns>The point.</returns>
    private Point ReadPoint(char cmd, bool allowComma)
    {
        var x = ReadNumber(allowComma);
        var y = ReadNumber(AllowComma);

        // A lower case command is relative; every upper case letter sorts before every lower case one.
        if (cmd >= 'a')
        {
            x += _lastPoint.X;
            y += _lastPoint.Y;
        }

        return new(x, y);
    }

    /// <summary>Reflects the second last point over the last point, which gives the control point of a smooth curve.</summary>
    /// <returns>The point.</returns>
    private Point Reflect() => new((ReflectionFactor * _lastPoint.X) - _secondLastPoint.X, (ReflectionFactor * _lastPoint.Y) - _secondLastPoint.Y);

    /// <summary>Starts the figure when the command that comes first does not.</summary>
    private void EnsureFigure()
    {
        if (_figureStarted)
        {
            return;
        }

        _context.BeginFigure(_lastStart, IsFilled, !IsClosed);
        _figureStarted = true;
    }

    /// <summary>Parses the figures of the path and writes them.</summary>
    private void ParseToContext()
    {
        var first = true;
        var lastCmd = ' ';

        // An empty path is allowed.
        while (ReadToken())
        {
            var cmd = _token;

            // The path starts with M or m.
            if (first && cmd is not ('M' or 'm'))
            {
                ThrowBadToken();
            }

            first = false;
            lastCmd = ParseCommand(cmd, lastCmd);
        }
    }

    /// <summary>Parses one command and the arguments that follow it.</summary>
    /// <param name="cmd">The command.</param>
    /// <param name="lastCmd">The command that came before.</param>
    /// <returns>The command that the last point belongs to.</returns>
    private char ParseCommand(char cmd, char lastCmd)
    {
        var kind = KindOf(cmd);
        if (kind == 'M')
        {
            return ParseMove(cmd);
        }

        if (kind == 'L')
        {
            ParseLine(cmd);
        }
        else if (kind == 'C')
        {
            ParseCubic(cmd, lastCmd);
        }
        else if (kind == 'Q')
        {
            ParseQuadratic(cmd, lastCmd);
        }
        else if (kind == 'A')
        {
            ParseArc(cmd);
        }
        else if (kind == 'Z')
        {
            ParseClose();
        }
        else
        {
            ThrowBadToken();
        }

        return kind;
    }

    /// <summary>Closes the figure.</summary>
    private void ParseClose()
    {
        EnsureFigure();
        _context.SetClosedState(IsClosed);
        _figureStarted = false;

        // The reference point is the first point of the figure that was closed.
        _lastPoint = _lastStart;
    }

    /// <summary>Parses a move command, which may be followed by points that are lines.</summary>
    /// <param name="cmd">The command.</param>
    /// <returns>The command that the last point belongs to.</returns>
    private char ParseMove(char cmd)
    {
        _lastPoint = ReadPoint(cmd, !AllowComma);
        _context.BeginFigure(_lastPoint, IsFilled, !IsClosed);
        _figureStarted = true;
        _lastStart = _lastPoint;
        var lastCmd = 'M';
        while (IsNumber(AllowComma))
        {
            _lastPoint = ReadPoint(cmd, !AllowComma);
            _context.LineTo(_lastPoint, IsStroked, !IsSmoothJoin);
            lastCmd = 'L';
        }

        return lastCmd;
    }

    /// <summary>Parses a line, horizontal line or vertical line command.</summary>
    /// <param name="cmd">The command.</param>
    private void ParseLine(char cmd)
    {
        EnsureFigure();
        do
        {
            _lastPoint = ReadLineEnd(cmd);
            _context.LineTo(_lastPoint, IsStroked, !IsSmoothJoin);
        }
        while (IsNumber(AllowComma));
    }

    /// <summary>Reads the end point of a line, horizontal line or vertical line.</summary>
    /// <param name="cmd">The command.</param>
    /// <returns>The end point.</returns>
    private Point ReadLineEnd(char cmd) => cmd switch
    {
        'l' or 'L' => ReadPoint(cmd, !AllowComma),
        'h' => new(_lastPoint.X + ReadNumber(!AllowComma), _lastPoint.Y),
        'H' => new(ReadNumber(!AllowComma), _lastPoint.Y),
        'v' => new(_lastPoint.X, _lastPoint.Y + ReadNumber(!AllowComma)),
        _ => new(_lastPoint.X, ReadNumber(!AllowComma)),
    };

    /// <summary>Parses a cubic Bezier or smooth cubic Bezier command.</summary>
    /// <param name="cmd">The command.</param>
    /// <param name="lastCmd">The command that came before.</param>
    private void ParseCubic(char cmd, char lastCmd)
    {
        EnsureFigure();
        do
        {
            Point control;
            if (cmd is 's' or 'S')
            {
                control = lastCmd == 'C' ? Reflect() : _lastPoint;
                _secondLastPoint = ReadPoint(cmd, !AllowComma);
            }
            else
            {
                control = ReadPoint(cmd, !AllowComma);
                _secondLastPoint = ReadPoint(cmd, AllowComma);
            }

            _lastPoint = ReadPoint(cmd, AllowComma);
            _context.BezierTo(control, _secondLastPoint, _lastPoint, IsStroked, !IsSmoothJoin);
            lastCmd = 'C';
        }
        while (IsNumber(AllowComma));
    }

    /// <summary>Parses a quadratic Bezier or smooth quadratic Bezier command.</summary>
    /// <param name="cmd">The command.</param>
    /// <param name="lastCmd">The command that came before.</param>
    private void ParseQuadratic(char cmd, char lastCmd)
    {
        EnsureFigure();
        do
        {
            if (cmd is 't' or 'T')
            {
                _secondLastPoint = lastCmd == 'Q' ? Reflect() : _lastPoint;
                _lastPoint = ReadPoint(cmd, !AllowComma);
            }
            else
            {
                _secondLastPoint = ReadPoint(cmd, !AllowComma);
                _lastPoint = ReadPoint(cmd, AllowComma);
            }

            _context.QuadraticBezierTo(_secondLastPoint, _lastPoint, IsStroked, !IsSmoothJoin);
            lastCmd = 'Q';
        }
        while (IsNumber(AllowComma));
    }

    /// <summary>Parses an arc command.</summary>
    /// <param name="cmd">The command.</param>
    private void ParseArc(char cmd)
    {
        EnsureFigure();
        do
        {
            var width = ReadNumber(!AllowComma);
            var height = ReadNumber(AllowComma);
            var rotation = ReadNumber(AllowComma);
            var large = ReadBool();
            var sweep = ReadBool();
            _lastPoint = ReadPoint(cmd, AllowComma);
            _context.ArcTo(_lastPoint, new(width, height), rotation, large, sweep, IsStroked, !IsSmoothJoin);
        }
        while (IsNumber(AllowComma));
    }
}
