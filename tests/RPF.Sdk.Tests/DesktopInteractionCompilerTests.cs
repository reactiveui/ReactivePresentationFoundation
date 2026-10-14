// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks desktop-control markup, secret diagnostics and generated C# against the real portable contracts.</summary>
public sealed class DesktopInteractionCompilerTests
{
    /// <summary>The presentation XML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Checks typed desktop properties, safe bindings, brush resources and event adapters together.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesktopControlsEmitBindingsResourcesAndTypedProperties()
    {
        var emitter = EmitDesktopView();
        var source = emitter.Statements.ToString() + emitter.DeferredStatements;
        await Assert.That(source).Contains("new global::System.Windows.Controls.Primitives.RepeatButton()");
        await Assert.That(source).Contains("new global::System.Windows.Controls.Primitives.Thumb()");
        await Assert.That(source).Contains("new global::System.Windows.Controls.GridSplitter()");
        await Assert.That(source).Contains("new global::System.Windows.Controls.PasswordBox()");
        await Assert.That(source).Contains("new global::System.Windows.Controls.Primitives.Popup()");
        await Assert.That(source).Contains("new global::System.Windows.Controls.ToolTip()");
        await Assert.That(source).Contains(".Interval = 25;");
        await Assert.That(source).Contains("SetBinding(\"Delay\"");
        await Assert.That(source).Contains("SetBinding(\"MaxLength\"");
        await Assert.That(source).Contains("SetBinding(\"IsOpen\"");
        await Assert.That(source).Contains("global::System.Windows.Controls.ClickMode.Press");
        await Assert.That(source).Contains("global::System.Windows.Controls.GridResizeDirection.Columns");
        await Assert.That(source).Contains("global::System.Windows.Controls.GridResizeBehavior.PreviousAndNext");
        await Assert.That(source).Contains("global::System.Windows.Controls.Primitives.PlacementMode.Bottom");
        await Assert.That(source).Contains(".Password = \"markup literal\";");
        await Assert.That(source).Contains(".PasswordChar = \"*\"[0];");
        await Assert.That(source).DoesNotContain("PasswordProperty");
        await Assert.That(source).Contains("SetResourceReference(");
        await Assert.That(source).Contains(".SelectionBrush = (global::System.Windows.Media.Brush)");
        await Assert.That(source).Contains(".Click +=");
        await Assert.That(source).Contains(".DragStarted +=");
        await Assert.That(source).Contains(".DragDelta +=");
        await Assert.That(source).Contains(".DragCompleted +=");
        await Assert.That(source).Contains(".PasswordChanged +=");
        await Assert.That(source).Contains(".Opened +=");
        await Assert.That(source).Contains(".Closed +=");
        await Assert.That(source).Contains(".Child =");
        await Assert.That(source).Contains(".ToolTip =");
    }

    /// <summary>Checks explicit popup children and tooltip content property elements retain their separate host contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupAndToolTipPropertyElementsUseChildAndContent()
    {
        var root = XElement.Parse($"""
            <StackPanel xmlns="{PresentationNamespace}">
              <Popup><Popup.Child><TextBlock Text="Popup child" /></Popup.Child></Popup>
              <Button Content="Owner"><Button.ToolTip>
                <ToolTip><ToolTip.Content><TextBlock Text="Tooltip content" /></ToolTip.Content></ToolTip>
              </Button.ToolTip></Button>
            </StackPanel>
            """);
        var emitter = new XamlEmitter(new("PopupContent.xaml"));
        _ = emitter.Emit(root, null, false);
        var source = emitter.Statements.ToString();
        await Assert.That(source).Contains(".Child =");
        await Assert.That(source).Contains(".ToolTip =");
        await Assert.That(source).Contains(".Content =");
        await Assert.That(source).Contains(".Text = \"Popup child\";");
        await Assert.That(source).Contains(".Text = \"Tooltip content\";");
    }

    /// <summary>Checks password binding and invalid mask declarations fail at their source location.</summary>
    /// <param name="attributes">The rejected password attributes.</param>
    /// <param name="diagnostic">The expected diagnostic text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Password=\"{Binding Secret}\"", "cannot be bound")]
    [Arguments("Password=\"{Binding}\"", "cannot be bound")]
    [Arguments("Password=\"{TemplateBinding Secret}\"", "cannot be bound")]
    [Arguments("Password=\"{DynamicResource Secret}\"", "cannot be bound")]
    [Arguments("PasswordChar=\"ab\"", "one UTF-16 character")]
    [Arguments("PasswordChar=\"😀\"", "one UTF-16 character")]
    [Arguments("PasswordChar=\"\"", "one UTF-16 character")]
    public async Task InvalidPasswordMarkupReportsSourceDiagnostics(string attributes, string diagnostic)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var xaml = $"""
                <UserControl xmlns="{PresentationNamespace}"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Test.SecretView">
                  <PasswordBox {attributes} />
                </UserControl>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "SecretView.xaml"), xaml);
            var error = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, Path.Combine(directory, "obj"))).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(error);
            await Assert.That(error.Message).Contains("SecretView.xaml(");
            await Assert.That(error.Message).Contains("error RPF1001:");
            await Assert.That(error.Message).Contains(diagnostic);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Checks numeric attached-property errors retain the original file and attribute line.</summary>
    /// <param name="attributes">The invalid tooltip setting.</param>
    /// <param name="diagnostic">The expected value diagnostic.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ToolTipService.InitialShowDelay=\"-1\"", "non-negative integer")]
    [Arguments("ToolTipService.ShowDuration=\"invalid\"", "non-negative integer")]
    [Arguments("ToolTipService.HorizontalOffset=\"NaN\"", "finite number")]
    [Arguments("ToolTipService.VerticalOffset=\"Infinity\"", "finite number")]
    public async Task InvalidToolTipNumericSettingsRetainOriginalSourceLine(string attributes, string diagnostic)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var xaml = $"""
                <UserControl xmlns="{PresentationNamespace}"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Test.ToolTipSettings">
                  <Button Content="Help" {attributes} />
                </UserControl>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "ToolTipSettings.xaml"), xaml);
            var error = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, Path.Combine(directory, "obj"))).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(error);
            await Assert.That(error.Message).Contains("ToolTipSettings.xaml(3,");
            await Assert.That(error.Message).Contains("error RPF1001:");
            await Assert.That(error.Message).Contains(diagnostic);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Checks attached bindings target the ToolTipService dependency properties in ordinary and template content.</summary>
    /// <param name="template">Whether the element belongs to a template.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ToolTipBindingsUseActualDependencyPropertyOwner(bool template)
    {
        var root = XElement.Parse($$"""
            <Button xmlns="{{PresentationNamespace}}" ToolTipService.IsEnabled="{Binding Enabled}"
                    ToolTipService.InitialShowDelay="{Binding Delay}" ToolTipService.Placement="{Binding Placement}" />
            """);
        var emitter = new XamlEmitter(new("AttachedBindings.xaml"));
        _ = emitter.Emit(root, null, template);
        var source = emitter.Statements.ToString();
        var method = template ? "SetTemplateBinding" : "SetBinding";
        await Assert.That(source).Contains($"{method}(global::System.Windows.Controls.ToolTipService.IsEnabledProperty,");
        await Assert.That(source).Contains($"{method}(global::System.Windows.Controls.ToolTipService.InitialShowDelayProperty,");
        await Assert.That(source).Contains($"{method}(global::System.Windows.Controls.ToolTipService.PlacementProperty,");
        await Assert.That(source).DoesNotContain($"{method}(\"ToolTipService.");
        await Assert.That(source).DoesNotContain("Button.InitialShowDelayProperty");
    }

    /// <summary>Checks attached static resources use typed assignments and dynamic resources retain their actual owner.</summary>
    /// <param name="template">Whether the element belongs to a template.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ToolTipResourcesUseTypedAttachedAssignments(bool template)
    {
        var root = XElement.Parse($$"""
            <Button xmlns="{{PresentationNamespace}}" ToolTipService.InitialShowDelay="{StaticResource Delay}"
                    ToolTipService.ShowDuration="{DynamicResource Duration}" ToolTipService.ToolTip="{StaticResource Help}" />
            """);
        var emitter = new XamlEmitter(new("AttachedResources.xaml"));
        _ = emitter.Emit(root, null, template);
        var source = emitter.Statements.ToString() + emitter.DeferredStatements;
        var assignment = template ? "SetTemplateValue" : "SetValue";
        var resource = template ? "SetTemplateResourceReference" : "SetResourceReference";
        await Assert.That(source).Contains($"{assignment}(global::System.Windows.Controls.ToolTipService.InitialShowDelayProperty, (int)");
        await Assert.That(source).Contains($"{assignment}(global::System.Windows.Controls.ToolTipService.ToolTipProperty, (object)");
        await Assert.That(source).Contains($"{resource}(global::System.Windows.Controls.ToolTipService.ShowDurationProperty, \"Duration\")");
        await Assert.That(source).DoesNotContain("Button.ToolTipService.");
    }

    /// <summary>Compiles event adapters against real portable controls so incompatible event argument types cannot pass textual checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedDesktopViewCompilesWithExactEventHandlerSignatures()
    {
        var emitter = EmitDesktopView();
        var source = DesktopFixtureSource(emitter);
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var input = Path.Combine(directory, "DesktopView.cs");
            await File.WriteAllTextAsync(input, source);
            using var process = new Process
            {
                StartInfo = new("dotnet")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                },
            };
            process.StartInfo.ArgumentList.Add(FindCSharpCompiler());
            process.StartInfo.ArgumentList.Add("-nologo");
            process.StartInfo.ArgumentList.Add("-target:library");
            process.StartInfo.ArgumentList.Add("-nullable:enable");
            process.StartInfo.ArgumentList.Add($"-out:{Path.Combine(directory, "DesktopView.dll")}");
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
#else
            await process.WaitForExitAsync();
#endif
            var diagnostic = await outputTask + await errorTask;
            await Assert.That(diagnostic).DoesNotContain("error CS");
#if NET11_0_OR_GREATER
            await Assert.That(status.Signal).IsNull();
            await Assert.That(status.ExitCode).IsEqualTo(0);
#else
            await Assert.That(process.ExitCode).IsEqualTo(0);
#endif
            await Assert.That(File.Exists(Path.Combine(directory, "DesktopView.dll"))).IsTrue();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Builds code-behind with the exact desktop event delegates and attached service declarations.</summary>
    /// <param name="emitter">The generated desktop initialization statements.</param>
    /// <returns>The independently compilable C# fixture.</returns>
    private static string DesktopFixtureSource(XamlEmitter emitter) => $$"""
            #nullable enable
            namespace DesktopContract;
            public sealed class View : global::System.Windows.Controls.UserControl
            {
                {{emitter.Fields}}
                public View()
                {
                    Resources["InitialDelay"] = 125;
                    Resources["DisplayDuration"] = 5000;
                    Resources["VerticalDisplacement"] = 2.5;
                    {{emitter.Statements}}
                    {{emitter.DeferredStatements}}
                    global::System.Windows.RoutedEventHandler passwordHandler = HandlePasswordChanged;
                    Secret.PasswordChanged += passwordHandler;
                    global::System.Windows.Controls.Primitives.DragStartedEventHandler startedHandler = HandleDragStarted;
                    Grip.DragStarted += startedHandler;
                    global::System.Windows.Controls.Primitives.DragDeltaEventHandler deltaHandler = HandleDragDelta;
                    Splitter.DragDelta += deltaHandler;
                    global::System.Windows.Controls.Primitives.DragCompletedEventHandler completedHandler = HandleDragCompleted;
                    Grip.DragCompleted += completedHandler;
                    global::System.EventHandler popupHandler = HandlePopupOpened;
                    Flyout.Opened += popupHandler;
                    global::System.Windows.RoutedEventHandler toolTipHandler = HandleToolTipOpened;
                    HelpTip.Opened += toolTipHandler;
                }
                private void HandleClick(object sender, global::System.Windows.RoutedEventArgs args) { }
                private void HandleDragStarted(object sender, global::System.Windows.Controls.Primitives.DragStartedEventArgs args) { }
                private void HandleDragDelta(object sender, global::System.Windows.Controls.Primitives.DragDeltaEventArgs args) { }
                private void HandleDragCompleted(object sender, global::System.Windows.Controls.Primitives.DragCompletedEventArgs args) { }
                private void HandlePasswordChanged(object sender, global::System.Windows.RoutedEventArgs args) { }
                private void HandlePopupOpened(object sender, global::System.EventArgs args) { }
                private void HandlePopupClosed(object sender, global::System.EventArgs args) { }
                private void HandleToolTipOpened(object sender, global::System.Windows.RoutedEventArgs args) { }
                private void HandleToolTipClosed(object sender, global::System.Windows.RoutedEventArgs args) { }
            }
            """;

    /// <summary>Emits a view exercising public properties and each distinct desktop event delegate.</summary>
    /// <returns>The emitted source buffers.</returns>
    private static XamlEmitter EmitDesktopView()
    {
        var root = XElement.Parse($$"""
            <UserControl xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <UserControl.Resources>
                <SolidColorBrush x:Key="Accent" Color="#336699" />
                <x:String x:Key="HoverContent">Tooltip resource content</x:String>
                <ControlTemplate x:Key="HoverTemplate" TargetType="Button">
                  <Border ToolTipService.InitialShowDelay="{StaticResource InitialDelay}"
                          ToolTipService.ShowDuration="{DynamicResource DisplayDuration}"
                          ToolTipService.BetweenShowDelay="{Binding Gap}" />
                </ControlTemplate>
              </UserControl.Resources>
              <StackPanel>
                <RepeatButton x:Name="Repeat" Content="Repeat" Delay="{Binding Delay}" Interval="25"
                              ClickMode="Press" Background="{DynamicResource Accent}" Click="HandleClick" />
                <Thumb x:Name="Grip" DragStarted="HandleDragStarted" DragDelta="HandleDragDelta" DragCompleted="HandleDragCompleted" />
                <GridSplitter x:Name="Splitter" ResizeDirection="Columns" ResizeBehavior="PreviousAndNext" ShowsPreview="True"
                              KeyboardIncrement="5" DragIncrement="0.5" DragDelta="HandleDragDelta" />
                <PasswordBox x:Name="Secret" Password="markup literal" PasswordChar="*" MaxLength="{Binding Limit}"
                             SelectionBrush="{StaticResource Accent}" SelectionOpacity="0.5" PasswordChanged="HandlePasswordChanged" />
                <Popup x:Name="Flyout" IsOpen="{Binding FlyoutOpen}" Placement="Bottom" StaysOpen="False" HorizontalOffset="2"
                       Opened="HandlePopupOpened" Closed="HandlePopupClosed">
                  <Popup.Child><TextBlock Text="Flyout" /></Popup.Child>
                </Popup>
                <Button Content="Help"><Button.ToolTip>
                  <ToolTip x:Name="HelpTip" Placement="Right" Opened="HandleToolTipOpened" Closed="HandleToolTipClosed"><TextBlock Text="Help text" /></ToolTip>
                </Button.ToolTip></Button>
                <Button x:Name="ServiceOwner" Content="Service help" ToolTipService.ToolTip="{StaticResource HoverContent}"
                        ToolTipService.InitialShowDelay="{StaticResource InitialDelay}" ToolTipService.ShowDuration="{DynamicResource DisplayDuration}"
                        ToolTipService.BetweenShowDelay="{Binding Gap}" ToolTipService.IsEnabled="{Binding TooltipsEnabled}"
                        ToolTipService.HorizontalOffset="-2.5" ToolTipService.VerticalOffset="{DynamicResource VerticalDisplacement}" />
              </StackPanel>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("DesktopView.xaml"));
        _ = emitter.Emit(root, "this", false);
        return emitter;
    }

    /// <summary>Finds the compiler bundled with an installed SDK without adding a Roslyn package dependency.</summary>
    /// <returns>The C# compiler path.</returns>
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

    /// <summary>Uses the running framework and built portable assemblies, replacing framework facades with their actual portable identities.</summary>
    /// <returns>The compiler metadata references.</returns>
    private static string[] PortableReferences()
    {
        var runtime = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? throw new InvalidOperationException("Runtime compiler references are unavailable.");
        var references = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in runtime.Split(Path.PathSeparator))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        _ = references.Remove("WindowsBase.dll");
        var presentationOutput = Path.GetDirectoryName(typeof(System.Windows.Controls.PasswordBox).Assembly.Location)
            ?? throw new InvalidOperationException("The portable presentation assembly directory is unavailable.");
        foreach (var assembly in Directory.EnumerateFiles(presentationOutput, "*.dll"))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        return [.. references.Values];
    }
}
