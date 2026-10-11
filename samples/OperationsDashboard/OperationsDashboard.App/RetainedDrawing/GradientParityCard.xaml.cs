// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RetainedDrawingParitySample;

/// <summary>Exercises one shared mutable gradient through control and retained rendering paths.</summary>
public partial class GradientParityCard : UserControl
{
    /// <summary>The baseline middle-stop offset.</summary>
    private const double BaselineMiddleOffset = 0.48;

    /// <summary>The mutated middle-stop offset.</summary>
    private const double MutatedMiddleOffset = 0.68;

    /// <summary>The mutated brush opacity.</summary>
    private const double MutatedOpacity = 0.86;

    /// <summary>The tolerance used for exact assigned scalar state.</summary>
    private const double ScalarTolerance = 0.0001;

    /// <summary>The resource key consumed by the nested DynamicResource stop.</summary>
    private const string DynamicAccentKey = "DynamicAccentColor";

    /// <summary>The resource key for the expression-bearing brush template.</summary>
    private const string DynamicBrushKey = "DynamicGradientBrush";

    /// <summary>The short repeated-axis endpoint.</summary>
    private static readonly Point SpreadEndPoint = new(0.34, 0.72);

    /// <summary>The absolute endpoint used to verify device-independent coordinate mapping.</summary>
    private static readonly Point AbsoluteEndPoint = new(360, 100);

    /// <summary>The inset axis start used to expose padded boundary colors.</summary>
    private static readonly Point BoundaryStartPoint = new(60, 0);

    /// <summary>The inset axis end used to expose an exact duplicate-stop transition.</summary>
    private static readonly Point BoundaryEndPoint = new(300, 0);

    /// <summary>The baseline first color.</summary>
    private static readonly Color BaselineStart = Color.FromRgb(0x06, 0xB6, 0xD4);

    /// <summary>The baseline middle color.</summary>
    private static readonly Color BaselineMiddle = Color.FromRgb(0x8B, 0x5C, 0xF6);

    /// <summary>The baseline final color.</summary>
    private static readonly Color BaselineEnd = Color.FromRgb(0xF5, 0x9E, 0x0B);

    /// <summary>The live-mutated middle color.</summary>
    private static readonly Color MutatedMiddle = Color.FromRgb(0xEC, 0x48, 0x99);

    /// <summary>The initial nested DynamicResource color.</summary>
    private static readonly Color DynamicAccentInitial = Color.FromRgb(0x0E, 0xA5, 0xE9);

    /// <summary>The live replacement nested DynamicResource color.</summary>
    private static readonly Color DynamicAccentUpdated = Color.FromRgb(0x22, 0xC5, 0x5E);

    /// <summary>The independent clone-owner DynamicResource color.</summary>
    private static readonly Color DynamicCloneAccent = Color.FromRgb(0xF9, 0x73, 0x16);

    /// <summary>The shared brush graph.</summary>
    private LinearGradientBrush _brush = null!;

    /// <summary>Remembers the complete DynamicResource clone and replacement proof.</summary>
    private bool _dynamicResourcePassed;

    /// <summary>Initializes a new instance of the <see cref="GradientParityCard"/> class.</summary>
    public GradientParityCard()
    {
        InitializeComponent();
        ResetGradient();
    }

    /// <summary>Gets the current compatibility receipt.</summary>
    public string Receipt { get; private set; } = string.Empty;

    /// <summary>Restores the baseline shared gradient graph.</summary>
    public void ResetGradient()
    {
        StopAnimationClock();
        _animationClockPassed = false;
        _animationClockDetails = NotRun;
        _dynamicResourcePassed = false;
        _brush = new()
        {
            StartPoint = new(0, 0),
            EndPoint = new(1, 0),
            MappingMode = BrushMappingMode.RelativeToBoundingBox,
            SpreadMethod = GradientSpreadMethod.Pad,
            ColorInterpolationMode = ColorInterpolationMode.SRgbLinearInterpolation,
        };
        _brush.GradientStops.Add(new(BaselineStart, 0));
        _brush.GradientStops.Add(new(BaselineMiddle, BaselineMiddleOffset));
        _brush.GradientStops.Add(new(BaselineEnd, 1));
        ControlSwatch.Background = _brush;
        RetainedSwatch.SetBrush(_brush);
        Report("Baseline shared relative gradient", VerifyBaseline());
    }

    /// <summary>Mutates nested stops and brush properties without reopening retained commands.</summary>
    public void MutateGradient()
    {
        _brush.GradientStops[1].Color = MutatedMiddle;
        _brush.GradientStops[1].Offset = MutatedMiddleOffset;
        _brush.EndPoint = new(1, 1);
        _brush.Opacity = MutatedOpacity;
        Report("Live nested-stop, axis, and opacity mutation", VerifyMutation());
    }

    /// <summary>Selects a short reflected relative gradient axis.</summary>
    public void UseReflectSpread()
    {
        _brush.MappingMode = BrushMappingMode.RelativeToBoundingBox;
        _brush.EndPoint = SpreadEndPoint;
        _brush.SpreadMethod = GradientSpreadMethod.Reflect;
        Report("Relative reflected spread", VerifySpread(GradientSpreadMethod.Reflect));
    }

    /// <summary>Selects a short repeated relative gradient axis.</summary>
    public void UseRepeatSpread()
    {
        _brush.MappingMode = BrushMappingMode.RelativeToBoundingBox;
        _brush.EndPoint = SpreadEndPoint;
        _brush.SpreadMethod = GradientSpreadMethod.Repeat;
        Report("Relative repeated spread", VerifySpread(GradientSpreadMethod.Repeat));
    }

    /// <summary>Selects absolute device-independent coordinates across both equal-sized render paths.</summary>
    public void UseAbsoluteMapping()
    {
        _brush.MappingMode = BrushMappingMode.Absolute;
        _brush.StartPoint = new(0, 0);
        _brush.EndPoint = AbsoluteEndPoint;
        _brush.SpreadMethod = GradientSpreadMethod.Pad;
        Report("Absolute coordinate mapping", VerifyAbsoluteMapping());
    }

    /// <summary>Selects linear-light scRGB interpolation for the shared render graph.</summary>
    public void UseScRgbInterpolation()
    {
        _brush.ColorInterpolationMode = ColorInterpolationMode.ScRgbLinearInterpolation;
        Report("Linear-light scRGB interpolation", VerifyScRgbInterpolation());
    }

    /// <summary>Selects WPF's clipped out-of-range interpolation and duplicate-end hard transition.</summary>
    public void UseBoundaryStressGradient()
    {
        _brush.MappingMode = BrushMappingMode.Absolute;
        _brush.StartPoint = BoundaryStartPoint;
        _brush.EndPoint = BoundaryEndPoint;
        _brush.SpreadMethod = GradientSpreadMethod.Pad;
        _brush.ColorInterpolationMode = ColorInterpolationMode.SRgbLinearInterpolation;
        _brush.Opacity = 1;
        _brush.GradientStops.Clear();
        _brush.GradientStops.Add(new(Colors.Red, -1));
        _brush.GradientStops.Add(new(Colors.Lime, 1));
        _brush.GradientStops.Add(new(Colors.Blue, 1));
        Report("Out-of-range clipping and duplicate-end transition", VerifyBoundaryStressGradient());
    }

    /// <summary>Exercises nested DynamicResource inheritance, replacement, clone, snapshot, and freeze behavior.</summary>
    /// <returns>Whether the complete WPF-compatible resource scenario passed.</returns>
    public bool UseDynamicResourceGradient()
    {
        StopAnimationClock();
        Resources[DynamicAccentKey] = DynamicAccentInitial;
        var template = (LinearGradientBrush)Resources[DynamicBrushKey];
        _brush = template.Clone();
        ControlSwatch.Background = _brush;
        RetainedSwatch.SetBrush(_brush);

        var initialResolved = _brush.GradientStops[0].Color == DynamicAccentInitial;
        var expressionClone = _brush.Clone();
        var currentClone = _brush.CloneCurrentValue();
        var cloneDetached = expressionClone.GradientStops[0].Color == Colors.Transparent && !expressionClone.CanFreeze;
        var currentSnapshot = currentClone.GradientStops[0].Color == DynamicAccentInitial && currentClone.CanFreeze;
        currentClone.Freeze();
        currentSnapshot &= currentClone.IsFrozen && currentClone.GradientStops[0].IsFrozen;

        var cloneOwner = new Border();
        cloneOwner.Resources[DynamicAccentKey] = DynamicCloneAccent;
        cloneOwner.Background = expressionClone;
        var cloneResolved = expressionClone.GradientStops[0].Color == DynamicCloneAccent;

        Resources[DynamicAccentKey] = DynamicAccentUpdated;
        var replacementResolved = _brush.GradientStops[0].Color == DynamicAccentUpdated;
        var cloneIndependent = expressionClone.GradientStops[0].Color == DynamicCloneAccent;
        _dynamicResourcePassed = initialResolved && cloneDetached && currentSnapshot && cloneResolved &&
            replacementResolved && cloneIndependent && !_brush.CanFreeze;
        Report("Nested DynamicResource inheritance and expression cloning", _dynamicResourcePassed);
        GC.KeepAlive(cloneOwner);
        return _dynamicResourcePassed;
    }

    /// <summary>Creates, mutates, and deeply freezes an independent graph copy.</summary>
    /// <returns>Whether clone and freeze semantics are intact.</returns>
    public bool VerifyCloneAndFreeze()
    {
        var clone = _brush.Clone();
        var independent = !ReferenceEquals(clone.GradientStops, _brush.GradientStops) &&
            !ReferenceEquals(clone.GradientStops[1], _brush.GradientStops[1]);
        var sourceColor = _brush.GradientStops[1].Color;
        clone.GradientStops[1].Color = Colors.White;
        independent &= _brush.GradientStops[1].Color == sourceColor;
        clone.Freeze();
        var passed = independent && clone.IsFrozen && clone.GradientStops.IsFrozen && clone.GradientStops[1].IsFrozen;
        Report("Independent clone and deep freeze", passed);
        return passed;
    }

    /// <summary>Verifies baseline mapping, stops, and shared paint identity.</summary>
    /// <returns>Whether the baseline graph is correct.</returns>
    public bool VerifyBaseline() => VerifySharedIdentity() &&
        _brush.MappingMode == BrushMappingMode.RelativeToBoundingBox &&
        _brush.SpreadMethod == GradientSpreadMethod.Pad &&
        _brush.ColorInterpolationMode == ColorInterpolationMode.SRgbLinearInterpolation &&
        _brush.StartPoint == new Point(0, 0) &&
        _brush.EndPoint == new Point(1, 0) &&
        _brush.GradientStops.Count == 3 &&
        _brush.GradientStops[1].Color == BaselineMiddle &&
        Close(_brush.GradientStops[1].Offset, BaselineMiddleOffset);

    /// <summary>Verifies current nested graph values after live mutation.</summary>
    /// <returns>Whether the mutation is visible to both retained owners.</returns>
    public bool VerifyMutation() => VerifySharedIdentity() &&
        _brush.GradientStops[1].Color == MutatedMiddle &&
        Close(_brush.GradientStops[1].Offset, MutatedMiddleOffset) &&
        _brush.EndPoint == new Point(1, 1) &&
        Close(_brush.Opacity, MutatedOpacity);

    /// <summary>Verifies the selected spread method and short relative axis.</summary>
    /// <param name="spreadMethod">The expected spread method.</param>
    /// <returns>Whether spread state and paint sharing remain intact.</returns>
    public bool VerifySpread(GradientSpreadMethod spreadMethod) => VerifySharedIdentity() &&
        _brush.MappingMode == BrushMappingMode.RelativeToBoundingBox &&
        _brush.EndPoint == SpreadEndPoint &&
        _brush.SpreadMethod == spreadMethod;

    /// <summary>Verifies absolute mapping and its deterministic endpoint.</summary>
    /// <returns>Whether absolute mapping remains shared by both paths.</returns>
    public bool VerifyAbsoluteMapping() => VerifySharedIdentity() &&
        _brush.MappingMode == BrushMappingMode.Absolute &&
        _brush.StartPoint == new Point(0, 0) &&
        _brush.EndPoint == AbsoluteEndPoint &&
        _brush.SpreadMethod == GradientSpreadMethod.Pad;

    /// <summary>Verifies linear-light interpolation remains shared by both paths.</summary>
    /// <returns>Whether scRGB interpolation is selected.</returns>
    public bool VerifyScRgbInterpolation() => VerifySharedIdentity() &&
        _brush.ColorInterpolationMode == ColorInterpolationMode.ScRgbLinearInterpolation;

    /// <summary>Verifies the advanced clipping and equal-offset stop graph.</summary>
    /// <returns>Whether WPF boundary semantics remain shared by both paint paths.</returns>
    public bool VerifyBoundaryStressGradient() => VerifySharedIdentity() &&
        VerifyBoundaryBrushState() &&
        VerifyBoundaryStops();

    /// <summary>Verifies the final live DynamicResource state shared by both paint paths.</summary>
    /// <returns>Whether the nested resource scenario remains intact.</returns>
    public bool VerifyDynamicResourceGradient() => _dynamicResourcePassed &&
        VerifySharedIdentity() &&
        _brush.GradientStops.Count == 3 &&
        _brush.GradientStops[0].Color == DynamicAccentUpdated &&
        !_brush.CanFreeze;

    /// <summary>Compares finite scalar values using the sample's deterministic tolerance.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether the values are close.</returns>
    private static bool Close(double left, double right) => Math.Abs(left - right) < ScalarTolerance;

    /// <summary>Verifies the advanced boundary brush configuration.</summary>
    /// <returns>Whether the boundary mapping and interpolation state is exact.</returns>
    private bool VerifyBoundaryBrushState() =>
        _brush.MappingMode == BrushMappingMode.Absolute &&
        _brush.StartPoint == BoundaryStartPoint &&
        _brush.EndPoint == BoundaryEndPoint &&
        _brush.SpreadMethod == GradientSpreadMethod.Pad &&
        _brush.ColorInterpolationMode == ColorInterpolationMode.SRgbLinearInterpolation &&
        Close(_brush.Opacity, 1);

    /// <summary>Verifies the clipped and duplicate-boundary stop graph.</summary>
    /// <returns>Whether the boundary stops retain exact WPF-compatible state.</returns>
    private bool VerifyBoundaryStops() => _brush.GradientStops.Count == 3 &&
        _brush.GradientStops[0].Color == Colors.Red &&
        Close(_brush.GradientStops[0].Offset, -1) &&
        _brush.GradientStops[1].Color == Colors.Lime &&
        Close(_brush.GradientStops[1].Offset, 1) &&
        _brush.GradientStops[2].Color == Colors.Blue &&
        Close(_brush.GradientStops[2].Offset, 1);

    /// <summary>Resets the gradient from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnReset(object sender, RoutedEventArgs e) => ResetGradient();

    /// <summary>Mutates the gradient from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnMutate(object sender, RoutedEventArgs e) => MutateGradient();

    /// <summary>Selects reflected spread from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnReflect(object sender, RoutedEventArgs e) => UseReflectSpread();

    /// <summary>Selects repeated spread from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnRepeat(object sender, RoutedEventArgs e) => UseRepeatSpread();

    /// <summary>Selects absolute mapping from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnAbsolute(object sender, RoutedEventArgs e) => UseAbsoluteMapping();

    /// <summary>Selects scRGB interpolation from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnScRgb(object sender, RoutedEventArgs e) => UseScRgbInterpolation();

    /// <summary>Selects out-of-range and duplicate-stop boundary behavior from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnBoundaryStress(object sender, RoutedEventArgs e) => UseBoundaryStressGradient();

    /// <summary>Checks clone and freeze behavior from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnVerifyClone(object sender, RoutedEventArgs e) => _ = VerifyCloneAndFreeze();

    /// <summary>Runs nested DynamicResource compatibility checks from the interactive button.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="e">The routed event.</param>
    private void OnDynamicResource(object sender, RoutedEventArgs e) => _ = UseDynamicResourceGradient();

    /// <summary>Verifies ordinary and retained owners share the exact brush identity.</summary>
    /// <returns>Whether the owner graph remains shared.</returns>
    private bool VerifySharedIdentity() =>
        ReferenceEquals(ControlSwatch.Background, _brush) &&
        RetainedSwatch.Verify(_brush);

    /// <summary>Publishes an interactive gradient receipt.</summary>
    /// <param name="scenario">The scenario label.</param>
    /// <param name="passed">Whether validation succeeded.</param>
    private void Report(string scenario, bool passed)
    {
        Receipt = string.Create(
            CultureInfo.InvariantCulture,
            $"shared={VerifySharedIdentity()}; stops={_brush.GradientStops.Count}; " +
            $"offsets={_brush.GradientStops[0].Offset:F2},{_brush.GradientStops[1].Offset:F2},{_brush.GradientStops[2].Offset:F2}; " +
            $"mapping={_brush.MappingMode}; " +
            $"spread={_brush.SpreadMethod}; interpolation={_brush.ColorInterpolationMode}; opacity={_brush.Opacity:F2}; " +
            $"dynamic-resource={VerifyDynamicResourceGradient()}; animation-clock={_animationClockPassed}; animation-details={_animationClockDetails}; " +
            $"accent={_brush.GradientStops[0].Color}; can-freeze={_brush.CanFreeze}");
        GradientStatus.Text = $"{scenario}: {(passed ? "PASS" : "FAIL")} | {Receipt}";
    }
}
