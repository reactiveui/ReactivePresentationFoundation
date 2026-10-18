// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Threading;

namespace RetainedDrawingParitySample;

/// <summary>Runs deterministic retained drawing compatibility checks.</summary>
public partial class MainWindow : Window
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    /// <summary>Runs either the baseline or requested full scenario after layout.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="e">The routed event.</param>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        var fullRequested = string.Equals(
            Environment.GetEnvironmentVariable("RPF_RETAINED_DRAWING_SCENARIO"),
            "full",
            StringComparison.OrdinalIgnoreCase) ||
            Environment.GetCommandLineArgs().Contains("--full", StringComparer.OrdinalIgnoreCase);
        if (fullRequested)
        {
            _ = Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, (Action)RunFullScenario);
            return;
        }

        ResetScene();
    }

    /// <summary>Restores and validates the baseline scene.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnReset(object sender, RoutedEventArgs e) => ResetScene();

    /// <summary>Mutates and validates live retained paint.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnMutatePaint(object sender, RoutedEventArgs e)
    {
        Scene.MutateLivePaint();
        Report("Live retained brush mutation", Scene.VerifyLivePaint());
    }

    /// <summary>Replaces and validates the front drawing command list.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnReplaceFront(object sender, RoutedEventArgs e)
    {
        Scene.ReplaceFrontDrawing();
        Report("Retained command-list replacement", Scene.VerifyReplacement());
    }

    /// <summary>Clears and validates the front drawing command list.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnClearFront(object sender, RoutedEventArgs e)
    {
        Scene.ClearFrontDrawing();
        Report("Empty retained publication", Scene.VerifyClear());
    }

    /// <summary>Runs the complete deterministic scenario.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnRunFullScenario(object sender, RoutedEventArgs e) => RunFullScenario();

    /// <summary>Restores and checks the baseline scene.</summary>
    private void ResetScene()
    {
        Scene.ResetScene();
        GradientCard.ResetGradient();
        Report("Baseline retained bounds, ancestry, clip, hit order, and shared gradient", Scene.VerifyBaseline() && GradientCard.VerifyBaseline());
    }

    /// <summary>Runs every mutation and leaves a visually distinctive verified final scene.</summary>
    private void RunFullScenario()
    {
        Scene.ResetScene();
        var baseline = Scene.VerifyBaseline();
        Scene.MutateLivePaint();
        var livePaint = Scene.VerifyLivePaint();
        Scene.ReplaceFrontDrawing();
        var replaced = Scene.VerifyReplacement();
        Scene.ClearFrontDrawing();
        var cleared = Scene.VerifyClear();
        Scene.ResetScene();
        Scene.MutateLivePaint();
        var restored = Scene.VerifyLivePaint();
        GradientCard.ResetGradient();
        var gradientBaseline = GradientCard.VerifyBaseline();
        GradientCard.MutateGradient();
        var gradientMutation = GradientCard.VerifyMutation();
        GradientCard.UseRepeatSpread();
        var gradientRepeat = GradientCard.VerifySpread(System.Windows.Media.GradientSpreadMethod.Repeat);
        GradientCard.UseAbsoluteMapping();
        var gradientAbsolute = GradientCard.VerifyAbsoluteMapping();
        GradientCard.UseScRgbInterpolation();
        var gradientScRgb = GradientCard.VerifyScRgbInterpolation();
        GradientCard.UseReflectSpread();
        var gradientReflect = GradientCard.VerifySpread(System.Windows.Media.GradientSpreadMethod.Reflect);
        GradientCard.UseBoundaryStressGradient();
        var gradientBoundaryStress = GradientCard.VerifyBoundaryStressGradient();
        var gradientFrozenClone = GradientCard.VerifyCloneAndFreeze();
        var gradientAnimationClock = GradientCard.UseAnimationClock() && GradientCard.VerifyAnimationClock();
        var gradientDynamicResource = GradientCard.UseDynamicResourceGradient() && GradientCard.VerifyDynamicResourceGradient();
        var passed = Array.TrueForAll(
        [
            baseline, livePaint, replaced, cleared, restored,
            gradientBaseline, gradientMutation, gradientRepeat, gradientAbsolute,
            gradientScRgb, gradientReflect, gradientBoundaryStress, gradientFrozenClone, gradientAnimationClock, gradientDynamicResource,
        ],
        static value => value);
        Status.Text = $"Full retained drawing and linear-gradient scenario: {(passed ? "PASS" : "FAIL")}";
        Receipt.Text = string.Join(
            " | ",
            string.Create(CultureInfo.InvariantCulture, $"baseline={baseline}"),
            string.Create(CultureInfo.InvariantCulture, $"live-paint={livePaint}"),
            string.Create(CultureInfo.InvariantCulture, $"replaced={replaced}"),
            string.Create(CultureInfo.InvariantCulture, $"cleared={cleared}"),
            string.Create(CultureInfo.InvariantCulture, $"restored={restored}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-baseline={gradientBaseline}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-mutation={gradientMutation}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-repeat={gradientRepeat}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-absolute={gradientAbsolute}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-scRGB={gradientScRgb}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-reflect={gradientReflect}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-boundary-stress={gradientBoundaryStress}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-frozen-clone={gradientFrozenClone}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-animation-clock={gradientAnimationClock}"),
            string.Create(CultureInfo.InvariantCulture, $"gradient-dynamic-resource={gradientDynamicResource}"),
            GradientCard.Receipt);
    }

    /// <summary>Displays one scenario result and current paint state.</summary>
    /// <param name="scenario">The scenario label.</param>
    /// <param name="passed">Whether validation succeeded.</param>
    private void Report(string scenario, bool passed)
    {
        Status.Text = $"{scenario}: {(passed ? "PASS" : "FAIL")}";
        Receipt.Text = string.Create(
            CultureInfo.InvariantCulture,
            $"verified={passed}; front-color={Scene.FrontColor}; front-opacity={Scene.FrontOpacity:F2}");
    }
}
