// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks resource block validation, source callbacks and actual factory-local ownership.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>A Source callback can replace the getter result without moving the ongoing population to that result.</summary>
    /// <returns>The actual source phase and same-target accepted mutations.</returns>
    [Test]
    public async Task ResourcePopulationSourceCallbackKeepsTheAcquiredTarget()
    {
        const string contents = """
            <ResourceDictionary Source="memory://population/source"><probe:PopulationEntry x:Key="first" /></ResourceDictionary>
            """;
        const string verify = """
            var view = new View();
            global::System.Windows.ResourceDictionary.RegisterSource(new Uri("memory://population/source"), () =>
            {
                ResourceJournal.SourceSawActive = view.First.Active;
                view.Current = view.Second;
                return new global::System.Windows.ResourceDictionary { ["loaded"] = "source-value" };
            });
            view.InitializeComponent();
            return ResourceJournal.SourceSawActive && view.Gets == 1 && view.First.Count == 2 && view.First.Contains("first") &&
                view.First.Contains("loaded") && view.Second.Count == 0 && view.First.Begins == 1 && view.First.Ends == 1 &&
                view.First.Source?.OriginalString == "memory://population/source";
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(contents), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Wrapper and merged declarations share only their enclosing property's acquired sink.</summary>
    /// <returns>The actual outer and separately constructed merged dictionary contents.</returns>
    [Test]
    public async Task ResourcePopulationMergedAdditionUsesTheSamePropertyTarget()
    {
        const string contents = """
            <ResourceDictionary>
              <probe:PopulationEntry x:Key="first" />
              <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary><probe:PopulationEntry x:Key="merged" /></ResourceDictionary>
              </ResourceDictionary.MergedDictionaries>
            </ResourceDictionary>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Gets == 1 && view.First.Count == 1 && view.First.Contains("first") &&
                view.First.MergedDictionaries.Count == 1 && view.First.MergedDictionaries[0].Contains("merged") &&
                view.First.Begins == 1 && view.First.Ends == 1 && ResourceJournal.Phases.SequenceEqual(new[] { "A", "A" });
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(contents), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Resource reads inside an escaping template factory keep the original live getter expression.</summary>
    /// <returns>The actual changed resource value and post-construction getter call.</returns>
    [Test]
    public async Task ResourcePopulationTemplateLookupRemainsLiveAfterTargetChanges()
    {
        const string contents = "<DataTemplate x:Key=\"row\"><TextBlock Text=\"{StaticResource Accent}\" /></DataTemplate>";
        const string verify = """
            var view = new View(); view.First["Accent"] = "A"; view.Second["Accent"] = "B";
            view.InitializeComponent();
            var template = (global::System.Windows.DataTemplate)view.First["row"];
            if (view.Gets != 1 || view.First.Begins != 1 || view.First.Ends != 1) return false;
            view.Current = view.Second;
            var content = (global::System.Windows.Controls.TextBlock)template.LoadContent();
            return content.Text == "B" && view.Gets == 2 && view.First.Ends == 1 && content.IsInitialized;
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(contents), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Resources inside repeated outer factory invocations acquire independent dictionaries and keep inner lookups live.</summary>
    /// <returns>The actual fresh dictionary phases and later inner-factory lookup.</returns>
    [Test]
    public async Task ResourcePopulationNestedTemplateScopesDoNotCaptureThePopulationTarget()
    {
        const string contents = """
            <DataTemplate x:Key="outer">
              <probe:PopulationFactoryHost>
                <probe:PopulationFactoryHost.Resources>
                  <DataTemplate x:Key="inner"><TextBlock Text="{StaticResource Accent}" /></DataTemplate>
                </probe:PopulationFactoryHost.Resources>
              </probe:PopulationFactoryHost>
            </DataTemplate>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var outer = (global::System.Windows.DataTemplate)view.First["outer"];
            var first = (PopulationFactoryHost)outer.LoadContent();
            var second = (PopulationFactoryHost)outer.LoadContent();
            if (ReferenceEquals(first, second) || first.Gets != 1 || second.Gets != 1 ||
                first.Dictionary.Begins != 1 || first.Dictionary.Ends != 1 || second.Dictionary.Begins != 1 || second.Dictionary.Ends != 1) return false;
            var inner = (global::System.Windows.DataTemplate)first.Dictionary["inner"];
            first.Current = new global::System.Windows.ResourceDictionary { ["Accent"] = "B" };
            var result = (global::System.Windows.Controls.TextBlock)inner.LoadContent();
            return result.Text == "B" && first.Gets == 2 && second.Gets == 1 && view.Gets == 1 && view.First.Ends == 1;
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(contents), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Empty-block detection never bypasses the original resource attribute validation.</summary>
    /// <param name="contents">The empty but invalid resource declaration.</param>
    /// <returns>The actual source diagnostic assertion.</returns>
    [Test]
    [Arguments("<ResourceDictionary Unsupported=\"1\" />")]
    [Arguments("<ResourceDictionary><ResourceDictionary.MergedDictionaries Unsupported=\"1\" /></ResourceDictionary>")]
    public async Task ResourcePopulationEmptyValidationStillRejectsUnsupportedAttributes(string contents)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "ResourcePopulationValidation", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var markup = $$"""
                <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="InitializationFixture.View">
                  <UserControl.Resources>{{contents}}</UserControl.Resources>
                </UserControl>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), markup);
            var error = await Assert.That(() => Compiler.Compile(directory, Path.Combine(directory, "generated"))).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(error);
            await Assert.That(error.Message).Contains("Unsupported resource attribute 'Unsupported'");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Existing Resources inside a real standalone registry factory settle on failure and populate fresh instances on success.</summary>
    /// <returns>The actual generated CreateN and nested resource phase assertions.</returns>
    [Test]
    public async Task ResourcePopulationStandaloneRegistryOwnsOnlyItsNestedAcquiredPhases()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "ResourcePopulationRegistry", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string declarations = """
                xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                xmlns:probe="clr-namespace:InitializationFixture"
                """;
            const string markup = $$"""
                <ResourceDictionary {{declarations}}>
                  <probe:PopulationFactoryHost x:Key="host">
                    <probe:PopulationFactoryHost.Resources>{{ResourcePopulationEntries}}</probe:PopulationFactoryHost.Resources>
                  </probe:PopulationFactoryHost>
                </ResourceDictionary>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "Dictionary.xaml"), markup);
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), $"<UserControl {declarations} x:Class=\"InitializationFixture.View\" />");
            var generated = Path.Combine(directory, "generated");
            Compiler.Compile(directory, generated, "InitializationFixture");
            const string verify = """
                _ = new View(); global::RpfResourceRegistry.Register();
                var source = new Uri("Dictionary.xaml", UriKind.Relative);
                ResourceJournal.Mode = "body-end-error";
                var receiver = new global::System.Windows.ResourceDictionary(); Exception? first = null;
                try { receiver.Source = source; } catch (Exception error) { first = error; }
                var failed = PopulationFactoryHost.Last!;
                if (!ReferenceEquals(first, ResourceJournal.Body) || failed.Gets != 1 || failed.Dictionary.Begins != 1 ||
                    failed.Dictionary.Ends != 1 || failed.Dictionary.Active || !failed.IsInitialized || receiver.Source is not null) return false;
                ResourceJournal.Mode = "stable"; ResourceJournal.Entries = 0;
                receiver.Source = source;
                var next = (PopulationFactoryHost)receiver["host"];
                return !ReferenceEquals(failed, next) && next.Gets == 1 && next.Dictionary.Begins == 1 && next.Dictionary.Ends == 1 &&
                    next.Dictionary.Contains("first") && next.Dictionary.Contains("second") && next.IsInitialized;
                """;
            var support = Path.Combine(directory, "Probe.cs");
            await File.WriteAllTextAsync(support, FixtureSource(verify, ResourcePopulationSupport));
            var output = await CompileAsync(
                directory,
                Path.Combine(generated, "InitializationFixture.View.g.cs"),
                Path.Combine(generated, "RpfResourceRegistry.g.cs"),
                support);
            File.Copy(
                Path.ChangeExtension(typeof(FrameworkInitializationCompilerTests).Assembly.Location, ".runtimeconfig.json"),
                Path.ChangeExtension(output, ".runtimeconfig.json"));
            await Assert.That(await RunFixtureAsync(output)).IsTrue();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
