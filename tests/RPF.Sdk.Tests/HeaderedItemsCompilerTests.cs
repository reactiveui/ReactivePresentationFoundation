// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks HeaderedItemsControl markup against its real header and inherited item contracts.</summary>
[NotInParallel(GeneratedFixtureConcurrency.CompilerProcess)]
public sealed class HeaderedItemsCompilerTests
{
    /// <summary>The portable presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Declares independent header and item templates and a read-only header-state trigger.</summary>
    private const string ViewResources = """
        <DataTemplate x:Key="HeaderTemplate"><TextBlock Text="{Binding}" /></DataTemplate>
        <DataTemplate x:Key="ItemTemplate"><TextBlock Text="{Binding}" /></DataTemplate>
        <DataTemplateSelector x:Key="Selector" />
        <x:String x:Key="Format">Header: {0}</x:String>
        <Style x:Key="HeaderState" TargetType="HeaderedItemsControl">
          <Setter Property="HeaderStringFormat" Value="Header: {0}" />
          <Style.Triggers><Trigger Property="HasHeader" Value="True"><Setter Property="IsEnabled" Value="True" /></Trigger></Style.Triggers>
        </Style>
        <ControlTemplate x:Key="HeaderControl" TargetType="HeaderedItemsControl">
          <StackPanel>
            <HeaderedItemsControl Header="{TemplateBinding Header}" HeaderTemplate="{TemplateBinding HeaderTemplate}"
                                 HeaderTemplateSelector="{TemplateBinding HeaderTemplateSelector}" HeaderStringFormat="{TemplateBinding HeaderStringFormat}"
                                 ItemsSource="{Binding Items}" IsTextSearchEnabled="True" />
            <TextBlock Text="{TemplateBinding HasHeader}" />
          </StackPanel>
        </ControlTemplate>
        """;

    /// <summary>Declares visual and data headers alongside independent item collections and inherited event handlers.</summary>
    private const string ViewItems = """
        <HeaderedItemsControl x:Name="BoundHeader" Header="{Binding Header}" HeaderTemplate="{Binding HeaderTemplate}"
                             HeaderTemplateSelector="{Binding Selector}" HeaderStringFormat="{Binding Format}" ItemsSource="{Binding Items}"
                             ItemTemplate="{StaticResource ItemTemplate}" IsTextSearchEnabled="True" IsTextSearchCaseSensitive="False"
                             Loaded="HandleLoaded" Unloaded="HandleUnloaded" KeyDown="HandleKeyDown" TextInput="HandleTextInput" />
        <HeaderedItemsControl x:Name="VisualHeader" Style="{StaticResource HeaderState}">
          <HeaderedItemsControl.Header><TextBlock Text="Visual header" /></HeaderedItemsControl.Header>
          <HeaderedItemsControl.HeaderTemplate><DataTemplate><TextBlock Text="{Binding}" /></DataTemplate></HeaderedItemsControl.HeaderTemplate>
          <HeaderedItemsControl.HeaderTemplateSelector><DataTemplateSelector /></HeaderedItemsControl.HeaderTemplateSelector>
          <HeaderedItemsControl.HeaderStringFormat><x:String>Header: {0}</x:String></HeaderedItemsControl.HeaderStringFormat>
          <HeaderedItemsControl.Items><TextBlock Text="Explicit item" /></HeaderedItemsControl.Items>
          <TextBlock Text="Implicit item" />
        </HeaderedItemsControl>
        <HeaderedItemsControl Header="{DynamicResource Header}" HeaderTemplate="{StaticResource HeaderTemplate}"
                             HeaderTemplateSelector="{DynamicResource Selector}" HeaderStringFormat="{StaticResource Format}"
                             ItemsSource="{StaticResource Items}" DisplayMemberPath="{StaticResource DisplayPath}"
                             IsTextSearchEnabled="{StaticResource SearchEnabled}" IsTextSearchCaseSensitive="{DynamicResource SearchCase}" />
        <HeaderedItemsControl Header="Template owner" Template="{StaticResource HeaderControl}" />
        <TextBlock Text="{Binding HasHeader, ElementName=BoundHeader}" />
        """;

    /// <summary>Header property elements remain separate from explicit and implicit item collections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderPropertyElementsUseIndependentHeaderAndItemSlots()
    {
        const int CollectionSegments = 3;
        var element = XElement.Parse($$"""
            <HeaderedItemsControl xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <HeaderedItemsControl.Header><TextBlock Text="Header visual" /></HeaderedItemsControl.Header>
              <HeaderedItemsControl.HeaderTemplate><DataTemplate><TextBlock Text="{Binding}" /></DataTemplate></HeaderedItemsControl.HeaderTemplate>
              <HeaderedItemsControl.HeaderTemplateSelector><DataTemplateSelector /></HeaderedItemsControl.HeaderTemplateSelector>
              <HeaderedItemsControl.HeaderStringFormat><x:String>Header: {0}</x:String></HeaderedItemsControl.HeaderStringFormat>
              <HeaderedItemsControl.Items><TextBlock Text="Explicit item" /></HeaderedItemsControl.Items>
              <TextBlock Text="Implicit item" />
            </HeaderedItemsControl>
            """);
        var emitter = new XamlEmitter(new("HeaderSlots.xaml"));
        _ = emitter.Emit(element, null, false);
        var source = emitter.Statements.ToString();
        var collectionSegments = source.Split(".Items.Add(").Length;
        await Assert.That(source).Contains("new global::System.Windows.Controls.HeaderedItemsControl()");
        await Assert.That(source).Contains(".Header =");
        await Assert.That(source).Contains(".HeaderTemplate =");
        await Assert.That(source).Contains(".HeaderTemplateSelector =");
        await Assert.That(source).Contains(".HeaderStringFormat = \"Header: {0}\";");
        await Assert.That(collectionSegments).IsEqualTo(CollectionSegments);
        await Assert.That(source).DoesNotContain(".Content =");
        await Assert.That(source).DoesNotContain("HeaderedContentControl.HeaderProperty");
    }

    /// <summary>Resource assignments use the resolved control's header properties and inherited item fields in either value layer.</summary>
    /// <param name="template">Whether these declarations belong to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HeaderAndInheritedItemResourcesKeepTheirActualOwner(bool template)
    {
        var element = XElement.Parse($$"""
            <HeaderedItemsControl xmlns="{{PresentationNamespace}}" Header="{DynamicResource Header}"
                 HeaderTemplate="{StaticResource HeaderTemplate}" HeaderTemplateSelector="{DynamicResource Selector}"
                 HeaderStringFormat="{StaticResource Format}" ItemsSource="{DynamicResource Items}"
                 DisplayMemberPath="{StaticResource DisplayPath}" IsTextSearchEnabled="{StaticResource SearchEnabled}"
                 IsTextSearchCaseSensitive="{DynamicResource SearchCase}" />
            """);
        var emitter = new XamlEmitter(new("HeaderResources.xaml"));
        _ = emitter.Emit(element, null, template);
        var source = emitter.Statements.ToString() + emitter.DeferredStatements;
        var resource = template ? "SetTemplateResourceReference" : "SetResourceReference";
        var assignment = template
            ? "SetTemplateValue(global::System.Windows.Controls.HeaderedItemsControl.HeaderTemplateProperty, (global::System.Windows.DataTemplate)"
            : ".HeaderTemplate = (global::System.Windows.DataTemplate)";
        await Assert.That(source).Contains($"{resource}(global::System.Windows.Controls.HeaderedItemsControl.HeaderProperty,");
        await Assert.That(source).Contains($"{resource}(global::System.Windows.Controls.HeaderedItemsControl.HeaderTemplateSelectorProperty,");
        await Assert.That(source).Contains($"{resource}(global::System.Windows.Controls.HeaderedItemsControl.ItemsSourceProperty,");
        await Assert.That(source).Contains("(global::System.Windows.DataTemplate)");
        await Assert.That(source).Contains("(string)");
        await Assert.That(source).Contains("(bool)");
        await Assert.That(source).Contains(assignment);
        await Assert.That(source).DoesNotContain("HeaderedContentControl.");
    }

    /// <summary>HasHeader is an observable Boolean trigger source while all header bindings remain assignable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderBindingsInheritedEventsAndReadOnlyTriggerSourcesCompile()
    {
        var emitter = EmitView(false);
        var source = emitter.Statements.ToString();
        await Assert.That(source).Contains("SetBinding(\"Header\"");
        await Assert.That(source).Contains("SetBinding(\"HeaderTemplate\"");
        await Assert.That(source).Contains("SetBinding(\"HeaderTemplateSelector\"");
        await Assert.That(source).Contains("SetBinding(\"HeaderStringFormat\"");
        await Assert.That(source).Contains("SetBinding(\"ItemsSource\"");
        await Assert.That(source).Contains(".Loaded +=");
        await Assert.That(source).Contains(".Unloaded +=");
        await Assert.That(source).Contains(".KeyDown +=");
        await Assert.That(source).Contains(".TextInput +=");
        await Assert.That(source).Contains("Property = global::System.Windows.Controls.HeaderedItemsControl.HasHeaderProperty");
        await Assert.That(source).Contains("Value = true;");
        await Assert.That(source).Contains("new global::System.Windows.Data.Binding(\"HasHeader\")");
    }

    /// <summary>Read-only state rejects literal, binding, resource, property-element, and style-setter writes at their original source location.</summary>
    /// <param name="declaration">The rejected control or resource declaration.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<HeaderedItemsControl HasHeader=\"True\" />")]
    [Arguments("<HeaderedItemsControl HasHeader=\"{Binding Present}\" />")]
    [Arguments("<HeaderedItemsControl HasHeader=\"{TemplateBinding Present}\" />")]
    [Arguments("<HeaderedItemsControl HasHeader=\"{StaticResource Present}\" />")]
    [Arguments("<HeaderedItemsControl HasHeader=\"{DynamicResource Present}\" />")]
    [Arguments("<HeaderedItemsControl><HeaderedItemsControl.HasHeader><x:Boolean>True</x:Boolean></HeaderedItemsControl.HasHeader></HeaderedItemsControl>")]
    [Arguments("<UserControl.Resources><Style TargetType=\"HeaderedItemsControl\"><Setter Property=\"HasHeader\" Value=\"True\" /></Style></UserControl.Resources>")]
    [Arguments("""
        <UserControl.Resources><Style TargetType="Button"><Setter Property="HeaderedItemsControl.HasHeader" Value="True" /></Style></UserControl.Resources>
        """)]
    [Arguments("""
        <UserControl.Resources><Style TargetType="HeaderedItemsControl"><Style.Triggers><Trigger Property="IsEnabled" Value="True">
        <Setter Property="HasHeader" Value="True" /></Trigger></Style.Triggers></Style></UserControl.Resources>
        """)]
    [Arguments("""
        <UserControl.Resources><ControlTemplate x:Key="Invalid" TargetType="Button"><HeaderedItemsControl x:Name="Owner" />
        <ControlTemplate.Triggers><Trigger Property="IsEnabled" Value="True"><Setter TargetName="Owner" Property="HasHeader" Value="True" /></Trigger>
        </ControlTemplate.Triggers></ControlTemplate></UserControl.Resources>
        """)]
    public async Task ReadOnlyHeaderAssignmentsReportSourceDiagnostics(string declaration)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var source = $$"""
                <UserControl xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="HeaderedContract.ReadOnlyView">
                  {{declaration}}
                </UserControl>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "ReadOnlyHeader.xaml"), source);
            var failure = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, Path.Combine(directory, "obj"))).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(failure);
            await Assert.That(failure.Message).Contains("ReadOnlyHeader.xaml(");
            await Assert.That(failure.Message).Contains("error RPF1001:");
            await Assert.That(failure.Message).Contains("HasHeader is read-only.");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Generated initialization code compiles against actual portable declarations, including inherited events and template value layers.</summary>
    /// <param name="template">Whether the outer declarations use template values.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GeneratedHeaderedViewCompilesAgainstActualPortableContracts(bool template)
    {
        var emitter = EmitView(template);
        var result = await CompileGeneratedSource(FixtureSource(emitter));
        await Assert.That(result.Diagnostics).DoesNotContain("error CS");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.AssemblyExists).IsTrue();
    }

    /// <summary>Builds a view containing headers, items, source bindings, resources, styles, and owner-relative templates.</summary>
    /// <param name="template">Whether the outer declarations use template values.</param>
    /// <returns>The generated source buffers.</returns>
    private static XamlEmitter EmitView(bool template)
    {
        var root = XElement.Parse($$"""
            <UserControl xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <UserControl.Resources>
                {{ViewResources}}
              </UserControl.Resources>
              <StackPanel>
                {{ViewItems}}
              </StackPanel>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("HeaderedView.xaml"));
        _ = emitter.Emit(root, "this", template);
        return emitter;
    }

    /// <summary>Combines generated statements with exact inherited portable event argument types.</summary>
    /// <param name="emitter">The generated view.</param>
    /// <returns>An independently compilable fixture.</returns>
    private static string FixtureSource(XamlEmitter emitter) => $$"""
        #nullable enable
        namespace HeaderedContract;
        public sealed class View : global::System.Windows.Controls.UserControl
        {
            {{emitter.Fields}}
            public View()
            {
                Resources["Header"] = "Resource header";
                Resources["Items"] = new string[] { "First", "Second" };
                Resources["DisplayPath"] = "Length";
                Resources["SearchEnabled"] = true;
                Resources["SearchCase"] = false;
                {{emitter.Statements}}
                {{emitter.DeferredStatements}}
            }
            private void HandleLoaded(object sender, global::System.Windows.RoutedEventArgs args) { }
            private void HandleUnloaded(object sender, global::System.Windows.RoutedEventArgs args) { }
            private void HandleKeyDown(object sender, global::System.Windows.Input.KeyEventArgs args) { }
            private void HandleTextInput(object sender, global::System.Windows.Input.TextCompositionEventArgs args) { }
        }
        """;

    /// <summary>Runs the installed C# compiler on the generated fixture without a Roslyn package dependency.</summary>
    /// <param name="source">The complete generated fixture.</param>
    /// <returns>The exit status, diagnostics, and assembly existence.</returns>
    private static async Task<(int ExitCode, string Diagnostics, bool AssemblyExists)> CompileGeneratedSource(string source)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var input = Path.Combine(directory, "HeaderedView.cs");
            var output = Path.Combine(directory, "HeaderedView.dll");
            await File.WriteAllTextAsync(input, source);
            using var process = new Process { StartInfo = new("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true } };
            process.StartInfo.ArgumentList.Add(FindCSharpCompiler());
            process.StartInfo.ArgumentList.Add("-nologo");
            process.StartInfo.ArgumentList.Add("-target:library");
            process.StartInfo.ArgumentList.Add("-nullable:enable");
            process.StartInfo.ArgumentList.Add($"-out:{output}");
            foreach (var reference in PortableReferences())
            {
                process.StartInfo.ArgumentList.Add($"-reference:{reference}");
            }

            process.StartInfo.ArgumentList.Add(input);
            _ = process.Start();
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync();
            if (status.Signal is not null || status.Canceled)
            {
                throw new InvalidOperationException("The C# compiler process did not exit normally.");
            }

            var exitCode = status.ExitCode;
#else
            await process.WaitForExitAsync();
            var exitCode = process.ExitCode;
#endif
            var diagnostics = await outputTask + await errorTask;
            return (exitCode, diagnostics, File.Exists(output));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Finds the most recent C# compiler installed beside the active runtime.</summary>
    /// <returns>The compiler assembly path.</returns>
    private static string FindCSharpCompiler()
    {
        var runtime = new DirectoryInfo(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory());
        var sdk = Path.Combine(runtime.Parent?.Parent?.Parent?.FullName ?? throw new InvalidOperationException("The .NET installation root is unavailable."), "sdk");
        string? selected = null;
        var selectedVersion = new Version();
        foreach (var directory in Directory.EnumerateDirectories(sdk))
        {
            var version = Version.Parse(Path.GetFileName(directory).Split('-')[0]);
            var compiler = Path.Combine(directory, "Roslyn", "bincore", "csc.dll");
            if (version <= selectedVersion || !File.Exists(compiler))
            {
                continue;
            }

            selected = compiler;
            selectedVersion = version;
        }

        return selected ?? throw new InvalidOperationException("An installed SDK C# compiler is required.");
    }

    /// <summary>References the running framework plus actual portable presentation assemblies.</summary>
    /// <returns>The metadata reference paths.</returns>
    private static string[] PortableReferences()
    {
        var runtime = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? throw new InvalidOperationException("Runtime compiler references are unavailable.");
        var references = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in runtime.Split(Path.PathSeparator))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        _ = references.Remove("WindowsBase.dll");
        var presentation = Path.GetDirectoryName(typeof(System.Windows.Controls.HeaderedItemsControl).Assembly.Location)
            ?? throw new InvalidOperationException("The portable presentation assembly directory is unavailable.");
        foreach (var assembly in Directory.EnumerateFiles(presentation, "*.dll"))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        return [.. references.Values];
    }
}
