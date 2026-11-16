// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that a lookup of a type key reaches the theme style after the tree and the application, as WPF does for every key, and that the
/// implicit style lookup of an element still stops before the theme.
/// </summary>
[NotInParallel]
public sealed class ThemeStyleKeyLookupTests
{
    /// <summary>The value a style based on the theme style gives the tag.</summary>
    private const string BasedTag = "based";

    /// <summary>The background of a button in the theme (Button.Static.Background).</summary>
    private const string StaticBackground = "#FFDDDDDD";

    /// <summary>The bounded owner completion deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The XAML of a dictionary with a style for buttons that is based on the theme style by the type key.</summary>
    private const string BasedDictionaryXaml =
        "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
        "<Style x:Key='based' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'><Setter Property='Tag' Value='based'/></Style>" +
        "</ResourceDictionary>";

    /// <summary>The XAML of a dictionary whose implicit button style is based on the theme style by its own key.</summary>
    private const string ImplicitBasedDictionaryXaml =
        "<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
        "<Style x:Key='{x:Type Button}' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'><Setter Property='Tag' Value='based'/></Style>" +
        "</ResourceDictionary>";

    /// <summary>FindResource, TryFindResource and a dynamic resource reference with a type key return the theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TypeKeyLookupsReturnTheThemeStyle()
    {
        var button = new Button();
        var found = button.FindResource(typeof(Button)) as Style;
        await Assert.That(found).IsNotNull();
        await Assert.That(found!.TargetType).IsEqualTo(typeof(Button));
        await Assert.That(found.IsSealed).IsTrue();
        await Assert.That(button.TryFindResource(typeof(Button))).IsSameReferenceAs(found);
        button.SetResourceReference(FrameworkElement.TagProperty, typeof(Button));
        await Assert.That(button.Tag).IsSameReferenceAs(found);
        await Assert.That(new ToggleButton().FindResource(typeof(ToggleButton))).IsNotSameReferenceAs(found);
    }

    /// <summary>A resource of the tree comes before the theme style for the same type key.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TreeResourceComesBeforeTheThemeStyle()
    {
        var button = new Button();
        var theme = button.FindResource(typeof(Button));
        var local = new Style(typeof(Button));
        button.Resources.Add(typeof(Button), local);
        await Assert.That(button.FindResource(typeof(Button))).IsSameReferenceAs(local);
        await Assert.That(local).IsNotSameReferenceAs(theme);
    }

    /// <summary>The implicit style lookup never returns the theme style, so the theme style stays the default style of the element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ImplicitStyleLookupStopsBeforeTheTheme()
    {
        var button = new Button();
        _ = button.FindResource(typeof(Button));
        await Assert.That(button.Style).IsNull();
        await Assert.That(DependencyPropertyHelper.GetValueSource(button, FrameworkElement.StyleProperty).BaseValueSource).IsEqualTo(BaseValueSource.Default);
        await Assert.That(DependencyPropertyHelper.GetValueSource(button, Control.BackgroundProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(ColorOf(button.Background)).IsEqualTo(StaticBackground);
    }

    /// <summary>A style of the tree that is based on the theme style through a code lookup gets the values of the theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplicationStyleCanBeBasedOnTheThemeStyle()
    {
        var host = new StackPanel();
        var style = new Style(typeof(Button)) { BasedOn = (Style)host.FindResource(typeof(Button)) };
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, BasedTag));
        host.Resources.Add(typeof(Button), style);
        var button = new Button();
        _ = host.Children.Add(button);
        await Assert.That(button.Tag).IsEqualTo(BasedTag);
        await Assert.That(ColorOf(button.Background)).IsEqualTo(StaticBackground);
        await Assert.That(DependencyPropertyHelper.GetValueSource(button, FrameworkElement.StyleProperty).BaseValueSource).IsEqualTo(BaseValueSource.ImplicitStyleReference);
    }

    /// <summary>A style of a resource dictionary with BasedOn="{StaticResource {x:Type Button}}" is based on the theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DictionaryStyleCanBeBasedOnTheThemeStyleByStaticResource()
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse(BasedDictionaryXaml);
        var style = (Style)dictionary["based"]!;
        await Assert.That(style.BasedOn).IsNotNull();
        await Assert.That(style.BasedOn!.TargetType).IsEqualTo(typeof(Button));
        var button = new Button { Style = style };
        await Assert.That(button.Tag).IsEqualTo(BasedTag);
        await Assert.That(ColorOf(button.Background)).IsEqualTo(StaticBackground);
    }

    /// <summary>The implicit style of an application that is based on the theme style by the same key is based on the theme style, not on itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplicationImplicitStyleCanBeBasedOnTheThemeStyle()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application { Resources = (ResourceDictionary)XamlReader.Parse(ImplicitBasedDictionaryXaml) };
            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            var button = new Button();
            var theme = application.FindResource(typeof(Button));
            return (button.Tag, ColorOf(button.Background), application.Resources[typeof(Button)] is Style, theme is Style);
        });
        await Assert.That(result).IsEqualTo((BasedTag, StaticBackground, true, true));
    }

    /// <summary>Application.FindResource and TryFindResource with a type key return the theme style when the application has none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplicationFindResourceReturnsTheThemeStyle()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            var found = application.FindResource(typeof(Button)) as Style;
            return (TargetType: found?.TargetType, Same: ReferenceEquals(application.TryFindResource(typeof(Button)), found), Missing: application.TryFindResource(typeof(StackPanel)));
        });
        await Assert.That(result.TargetType).IsEqualTo(typeof(Button));
        await Assert.That(result.Same).IsTrue();
        await Assert.That(result.Missing).IsNull();
    }

    /// <summary>Gets the color of a solid brush in the notation of the theme sources.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The color.</returns>
    private static string? ColorOf(Brush? brush) => Aero2ButtonThemeTests.ColorOf(brush);

    /// <summary>Runs a type key lookup scenario that needs an application, on an owner thread of its own.</summary>
    /// <typeparam name="T">The observations.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The values the scenario returned, once the owner thread finished.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        T? result = default;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        catch (Exception error)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }

        if (owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            current.SetValue(null, previous);
        }
        else
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new TimeoutException("The application owner did not finish."));
        }

        failure?.Throw();
        return result!;
    }
}
#endif
