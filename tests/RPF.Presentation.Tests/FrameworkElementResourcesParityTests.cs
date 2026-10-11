// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks FrameworkElement resource scope behavior against WPF contracts.</summary>
public sealed class FrameworkElementResourcesParityTests
{
    /// <summary>The fully qualified name of WPF's shared XAML schema context.</summary>
    private const string SharedSchemaContextTypeName = "System.Windows.Baml2006.WpfSharedXamlSchemaContext";

    /// <summary>The presentation XAML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XAML language namespace.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The markup containing an explicit Grid resource dictionary.</summary>
    private const string GridResourcesMarkup = $"<Grid xmlns=\"{PresentationNamespace}\" xmlns:x=\"{XamlNamespace}\">"
        + "<Grid.Resources><ResourceDictionary><x:String x:Key=\"answer\">value</x:String></ResourceDictionary></Grid.Resources></Grid>";

    /// <summary>The resource lookup key used for dynamic resource replacement.</summary>
    private const string DynamicWidthKey = "framework-element-width";

    /// <summary>The first dynamic width value.</summary>
    private const double FirstWidth = 10;

    /// <summary>The replacement dynamic width value.</summary>
    private const double SecondWidth = 20;

    /// <summary>The value introduced after replacement with an empty dictionary.</summary>
    private const double ThirdWidth = 30;

    /// <summary>The first inherited binding value.</summary>
    private const double FirstInheritedValue = 0.25;

    /// <summary>The second inherited binding value.</summary>
    private const double SecondInheritedValue = 0.75;

    /// <summary>The Resources property exposes its public WPF metadata surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesPropertyHasPublicAmbientAndSerializationMetadata()
    {
        PropertyInfo property = typeof(FrameworkElement).GetProperty(nameof(FrameworkElement.Resources), BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException("FrameworkElement.Resources is missing.");
        MethodInfo? shouldSerialize = typeof(FrameworkElement).GetMethod(nameof(FrameworkElement.ShouldSerializeResources), BindingFlags.Instance | BindingFlags.Public);
        var browsing = shouldSerialize?.GetCustomAttribute<EditorBrowsableAttribute>(inherit: false);

        await Assert.That(property.PropertyType).IsEqualTo(typeof(ResourceDictionary));
        await Assert.That(property.GetMethod?.IsPublic).IsTrue();
        await Assert.That(property.SetMethod?.IsPublic).IsTrue();
        await Assert.That(property.GetCustomAttribute<AmbientAttribute>(inherit: false)).IsTypeOf<AmbientAttribute>();
        await Assert.That(shouldSerialize?.IsPublic).IsTrue();
        await Assert.That(shouldSerialize?.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(browsing?.State).IsEqualTo(EditorBrowsableState.Never);
    }

    /// <summary>The getter creates and caches a dictionary, and assigning null resets it to a new dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterCreatesStableDictionaryAndNullAssignmentResetsIt()
    {
        var element = new FrameworkElement();
        var initial = element.Resources;
        var repeated = element.Resources;
        element.Resources = null!;
        var reset = element.Resources;

        await Assert.That(initial).IsSameReferenceAs(repeated);
        await Assert.That(initial).IsNotSameReferenceAs(reset);
        await Assert.That(element.ShouldSerializeResources()).IsFalse();
        reset[DynamicWidthKey] = FirstWidth;
        await Assert.That(element.ShouldSerializeResources()).IsTrue();
    }

    /// <summary>Replacing a resource dictionary updates dynamic references and detaches the old dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourceTracksReplacementAndCurrentDictionaryMutations()
    {
        var first = new ResourceDictionary { [DynamicWidthKey] = FirstWidth };
        var second = new ResourceDictionary { [DynamicWidthKey] = SecondWidth };
        var element = new FrameworkElement { Resources = first };
        var assignedDictionary = element.Resources;
        element.SetResourceReference(FrameworkElement.WidthProperty, DynamicWidthKey);
        var initialWidth = element.Width;

        element.Resources = first;
        first[DynamicWidthKey] = ThirdWidth;
        var sameDictionaryWidth = element.Width;
        first[DynamicWidthKey] = FirstWidth;
        element.Resources = second;
        var replacementWidth = element.Width;
        first[DynamicWidthKey] = FirstWidth;
        var afterOldMutation = element.Width;
        second[DynamicWidthKey] = ThirdWidth;
        var afterCurrentMutation = element.Width;
        element.Resources = new();
        var afterEmptyReplacement = element.Width;
        element.Resources[DynamicWidthKey] = FirstWidth;
        var afterEmptyDictionaryMutation = element.Width;

        await Assert.That(initialWidth).IsEqualTo(FirstWidth);
        await Assert.That(assignedDictionary).IsSameReferenceAs(first);
        await Assert.That(sameDictionaryWidth).IsEqualTo(ThirdWidth);
        await Assert.That(replacementWidth).IsEqualTo(SecondWidth);
        await Assert.That(afterOldMutation).IsEqualTo(SecondWidth);
        await Assert.That(afterCurrentMutation).IsEqualTo(ThirdWidth);
        await Assert.That(double.IsNaN(afterEmptyReplacement)).IsTrue();
        await Assert.That(afterEmptyDictionaryMutation).IsEqualTo(FirstWidth);
    }

    /// <summary>Moving a dictionary between owners moves the inherited DataContext mentoring for its Freezable values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceDictionaryReplacementTransfersFreezableInheritanceContext()
    {
        var firstContext = new InheritedValueContext(FirstInheritedValue);
        var secondContext = new InheritedValueContext(SecondInheritedValue);
        var stop = new GradientStop(Colors.Red, 0);
        _ = BindingOperations.SetBinding(stop, GradientStop.OffsetProperty, new Binding(nameof(InheritedValueContext.Value)));
        var dictionary = new ResourceDictionary { [DynamicWidthKey] = stop };
        var firstOwner = new FrameworkElement { DataContext = firstContext, Resources = dictionary };
        var inheritedFirst = stop.Offset;

        firstOwner.Resources = new();
        var retainedAfterRemoval = stop.Offset;
        var secondOwner = new FrameworkElement { DataContext = secondContext, Resources = dictionary };
        var inheritedSecond = stop.Offset;

        await Assert.That(inheritedFirst).IsEqualTo(FirstInheritedValue);
        await Assert.That(retainedAfterRemoval).IsEqualTo(FirstInheritedValue);
        await Assert.That(inheritedSecond).IsEqualTo(SecondInheritedValue);
        GC.KeepAlive(firstOwner);
        GC.KeepAlive(secondOwner);
    }

    /// <summary>WPF's shared schema context can assign an explicit ResourceDictionary through Grid.Resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedXamlSchemaContextAssignsExplicitGridResources()
    {
        using var reader = new XamlXmlReader(new StringReader(GridResourcesMarkup), GetSharedSchemaContext());
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer);

        var grid = writer.Result as Grid
            ?? throw new InvalidOperationException("The XAML object writer did not create a Grid.");
        await Assert.That(grid.Resources["answer"]).IsEqualTo("value");
        await Assert.That(grid.ShouldSerializeResources()).IsTrue();
    }

    /// <summary>Finds the shared context through its internal singleton surface.</summary>
    /// <returns>The WPF schema context.</returns>
    private static XamlSchemaContext GetSharedSchemaContext()
    {
        Type contextType = typeof(FrameworkElement).Assembly.GetType(SharedSchemaContextTypeName, throwOnError: true)!;
        PropertyInfo? instanceProperty = contextType.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        object? instance = instanceProperty?.GetGetMethod(nonPublic: true)?.Invoke(null, null);
        if (instance is null)
        {
            FieldInfo instanceField = contextType.GetField("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("The shared WPF schema context singleton was not found.");
            instance = instanceField.GetValue(null);
        }

        return instance as XamlSchemaContext
            ?? throw new InvalidOperationException("The shared WPF schema context singleton did not contain a schema context.");
    }

    /// <summary>Supplies a DataContext value for an inherited Freezable binding.</summary>
    /// <param name="value">The value exposed to the binding.</param>
    private sealed class InheritedValueContext(double value)
    {
        /// <summary>Gets the value inherited by the resource Freezable.</summary>
        public double Value { get; } = value;
    }
}
