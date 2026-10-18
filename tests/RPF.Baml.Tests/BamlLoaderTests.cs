// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml.Tests;

/// <summary>Verifies genuine SDK compiled markup hydration.</summary>
public sealed class BamlLoaderTests
{
    /// <summary>Stores the generated fixture name.</summary>
    private const string FixtureTextName = "ProbeText";

    /// <summary>Stores the fixture folder.</summary>
    private const string FixtureFolder = "Fixtures";

    /// <summary>Stores the fixture file.</summary>
    private const string FixtureFile = "fixture.baml";

    /// <summary>Stores the fixture child count.</summary>
    private const int FixtureChildCount = 2;

    /// <summary>Stores the documented Microsoft BAML header size.</summary>
    private const int BamlHeaderSize = 28;

    /// <summary>Stores an invalid protocol record identifier.</summary>
    private const byte UnknownRecord = byte.MaxValue;

    /// <summary>Stores the type metadata record identifier.</summary>
    private const byte TypeMetadataRecord = 29;

    /// <summary>Stores an invalid record size.</summary>
    private const byte InvalidRecordSize = 127;

    /// <summary>Compiles and activates an original binary through its connector contract.</summary>
    /// <returns>The hydrated child count.</returns>
    [System.Runtime.Versioning.SupportedOSPlatform("windows7.0")]
    public static int ActivateTypedSdkConnector()
    {
        PresentationRuntime.ComponentLoader = new BamlComponentLoader();
        IComponentConnector connector = new PrecompiledMicrosoftControl();
        return ((StackPanel)((UserControl)connector).Content!).Children.Count;
    }

    /// <summary>Activates the unchanged Microsoft SDK compiled component in the current isolated context.</summary>
    /// <returns>The fixture child count when names and content were connected.</returns>
    public static int ActivateOriginalSdkControl()
    {
        PresentationRuntime.ComponentLoader = new BamlComponentLoader();
        var context = AssemblyLoadContext.GetLoadContext(typeof(BamlLoaderTests).Assembly) ?? throw new InvalidOperationException();
        var assembly = context.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "GenuineWpfFixture.dll"));
        var type = assembly.GetType(nameof(PrecompiledMicrosoftControl), throwOnError: true) ?? throw new TypeLoadException();
        var component = Activator.CreateInstance(type) as UserControl ?? throw new InvalidOperationException("The SDK component root could not be created.");
        var panel = component.Content as StackPanel ?? throw new InvalidOperationException("The SDK component content was not loaded.");
        var text = panel.Children[0] as TextBlock ?? throw new InvalidOperationException("The SDK text element was not loaded.");
        var generatedField = type.GetField(FixtureTextName, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(component);
        if (text.Text != "Genuine Microsoft compiled BAML" || !ReferenceEquals(generatedField, text) || !ReferenceEquals(component.FindName(FixtureTextName), text))
        {
            throw new InvalidOperationException("The generated SDK connector did not hydrate text and names correctly.");
        }

        return panel.Children.Count;
    }

    /// <summary>Runs the untouched SDK DLL constructor and generated InitializeComponent.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ActivatesOriginalSdkBinary()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(typeof(BamlLoaderTests).Assembly, typeof(BamlLoaderTests).FullName!, nameof(ActivateOriginalSdkControl));
        await Assert.That(result).IsEqualTo(FixtureChildCount);
    }

    /// <summary>Uses the original System.Xaml public-key identity without rewriting the binary.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ActivatesTypedOriginalConnector()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(typeof(BamlLoaderTests).Assembly, typeof(BamlLoaderTests).FullName!, nameof(ActivateTypedSdkConnector));
        await Assert.That(result).IsEqualTo(FixtureChildCount);
    }

    /// <summary>Hydrates the original SDK BAML into an existing root.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task HydratesGenuineMicrosoftSdkBaml()
    {
        var root = new FixtureRoot();
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, FixtureFolder, FixtureFile));
        new BamlComponentLoader().Load(root, stream);
        var panel = (StackPanel)root.Content!;
        await Assert.That(panel.Children.Count).IsEqualTo(FixtureChildCount);
        await Assert.That(((TextBlock)panel.Children[0]).Text).IsEqualTo("Genuine Microsoft compiled BAML");
        await Assert.That(((Button)panel.Children[1]).Content).IsEqualTo("SDK Button");
        await Assert.That(root.Connected).IsEqualTo(panel.Children[0]);
        await Assert.That(root.FindName(FixtureTextName)).IsEqualTo(panel.Children[0]);
    }

    /// <summary>Loads genuine assembly resource data through the generated component URI.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task LoadsGenuineResourceByComponentUri()
    {
        var root = new FixtureRoot();
        new BamlComponentLoader().LoadComponent(root, new("/GenuineWpfFixture;component/precompiledmicrosoftcontrol.xaml", UriKind.Relative));
        await Assert.That(root.Content).IsTypeOf<StackPanel>();
    }

    /// <summary>Loads implicit text records produced by Microsoft SDK.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task LoadsGenuineImplicitText()
    {
        var root = new FixtureRoot();
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, FixtureFolder, "text.baml"));
        new BamlComponentLoader().Load(root, stream);
        var panel = (StackPanel)root.Content!;
        await Assert.That(((TextBlock)panel.Children[0]).Text).IsEqualTo("SDK implicit text");
        await Assert.That(((Button)panel.Children[1]).Content).IsEqualTo("SDK implicit content");
    }

    /// <summary>Reports a missing compiled resource.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ReportsMissingComponent()
    {
        await Assert.That(static () => new BamlComponentLoader().LoadComponent(new FixtureRoot(), new("missing.xaml", UriKind.Relative)))
            .Throws<FileNotFoundException>();
    }

    /// <summary>Rejects invalid compiled markup signatures.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task RejectsInvalidSignature()
    {
        await using var stream = new MemoryStream(new byte[sizeof(int)]);
        await Assert.That(() => new BamlComponentLoader().Load(new FixtureRoot(), stream)).Throws<InvalidDataException>();
    }

    /// <summary>Reports a truncated document.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task RejectsTruncatedDocument()
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixtureFolder, FixtureFile));
        await using var stream = new MemoryStream(bytes[..^1]);
        await Assert.That(() => new BamlComponentLoader().Load(new FixtureRoot(), stream)).Throws<InvalidDataException>();
    }

    /// <summary>Reports unknown records with a portable compatibility diagnostic.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ReportsUnsupportedRecord()
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixtureFolder, FixtureFile));
        await using var stream = new MemoryStream([.. bytes[..BamlHeaderSize], UnknownRecord]);
        await Assert.That(() => new BamlComponentLoader().Load(new FixtureRoot(), stream)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects records that extend past the supplied data.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task RejectsRecordOutsideStream()
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixtureFolder, FixtureFile));
        await using var stream = new MemoryStream([.. bytes[..BamlHeaderSize], TypeMetadataRecord, InvalidRecordSize]);
        await Assert.That(() => new BamlComponentLoader().Load(new FixtureRoot(), stream)).Throws<InvalidDataException>();
    }

    /// <summary>Captures generated component connections.</summary>
    private sealed class FixtureRoot : UserControl, IComponentConnector
    {
        /// <summary>Gets the connected element.</summary>
        public object? Connected { get; private set; }

        /// <inheritdoc/>
        public void InitializeComponent()
        {
        }

        /// <inheritdoc/>
        public void Connect(int connectionId, object target) => Connected = target;
    }
}
