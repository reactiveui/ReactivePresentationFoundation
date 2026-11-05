// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks journaled dependency properties while loading real XAML through WPF's loader.</summary>
public sealed class WpfJournalLoaderTests
{
    /// <summary>The presentation XAML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XAML language namespace.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The test fixture CLR namespace.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The internal type name of the shared WPF schema context.</summary>
    private const string SharedSchemaContextTypeName = "System.Windows.Baml2006.WpfSharedXamlSchemaContext";

    /// <summary>The base URI provided to WPF's loader.</summary>
    private const string BaseUriText = "https://example.test/journal.xaml";

    /// <summary>The ordinary dependency-property value used to verify adjacent assignments continue.</summary>
    private const string OrdinaryValue = "ordinary-value";

    /// <summary>The journaled dependency-property value used to verify assignment behavior.</summary>
    private const string JournalValue = "journal-value";

    /// <summary>The XML prefix used for XAML language members.</summary>
    private const string XamlPrefix = "x";

    /// <summary>The common XML namespace declarations for the fixture elements.</summary>
    private const string FixtureNamespaces = $"xmlns=\"{PresentationNamespace}\" xmlns:local=\"{FixtureNamespace}\"";

    /// <summary>The journaled CLR property name used in XAML markup.</summary>
    private const string JournalValuePropertyName = nameof(JournalTarget.JournalValue);

    /// <summary>The ordinary CLR property name used in XAML markup.</summary>
    private const string OrdinaryValuePropertyName = nameof(JournalTarget.OrdinaryValue);

    /// <summary>The journaled graph property name used in XAML markup.</summary>
    private const string JournalGraphValuePropertyName = nameof(JournalTarget.JournalGraphValue);

    /// <summary>The resource key used by the dynamic-resource test.</summary>
    private const string JournalResourceKey = "JournalResource";

    /// <summary>The binding source attribute used by the binding tests.</summary>
    private const string BindingSourceAttributeName = "Source";

    /// <summary>The nested binding value used to confirm skipped graph traversal remains inert.</summary>
    private const string NestedBindingValue = "nested";

    /// <summary>Creates readers with WPF's shared schema and a caller-selected schema context.</summary>
    private static readonly XamlSchemaContext SharedSchemaContext = GetSharedSchemaContext();

    /// <summary>Finds the loader overload that accepts the journal-skip flag.</summary>
    private static readonly MethodInfo LoadMethod = GetLoaderType().GetMethod(
        nameof(Load),
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
        binder: null,
        types: [
            typeof(XamlReader),
            typeof(bool),
            typeof(Uri),
            typeof(bool)],
        modifiers: null)
        ?? throw new InvalidOperationException("The four-parameter WPF XAML loader entry point was not found.");

    /// <summary>Skips a journaled literal while loading an adjacent ordinary dependency property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipJournaledPropertyLeavesDefaultAndLoadsOrdinaryProperty()
    {
        const string markup = $"<local:JournalOverrideTarget {FixtureNamespaces} {JournalValuePropertyName}=\"{JournalValue}\" {OrdinaryValuePropertyName}=\"{OrdinaryValue}\" />";
        JournalOverrideTarget target = (JournalOverrideTarget)Load(
            markup,
            skipJournaledProperties: true,
            SharedSchemaContext)!;

        await Assert.That(target.GetValue(JournalTarget.JournalValueProperty)).IsEqualTo(JournalTarget.DefaultJournalValue);
        await Assert.That(target.GetValue(JournalTarget.OrdinaryValueProperty)).IsEqualTo(OrdinaryValue);
        await Assert.That(target.JournalValueSetterCount).IsEqualTo(0);
        await Assert.That(target.OrdinaryValueSetterCount).IsEqualTo(0);
    }

    /// <summary>Loads an ordinary property element while consuming a skipped journaled object graph.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipJournaledPropertyConsumesNestedGraphWithoutConstructingIt()
    {
        const string markup = $"<local:JournalOverrideTarget {FixtureNamespaces} xmlns:{XamlPrefix}=\"{XamlNamespace}\">"
            + $"<local:JournalOverrideTarget.{JournalGraphValuePropertyName}><local:JournalThrowingValue>"
            + $"<local:JournalThrowingValue.Child><Binding {BindingSourceAttributeName}=\"{NestedBindingValue}\" />"
            + "</local:JournalThrowingValue.Child></local:JournalThrowingValue>"
            + $"</local:JournalOverrideTarget.{JournalGraphValuePropertyName}>"
            + $"<local:JournalOverrideTarget.{OrdinaryValuePropertyName}>{OrdinaryValue}"
            + $"</local:JournalOverrideTarget.{OrdinaryValuePropertyName}></local:JournalOverrideTarget>";
        JournalOverrideTarget target = (JournalOverrideTarget)Load(
            markup,
            skipJournaledProperties: true,
            SharedSchemaContext)!;

        await Assert.That(target.GetValue(JournalTarget.JournalGraphValueProperty)).IsNull();
        await Assert.That(target.GetValue(JournalTarget.OrdinaryValueProperty)).IsEqualTo(OrdinaryValue);
    }

    /// <summary>Assigns a journaled property when the loader is asked to preserve journal state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreserveJournaledPropertyAssignsItsLiteral()
    {
        const string markup = $"<local:JournalTarget {FixtureNamespaces} {JournalValuePropertyName}=\"{JournalValue}\" />";
        JournalTarget target = (JournalTarget)Load(
            markup,
            skipJournaledProperties: false,
            SharedSchemaContext)!;

        await Assert.That(target.GetValue(JournalTarget.JournalValueProperty)).IsEqualTo(JournalValue);
        await Assert.That(target.JournalValueSetterCount).IsEqualTo(0);
    }

    /// <summary>Uses metadata for the concrete element type when deciding whether to skip a property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipDecisionUsesMetadataForConcreteElementType()
    {
        const string markup = $"<local:JournalOverrideTarget {FixtureNamespaces} {JournalValuePropertyName}=\"{JournalValue}\" />";
        JournalOverrideTarget target = (JournalOverrideTarget)Load(
            markup,
            skipJournaledProperties: true,
            SharedSchemaContext)!;

        await Assert.That(((FrameworkPropertyMetadata)JournalTarget.JournalValueProperty.GetMetadata(typeof(JournalTarget))).Journal).IsFalse();
        await Assert.That(((FrameworkPropertyMetadata)JournalTarget.JournalValueProperty.GetMetadata(typeof(JournalOverrideTarget))).Journal).IsTrue();
        await Assert.That(target.GetValue(JournalTarget.JournalValueProperty)).IsEqualTo(JournalTarget.DefaultJournalValue);
    }

    /// <summary>Preserves a top-level binding expression assigned to a journaled dependency property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipJournaledPropertyPreservesTopLevelBinding()
    {
        const string markup = $"<local:JournalOverrideTarget {FixtureNamespaces} {JournalValuePropertyName}=\"{{Binding {BindingSourceAttributeName}={JournalValue}}}\" />";
        JournalOverrideTarget target = (JournalOverrideTarget)Load(
            markup,
            skipJournaledProperties: true,
            SharedSchemaContext)!;

        await Assert.That(target.GetValue(JournalTarget.JournalValueProperty)).IsEqualTo(JournalValue);
        await Assert.That(target.GetBindingExpression(JournalTarget.JournalValueProperty)).IsNotNull();
    }

    /// <summary>Preserves and resolves a top-level dynamic-resource expression assigned to a journaled property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipJournaledPropertyPreservesTopLevelDynamicResource()
    {
        const string markup = $"<local:JournalOverrideTarget {FixtureNamespaces} xmlns:{XamlPrefix}=\"{XamlNamespace}\" "
            + $"{JournalValuePropertyName}=\"{{DynamicResource {JournalResourceKey}}}\">"
            + $"<local:JournalOverrideTarget.Resources><ResourceDictionary><{XamlPrefix}:String "
            + $"{XamlPrefix}:Key=\"{JournalResourceKey}\">{JournalValue}</{XamlPrefix}:String>"
            + "</ResourceDictionary></local:JournalOverrideTarget.Resources></local:JournalOverrideTarget>";
        JournalOverrideTarget target = (JournalOverrideTarget)Load(
            markup,
            skipJournaledProperties: true,
            SharedSchemaContext)!;

        await Assert.That(target.GetValue(JournalTarget.JournalValueProperty)).IsEqualTo(JournalValue);
        await Assert.That(target.ReadLocalValue(JournalTarget.JournalValueProperty)).IsNotEqualTo(DependencyProperty.UnsetValue);
    }

    /// <summary>Allows ordinary CLR property assignment with a generic schema context when the skip flag is set.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GenericSchemaContextDoesNotTreatClrMemberAsWpfJournalMember()
    {
        const string markup = $"<local:JournalOverrideTarget {FixtureNamespaces} {JournalValuePropertyName}=\"{JournalValue}\" />";
        JournalOverrideTarget target = (JournalOverrideTarget)Load(
            markup,
            skipJournaledProperties: true,
            new())!;

        await Assert.That(target.GetValue(JournalTarget.JournalValueProperty)).IsEqualTo(JournalValue);
        await Assert.That(target.JournalValueSetterCount).IsEqualTo(1);
    }

    /// <summary>Creates a real XML XAML reader and invokes the selected loader overload.</summary>
    /// <param name="markup">The XAML document to load.</param>
    /// <param name="skipJournaledProperties">Whether journaled dependency properties should be skipped.</param>
    /// <param name="schemaContext">The schema context to use for markup member resolution.</param>
    /// <returns>The loaded root object.</returns>
    private static object? Load(string markup, bool skipJournaledProperties, XamlSchemaContext schemaContext)
    {
        using XamlXmlReader reader = new(new StringReader(markup), schemaContext);
        return InvokeUnwrapped(
            LoadMethod,
            null,
            reader,
            skipJournaledProperties,
            new Uri(BaseUriText),
            false);
    }

    /// <summary>Finds the internal WPF loader type in the presentation assembly.</summary>
    /// <returns>The WPF XAML loader type.</returns>
    private static Type GetLoaderType() => typeof(FrameworkElement).Assembly.GetType("System.Windows.Markup.WpfXamlLoader", throwOnError: true)!;

    /// <summary>Finds WPF's singleton schema context exposed to its shared XAML readers.</summary>
    /// <returns>The shared WPF schema context.</returns>
    private static XamlSchemaContext GetSharedSchemaContext()
    {
        Type contextType = typeof(FrameworkElement).Assembly.GetType(SharedSchemaContextTypeName, throwOnError: true)!;
        PropertyInfo instanceProperty = contextType.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("The shared WPF schema context singleton was not found.");
        object? instance = instanceProperty.GetValue(null);
        return instance as XamlSchemaContext
            ?? throw new InvalidOperationException("The shared WPF schema context singleton did not contain a schema context.");
    }

    /// <summary>Invokes the loader and rethrows its original exception type.</summary>
    /// <param name="method">The reflected method to invoke.</param>
    /// <param name="target">The method target, or null for a static method.</param>
    /// <param name="arguments">The reflected method arguments.</param>
    /// <returns>The method result.</returns>
    private static object? InvokeUnwrapped(MethodInfo method, object? target, params object?[] arguments)
    {
        try
        {
            return method.Invoke(target, arguments);
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
            throw;
        }
    }
}
