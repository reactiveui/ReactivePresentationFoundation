// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Parses the WPF path mini-language into managed path geometry.</summary>
internal static class GeometryPathParser
{
    /// <summary>Parses path markup using invariant numeric syntax.</summary>
    /// <param name="data">The path markup.</param>
    /// <returns>The parsed geometry.</returns>
    internal static PathGeometry Parse(string data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return new Parser(data).Parse();
    }

    /// <summary>Maintains the tokenizer and current path command state.</summary>
    /// <param name="text">The invariant path markup.</param>
    private sealed class Parser(string text)
    {
        /// <summary>The input path markup.</summary>
        private readonly string _text = text;

        /// <summary>The accumulating geometry.</summary>
        private readonly PathGeometry _geometry = new();

        /// <summary>The next unread character position.</summary>
        private int _position;

        /// <summary>The current repeated command.</summary>
        private char _command;

        /// <summary>The active path figure.</summary>
        private PathFigure? _figure;

        /// <summary>The current endpoint.</summary>
        private Point _current;

        /// <summary>The active figure's starting point.</summary>
        private Point _figureStart;

        /// <summary>The preceding cubic control point.</summary>
        private Point _lastCubicControl;

        /// <summary>The preceding quadratic control point.</summary>
        private Point _lastQuadraticControl;

        /// <summary>The previously executed command.</summary>
        private char _lastCommand;

        /// <summary>Parses all path commands.</summary>
        /// <returns>The parsed path.</returns>
        internal PathGeometry Parse()
        {
            while (true)
            {
                SkipSeparators();
                if (_position == _text.Length)
                {
                    return _geometry;
                }

                ReadCommand();
                var command = char.ToUpperInvariant(_command);
                var relative = char.IsLower(_command);
                Execute(command, relative);
                _lastCommand = _command;
                if (command == 'M')
                {
                    _command = relative ? 'l' : 'L';
                }

                if (command is 'Z' or 'F' || !HasNumberAhead())
                {
                    _command = '\0';
                }
            }
        }

        /// <summary>Identifies a command letter in the supported path language.</summary>
        /// <param name="value">The candidate character.</param>
        /// <returns>Whether the character names a command.</returns>
        private static bool IsCommand(char value) => "MLHVCSQTAZF".Contains(char.ToUpperInvariant(value));

        /// <summary>Checks whether the previous command controls a cubic curve.</summary>
        /// <param name="command">The preceding command.</param>
        /// <returns>Whether it has a cubic control point.</returns>
        private static bool IsCubicCommand(char command) => char.ToUpperInvariant(command) is 'C' or 'S';

        /// <summary>Checks whether the previous command controls a quadratic curve.</summary>
        /// <param name="command">The preceding command.</param>
        /// <returns>Whether it has a quadratic control point.</returns>
        private static bool IsQuadraticCommand(char command) => char.ToUpperInvariant(command) is 'Q' or 'T';

        /// <summary>Reads a new command or retains a repeated command.</summary>
        private void ReadCommand()
        {
            if (IsCommand(_text[_position]))
            {
                _command = _text[_position];
                _position++;
            }
            else if (_command == '\0')
            {
                throw Error("Expected a path command.");
            }
        }

        /// <summary>Executes figure and straight segment commands.</summary>
        /// <param name="command">The uppercase command.</param>
        /// <param name="relative">Whether coordinates are relative.</param>
        private void Execute(char command, bool relative)
        {
            if (command == 'M')
            {
                var start = ReadPoint(relative);
                _current = start;
                _figureStart = start;
                _figure = new PathFigure { StartPoint = start };
                _geometry.Figures.Add(_figure);
                return;
            }

            if (command == 'Z')
            {
                CloseFigure();
                return;
            }

            if (command == 'F')
            {
                _geometry.FillRule = ReadFlag() == 0 ? FillRule.EvenOdd : FillRule.Nonzero;
                return;
            }

            if (command == 'L')
            {
                AddLine(ReadPoint(relative));
                return;
            }

            if (command == 'H')
            {
                var x = ReadNumber();
                AddLine(new(relative ? _current.X + x : x, _current.Y));
                return;
            }

            if (command == 'V')
            {
                var y = ReadNumber();
                AddLine(new(_current.X, relative ? _current.Y + y : y));
                return;
            }

            ExecuteCurve(command, relative);
        }

        /// <summary>Executes curved segment commands.</summary>
        /// <param name="command">The uppercase command.</param>
        /// <param name="relative">Whether coordinates are relative.</param>
        private void ExecuteCurve(char command, bool relative)
        {
            if (command is 'C' or 'S')
            {
                var first = command == 'C' ? ReadPoint(relative) : PreviousCubicControl();
                var second = ReadPoint(relative);
                var cubicEnd = ReadPoint(relative);
                Add(new BezierSegment(first, second, cubicEnd, true));
                _current = cubicEnd;
                _lastCubicControl = second;
                return;
            }

            if (command is 'Q' or 'T')
            {
                var control = command == 'Q' ? ReadPoint(relative) : PreviousQuadraticControl();
                var quadraticEnd = ReadPoint(relative);
                Add(new QuadraticBezierSegment(control, quadraticEnd, true));
                _current = quadraticEnd;
                _lastQuadraticControl = control;
                return;
            }

            if (command == 'A')
            {
                ReadArc(relative);
                return;
            }

            throw Error($"Unsupported path command '{_command}'.");
        }

        /// <summary>Closes the current figure and restores its starting point.</summary>
        private void CloseFigure()
        {
            RequireFigure();
            _figure!.IsClosed = true;
            _current = _figureStart;
        }

        /// <summary>Appends a straight segment and advances the endpoint.</summary>
        /// <param name="point">The new endpoint.</param>
        private void AddLine(Point point)
        {
            Add(new LineSegment(point, true));
            _current = point;
        }

        /// <summary>Reads endpoint arc parameters.</summary>
        /// <param name="relative">Whether the endpoint is relative.</param>
        private void ReadArc(bool relative)
        {
            var rx = ReadNumber();
            var ry = ReadNumber();
            var rotation = ReadNumber();
            var largeArc = ReadFlag() != 0;
            var sweep = ReadFlag() == 0 ? SweepDirection.Counterclockwise : SweepDirection.Clockwise;
            var end = ReadPoint(relative);
            Add(new ArcSegment(end, new Size(Math.Abs(rx), Math.Abs(ry)), rotation, largeArc, sweep, true));
            _current = end;
        }

        /// <summary>Gets the reflected cubic control when the preceding command was cubic.</summary>
        /// <returns>The initial control point.</returns>
        private Point PreviousCubicControl() => IsCubicCommand(_lastCommand) ? Reflect(_lastCubicControl) : _current;

        /// <summary>Gets the reflected quadratic control when the preceding command was quadratic.</summary>
        /// <returns>The initial control point.</returns>
        private Point PreviousQuadraticControl() => IsQuadraticCommand(_lastCommand) ? Reflect(_lastQuadraticControl) : _current;

        /// <summary>Appends a segment to the current figure.</summary>
        /// <param name="segment">The parsed segment.</param>
        private void Add(PathSegment segment)
        {
            RequireFigure();
            _figure!.Segments.Add(segment);
        }

        /// <summary>Ensures a drawing command has an active figure.</summary>
        private void RequireFigure()
        {
            if (_figure is not null)
            {
                return;
            }

            throw Error("A path figure must start with a move command.");
        }

        /// <summary>Reads a point, applying relative coordinates when requested.</summary>
        /// <param name="relative">Whether coordinates are relative to the current point.</param>
        /// <returns>The absolute endpoint.</returns>
        private Point ReadPoint(bool relative)
        {
            var x = ReadNumber();
            var y = ReadNumber();
            return relative ? new(_current.X + x, _current.Y + y) : new(x, y);
        }

        /// <summary>Reads one numeric token using invariant culture.</summary>
        /// <returns>The numeric value.</returns>
        private double ReadNumber()
        {
            SkipSeparators();
            var start = _position;
            ReadSign();
            var digits = ReadDigits();
            if (_position < _text.Length && _text[_position] == '.')
            {
                _position++;
                digits += ReadDigits();
            }

            if (digits == 0)
            {
                throw Error("Expected a number.");
            }

            ReadExponent();
            if (!double.TryParse(_text.AsSpan(start, _position - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                throw Error("The number is invalid.");
            }

            return value;
        }

        /// <summary>Consumes an optional leading sign.</summary>
        private void ReadSign()
        {
            if (_position >= _text.Length || _text[_position] is not ('+' or '-'))
            {
                return;
            }

            _position++;
        }

        /// <summary>Consumes decimal digits.</summary>
        /// <returns>The number of consumed digits.</returns>
        private int ReadDigits()
        {
            var start = _position;
            while (_position < _text.Length && char.IsAsciiDigit(_text[_position]))
            {
                _position++;
            }

            return _position - start;
        }

        /// <summary>Consumes an optional numeric exponent.</summary>
        private void ReadExponent()
        {
            if (_position >= _text.Length || _text[_position] is not ('e' or 'E'))
            {
                return;
            }

            _position++;
            ReadSign();
            if (ReadDigits() != 0)
            {
                return;
            }

            throw Error("Expected exponent digits.");
        }

        /// <summary>Reads an arc or fill flag, which must be zero or one.</summary>
        /// <returns>The flag value.</returns>
        private int ReadFlag()
        {
            SkipSeparators();
            if (_position >= _text.Length || _text[_position] is not ('0' or '1'))
            {
                throw Error("Expected a zero or one flag.");
            }

            var flag = _text[_position] - '0';
            _position++;
            return flag;
        }

        /// <summary>Checks whether another numeric argument follows the current command.</summary>
        /// <returns>Whether a further argument follows.</returns>
        private bool HasNumberAhead()
        {
            var position = _position;
            while (position < _text.Length && (char.IsWhiteSpace(_text[position]) || _text[position] == ','))
            {
                position++;
            }

            return position < _text.Length && !IsCommand(_text[position]);
        }

        /// <summary>Consumes optional whitespace and comma separators.</summary>
        private void SkipSeparators()
        {
            while (_position < _text.Length && (char.IsWhiteSpace(_text[_position]) || _text[_position] == ','))
            {
                _position++;
            }
        }

        /// <summary>Reflects the prior control point through the current point.</summary>
        /// <param name="point">The preceding control point.</param>
        /// <returns>The reflected control point.</returns>
        private Point Reflect(Point point)
        {
            const double ReflectionScale = 2;
            return new((ReflectionScale * _current.X) - point.X, (ReflectionScale * _current.Y) - point.Y);
        }

        /// <summary>Creates a location-aware parse error.</summary>
        /// <param name="message">The parse failure description.</param>
        /// <returns>The contextual exception.</returns>
        private FormatException Error(string message) => new($"{message} (position {_position}).");
    }
}
