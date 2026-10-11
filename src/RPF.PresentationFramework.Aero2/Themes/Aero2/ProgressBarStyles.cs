// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="ProgressBar"/>: the track, the indicator and the animation of the indeterminate state.</summary>
internal static class ProgressBarStyles
{
    /// <summary>The name of the root grid of the template.</summary>
    internal const string TemplateRootName = "TemplateRoot";

    /// <summary>The name of the track of the template.</summary>
    internal const string TrackName = "PART_Track";

    /// <summary>The name of the indicator grid of the template.</summary>
    internal const string IndicatorGridName = "PART_Indicator";

    /// <summary>The name of the rectangle that shows the completed fraction.</summary>
    internal const string IndicatorName = "Indicator";

    /// <summary>The name of the rectangle that moves across the track while the bar is indeterminate.</summary>
    internal const string AnimationName = "Animation";

    /// <summary>The name of the state group of the template.</summary>
    internal const string StateGroupName = "CommonStates";

    /// <summary>The name of the state of a bar that shows its value.</summary>
    internal const string DeterminateName = "Determinate";

    /// <summary>The name of the state of a bar that shows continuous feedback.</summary>
    internal const string IndeterminateName = "Indeterminate";

    /// <summary>The angle that turns the template of a vertical bar.</summary>
    private const double VerticalAngle = -90;

    /// <summary>The center of the rectangle, which its transforms turn and scale around.</summary>
    private const double Center = 0.5;

    /// <summary>The transform of the template of a vertical bar.</summary>
    private static readonly RotateTransform Vertical = CreateVerticalTransform();

    /// <summary>Adds the style to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var foreground = ThemeParts.CreateBrush("#FF06B025");
        var background = ThemeParts.CreateBrush("#FFE6E6E6");
        var border = ThemeParts.CreateBrush("#FFBCBCBC");
        dictionary.Add("ŷ", foreground);
        dictionary.Add("Ÿ", background);
        dictionary.Add("Ź", border);
        var style = new Style(typeof(ProgressBar));
        style.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        style.Setters.Add(new Setter(Control.BackgroundProperty, background));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, border));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate()));
        dictionary.Add(typeof(ProgressBar), style);
    }

    /// <summary>Creates the template of a progress bar.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate()
    {
        var root = new FrameworkElementFactory(typeof(Grid), TemplateRootName);
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, new StateGroupsExtension());
        var outline = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(outline, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(outline, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(outline, Border.BackgroundProperty, Control.BackgroundProperty);
        root.AppendChild(outline);
        root.AppendChild(new(typeof(Rectangle), TrackName));
        root.AppendChild(CreateIndicator());
        var template = new ControlTemplate(typeof(ProgressBar)) { VisualTree = root };
        template.Triggers.Add(ThemeParts.CreateTrigger(ProgressBar.OrientationProperty, Orientation.Vertical, new Setter(FrameworkElement.LayoutTransformProperty, Vertical, TemplateRootName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(ProgressBar.IsIndeterminateProperty, true, new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, IndicatorName)));
        return template;
    }

    /// <summary>Creates the indicator grid: the rectangle of the completed fraction and the rectangle that moves while the bar is indeterminate.</summary>
    /// <returns>The factory of the grid.</returns>
    private static FrameworkElementFactory CreateIndicator()
    {
        var grid = new FrameworkElementFactory(typeof(Grid), IndicatorGridName);
        grid.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        grid.SetValue(UIElement.ClipToBoundsProperty, true);
        var indicator = new FrameworkElementFactory(typeof(Rectangle), IndicatorName);
        ThemeParts.TemplateBind(indicator, Shape.FillProperty, Control.ForegroundProperty);
        grid.AppendChild(indicator);
        var animation = new FrameworkElementFactory(typeof(Rectangle), AnimationName);
        animation.SetValue(UIElement.RenderTransformOriginProperty, new Point(Center, Center));
        ThemeParts.TemplateBind(animation, Shape.FillProperty, Control.ForegroundProperty);
        animation.SetValue(UIElement.RenderTransformProperty, new AnimatedTransformExtension());
        grid.AppendChild(animation);
        return grid;
    }

    /// <summary>Creates the transform that turns the template of a vertical bar.</summary>
    /// <returns>The frozen transform.</returns>
    private static RotateTransform CreateVerticalTransform()
    {
        var transform = new RotateTransform(VerticalAngle);
        transform.Freeze();
        return transform;
    }

    /// <summary>Creates the transforms of one instance of the template, which an animation changes, so they cannot be the frozen transforms that the template would share.</summary>
    private sealed class AnimatedTransformExtension : MarkupExtension
    {
        /// <summary>Creates the group of the scale, skew, rotate and translate transforms.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>The group.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var transforms = new TransformGroup();
            transforms.Children.Add(new ScaleTransform());
            transforms.Children.Add(new SkewTransform());
            transforms.Children.Add(new RotateTransform());
            transforms.Children.Add(new TranslateTransform());
            return transforms;
        }
    }

    /// <summary>Creates the state groups of one instance of the template, which must not share its groups and storyboards with another instance.</summary>
    private sealed class StateGroupsExtension : MarkupExtension
    {
        /// <summary>The scale of the width of the moving rectangle.</summary>
        private const double AnimationScale = 0.25;

        /// <summary>The seconds between two key frames of the animation.</summary>
        private const double KeyFrameSeconds = 1;

        /// <summary>The seconds between the start and the last key frame.</summary>
        private const double LastKeyFrameSeconds = 2;

        /// <summary>The origin of the moving rectangle, which is left of the track at the start.</summary>
        private const double StartOrigin = -0.5;

        /// <summary>The origin of the moving rectangle, which is right of the track at the end.</summary>
        private const double EndOrigin = 1.5;

        /// <summary>Creates the state groups.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>A collection with the group of the template.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => new ObservableCollection<VisualStateGroup> { CreateStateGroup() };

        /// <summary>Creates the state group of the template, whose indeterminate state moves the rectangle of the animation across the track.</summary>
        /// <returns>The group.</returns>
        private static VisualStateGroup CreateStateGroup()
        {
            var group = new VisualStateGroup { Name = StateGroupName };
            _ = group.States.Add(new VisualState { Name = DeterminateName });
            _ = group.States.Add(new VisualState { Name = IndeterminateName, Storyboard = CreateIndeterminateStoryboard() });
            return group;
        }

        /// <summary>Creates the storyboard that scales the animation rectangle to a quarter of the track and moves it from the left of the track to its right, forever.</summary>
        /// <returns>The storyboard.</returns>
        private static Storyboard CreateIndeterminateStoryboard()
        {
            var storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
            var scale = new DoubleAnimationUsingKeyFrames();
            Storyboard.SetTargetName(scale, AnimationName);
            Storyboard.SetTargetProperty(
                scale,
                new("(0).(1)[0].(2)", UIElement.RenderTransformProperty, TransformGroup.ChildrenProperty, ScaleTransform.ScaleXProperty));
            _ = scale.KeyFrames.Add(new EasingDoubleKeyFrame(AnimationScale, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            _ = scale.KeyFrames.Add(new EasingDoubleKeyFrame(AnimationScale, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(KeyFrameSeconds))));
            _ = scale.KeyFrames.Add(new EasingDoubleKeyFrame(AnimationScale, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(LastKeyFrameSeconds))));
            storyboard.Children.Add(scale);
            var origin = new PointAnimationUsingKeyFrames();
            Storyboard.SetTargetName(origin, AnimationName);
            Storyboard.SetTargetProperty(origin, new(UIElement.RenderTransformOriginProperty));
            _ = origin.KeyFrames.Add(new EasingPointKeyFrame(new(StartOrigin, Center), KeyTime.FromTimeSpan(TimeSpan.Zero)));
            _ = origin.KeyFrames.Add(new EasingPointKeyFrame(new(Center, Center), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(KeyFrameSeconds))));
            _ = origin.KeyFrames.Add(new EasingPointKeyFrame(new(EndOrigin, Center), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(LastKeyFrameSeconds))));
            storyboard.Children.Add(origin);
            return storyboard;
        }
    }
}
