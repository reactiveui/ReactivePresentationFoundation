// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks standalone validity against native WPF without assuming an ancestor layout queue.</summary>
[NotInParallel]
public sealed partial class UIElementStandaloneInvalidationTests
{
    /// <summary>The changed explicit dimension.</summary>
    private const double ChangedDimension = 20;

    /// <summary>The changed uniform margin.</summary>
    private const double ChangedMargin = 2;

    /// <summary>The composition-only opacity.</summary>
    private const double ChangedOpacity = 0.5;

    /// <summary>The stable explicit layout input.</summary>
    private static readonly Size Constraint = new(100, 80);

    /// <summary>The stable explicit arrangement input.</summary>
    private static readonly Rect Slot = new(0, 0, 100, 80);

    /// <summary>The native changes applied independently after completed layout.</summary>
    private static readonly Dictionary<string, Action<Leaf>> Changes = new(StringComparer.Ordinal)
    {
        ["measure"] = static element => element.InvalidateMeasure(),
        ["arrange"] = static element => element.InvalidateArrange(),
        ["visual"] = static element => element.InvalidateVisual(),
        ["width"] = static element => element.Width = ChangedDimension,
        ["height"] = static element => element.Height = ChangedDimension,
        ["margin"] = static element => element.Margin = new(ChangedMargin),
        ["alignment"] = static element => element.HorizontalAlignment = HorizontalAlignment.Left,
        ["measure-dp"] = static element => element.SetValue(Leaf.MeasureProperty, 1),
        ["arrange-dp"] = static element => element.SetValue(Leaf.ArrangeProperty, 1),
        ["render-dp"] = static element => element.SetValue(Leaf.RenderProperty, 1),
        ["none-dp"] = static element => element.SetValue(Leaf.NoneProperty, 1),
        ["opacity"] = static element => element.Opacity = ChangedOpacity,
        ["hidden"] = static element => element.Visibility = Visibility.Hidden,
    };

    /// <summary>Checks direct and metadata invalidation independently of inherited scheduling.</summary>
    /// <param name="action">The accepted change after successful layout.</param>
    /// <param name="changed">The native validity immediately after the change.</param>
    /// <returns>The native trace assertion.</returns>
    [Test]
    [Arguments("measure", "False/True")]
    [Arguments("arrange", "True/False")]
    [Arguments("visual", "True/False")]
    [Arguments("width", "False/True")]
    [Arguments("height", "False/True")]
    [Arguments("margin", "False/True")]
    [Arguments("alignment", "True/False")]
    [Arguments("measure-dp", "False/True")]
    [Arguments("arrange-dp", "True/False")]
    [Arguments("render-dp", "True/False")]
    [Arguments("none-dp", "True/True")]
    [Arguments("opacity", "True/True")]
    [Arguments("hidden", "True/True")]
    public async Task AcceptedChangesMatchNativeValidity(string action, string changed)
    {
        var actual = await RunOnThread(() =>
        {
            var element = new Leaf();
            var trace = new List<string> { Flags(element) };
            element.Measure(Constraint);
            element.Arrange(Slot);
            trace.Add(Flags(element));
            Change(element, action);
            trace.Add(Flags(element));
            element.Measure(Constraint);
            trace.Add(Flags(element));
            element.Arrange(Slot);
            trace.Add(Flags(element));
            return string.Join(";", trace);
        });
        var measured = changed.StartsWith("False", StringComparison.Ordinal) ? "True/False" : changed;
        await Assert.That(actual).IsEqualTo($"True/True;True/True;{changed};{measured};True/True");
    }

    /// <summary>Checks ignored same-phase requests and independent measurement requests during arrangement.</summary>
    /// <param name="phase">The callback receiving an invalidation.</param>
    /// <param name="action">The explicit invalidation requested inside the callback.</param>
    /// <param name="expected">The native callback and completed-pass flag sequence.</param>
    /// <returns>The native trace assertion.</returns>
    [Test]
    [Arguments("measure", "measure", "True/True;True/False;True/False;True/False;True/True")]
    [Arguments("measure", "arrange", "True/True;True/False;True/False;True/False;True/True")]
    [Arguments("measure", "visual", "True/True;True/False;True/False;True/False;True/True")]
    [Arguments("arrange", "measure", "True/True;True/False;True/False;False/False;False/True")]
    [Arguments("arrange", "arrange", "True/True;True/False;True/False;True/False;True/True")]
    [Arguments("arrange", "visual", "True/True;True/False;True/False;True/False;True/True")]
    public async Task CallbackInvalidationMatchesNativeValidity(string phase, string action, string expected)
    {
        var actual = await RunOnThread(() =>
        {
            var element = new Leaf();
            var trace = new List<string> { Flags(element) };
            void Callback()
            {
                trace.Add(Flags(element));
                Change(element, action);
                trace.Add(Flags(element));
            }

            if (phase == "measure")
            {
                element.Measuring = Callback;
            }
            else
            {
                element.Arranging = Callback;
            }

            element.Measure(Constraint);
            trace.Add(Flags(element));
            element.Arrange(Slot);
            trace.Add(Flags(element));
            return string.Join(";", trace);
        });
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Checks clean initial flags do not skip the first zero-size layout operation.</summary>
    /// <returns>The native callback-count assertion.</returns>
    [Test]
    public async Task InitiallyCleanFlagsStillRequireFirstZeroSizePass()
    {
        var actual = await RunOnThread(static () =>
        {
            var element = new Leaf();
            var initial = Flags(element);
            element.Measure(default);
            element.Arrange(default);
            element.Measure(default);
            element.Arrange(default);
            return $"{initial};{Flags(element)};{element.MeasureCount}/{element.ArrangeCount}";
        });
        await Assert.That(actual).IsEqualTo("True/True;True/True;1/1");
    }

    /// <summary>Checks metadata consumers whose painting and structural updates have different native layout effects.</summary>
    /// <returns>The complete native consumer validity trace.</returns>
    [Test]
    public async Task ConsumerInvalidationMatchesNativeValidity()
    {
        var actual = await RunOnThread(static () =>
        {
            var trace = new List<string>();
            void Observe(string name, FrameworkElement target, Action change)
            {
                target.Measure(Constraint);
                target.Arrange(Slot);
                change();
                trace.Add($"{name}:{Flags(target)}");
            }

            var text = new TextBlock();
            Observe("text-foreground", text, () => text.Foreground = Brushes.Red);
            var control = new Control();
            Observe("control-foreground", control, () => control.Foreground = Brushes.Red);
            Observe("control-alignment", control, () => control.HorizontalContentAlignment = HorizontalAlignment.Right);
            var splitter = new GridSplitter();
            Observe("splitter-background", splitter, () => splitter.Background = Brushes.Red);
            var owner = new Decorator { Child = new() };
            Observe("decorator-remove", owner, () => owner.Child = null);
            var border = new Border();
            var panel = new Grid();
            _ = panel.Children.Add(border);
            Observe("zindex", panel, () => Panel.SetZIndex(border, 1));
            trace.Add($"zindex-child:{Flags(border)}");
            border = new();
            Observe("border-padding", border, () => border.Padding = new(1));
            text = new();
            Observe("text-padding", text, () => text.Padding = new(1));
            return string.Join(";", trace);
        });
        const string expected = "text-foreground:True/False;control-foreground:True/False;control-alignment:True/True;" +
            "splitter-background:True/True;decorator-remove:False/True;zindex:True/True;zindex-child:True/True;" +
            "border-padding:False/False;text-padding:False/True";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Checks the public invalidator is declared on the native layout element type.</summary>
    /// <returns>The API ownership assertion.</returns>
    [Test]
    public async Task PublicVisualInvalidatorIsDeclaredOnUIElement()
    {
        var method = typeof(UIElement).GetMethod(nameof(UIElement.InvalidateVisual));
        await Assert.That(method?.DeclaringType).IsEqualTo(typeof(UIElement));
    }

    /// <summary>Captures native layout validity in a culture-independent form.</summary>
    /// <param name="element">The standalone element.</param>
    /// <returns>The measure and arrange validity.</returns>
    private static string Flags(UIElement element) => $"{element.IsMeasureValid}/{element.IsArrangeValid}";

    /// <summary>Applies one direct or metadata-controlled invalidation.</summary>
    /// <param name="element">The already arranged standalone element.</param>
    /// <param name="action">The requested change.</param>
    private static void Change(Leaf element, string action) => Changes[action](element);

    /// <summary>Runs native-compatible elements on an independent STA.</summary>
    /// <param name="action">The observation to run.</param>
    /// <returns>The result or original callback exception.</returns>
    private static async Task<string> RunOnThread(Func<string> action)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return await completion.Task;
    }

    /// <summary>Provides predictable font-independent layout and explicit metadata flags.</summary>
    private sealed class Leaf : FrameworkElement
    {
        /// <summary>The measurement-only metadata property.</summary>
        public static readonly DependencyProperty MeasureProperty = DependencyProperty.Register(
            "MeasureValue",
            typeof(int),
            typeof(Leaf),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>The arrangement-only metadata property.</summary>
        public static readonly DependencyProperty ArrangeProperty = DependencyProperty.Register(
            "ArrangeValue",
            typeof(int),
            typeof(Leaf),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsArrange));

        /// <summary>The rendering metadata property.</summary>
        public static readonly DependencyProperty RenderProperty = DependencyProperty.Register(
            "RenderValue",
            typeof(int),
            typeof(Leaf),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>The explicitly layout-neutral metadata property.</summary>
        public static readonly DependencyProperty NoneProperty = DependencyProperty.Register(
            "NoneValue",
            typeof(int),
            typeof(Leaf),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.None));

        /// <summary>Gets the completed measurement callback count.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets the completed arrangement callback count.</summary>
        public int ArrangeCount { get; private set; }

        /// <summary>Gets or sets the one-shot measurement callback.</summary>
        public Action? Measuring { get; set; }

        /// <summary>Gets or sets the one-shot arrangement callback.</summary>
        public Action? Arranging { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            MeasureCount++;
            var callback = Measuring;
            Measuring = null;
            callback?.Invoke();
            return default;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            ArrangeCount++;
            var callback = Arranging;
            Arranging = null;
            callback?.Invoke();
            return finalSize;
        }
    }
}
