// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace FixedPageNavigationOracle;

/// <summary>Checks the genuine WPF fixed page navigation property.</summary>
public class FixedPageTests
{
    /// <summary>The WPF element parameter name.</summary>
    private const string ElementParameterName = "element";

    /// <summary>The first navigation destination.</summary>
    private const string FirstUriText = "https://example.org/one";

    /// <summary>Checks the dependency property and accessor signatures.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NavigateUriMetadataAndPublicSignaturesMatchWpf()
    {
        var dp = FixedPage.NavigateUriProperty;
        var metadata = dp.GetMetadata(typeof(FixedPage));
        var getter = typeof(FixedPage).GetMethod(nameof(FixedPage.GetNavigateUri))!;
        var setter = typeof(FixedPage).GetMethod(nameof(FixedPage.SetNavigateUri))!;
        await Assert.That(typeof(FixedPage).Assembly.Location).Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationFramework.dll");
        await Assert.That(dp.Name).IsEqualTo("NavigateUri");
        await Assert.That(dp.OwnerType).IsEqualTo(typeof(FixedPage));
        await Assert.That(dp.PropertyType).IsEqualTo(typeof(Uri));
        await Assert.That(ReferenceEquals(dp, Hyperlink.NavigateUriProperty)).IsFalse();
        await Assert.That(metadata.DefaultValue).IsNull();
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That(metadata.PropertyChangedCallback!.Method.Name).IsEqualTo("OnNavigateUriChanged");
        await Assert.That(metadata.CoerceValueCallback!.Method.Name).IsEqualTo("CoerceNavigateUri");
        await Assert.That(getter.ReturnType).IsEqualTo(typeof(Uri));
        await Assert.That(getter.GetParameters()[0].ParameterType).IsEqualTo(typeof(UIElement));
        await Assert.That(getter.GetParameters()[0].Name).IsEqualTo(ElementParameterName);
        await Assert.That(getter.GetCustomAttribute<AttachedPropertyBrowsableForChildrenAttribute>()).IsNotNull();
        await Assert.That(setter.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(setter.GetParameters()[0].ParameterType).IsEqualTo(typeof(UIElement));
        await Assert.That(setter.GetParameters()[0].Name).IsEqualTo(ElementParameterName);
        await Assert.That(setter.GetParameters()[1].ParameterType).IsEqualTo(typeof(Uri));
        await Assert.That(setter.GetParameters()[1].Name).IsEqualTo("uri");
    }

    /// <summary>Checks both accessors reject a null element.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NavigateUriNullElementThrowsForBothAccessors()
    {
        var getException = await Assert.That(static () => FixedPage.GetNavigateUri(null!)).Throws<ArgumentNullException>();
        var setException = await Assert.That(static () => FixedPage.SetNavigateUri(null!, null)).Throws<ArgumentNullException>();
        await Assert.That(getException!.ParamName).IsEqualTo(ElementParameterName);
        await Assert.That(setException!.ParamName).IsEqualTo(ElementParameterName);
    }

    /// <summary>Checks navigation cursor behavior for eligible elements.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NavigateUriEligibleElementsSetHandAndDoNotRestoreCursorOnClear()
    {
        var observations = await OnSta(static () => ObserveAll([new Canvas(), new System.Windows.Shapes.Path(), new Glyphs(), new FixedPage()]));
        foreach (var observation in observations)
        {
            await Assert.That(observation.DefaultUri).IsNull();
            await Assert.That(observation.FirstUri).IsEqualTo(new(FirstUriText));
            await Assert.That(observation.FirstCursor).IsEqualTo(Cursors.Hand);
            await Assert.That(observation.SameCursor).IsEqualTo(Cursors.Cross);
            await Assert.That(observation.SecondCursor).IsEqualTo(Cursors.Hand);
            await Assert.That(observation.NullUri).IsNull();
            await Assert.That(observation.NullCursor).IsEqualTo(Cursors.Hand);
            await Assert.That(observation.ClearedCursor).IsEqualTo(Cursors.Hand);
            await Assert.That(observation.DirectClearCursor).IsEqualTo(Cursors.Hand);
        }
    }

    /// <summary>Checks that other elements retain their cursor.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NavigateUriOtherElementsRetainTheirCursor()
    {
        var observations = await OnSta(static () => ObserveAll([new Border(), new FrameworkElement(), new TextBlock()]));
        foreach (var observation in observations)
        {
            await Assert.That(observation.FirstUri).IsEqualTo(new(FirstUriText));
            await Assert.That(observation.FirstCursor).IsEqualTo(Cursors.Wait);
            await Assert.That(observation.SameCursor).IsEqualTo(Cursors.Cross);
            await Assert.That(observation.SecondCursor).IsEqualTo(Cursors.Cross);
            await Assert.That(observation.NullUri).IsNull();
            await Assert.That(observation.NullCursor).IsEqualTo(Cursors.Cross);
            await Assert.That(observation.ClearedCursor).IsEqualTo(Cursors.Cross);
            await Assert.That(observation.DirectClearCursor).IsEqualTo(Cursors.Cross);
        }
    }

    /// <summary>Collects cursor observations for the supplied elements.</summary>
    /// <param name="elements">The elements to inspect.</param>
    /// <returns>Each element's observations.</returns>
    private static Observation[] ObserveAll(FrameworkElement[] elements)
    {
        var observations = new Observation[elements.Length];
        for (var i = 0; i < elements.Length; i++)
        {
            observations[i] = Observe(elements[i]);
        }

        return observations;
    }

    /// <summary>Records values and cursors across assignments and clearing.</summary>
    /// <param name="element">The element to inspect.</param>
    /// <returns>The observed property and cursor values.</returns>
    private static Observation Observe(FrameworkElement element)
    {
        var first = new Uri(FirstUriText);
        var second = new Uri("https://example.org/two");
        var defaultUri = FixedPage.GetNavigateUri(element);
        element.Cursor = Cursors.Wait;
        FixedPage.SetNavigateUri(element, first);
        var firstUri = FixedPage.GetNavigateUri(element);
        var firstCursor = element.Cursor;
        element.Cursor = Cursors.Cross;
        FixedPage.SetNavigateUri(element, first);
        var sameCursor = element.Cursor;
        FixedPage.SetNavigateUri(element, second);
        var secondCursor = element.Cursor;
        FixedPage.SetNavigateUri(element, null);
        var nullUri = FixedPage.GetNavigateUri(element);
        var nullCursor = element.Cursor;
        element.ClearValue(FixedPage.NavigateUriProperty);
        var clearedCursor = element.Cursor;
        FixedPage.SetNavigateUri(element, first);
        element.ClearValue(FixedPage.NavigateUriProperty);
        return new(defaultUri, firstUri, firstCursor, sameCursor, secondCursor, nullUri, nullCursor, clearedCursor, element.Cursor);
    }

    /// <summary>Runs an operation on an STA thread.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="action">The operation to run.</param>
    /// <returns>A task containing the operation's result.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    /// <summary>Captures the results of a navigation property sequence.</summary>
    /// <param name="DefaultUri">The initial URI.</param>
    /// <param name="FirstUri">The first assigned URI.</param>
    /// <param name="FirstCursor">The cursor after the first assignment.</param>
    /// <param name="SameCursor">The cursor after assigning the same URI.</param>
    /// <param name="SecondCursor">The cursor after assigning a different URI.</param>
    /// <param name="NullUri">The URI after assigning null.</param>
    /// <param name="NullCursor">The cursor after assigning null.</param>
    /// <param name="ClearedCursor">The cursor after clearing null.</param>
    /// <param name="DirectClearCursor">The cursor after directly clearing a URI.</param>
    private sealed record Observation(
        Uri? DefaultUri,
        Uri? FirstUri,
        Cursor? FirstCursor,
        Cursor? SameCursor,
        Cursor? SecondCursor,
        Uri? NullUri,
        Cursor? NullCursor,
        Cursor? ClearedCursor,
        Cursor? DirectClearCursor);
}
