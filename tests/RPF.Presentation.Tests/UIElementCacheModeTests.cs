// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical cache policy storage and resource-only repaint notifications.</summary>
public sealed class UIElementCacheModeTests
{
    /// <summary>The nondefault cache scale.</summary>
    private const double CacheScale = 2;

    /// <summary>The expected notifications after assignment and child mutation.</summary>
    private const int AssignmentAndMutation = 2;

    /// <summary>Defaults, metadata and direct dependency-property storage agree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalMetadataAndStorage()
    {
        var first = new UIElement();
        var second = new UIElement();
        var property = UIElement.CacheModeProperty;
        await Assert.That(property.Name).IsEqualTo(nameof(UIElement.CacheMode));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(UIElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(CacheMode));
        await Assert.That(property.GetMetadata(typeof(UIElement)).GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That(property.DefaultMetadata.DefaultValue).IsNull();
        await Assert.That(first.CacheMode).IsNull();
        var cache = new BitmapCache(CacheScale);
        first.SetValue(property, cache);
        await Assert.That(ReferenceEquals(first.CacheMode, cache)).IsTrue();
        await Assert.That(second.CacheMode).IsNull();
        await Assert.That(() => first.SetValue(property, Brushes.Red)).Throws<ArgumentException>();
        first.ClearValue(property);
        await Assert.That(first.CacheMode).IsNull();
    }

    /// <summary>Changing settings schedules presentation without regenerating retained commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceChangesRetainOnRenderSnapshot()
    {
        var element = new InkElement();
        element.Measure(new(1, 1));
        element.Arrange(new(0, 0, 1, 1));
        using DrawingRecorder first = new();
        element.RenderDrawing(first);
        var notifications = 0;
        element.Invalidated += (_, _) => notifications++;
        var cache = new BitmapCache();
        element.CacheMode = cache;
        cache.RenderAtScale = CacheScale;
        using DrawingRecorder second = new();
        element.RenderDrawing(second);
        await Assert.That(notifications).IsEqualTo(AssignmentAndMutation);
        await Assert.That(element.Recordings).IsEqualTo(1);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
        await Assert.That(ReferenceEquals(first.Commands[0], second.Commands[0])).IsTrue();
    }

    /// <summary>Replacing cache settings releases the old notification edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacedAndClearedSettingsDetachNotifications()
    {
        var original = new BitmapCache();
        var replacement = new BitmapCache();
        var element = new UIElement { CacheMode = original };
        var notifications = 0;
        element.Invalidated += (_, _) => notifications++;
        element.CacheMode = replacement;
        original.RenderAtScale = CacheScale;
        await Assert.That(notifications).IsEqualTo(1);
        replacement.RenderAtScale = CacheScale;
        await Assert.That(notifications).IsEqualTo(AssignmentAndMutation);
        element.ClearValue(UIElement.CacheModeProperty);
        notifications = 0;
        replacement.EnableClearType = true;
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>Shared frozen settings stay valid and retain their resource identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenSettingsCanBeShared()
    {
        var cache = new BitmapCache(CacheScale);
        cache.Freeze();
        var first = new UIElement { CacheMode = cache };
        var second = new UIElement { CacheMode = cache };
        await Assert.That(ReferenceEquals(first.CacheMode, second.CacheMode)).IsTrue();
        await Assert.That(cache.IsFrozen).IsTrue();
    }

    /// <summary>Ordinary presentation markup accepts scalar and property-element cache policies.</summary>
    /// <param name="propertyElement">Whether to use explicit settings markup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PresentationMarkupResolvesCacheMode(bool propertyElement)
    {
        const string scalar = """
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" CacheMode="BitmapCache" />
            """;
        const string expanded = """
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border.CacheMode><BitmapCache RenderAtScale="2" EnableClearType="True" /></Border.CacheMode>
            </Border>
            """;
        var element = (Border)System.Xaml.XamlServices.Parse(propertyElement ? expanded : scalar);
        var cache = (BitmapCache)element.CacheMode;
        await Assert.That(cache.RenderAtScale).IsEqualTo(propertyElement ? CacheScale : 1);
        await Assert.That(cache.EnableClearType).IsEqualTo(propertyElement);
    }

    /// <summary>Provides one observable retained callback.</summary>
    private sealed class InkElement : UIElement
    {
        /// <summary>Gets the number of recorded callbacks.</summary>
        internal int Recordings { get; private set; }

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext)
        {
            Recordings++;
            drawingContext.DrawRectangle(Brushes.Red, null, new(0, 0, 1, 1));
        }
    }
}
