// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Builds the visual state groups, storyboards and brushes that an instance of a template owns, from their XAML notation.</summary>
internal static class ThemeStates
{
    /// <summary>The name of the state group of the common states.</summary>
    internal const string CommonStates = "CommonStates";

    /// <summary>The name of the state of a control without mouse, press or focus.</summary>
    internal const string Normal = "Normal";

    /// <summary>The name of the state of a control that the mouse is over.</summary>
    internal const string MouseOver = "MouseOver";

    /// <summary>The name of the state of a pressed button.</summary>
    internal const string Pressed = "Pressed";

    /// <summary>The name of the state of a disabled control.</summary>
    internal const string Disabled = "Disabled";

    /// <summary>Creates the markup that gives each instance of a template its own state groups, because the groups hold its current state and its running storyboards.</summary>
    /// <param name="create">The method that builds the groups of one instance.</param>
    /// <returns>The markup extension.</returns>
    internal static MarkupExtension Groups(Func<VisualStateGroup[]> create) => new StateGroupsExtension(create);

    /// <summary>Creates the markup that gives each instance of a template its own solid color brush, which a storyboard can animate.</summary>
    /// <param name="color">The color in XAML notation.</param>
    /// <returns>The markup extension.</returns>
    internal static MarkupExtension FreshBrush(string color) => new FreshBrushExtension(color);

    /// <summary>Creates the markup that gives each instance of a template its own vertical gradient brush, which a storyboard can animate.</summary>
    /// <param name="start">The start point of the gradient, such as 0.7,0.</param>
    /// <param name="end">The end point of the gradient, such as 0.7,1.</param>
    /// <param name="stops">The stops as pairs of a color and an offset, separated by semicolons.</param>
    /// <returns>The markup extension.</returns>
    internal static MarkupExtension FreshGradient(string start, string end, string stops) => new FreshGradientExtension(start, end, stops);

    /// <summary>Creates a state group.</summary>
    /// <param name="name">The name of the group.</param>
    /// <param name="generatedDuration">The generated duration of the transition between its states, such as 0:0:0.1, or null for no transition.</param>
    /// <param name="states">The states.</param>
    /// <returns>The group.</returns>
    internal static VisualStateGroup Group(string name, string? generatedDuration, params VisualState[] states)
    {
        var group = new VisualStateGroup { Name = name };
        if (generatedDuration is not null)
        {
            _ = group.Transitions.Add(Transition(null, generatedDuration));
        }

        foreach (var state in states)
        {
            _ = group.States.Add(state);
        }

        return group;
    }

    /// <summary>Creates a transition that takes a generated duration.</summary>
    /// <param name="to">The state the transition ends in, or null for any state.</param>
    /// <param name="generatedDuration">The duration in XAML notation, such as 0:0:0.1.</param>
    /// <returns>The transition.</returns>
    internal static VisualTransition Transition(string? to, string generatedDuration) =>
        new() { To = to, GeneratedDuration = new(TimeSpan.Parse(generatedDuration, CultureInfo.InvariantCulture)) };

    /// <summary>Creates a state whose storyboard holds animations.</summary>
    /// <param name="name">The name of the state.</param>
    /// <param name="animations">The animations, or none for a state without a storyboard.</param>
    /// <returns>The state.</returns>
    internal static VisualState State(string name, params Timeline[] animations)
    {
        var state = new VisualState { Name = name };
        if (animations.Length == 0)
        {
            return state;
        }

        var storyboard = new Storyboard();
        foreach (var animation in animations)
        {
            storyboard.Children.Add(animation);
        }

        state.Storyboard = storyboard;
        return state;
    }

    /// <summary>Creates an animation that sets a double property of a named element at once.</summary>
    /// <param name="target">The name of the element.</param>
    /// <param name="property">The property.</param>
    /// <param name="to">The value.</param>
    /// <returns>The animation.</returns>
    internal static DoubleAnimation DoubleTo(string target, DependencyProperty property, double to) => DoubleTo(target, new PropertyPath(property), to);

    /// <summary>Creates an animation that sets a double property that a named element reaches through a path at once.</summary>
    /// <param name="target">The name of the element.</param>
    /// <param name="path">The property path.</param>
    /// <param name="to">The value.</param>
    /// <returns>The animation.</returns>
    internal static DoubleAnimation DoubleTo(string target, PropertyPath path, double to)
    {
        var animation = new DoubleAnimation { To = to, Duration = new(TimeSpan.Zero) };
        Storyboard.SetTargetName(animation, target);
        Storyboard.SetTargetProperty(animation, path);
        return animation;
    }

    /// <summary>Creates an animation that sets a color that a named element reaches through a path at once.</summary>
    /// <param name="target">The name of the element.</param>
    /// <param name="path">The property path.</param>
    /// <param name="color">The color in XAML notation.</param>
    /// <returns>The animation.</returns>
    internal static ColorAnimation ColorTo(string target, PropertyPath path, string color)
    {
        var animation = new ColorAnimation { To = (Color)ColorConverter.ConvertFromString(color)!, Duration = new(TimeSpan.Zero) };
        Storyboard.SetTargetName(animation, target);
        Storyboard.SetTargetProperty(animation, path);
        return animation;
    }

    /// <summary>Creates an animation that sets the foreground color of a named presenter, the color of the brush that its text foreground holds.</summary>
    /// <param name="target">The name of the presenter.</param>
    /// <param name="color">The color in XAML notation.</param>
    /// <returns>The animation.</returns>
    internal static ColorAnimation TextColor(string target, string color) =>
        ColorTo(target, new("(0).(1)", TextElement.ForegroundProperty, SolidColorBrush.ColorProperty), color);

    /// <summary>Creates an animation that sets the color of the fill of a named shape at once.</summary>
    /// <param name="target">The name of the shape.</param>
    /// <param name="color">The color in XAML notation.</param>
    /// <returns>The animation.</returns>
    internal static ColorAnimation FillColor(string target, string color) =>
        ColorTo(target, new("(0).(1)", Shape.FillProperty, SolidColorBrush.ColorProperty), color);

    /// <summary>Creates an animation that sets the visibility of a named element at once.</summary>
    /// <param name="target">The name of the element.</param>
    /// <param name="visibility">The visibility.</param>
    /// <returns>The animation.</returns>
    internal static ObjectAnimationUsingKeyFrames VisibilityTo(string target, Visibility visibility)
    {
        var animation = new ObjectAnimationUsingKeyFrames { Duration = new(TimeSpan.Zero) };
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame(visibility, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        Storyboard.SetTargetName(animation, target);
        Storyboard.SetTargetProperty(animation, new(UIElement.VisibilityProperty));
        return animation;
    }

    /// <summary>Creates the state groups of one instance of a template.</summary>
    private sealed class StateGroupsExtension : MarkupExtension
    {
        /// <summary>The method that builds the groups.</summary>
        private readonly Func<VisualStateGroup[]> _create;

        /// <summary>Initializes a new instance of the <see cref="StateGroupsExtension"/> class.</summary>
        /// <param name="create">The method that builds the groups.</param>
        public StateGroupsExtension(Func<VisualStateGroup[]> create) => _create = create;

        /// <summary>Creates the groups.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>A collection of the groups.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => new ObservableCollection<VisualStateGroup>(_create());
    }

    /// <summary>Creates a gradient brush of one instance of a template.</summary>
    /// <param name="start">The start point of the gradient.</param>
    /// <param name="end">The end point of the gradient.</param>
    /// <param name="stops">The stops of the gradient.</param>
    private sealed class FreshGradientExtension(string start, string end, string stops) : MarkupExtension
    {
        /// <summary>Creates the brush.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>A new brush.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => ThemeParts.CreateStopsGradient(start, end, stops, false);
    }

    /// <summary>Creates a brush of one instance of a template.</summary>
    private sealed class FreshBrushExtension : MarkupExtension
    {
        /// <summary>The color of the brush.</summary>
        private readonly Color _color;

        /// <summary>Initializes a new instance of the <see cref="FreshBrushExtension"/> class.</summary>
        /// <param name="color">The color in XAML notation.</param>
        public FreshBrushExtension(string color) => _color = (Color)ColorConverter.ConvertFromString(color)!;

        /// <summary>Creates the brush.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>A new brush.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => new SolidColorBrush(_color);
    }
}
