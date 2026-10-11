// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

[assembly: ThemeInfo(ResourceDictionaryLocation.SourceAssembly, ResourceDictionaryLocation.SourceAssembly)]

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks how an element finds its theme style in the theme dictionary and the generic dictionary of the assembly of its default style key,
/// with dictionaries this test assembly registers the way a theme assembly does.
/// </summary>
[NotInParallel]
public sealed class ThemeStyleLookupTests
{
    /// <summary>The value the theme dictionary of the default theme gives the tag of a probe.</summary>
    private const string ThemedTag = "themed";

    /// <summary>The value the generic dictionary gives the tag of a probe.</summary>
    private const string GenericTag = "generic";

    /// <summary>The value the theme dictionary of the test theme gives the tag of a probe.</summary>
    private const string TestThemeTag = "test theme";

    /// <summary>The value an application style gives the tag of a probe.</summary>
    private const string ApplicationTag = "application";

    /// <summary>The name of the theme the theme change test selects.</summary>
    private const string TestThemeName = "TestTheme";

    /// <summary>The color scheme of the theme the theme change test selects.</summary>
    private const string TestThemeColor = "Blue";

    /// <summary>The width the base style of the themed probe sets.</summary>
    private const double BaseStyleWidth = 42;

    /// <summary>The owner-thread observation deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The background the theme dictionary gives a themed probe.</summary>
    private static readonly SolidColorBrush ThemedBackground = CreateBrush(Colors.Red);

    /// <summary>The brush the generic dictionary keeps under <see cref="BrushKey"/>.</summary>
    private static readonly SolidColorBrush GenericBrush = CreateBrush(Colors.Green);

    /// <summary>The key of a brush in the generic dictionary.</summary>
    private static readonly ComponentResourceKey BrushKey = new(typeof(ThemedProbe), "Brush");

    /// <summary>Registers the dictionaries of this assembly once.</summary>
    private static readonly Lazy<bool> Registration = new(Register);

    /// <summary>The style of the theme dictionary is the theme style of an element whose default style key names its type.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThemeDictionaryStyleIsTheThemeStyle()
    {
        var result = Observe(static () =>
        {
            var probe = new ThemedProbe();
            return (probe.Tag, Source(probe, FrameworkElement.TagProperty), ReferenceEquals(probe.Background, ThemedBackground), probe.Width);
        });
        await Assert.That(result).IsEqualTo((ThemedTag, BaseValueSource.DefaultStyle, true, BaseStyleWidth));
    }

    /// <summary>The generic dictionary supplies the theme style when the theme dictionary has none for the key.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GenericDictionaryServesKeysTheThemeDictionaryLacks()
    {
        var result = Observe(static () =>
        {
            var probe = new GenericProbe();
            return (probe.Tag, Source(probe, FrameworkElement.TagProperty));
        });
        await Assert.That(result).IsEqualTo((GenericTag, BaseValueSource.DefaultStyle));
    }

    /// <summary>An implicit or an explicit application style comes before the theme style, whose other values stay.</summary>
    /// <param name="local">Whether the application style is assigned to the element rather than found in its resources.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ApplicationStyleComesBeforeTheThemeStyle(bool local)
    {
        var result = Observe(() =>
        {
            var probe = new ThemedProbe();
            var style = new Style(typeof(ThemedProbe));
            style.Setters.Add(new Setter(FrameworkElement.TagProperty, ApplicationTag));
            if (local)
            {
                probe.Style = style;
            }
            else
            {
                probe.Resources.Add(typeof(ThemedProbe), style);
            }

            return (probe.Tag, Source(probe, FrameworkElement.TagProperty), Source(probe, Control.BackgroundProperty));
        });
        await Assert.That(result).IsEqualTo((ApplicationTag, BaseValueSource.Style, BaseValueSource.DefaultStyle));
    }

    /// <summary>OverridesDefaultStyle removes the theme style, whether set locally or by the application style, and clearing it restores it.</summary>
    /// <param name="fromStyle">Whether an application style sets OverridesDefaultStyle.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OverridesDefaultStyleRemovesTheThemeStyle(bool fromStyle)
    {
        var result = Observe(() =>
        {
            var probe = new ThemedProbe();
            var before = probe.Tag;
            if (fromStyle)
            {
                var style = new Style(typeof(ThemedProbe));
                style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
                probe.Style = style;
            }
            else
            {
                probe.OverridesDefaultStyle = true;
            }

            var overridden = (probe.Tag, probe.Background, Source(probe, FrameworkElement.TagProperty));
            probe.ClearValue(fromStyle ? FrameworkElement.StyleProperty : FrameworkElement.OverridesDefaultStyleProperty);
            return (Before: before, Overridden: overridden, Restored: probe.Tag);
        });
        await Assert.That(result.Before).IsEqualTo(ThemedTag);
        await Assert.That(result.Overridden.Tag).IsNull();
        await Assert.That(result.Overridden.Background).IsNull();
        await Assert.That(result.Overridden.Item3).IsEqualTo(BaseValueSource.Default);
        await Assert.That(result.Restored).IsEqualTo(ThemedTag);
    }

    /// <summary>Changing the default style key selects the theme style of the new key; a key without a style leaves none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyChangeSelectsAnotherThemeStyle()
    {
        var result = Observe(static () =>
        {
            var probe = new ThemedProbe();
            var themed = probe.Tag;
            probe.SetKey(typeof(GenericProbe));
            var generic = probe.Tag;
            probe.SetKey(typeof(Decorator));
            return (themed, generic, probe.Tag);
        });
        await Assert.That((result.themed, result.generic)).IsEqualTo(((object)ThemedTag, (object)GenericTag));
        await Assert.That(result.Tag).IsNull();
    }

    /// <summary>Theme resources come after the resources of the tree, for FindResource and for a dynamic resource reference.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThemeResourcesAreFoundAfterTheTree()
    {
        var result = Observe(static () =>
        {
            var probe = new ThemedProbe();
            var found = ReferenceEquals(probe.FindResource(BrushKey), GenericBrush);
            probe.SetResourceReference(Control.BorderBrushProperty, BrushKey);
            var referenced = ReferenceEquals(probe.BorderBrush, GenericBrush);
            var local = CreateBrush(Colors.Blue);
            probe.Resources.Add(BrushKey, local);
            return (found, referenced, ReferenceEquals(probe.FindResource(BrushKey), local), ReferenceEquals(probe.BorderBrush, local));
        });
        await Assert.That(result).IsEqualTo((true, true, true, true));
    }

    /// <summary>A theme change forgets the cached theme styles and loads the dictionary of the new theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThemeChangeLoadsTheDictionaryOfTheNewTheme()
    {
        var result = Observe(static () =>
        {
            var probe = new ThemedProbe();
            var before = probe.Tag;
            SetTheme(TestThemeName, TestThemeColor);
            try
            {
                return (Before: before, Changed: probe.Tag, Fresh: new ThemedProbe().Tag);
            }
            finally
            {
                SetTheme(null, null);
            }
        });
        var restored = Observe(static () => new ThemedProbe().Tag);
        await Assert.That(result.Before).IsEqualTo(ThemedTag);
        await Assert.That(result.Changed).IsEqualTo(TestThemeTag);
        await Assert.That(result.Fresh).IsEqualTo(TestThemeTag);
        await Assert.That(restored).IsEqualTo(ThemedTag);
    }

    /// <summary>Runs an observation on a fresh owner thread after the dictionaries of this assembly are registered.</summary>
    /// <typeparam name="T">The observation.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The captured result.</returns>
    internal static T ObserveWithThemes<T>(Func<T> action) => Observe(action);

    /// <summary>Selects a theme for other test classes, as a change of the system theme does.</summary>
    /// <param name="name">The theme name, or null for the system theme.</param>
    /// <param name="color">The color scheme, or null for the system color scheme.</param>
    internal static void SelectTheme(string? name, string? color) => SetTheme(name, color);

    /// <summary>Reports where the value of a property comes from, for other test classes.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <returns>The base value source.</returns>
    internal static BaseValueSource SourceOf(DependencyObject element, DependencyProperty property) => Source(element, property);

    /// <summary>Registers the theme dictionaries of this assembly, as the module initializer of a theme assembly does.</summary>
    /// <returns>True.</returns>
    private static bool Register()
    {
        var name = typeof(ThemeStyleLookupTests).Assembly.GetName().Name!;
        var register = SystemResourcesType().GetMethod("RegisterThemeDictionary", BindingFlags.Static | BindingFlags.NonPublic)!;
        _ = register.Invoke(null, [name, "themes/aero2.normalcolor", (Func<ResourceDictionary>)(static () => CreateThemeDictionary(ThemedTag))]);
        _ = register.Invoke(null, [name, "themes/testtheme.blue", (Func<ResourceDictionary>)(static () => CreateThemeDictionary(TestThemeTag))]);
        _ = register.Invoke(null, [name, "themes/generic", (Func<ResourceDictionary>)CreateGenericDictionary]);
        return true;
    }

    /// <summary>Creates a theme dictionary with a style for the themed probe that is based on another style of the dictionary.</summary>
    /// <param name="tag">The tag the style sets.</param>
    /// <returns>The dictionary.</returns>
    private static ResourceDictionary CreateThemeDictionary(string tag)
    {
        var baseStyle = new Style(typeof(Control));
        baseStyle.Setters.Add(new Setter(FrameworkElement.WidthProperty, BaseStyleWidth));
        var style = new Style(typeof(ThemedProbe), baseStyle);
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, tag));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ThemedBackground));
        var content = new Style(typeof(ContentThemeProbe));
        content.Setters.Add(new Setter(FrameworkContentElement.TagProperty, tag));
        content.Triggers.Add(new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true, Setters = { new Setter(FrameworkContentElement.TagProperty, ContentThemeProbe.HotTag) } });
        return new() { ["BaseStyle"] = baseStyle, [typeof(ThemedProbe)] = style, [typeof(ContentThemeProbe)] = content };
    }

    /// <summary>Creates the generic dictionary, with a style for the generic probe and a brush under a component resource key.</summary>
    /// <returns>The dictionary.</returns>
    private static ResourceDictionary CreateGenericDictionary()
    {
        var style = new Style(typeof(Control));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, GenericTag));
        return new() { [typeof(GenericProbe)] = style, [BrushKey] = GenericBrush };
    }

    /// <summary>Selects a theme the way a change of the system theme does.</summary>
    /// <param name="name">The theme name, or null for the system theme.</param>
    /// <param name="color">The color scheme, or null for the system color scheme.</param>
    private static void SetTheme(string? name, string? color)
    {
        var wrapper = typeof(FrameworkElement).Assembly.GetType("System.Windows.UxThemeWrapper", throwOnError: true)!;
        _ = wrapper.GetMethod("SetThemeOverride", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [name, color]);
    }

    /// <summary>Gets the internal class that finds theme resources.</summary>
    /// <returns>The type.</returns>
    private static Type SystemResourcesType() => typeof(FrameworkElement).Assembly.GetType("System.Windows.SystemResources", throwOnError: true)!;

    /// <summary>Gets the source of the value of a property.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <returns>The base value source.</returns>
    private static BaseValueSource Source(DependencyObject element, DependencyProperty property) =>
        DependencyPropertyHelper.GetValueSource(element, property).BaseValueSource;

    /// <summary>Creates a frozen brush.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The brush.</returns>
    private static SolidColorBrush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Runs an observation on a fresh owner thread after registering the dictionaries.</summary>
    /// <typeparam name="T">The observation.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The captured result.</returns>
    private static T Observe<T>(Func<T> action)
    {
        _ = Registration.Value;
        T? result = default;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("Theme style observation did not complete.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>A control whose default style key names its own type, which the theme dictionaries of this assembly style.</summary>
    private sealed class ThemedProbe : Control
    {
        /// <summary>Initializes static members of the <see cref="ThemedProbe"/> class.</summary>
        static ThemedProbe() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ThemedProbe), new FrameworkPropertyMetadata(typeof(ThemedProbe)));

        /// <summary>Sets the default style key.</summary>
        /// <param name="key">The key.</param>
        internal void SetKey(object key) => DefaultStyleKey = key;
    }

    /// <summary>A control that only the generic dictionary of this assembly styles.</summary>
    private sealed class GenericProbe : Control
    {
        /// <summary>Initializes static members of the <see cref="GenericProbe"/> class.</summary>
        static GenericProbe() => DefaultStyleKeyProperty.OverrideMetadata(typeof(GenericProbe), new FrameworkPropertyMetadata(typeof(GenericProbe)));
    }
}
#endif
