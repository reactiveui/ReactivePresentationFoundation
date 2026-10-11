// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides drawing context behavior.</summary>
public sealed class DrawingContext : IDisposable
{
    /// <summary>Stores the commands.</summary>
    private readonly List<DrawCommand> _commands = [];

    /// <summary>Stores the complete.</summary>
    private readonly Action<IReadOnlyList<DrawCommand>>? _complete;

    /// <summary>Stores the closed.</summary>
    private int _closed;

    /// <summary>Initializes a new instance of the <see cref="DrawingContext"/> class.</summary>
    public DrawingContext()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DrawingContext"/> class.</summary>
    /// <param name = "complete">The complete value.</param>
    internal DrawingContext(Action<IReadOnlyList<DrawCommand>> complete)
    {
        _complete = complete;
    }

    /// <summary>Gets the commands.</summary>
    public IReadOnlyList<DrawCommand> Commands => _commands;

    /// <summary>Performs the draw rectangle operation.</summary>
    /// <param name = "brush">The brush value.</param>
    /// <param name = "pen">The pen value.</param>
    /// <param name = "rectangle">The rectangle value.</param>
    public void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle) => DrawRoundedRectangle(brush, pen, rectangle, 0, 0);

    /// <summary>Performs the draw rounded rectangle operation.</summary>
    /// <param name = "brush">The brush value.</param>
    /// <param name = "pen">The pen value.</param>
    /// <param name = "rectangle">The rectangle value.</param>
    /// <param name = "radiusX">The radiusX value.</param>
    /// <param name = "radiusY">The radiusY value.</param>
    public void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rectangle, double radiusX, double radiusY)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        _commands.Add(new RectangleDrawCommand(brush, pen, rectangle, radiusX, radiusY));
    }

    /// <summary>Performs the draw text operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "foreground">The foreground value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "origin">The origin value.</param>
    public void DrawText(string text, Brush foreground, double fontSize, Point origin)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(foreground);
        _commands.Add(new TextDrawCommand(text, foreground, fontSize, origin));
    }

    /// <summary>Performs the close operation.</summary>
    public void Close() => Dispose();

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0)
        {
            return;
        }

        _complete?.Invoke(_commands.ToArray());
    }
}
