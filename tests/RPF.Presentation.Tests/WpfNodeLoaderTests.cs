// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Windows.Markup;
using System.Xaml;
using XamlParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF-specific transformations performed while loading ordinary XAML node streams.</summary>
public sealed class WpfNodeLoaderTests
{
    /// <summary>The presentation XAML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The namespace for XAML language directives.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The namespace for presentation options directives.</summary>
    private const string OptionsNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation/options";

    /// <summary>The outer XML prefix used for nested namespace declarations.</summary>
    private const string NamespacePrefix = "p";

    /// <summary>The XML prefix for presentation options.</summary>
    private const string OptionsPrefix = "options";

    /// <summary>The XML prefix for XAML language directives.</summary>
    private const string XamlPrefix = "x";

    /// <summary>The XML whitespace mode that preserves whitespace.</summary>
    private const string PreserveXmlSpace = "preserve";

    /// <summary>The XML whitespace mode that uses the default behavior.</summary>
    private const string DefaultXmlSpace = "default";

    /// <summary>The textual true value for a XAML directive.</summary>
    private const string TrueValue = "true";

    /// <summary>The textual false value for a XAML directive.</summary>
    private const string FalseValue = "false";

    /// <summary>An unparseable textual value for the shared directive.</summary>
    private const string SharedUnparseableValue = "sometimes";

    /// <summary>The outer namespace used to check nested prefix shadowing.</summary>
    private const string OuterNamespace = "urn:outer";

    /// <summary>The inner namespace used to check nested prefix shadowing.</summary>
    private const string InnerNamespace = "urn:inner";

    /// <summary>The XML source URI supplied to the loader.</summary>
    private const string BaseUriText = "https://example.test/views/page.xaml";

    /// <summary>The markup with a root and nested XML prefix declaration.</summary>
    private const string NamespaceMarkup = $"<Grid xmlns=\"{PresentationNamespace}\" xmlns:{NamespacePrefix}=\"{OuterNamespace}\"><Grid xmlns:{NamespacePrefix}=\"{InnerNamespace}\" /></Grid>";

    /// <summary>The markup with inherited and overridden XML whitespace modes.</summary>
    private const string XmlSpaceMarkup = $"<Grid xmlns=\"{PresentationNamespace}\" xml:space=\"{PreserveXmlSpace}\"><Grid xml:space=\"{DefaultXmlSpace}\" /></Grid>";

    /// <summary>The markup using the dependency-property form of XML whitespace metadata.</summary>
    private const string AttachedXmlSpaceMarkup =
        $"<Grid xmlns=\"{PresentationNamespace}\" xmlns:m=\"clr-namespace:System.Windows.Markup;assembly=PresentationFramework\" " +
        $"m:XmlAttributeProperties.XmlSpace=\"{PreserveXmlSpace}\" />";

    /// <summary>The markup for a frozen root brush.</summary>
    private const string FrozenBrushMarkup =
        $"<SolidColorBrush xmlns=\"{PresentationNamespace}\" " +
        $"xmlns:{OptionsPrefix}=\"{OptionsNamespace}\" Color=\"Red\" " +
        $"{OptionsPrefix}:Freeze=\"{TrueValue}\" />";

    /// <summary>The malformed freeze directive and its known source line.</summary>
    private const string InvalidFreezeMarkup = $"<SolidColorBrush xmlns=\"{PresentationNamespace}\" xmlns:{OptionsPrefix}=\"{OptionsNamespace}\"\n    {OptionsPrefix}:Freeze=\"not-a-boolean\" />";

    /// <summary>The loose resource dictionary containing a shared resource directive.</summary>
    private const string SharedMarkupFormat =
        $"<ResourceDictionary xmlns=\"{PresentationNamespace}\" " +
        $"xmlns:{XamlPrefix}=\"{XamlNamespace}\"><SolidColorBrush {XamlPrefix}:Key=\"brush\" " +
        $"{XamlPrefix}:Shared=\"{{0}}\" Color=\"Red\" /></ResourceDictionary>";

    /// <summary>The first generated persistence identifier.</summary>
    private const int FirstPersistId = 1;

    /// <summary>The second generated persistence identifier.</summary>
    private const int SecondPersistId = 2;

    /// <summary>The expected line number of the malformed directive.</summary>
    private const int InvalidFreezeLineNumber = 2;

    /// <summary>The pre-parsed shared directive markup template.</summary>
    private static readonly CompositeFormat SharedMarkup = CompositeFormat.Parse(SharedMarkupFormat);

    /// <summary>The method that loads an entire reader using WPF node transformations.</summary>
    private static readonly MethodInfo LoadMethod = GetLoaderType().GetMethod(
        nameof(Load),
        BindingFlags.Static | BindingFlags.NonPublic,
        null,
        [typeof(System.Xaml.XamlReader), typeof(Uri), typeof(bool)],
        null)
        ?? throw new InvalidOperationException("The WPF XAML loader entry point was not found.");

    /// <summary>Loads real XML and preserves scoped, sealed namespace dictionaries and an empty namespace map table.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadBuildsStableScopedNamespaceMetadata()
    {
        var root = Load(NamespaceMarkup) as Grid ?? throw new InvalidOperationException("The loaded root was not a Grid.");
        var child = root.Children[0] as Grid ?? throw new InvalidOperationException("The nested object was not a Grid.");
        XmlnsDictionary rootNamespaces = XmlAttributeProperties.GetXmlnsDictionary(root);
        XmlnsDictionary childNamespaces = XmlAttributeProperties.GetXmlnsDictionary(child);
        Hashtable rootMaps = XmlAttributeProperties.GetXmlNamespaceMaps(root);

        await Assert.That(rootNamespaces.Sealed).IsTrue();
        await Assert.That(childNamespaces.Sealed).IsTrue();
        await Assert.That(ReferenceEquals(rootNamespaces, childNamespaces)).IsFalse();
        await Assert.That(rootNamespaces[NamespacePrefix]).IsEqualTo(OuterNamespace);
        await Assert.That(childNamespaces[NamespacePrefix]).IsEqualTo(InnerNamespace);
        await Assert.That(rootNamespaces[NamespacePrefix]).IsEqualTo(OuterNamespace);
        await Assert.That(rootMaps).IsNotNull();
        await Assert.That(rootMaps.Count).IsEqualTo(0);
        await Assert.That(() => rootNamespaces.Add(NamespacePrefix, "urn:changed")).Throws<InvalidOperationException>();
        await Assert.That(rootNamespaces[NamespacePrefix]).IsEqualTo(OuterNamespace);
    }

    /// <summary>Assigns xml:space values to each completed dependency object.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadAttachesXmlSpaceAfterEachObjectCompletes()
    {
        var root = Load(XmlSpaceMarkup) as Grid ?? throw new InvalidOperationException("The loaded root was not a Grid.");
        var child = root.Children[0] as Grid ?? throw new InvalidOperationException("The nested object was not a Grid.");

        await Assert.That(XmlAttributeProperties.GetXmlSpace(root)).IsEqualTo(PreserveXmlSpace);
        await Assert.That(XmlAttributeProperties.GetXmlSpace(child)).IsEqualTo(DefaultXmlSpace);
    }

    /// <summary>Recognizes the WPF dependency-property descriptor for attached XML whitespace.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadRecognizesAttachedXmlSpaceMember()
    {
        Type contextType = typeof(Grid).Assembly.GetType("System.Windows.Baml2006.WpfSharedXamlSchemaContext", true)!;
        var schema = (XamlSchemaContext)contextType.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        using var reader = new XamlXmlReader(new StringReader(AttachedXmlSpaceMarkup), schema);
        var root = (Grid)InvokeUnwrapped(LoadMethod, null, reader, new Uri(BaseUriText), false)!;

        await Assert.That(XmlAttributeProperties.GetXmlSpace(root)).IsEqualTo(PreserveXmlSpace);
    }

    /// <summary>Preserves WPF's failure when final namespace metadata is assigned to a frozen root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrozenRootRejectsFinalNamespaceMetadata()
    {
        await Assert.That(static () => Load(FrozenBrushMarkup)).Throws<InvalidOperationException>();
    }

    /// <summary>Wraps malformed freeze values with source coordinates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidFreezeValueIsWrappedWithSourceCoordinates()
    {
        XamlParseException error = (await Assert.That(static () => Load(InvalidFreezeMarkup)).Throws<XamlParseException>())!;

        await Assert.That(error.LineNumber).IsEqualTo(InvalidFreezeLineNumber);
        await Assert.That(error.LinePosition).IsGreaterThan(0);
    }

    /// <summary>Rejects x:Shared false in loose XAML while allowing forwarded true and unparseable values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedDirectiveRejectsOnlyAnExplicitFalseValue()
    {
        string falseMarkup = string.Format(CultureInfo.InvariantCulture, SharedMarkup, FalseValue);
        XamlParseException error = (await Assert.That(() => Load(falseMarkup)).Throws<XamlParseException>())!;
        await Assert.That(error.Message.Contains("Shared", StringComparison.Ordinal)).IsTrue();

        string trueMarkup = string.Format(CultureInfo.InvariantCulture, SharedMarkup, TrueValue);
        string unparseableMarkup = string.Format(CultureInfo.InvariantCulture, SharedMarkup, SharedUnparseableValue);
        await Assert.That(Load(trueMarkup)).IsNotNull();
        await Assert.That(Load(unparseableMarkup)).IsNotNull();
    }

    /// <summary>Steps each node through loader state and compares its object graph with a complete load.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SteppedStateMatchesFullLoadAndLeavesTheReaderInputOpen()
    {
        TrackingStringReader input = new(NamespaceMarkup);
        using var reader = new XamlXmlReader(input, new XamlXmlReaderSettings { ProvideLineInfo = true });
        object? fullResult = InvokeUnwrapped(LoadMethod, null, reader, new Uri(BaseUriText), false);
        await Assert.That(input.WasDisposed).IsFalse();
        await Assert.That(await input.ReadToEndAsync()).IsEqualTo(string.Empty);

        using var steppedReader = CreateReader(NamespaceMarkup);
        Type stateType = GetLoaderType().Assembly.GetType("System.Windows.Markup.WpfXamlLoaderState", throwOnError: true)!;
        ConstructorInfo constructor = stateType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(System.Xaml.XamlReader), typeof(IStyleConnector)], null)
            ?? throw new InvalidOperationException("The WPF XAML loader state constructor was not found.");
        object state = InvokeUnwrapped(constructor, null, steppedReader, null)!;
        MethodInfo transformMethod = stateType.GetMethod("ReadAndTransformOneNode", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The WPF XAML loader state stepping method was not found.");
        PropertyInfo writerProperty = stateType.GetProperty("Writer", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The WPF XAML loader state writer was not found.");

        int transformedNodeCount = 0;
        while ((bool)InvokeUnwrapped(transformMethod, state)!)
        {
            transformedNodeCount++;
        }

        await Assert.That(transformedNodeCount).IsGreaterThan(0);

        var writer = (XamlObjectWriter)(writerProperty.GetValue(state)
            ?? throw new InvalidOperationException("The state writer was not created."));
        writer.Close();
        object? steppedResult = writer.Result;
        Grid fullRoot = fullResult as Grid ?? throw new InvalidOperationException("The full load did not produce a Grid.");
        Grid steppedRoot = steppedResult as Grid ?? throw new InvalidOperationException("The stepped load did not produce a Grid.");
        Grid fullChild = fullRoot.Children[0] as Grid ?? throw new InvalidOperationException("The full load did not produce a nested Grid.");
        Grid steppedChild = steppedRoot.Children[0] as Grid ?? throw new InvalidOperationException("The stepped load did not produce a nested Grid.");

        await Assert.That(fullRoot.GetType()).IsEqualTo(steppedRoot.GetType());
        await Assert.That(fullRoot.Children.Count).IsEqualTo(steppedRoot.Children.Count);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(steppedRoot)[NamespacePrefix]).IsEqualTo(OuterNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(steppedChild)[NamespacePrefix]).IsEqualTo(InnerNamespace);
        await Assert.That(GetPersistId(fullRoot)).IsEqualTo(FirstPersistId);
        await Assert.That(GetPersistId(fullChild)).IsEqualTo(SecondPersistId);
        await Assert.That(GetPersistId(steppedRoot)).IsEqualTo(FirstPersistId);
        await Assert.That(GetPersistId(steppedChild)).IsEqualTo(SecondPersistId);
        await Assert.That(steppedReader.Read()).IsFalse();
    }

    /// <summary>Invokes the internal loader and unwraps any reflected implementation exception.</summary>
    /// <param name="markup">The XML markup to load.</param>
    /// <returns>The loaded root object.</returns>
    private static object? Load(string markup)
    {
        using var reader = CreateReader(markup);
        return InvokeUnwrapped(LoadMethod, null, reader, new Uri(BaseUriText), false);
    }

    /// <summary>Creates a line-aware XML XAML reader.</summary>
    /// <param name="markup">The XML markup to parse.</param>
    /// <returns>The XAML reader.</returns>
    private static XamlXmlReader CreateReader(string markup) => new(new StringReader(markup), new XamlXmlReaderSettings { ProvideLineInfo = true });

    /// <summary>Finds the internal WPF loader type in the presentation assembly.</summary>
    /// <returns>The WPF loader type.</returns>
    private static Type GetLoaderType() => typeof(Grid).Assembly.GetType("System.Windows.Markup.WpfXamlLoader", throwOnError: true)!;

    /// <summary>Gets a UI element persistence identifier without calling its obsolete property directly.</summary>
    /// <param name="element">The element to inspect.</param>
    /// <returns>The assigned persistence identifier.</returns>
    private static int GetPersistId(UIElement element)
    {
        PropertyInfo property = typeof(UIElement).GetProperty("PersistId", BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException("The UIElement persistence identifier property was not found.");
        return (int)(property.GetValue(element) ?? throw new InvalidOperationException("The UIElement persistence identifier was null."));
    }

    /// <summary>Invokes a reflected method or constructor and rethrows its original exception type.</summary>
    /// <param name="member">The reflected member to invoke.</param>
    /// <param name="target">The target instance, or null for a static method.</param>
    /// <param name="arguments">The invocation arguments.</param>
    /// <returns>The result from the reflected member.</returns>
    private static object? InvokeUnwrapped(MethodBase member, object? target, params object?[] arguments)
    {
        try
        {
            return member switch
            {
                MethodInfo method => method.Invoke(target, arguments),
                ConstructorInfo constructor => constructor.Invoke(arguments),
                _ => throw new ArgumentException("The reflected member must be a method or constructor.", nameof(member))
            };
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Tracks whether the caller-owned markup input is disposed by the loader.</summary>
    private sealed class TrackingStringReader : StringReader
    {
        /// <summary>Initializes a new instance of the <see cref="TrackingStringReader"/> class.</summary>
        /// <param name="markup">The markup text.</param>
        internal TrackingStringReader(string markup)
            : base(markup)
        {
        }

        /// <summary>Gets whether disposal was requested.</summary>
        internal bool WasDisposed { get; private set; }

        /// <summary>Records disposal of the caller-owned input.</summary>
        /// <param name="disposing">Whether managed resources are being disposed.</param>
        protected override void Dispose(bool disposing)
        {
            WasDisposed = true;
            base.Dispose(disposing);
        }
    }
}
