// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the cached WPF Visibility accessor independently of dependency-property reads.</summary>
public sealed class UIElementIsVisibleParityVisibilityGetterTests
{
    /// <summary>The maximum time for the foreign-thread reads to finish.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>A foreign thread can read the cached CLR property but cannot read or write the dependency property.</summary>
    /// <param name="visibility">The value published on the owning thread before the worker starts.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Visibility.Visible)]
    [Arguments(Visibility.Hidden)]
    [Arguments(Visibility.Collapsed)]
    public async Task GetterReturnsCachedVisibilityOnForeignThread(Visibility visibility)
    {
        var element = new UIElement { Visibility = visibility };
        Visibility? actual = null;
        Exception? getterFailure = null;
        Exception? dependencyReadFailure = null;
        Exception? setterFailure = null;
        var worker = new Thread(() =>
        {
            try
            {
                actual = element.Visibility;
            }
            catch (Exception error)
            {
                getterFailure = error;
            }

            try
            {
                _ = element.GetValue(UIElement.VisibilityProperty);
            }
            catch (Exception error)
            {
                dependencyReadFailure = error;
            }

            try
            {
                element.Visibility = Visibility.Visible;
            }
            catch (Exception error)
            {
                setterFailure = error;
            }
        });
        worker.IsBackground = true;
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds));

        await Assert.That(joined).IsTrue();
        await Assert.That(getterFailure).IsNull();
        await Assert.That(actual).IsEqualTo(visibility);
        await Assert.That(dependencyReadFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(setterFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(element.Visibility).IsEqualTo(visibility);
    }

    /// <summary>Derived metadata initializes the cache and later property changes update it before derived callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DerivedDefaultAndChangedCallbackSeePublishedVisibility()
    {
        var element = new HiddenByDefaultElement();
        var initial = element.Visibility;
        element.Visibility = Visibility.Collapsed;
        var collapsed = element.Visibility;
        element.ClearValue(UIElement.VisibilityProperty);
        var restored = element.Visibility;
        var observed = element.Observed.ToArray();

        await Assert.That(initial).IsEqualTo(Visibility.Hidden);
        await Assert.That(collapsed).IsEqualTo(Visibility.Collapsed);
        await Assert.That(restored).IsEqualTo(Visibility.Hidden);
        await Assert.That(string.Join(",", observed)).IsEqualTo("Collapsed,Hidden");
    }

    /// <summary>A type with a nonstandard visibility default and an observing metadata callback.</summary>
    private sealed class HiddenByDefaultElement : UIElement
    {
        /// <summary>Registers the derived default and observer.</summary>
        static HiddenByDefaultElement() => VisibilityProperty.OverrideMetadata(
            typeof(HiddenByDefaultElement),
            new(Visibility.Hidden, static (owner, _) =>
                ((HiddenByDefaultElement)owner).Observed.Add(((HiddenByDefaultElement)owner).Visibility)));

        /// <summary>Gets visibility values observed during metadata callbacks.</summary>
        public List<Visibility> Observed { get; } = [];
    }
}
