// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.Platform.Windows;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Replays text service commands and records marks on a focused editor.</summary>
public class ImeClauseBenchmarks : IDisposable
{
    /// <summary>The hosted text editor.</summary>
    private readonly HwndSourceTextInputBenchmarks _host = new();

    /// <summary>The visual that owns the text.</summary>
    private UIElement _view = null!;

    /// <summary>Gets or sets the number of decorated clauses.</summary>
    [Params(1, 4)]
    public int Clauses { get; set; }

    /// <summary>Starts a composition with a repeating pattern of lines.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _host.Setup();
        const int PatternLength = 2;
        var runs = new ImePreeditRun[Clauses];
        for (var i = 0; i < runs.Length; i++)
        {
            var attribute = new TsfDisplayAttribute { LineStyle = i % PatternLength == 0 ? TsfConstants.LineDash : TsfConstants.LineSquiggle };
            runs[i] = new(i, 1, attribute.ToStyle());
        }

        new ImeCompositionRouter().SetPreedit(_host.Editor, new('m', Clauses), Clauses, runs);
        _host.Editor.UpdateLayout();
        _view = _host.Editor.Template?.FindName("PART_ContentHost", _host.Editor) is ScrollViewer { Content: UIElement content } ? content : _host.Editor;
        using var drawing = new DrawingRecorder();
        _view.RenderDrawing(drawing);
        foreach (var command in drawing.Commands)
        {
            if (command is GeometryDrawCommand { Geometry: LineGeometry, Pen: { } })
            {
                return;
            }
        }

        throw new InvalidOperationException("The composition underline was not drawn.");
    }

    /// <summary>Queries and dispatches the reconversion command.</summary>
    /// <returns>Whether the host offers reconversion.</returns>
    [Benchmark]
    public bool Reconvert()
    {
        var command = ApplicationCommands.CorrectionList;
        if (!command.CanExecute(null, _host.Editor))
        {
            return false;
        }

        command.Execute(null, _host.Editor);
        return true;
    }

    /// <summary>Records a frame with the current clause decorations.</summary>
    /// <returns>Number of drawing commands recorded.</returns>
    [Benchmark]
    public int DrawClauses()
    {
        _view.InvalidateVisual();
        using var drawing = new DrawingRecorder();
        _view.RenderDrawing(drawing);
        return drawing.Commands.Count;
    }

    /// <summary>Releases the source and restores the host services.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the hosted source.</summary>
    /// <param name="disposing">Whether the host should be disposed.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _host.Dispose();
        }
    }
}
