// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Wpf.Skia.Tests;

/// <summary>
/// Guards the allocation of steady-state frames of a scene of common controls: a layout pass with nothing invalid, a render of the unchanged
/// tree and the frame the application loop runs, which allocate nothing, and a frame after a hover change, which re-renders two buttons.
/// </summary>
[NotInParallel]
public sealed class SteadyFrameAllocationTests
{
    /// <summary>The number of frames that warm the scene up.</summary>
    private const int WarmUp = 20;

    /// <summary>The number of operations of one measured round.</summary>
    private const int Operations = 40;

    /// <summary>The number of interleaved measured rounds, of which the smallest counts.</summary>
    private const int Rounds = 5;

    /// <summary>
    /// The largest allocation of a frame after the pointer moved from one button to the other, in bytes, about 8 KB measured on Linux. The
    /// triggers of both button templates set their values, each button records its drawing again, and the routed mouse events of the
    /// move carry their arguments, as in WPF.
    /// </summary>
    private const double HoverFrameBound = 12_000;

    /// <summary>The divisor of the surface area that the painted pixels must exceed.</summary>
    private const int PaintedFractionDivisor = 20;

    /// <summary>The operations of the scene, indexed by <see cref="Case"/>.</summary>
    private enum Case
    {
        /// <summary>A layout pass with nothing invalid.</summary>
        Layout,

        /// <summary>A render of the unchanged tree.</summary>
        Render,

        /// <summary>The frame of the application loop.</summary>
        Frame,

        /// <summary>A frame after a hover change.</summary>
        Hover,
    }

    /// <summary>A layout pass of the unchanged scene allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALayoutPassWithNothingInvalidAllocatesNothing() => await Assert.That(await Measure(Case.Layout)).IsEqualTo(0);

    /// <summary>A render of the unchanged scene allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARenderOfTheUnchangedTreeAllocatesNothing() => await Assert.That(await Measure(Case.Render)).IsEqualTo(0);

    /// <summary>The frame the application loop runs for the unchanged scene allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheApplicationFrameOfTheUnchangedSceneAllocatesNothing() => await Assert.That(await Measure(Case.Frame)).IsEqualTo(0);

    /// <summary>A frame after the pointer moves between two buttons stays within its budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFrameAfterAHoverChangeStaysWithinItsBudget() => await Assert.That(await Measure(Case.Hover)).IsLessThanOrEqualTo(HoverFrameBound);

    /// <summary>The scene draws its controls, the focused text box has the focus, and a hover change moves the mouse over the other button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSceneDrawsItsControlsAndFollowsThePointer()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            using var scene = new SteadyFrameScene(1);
            _ = scene.Hover(true);
            var overSecond = (scene.First.IsMouseOver, scene.Second.IsMouseOver);
            _ = scene.Hover(false);
            var overFirst = (scene.First.IsMouseOver, scene.Second.IsMouseOver);
            var painted = 0;
            for (var y = 0; y < SteadyFrameScene.Height; y++)
            {
                for (var x = 0; x < SteadyFrameScene.Width; x++)
                {
                    painted += scene.Bitmap.GetPixel(x, y) == SKColors.White ? 0 : 1;
                }
            }

            await Assert.That(scene.FocusedBox.IsKeyboardFocused).IsTrue();
            await Assert.That(scene.UnfocusedBox.IsKeyboardFocused).IsFalse();
            await Assert.That(overSecond).IsEqualTo((false, true));
            await Assert.That(overFirst).IsEqualTo((true, false));
            await Assert.That(painted).IsGreaterThan(SteadyFrameScene.Width * SteadyFrameScene.Height / PaintedFractionDivisor);
        }
        finally
        {
            _ = Keyboard.Focus(null);
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Measures the smallest allocation of one operation of the scene over interleaved rounds of every case.</summary>
    /// <param name="measured">The case to report.</param>
    /// <returns>The smallest allocation of one operation, in bytes.</returns>
    private static async Task<double> Measure(Case measured)
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            using var scene = new SteadyFrameScene(WarmUp);
            var smallest = new double[Enum.GetValues<Case>().Length];
            Array.Fill(smallest, double.MaxValue);
            for (var round = 0; round < Rounds; round++)
            {
                for (var index = 0; index < smallest.Length; index++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    for (var operation = 0; operation < Operations; operation++)
                    {
                        _ = Run(scene, (Case)index);
                    }

                    smallest[index] = Math.Min(smallest[index], (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Operations);
                }
            }

            for (var index = 0; index < smallest.Length; index++)
            {
                await TestContext.Current!.OutputWriter.WriteLineAsync($"{(Case)index}: {smallest[index]:F1} bytes per operation");
            }

            return smallest[(int)measured];
        }
        finally
        {
            _ = Keyboard.Focus(null);
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Runs one operation of the scene.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="operation">The operation.</param>
    /// <returns>The width of the root.</returns>
    private static double Run(SteadyFrameScene scene, Case operation) => operation switch
    {
        Case.Layout => scene.LayOut(),
        Case.Render => scene.Render(),
        Case.Frame => scene.Frame(),
        _ => scene.ToggleHover(),
    };
}
