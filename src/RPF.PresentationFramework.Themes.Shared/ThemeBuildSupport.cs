// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Microsoft.Windows.Themes;

/// <summary>Builds the values that the generated theme dictionaries write in their XAML notation, and the markup that gives each instance of a template its own objects.</summary>
internal static partial class ThemeBuildSupport
{
    /// <summary>Converts the XAML notation of a thickness.</summary>
    /// <param name="text">The thickness, such as 4,-1,0,0.</param>
    /// <returns>The thickness.</returns>
    internal static Thickness ThicknessOf(string text) => (Thickness)new ThicknessConverter().ConvertFromInvariantString(text)!;

    /// <summary>Converts the XAML notation of a corner radius.</summary>
    /// <param name="text">The corner radius, such as 2,2,0,0.</param>
    /// <returns>The corner radius.</returns>
    internal static CornerRadius CornerRadiusOf(string text) => (CornerRadius)new CornerRadiusConverter().ConvertFromInvariantString(text)!;

    /// <summary>Converts the XAML notation of a point.</summary>
    /// <param name="text">The point, such as 0.5,1.</param>
    /// <returns>The point.</returns>
    internal static Point PointOf(string text) => Point.Parse(text);

    /// <summary>Converts the XAML notation of a size.</summary>
    /// <param name="text">The size, such as 10,5.</param>
    /// <returns>The size.</returns>
    internal static Size SizeOf(string text) => Size.Parse(text);

    /// <summary>Converts the XAML notation of a vector.</summary>
    /// <param name="text">The vector, such as 1,0.</param>
    /// <returns>The vector.</returns>
    internal static Vector VectorOf(string text) => Vector.Parse(text);

    /// <summary>Converts the XAML notation of a rectangle.</summary>
    /// <param name="text">The rectangle, such as 0,0,10,10.</param>
    /// <returns>The rectangle.</returns>
    internal static Rect RectOf(string text) => Rect.Parse(text);

    /// <summary>Converts the XAML notation of a color.</summary>
    /// <param name="text">The color, such as #FF707070 or Transparent.</param>
    /// <returns>The color.</returns>
    internal static Color ColorOf(string text) => (Color)ColorConverter.ConvertFromString(text)!;

    /// <summary>Creates a frozen solid color brush from the XAML notation of its color.</summary>
    /// <param name="text">The color.</param>
    /// <returns>The brush.</returns>
    internal static SolidColorBrush BrushOf(string text)
    {
        var brush = new SolidColorBrush(ColorOf(text));
        brush.Freeze();
        return brush;
    }

    /// <summary>Converts the XAML notation of a grid length.</summary>
    /// <param name="text">The length, such as Auto, * or 2*.</param>
    /// <returns>The length.</returns>
    internal static GridLength GridLengthOf(string text) => (GridLength)new GridLengthConverter().ConvertFromInvariantString(text)!;

    /// <summary>Converts the XAML notation of a duration.</summary>
    /// <param name="text">The duration, such as 0:0:0.2, Automatic or Forever.</param>
    /// <returns>The duration.</returns>
    internal static Duration DurationOf(string text) => (Duration)new DurationConverter().ConvertFromInvariantString(text)!;

    /// <summary>Converts the XAML notation of a time span.</summary>
    /// <param name="text">The time span, such as 0:0:0.2.</param>
    /// <returns>The time span.</returns>
    internal static TimeSpan TimeSpanOf(string text) => TimeSpan.Parse(text, CultureInfo.InvariantCulture);

    /// <summary>Converts the XAML notation of the time of a key frame.</summary>
    /// <param name="text">The key time, such as 0:0:0.2 or 50%.</param>
    /// <returns>The key time.</returns>
    internal static KeyTime KeyTimeOf(string text) => (KeyTime)new KeyTimeConverter().ConvertFromInvariantString(text)!;

    /// <summary>Converts the XAML notation of the spline of a key frame.</summary>
    /// <param name="text">The spline, such as 0.5,0,0.5,1.</param>
    /// <returns>The spline.</returns>
    internal static KeySpline KeySplineOf(string text) => (KeySpline)new KeySplineConverter().ConvertFromInvariantString(text)!;

    /// <summary>Converts the XAML notation of a repeat behavior.</summary>
    /// <param name="text">The behavior, such as 3x or Forever.</param>
    /// <returns>The behavior.</returns>
    internal static RepeatBehavior RepeatBehaviorOf(string text) => (RepeatBehavior)new RepeatBehaviorConverter().ConvertFromInvariantString(text)!;

    /// <summary>Creates a frozen geometry from its path markup.</summary>
    /// <param name="text">The path markup.</param>
    /// <returns>The geometry.</returns>
    internal static Geometry GeometryOf(string text)
    {
        var geometry = Geometry.Parse(text);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Converts the XAML notation of a list of numbers.</summary>
    /// <param name="text">The numbers, such as 1 2.</param>
    /// <returns>The frozen collection.</returns>
    internal static DoubleCollection DoubleCollectionOf(string text)
    {
        var collection = DoubleCollection.Parse(text);
        collection.Freeze();
        return collection;
    }

    /// <summary>Converts the XAML notation of a list of points.</summary>
    /// <param name="text">The points, such as 0,0 1,1.</param>
    /// <returns>The frozen collection.</returns>
    internal static PointCollection PointCollectionOf(string text)
    {
        var collection = PointCollection.Parse(text);
        collection.Freeze();
        return collection;
    }

    /// <summary>Creates a font family from its name.</summary>
    /// <param name="text">The name.</param>
    /// <returns>The font family.</returns>
    internal static FontFamily FontFamilyOf(string text) => new(text);

    /// <summary>Converts the XAML notation of a matrix.</summary>
    /// <param name="text">The matrix, such as 1,0,0,1,0.5,0.5.</param>
    /// <returns>The matrix.</returns>
    internal static Matrix MatrixOf(string text) => Matrix.Parse(text);

    /// <summary>Creates a frozen transform from the XAML notation of its matrix.</summary>
    /// <param name="text">The matrix.</param>
    /// <returns>The transform.</returns>
    internal static Transform TransformOf(string text)
    {
        var transform = new MatrixTransform(MatrixOf(text));
        transform.Freeze();
        return transform;
    }

    /// <summary>Freezes an object when it can be frozen.</summary>
    /// <param name="value">The object.</param>
    internal static void Freeze(Freezable value)
    {
        if (!value.CanFreeze)
        {
            return;
        }

        value.Freeze();
    }

    /// <summary>Gets a copy of a value that can change when the value is frozen, because an animation of a template changes the objects the template creates.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value itself, or an unfrozen copy of a frozen freezable.</returns>
    internal static object Unfrozen(object value) => value is Freezable { IsFrozen: true } frozen ? frozen.CloneCurrentValue() : value;

    /// <summary>Creates the markup that gives each instance of a template its own object, because an animation of the template changes it.</summary>
    /// <param name="create">The method that creates the object.</param>
    /// <returns>The markup extension.</returns>
    internal static MarkupExtension Fresh(Func<object> create) => new FreshExtension(create);

    /// <summary>Creates the markup that gives each instance of a template its own state groups, because the groups hold its current state and its running storyboards.</summary>
    /// <param name="create">The method that creates the groups of one instance.</param>
    /// <returns>The markup extension.</returns>
    internal static MarkupExtension Groups(Func<VisualStateGroup[]> create) => new StateGroupsExtension(create);

    /// <summary>Creates an object of one instance of a template.</summary>
    /// <param name="create">The method that creates the object.</param>
    private sealed class FreshExtension(Func<object> create) : MarkupExtension
    {
        /// <summary>Creates the object.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>A new object.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => create();
    }

    /// <summary>Creates the state groups of one instance of a template.</summary>
    /// <param name="create">The method that creates the groups.</param>
    private sealed class StateGroupsExtension(Func<VisualStateGroup[]> create) : MarkupExtension
    {
        /// <summary>Creates the groups.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>A collection of the groups.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => new ObservableCollection<VisualStateGroup>(create());
    }
}
