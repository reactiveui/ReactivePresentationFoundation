// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;
using RPF.Wpf.Skia.Tests;

namespace RPF.SteadyFrame.Benchmarks;

/// <summary>Measures the steady-state frames of a scene of common controls, laid out and drawn with <see cref="SkiaVisualRenderer"/>.</summary>
public class SteadyFrameBenchmarks : IDisposable
{
    /// <summary>The number of frames that warm the scene up.</summary>
    private const int WarmUpFrames = 20;

    /// <summary>The scene.</summary>
    private SteadyFrameScene _scene = null!;

    /// <summary>The text measurer before the setup.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Creates, lays out and draws the scene outside the measured operations.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        _scene = new(WarmUpFrames);
    }

    /// <summary>Releases the surface of the scene and restores the text measurer.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Runs a layout pass with nothing invalid.</summary>
    /// <returns>The width of the root.</returns>
    [Benchmark]
    public double LayOut() => _scene.LayOut();

    /// <summary>Renders the unchanged tree.</summary>
    /// <returns>The width of the root.</returns>
    [Benchmark]
    public double Render() => _scene.Render();

    /// <summary>Runs the frame of the application loop for the unchanged scene.</summary>
    /// <returns>The width of the root.</returns>
    [Benchmark]
    public double Frame() => _scene.Frame();

    /// <summary>Moves the pointer onto the other button and runs a frame, which re-renders both buttons.</summary>
    /// <returns>The width of the root.</returns>
    [Benchmark]
    public double Hover() => _scene.ToggleHover();

    /// <summary>Releases the surface of the scene and restores the text measurer.</summary>
    /// <param name="disposing">Whether the call comes from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || _scene is null)
        {
            return;
        }

        _scene.Dispose();
        _scene = null!;
        TextServices.Measurer = _previousMeasurer;
    }
}
