// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Sdk.Tests;

/// <summary>Exercises real emitted failure settlement without replacing its initialization calls.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>The independently authored callback and initialization recording fixture.</summary>
    private const string FailureSupport = """
        internal static class Journal
        {
            internal static readonly Exception Body = new InvalidOperationException("body-sentinel");
            internal static readonly Exception End = new InvalidOperationException("end-sentinel");
            internal static readonly Exception Constructor = new InvalidOperationException("constructor-sentinel");
            internal static readonly Exception Begin = new InvalidOperationException("begin-sentinel");
            internal static bool ThrowBody;
            internal static bool ThrowEnd;
            internal static bool TrackRootEarly;
            internal static string EarlyFailure = "";
            internal static int RootBegins;
            internal static int RootEnds;
            internal static int ProbeEnds;
            internal static int TemplateEnds;
            internal static bool ReadySawUnset;
            internal static readonly List<string> Order = new();
            internal static readonly List<ProbeElement> Elements = new();
        }
        public class Probe : global::System.ComponentModel.ISupportInitialize
        {
            public Probe()
            {
                if (Journal.EarlyFailure == "constructor") throw Journal.Constructor;
            }
            public string Label { get; set; } = "child";
            public double Value
            {
                set { if (Journal.ThrowBody) throw Journal.Body; }
            }
            public void BeginInit()
            {
                if (Journal.EarlyFailure == "begin") throw Journal.Begin;
            }
            public void EndInit()
            {
                Journal.ProbeEnds++;
                Journal.Order.Add(Label);
                if (Journal.ThrowEnd) throw Journal.End;
            }
        }
        public sealed class Parent : Probe, global::System.Windows.Markup.IAddChild
        {
            public Parent() { Label = "parent"; }
            public void AddChild(object value) { }
            public void AddText(string value) { }
        }
        public sealed class ProbeElement : global::System.Windows.Controls.TextBlock
        {
            public static readonly global::System.Windows.DependencyProperty ValueProperty = global::System.Windows.DependencyProperty.Register(
                "Value", typeof(double), typeof(ProbeElement), new global::System.Windows.PropertyMetadata(0d, static (owner, args) =>
                { if (Journal.ThrowBody) throw Journal.Body; }));
            public ProbeElement() { Journal.Elements.Add(this); }
            public double Value
            {
                get => (double)GetValue(ValueProperty);
                set => SetValue(ValueProperty, value);
            }
            public override void EndInit() { Journal.TemplateEnds++; base.EndInit(); if (Journal.ThrowEnd) throw Journal.End; }
        }
        public partial class View
        {
            public View() { if (Journal.TrackRootEarly) Initialized += OnReady; }
            public override void BeginInit()
            {
                Journal.RootBegins++;
                if (Journal.EarlyFailure == "root-begin") throw Journal.Begin;
                base.BeginInit();
            }
            public override void EndInit()
            {
                Journal.RootEnds++;
                Journal.Order.Add("root");
                base.EndInit();
            }
            private void OnTemplateReady(object sender, EventArgs e)
            {
                if (Journal.ThrowEnd) throw Journal.End;
                InitializeComponent();
            }
        }
        """;

    /// <summary>Preserves the first body or completion error and attempts each acquired completion once.</summary>
    /// <param name="bodyFails">Whether the real generated property setter throws.</param>
    /// <param name="endFails">Whether the real generated completion callback throws.</param>
    /// <returns>The actual compiled consumer assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task InitializationFailureKeepsFirstErrorAndCompletesOnce(bool bodyFails, bool endFails)
    {
        const string markup = """
            <UserControl xmlns:probe="clr-namespace:InitializationFixture">
              <UserControl.Resources><probe:Probe x:Key="item" Value="1" /></UserControl.Resources>
            </UserControl>
            """;
        var verify = $$"""
            Journal.ThrowBody = {{bodyFails.ToString().ToLowerInvariant()}};
            Journal.ThrowEnd = {{endFails.ToString().ToLowerInvariant()}};
            Journal.TrackRootEarly = true;
            var view = new View();
            Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            var expected = Journal.ThrowBody ? Journal.Body : Journal.ThrowEnd ? Journal.End : null;
            return ReferenceEquals(first, expected) && Journal.RootBegins == 1 && Journal.RootEnds == 1 &&
                Journal.ProbeEnds == 1 && view.IsInitialized && view._events.SequenceEqual(new[] { "root" });
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport)).IsTrue();
    }

    /// <summary>A constructor or Begin failure acquires no child completion obligation.</summary>
    /// <param name="failure">The original acquisition failure site.</param>
    /// <returns>The actual original-exception and ancestor-cleanup assertions.</returns>
    [Test]
    [Arguments("constructor")]
    [Arguments("begin")]
    public async Task InitializationAcquisitionFailureOnlySettlesAcquiredAncestors(string failure)
    {
        const string markup = """
            <UserControl xmlns:probe="clr-namespace:InitializationFixture" Initialized="OnReady">
              <UserControl.Resources><probe:Probe x:Key="item" /></UserControl.Resources>
            </UserControl>
            """;
        var verify = $$"""
            Journal.EarlyFailure = "{{failure}}";
            var view = new View();
            Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            var expected = Journal.EarlyFailure == "constructor" ? Journal.Constructor : Journal.Begin;
            return ReferenceEquals(first, expected) && Journal.ProbeEnds == 0 &&
                Journal.RootBegins == 1 && Journal.RootEnds == 1 && view.IsInitialized;
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport)).IsTrue();
    }

    /// <summary>Nested throwing cleanup remains child-before-parent while the first property error survives.</summary>
    /// <returns>The actual order and original-error assertions.</returns>
    [Test]
    public async Task InitializationFailureSettlesNestedScopesInReverseAcquisitionOrder()
    {
        const string markup = """
            <UserControl xmlns:probe="clr-namespace:InitializationFixture" Initialized="OnReady">
              <probe:Parent><probe:Probe Value="1" /></probe:Parent>
            </UserControl>
            """;
        const string verify = """
            Journal.ThrowBody = true;
            Journal.ThrowEnd = true;
            var view = new View();
            Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            return ReferenceEquals(first, Journal.Body) && Journal.ProbeEnds == 2 && Journal.RootEnds == 1 &&
                Journal.Order.SequenceEqual(new[] { "child", "parent", "root" }) && view.IsInitialized;
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport)).IsTrue();
    }

    /// <summary>A throwing outer acquisition does not manufacture an End for a phase that was never acquired.</summary>
    /// <returns>The actual original-error and zero-completion assertions.</returns>
    [Test]
    public async Task InitializationFailureBeforeOuterAcquisitionHasNoCleanup()
    {
        const string markup = "<UserControl Initialized=\"OnReady\" />";
        const string verify = """
            Journal.EarlyFailure = "root-begin";
            var view = new View();
            Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            return ReferenceEquals(first, Journal.Begin) && Journal.RootBegins == 1 && Journal.RootEnds == 0 && !view.IsInitialized;
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport)).IsTrue();
    }

    /// <summary>Completion clears its own cleanup slot before a callback starts a new user-owned phase and throws.</summary>
    /// <returns>The actual original-error, no-retry and explicit user-phase closure assertions.</returns>
    [Test]
    public async Task InitializationFailureDoesNotConsumeReentrantCompletionPhase()
    {
        const string markup = "<UserControl Initialized=\"OnReopenRoot\" />";
        const string verify = """
            var view = new View();
            Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            if (!ReferenceEquals(first, Journal.End) || Journal.RootBegins != 2 || Journal.RootEnds != 1) return false;
            view.EndInit();
            return Journal.RootEnds == 2 && view.IsInitialized;
            """;
        const string support = """
            public partial class View
            {
                private void OnReopenRoot(object sender, EventArgs e)
                {
                    BeginInit();
                    throw Journal.End;
                }
            }
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport + support)).IsTrue();
    }

    /// <summary>Template cleanup belongs to each invocation and cannot retry an already-completed declaring owner.</summary>
    /// <returns>The actual independent-instance and first-error assertions.</returns>
    [Test]
    public async Task InitializationFailureInsideTemplateKeepsFactoryLocalsIndependent()
    {
        const string markup = """
            <UserControl xmlns:probe="clr-namespace:InitializationFixture" Initialized="OnReady">
              <UserControl.Resources>
                <DataTemplate x:Key="row"><probe:ProbeElement Value="1" Initialized="OnTemplateReady" /></DataTemplate>
              </UserControl.Resources>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var template = (global::System.Windows.DataTemplate)view.Resources["row"];
            if (Journal.Elements.Count != 0 || Journal.RootEnds != 1) return false;
            Journal.ThrowBody = true;
            Journal.ThrowEnd = true;
            Exception? first = null;
            try { template.LoadContent(); } catch (Exception error) { first = error; }
            if (!ReferenceEquals(first, Journal.Body) || Journal.Elements.Count != 1 ||
                !Journal.Elements[0].IsInitialized || Journal.TemplateEnds != 1) return false;
            Journal.ThrowBody = false;
            Journal.ThrowEnd = false;
            var second = template.LoadContent();
            return Journal.Elements.Count == 2 && ReferenceEquals(second, Journal.Elements[1]) &&
                !ReferenceEquals(Journal.Elements[0], second) && Journal.Elements[1].IsInitialized &&
                Journal.TemplateEnds == 2 && Journal.RootEnds == 1 && view._events.SequenceEqual(new[] { "root" });
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport)).IsTrue();
    }

    /// <summary>Deferred reads keep their flat locals and original post-End timing, including failure after closure.</summary>
    /// <param name="missing">Whether the original deferred resource lookup fails.</param>
    /// <returns>The actual timing, scope and no-double-End assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializationFailurePreservesDeferredResourceTiming(bool missing)
    {
        var key = missing ? "Missing" : "Accent";
        var markup = $$"""
            <UserControl Initialized="OnDeferredReady">
              <UserControl.Resources><SolidColorBrush x:Key="Accent" Color="Red" /></UserControl.Resources>
              <Border x:Name="Box" Background="{StaticResource {{key}}}" />
            </UserControl>
            """;
        var verify = $$"""
            var view = new View();
            Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            if (!Journal.ReadySawUnset || Journal.RootEnds != 1 || !view.IsInitialized) return false;
            return {{missing.ToString().ToLowerInvariant()}}
                ? first is global::System.Windows.ResourceReferenceKeyNotFoundException failure &&
                    Equals(failure.Key, "Missing") && view.Box.Background is null
                : first is null && ReferenceEquals(view.Box.Background, view.Resources["Accent"]);
            """;
        const string support = """
            public partial class View
            {
                private void OnDeferredReady(object sender, EventArgs e)
                {
                    Journal.ReadySawUnset = Box.Background is null;
                    OnReady(sender, e);
                }
            }
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport + support)).IsTrue();
    }

    /// <summary>A nested factory owns only its own active phases, never its completed declaring factory or page.</summary>
    /// <returns>The actual nested-factory instance and completion-count assertions.</returns>
    [Test]
    public async Task InitializationFailureKeepsNestedFactoriesLexicallyIndependent()
    {
        const string markup = """
            <UserControl xmlns:probe="clr-namespace:InitializationFixture" Initialized="OnReady">
              <UserControl.Resources>
                <DataTemplate x:Key="outer">
                  <probe:FactoryHost>
                    <probe:FactoryHost.Resources>
                      <DataTemplate x:Key="inner">
                        <probe:ProbeElement Value="1" Initialized="OnTemplateReady" />
                      </DataTemplate>
                    </probe:FactoryHost.Resources>
                  </probe:FactoryHost>
                </DataTemplate>
              </UserControl.Resources>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var outer = (global::System.Windows.DataTemplate)view.Resources["outer"];
            var host = (FactoryHost)outer.LoadContent();
            var inner = (global::System.Windows.DataTemplate)host.Resources["inner"];
            if (!host.IsInitialized || FactoryHost.Ends != 1 || Journal.Elements.Count != 0) return false;
            Journal.ThrowBody = true;
            Journal.ThrowEnd = true;
            Exception? first = null;
            try { inner.LoadContent(); } catch (Exception error) { first = error; }
            if (!ReferenceEquals(first, Journal.Body) || Journal.TemplateEnds != 1 || FactoryHost.Ends != 1) return false;
            Journal.ThrowBody = false;
            Journal.ThrowEnd = false;
            var second = inner.LoadContent();
            return Journal.Elements.Count == 2 && ReferenceEquals(second, Journal.Elements[1]) &&
                !ReferenceEquals(second, Journal.Elements[0]) && Journal.TemplateEnds == 2 &&
                FactoryHost.Ends == 1 && Journal.RootEnds == 1;
            """;
        const string support = """
            public sealed class FactoryHost : global::System.Windows.Controls.UserControl
            {
                public static int Ends;
                public override void EndInit() { Ends++; base.EndInit(); }
            }
            """;
        await Assert.That(await ExecuteAsync(markup, verify, FailureSupport + support)).IsTrue();
    }

    /// <summary>Executes actual generated CreateN failure and return paths through the registered standalone resource source.</summary>
    /// <returns>The actual original-error, acquired-only completion and fresh source-result assertions.</returns>
    [Test]
    public async Task InitializationFailureSettlesActualStandaloneRegistryFactory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "RegistrySettlement", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string markup = """
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                    xmlns:probe="clr-namespace:RegistryFixture">
                  <probe:Probe x:Key="entry" Value="1" />
                </ResourceDictionary>
                """;
            await File.WriteAllTextAsync(Path.Combine(directory, "Dictionary.xaml"), markup);
            var generated = Path.Combine(directory, "generated");
            RPF.Xaml.Compiler.Compiler.Compile(directory, generated, "RegistryFixture");
            var support = Path.Combine(directory, "Probe.cs");
            var productDirectory = Path.GetDirectoryName(typeof(FrameworkElement).Assembly.Location) ??
                throw new InvalidOperationException("The current presentation assembly has no directory.");
            await File.WriteAllTextAsync(support, RegistryConsumerSource(productDirectory));
            string[] sources = [.. Directory.EnumerateFiles(generated, "*.g.cs"), support];
            var output = await CompileAsync(directory, sources);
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

    /// <summary>Supplies independently authored probe behavior while using the compiler's real registry and CreateN code.</summary>
    /// <param name="productDirectory">The actual source-matched runtime assembly directory.</param>
    /// <returns>The standalone registry consumer source.</returns>
    private static string RegistryConsumerSource(string productDirectory) => $$"""
        #nullable enable
        using System;
        using System.Collections.Generic;
        namespace RegistryFixture;
        internal static class Program
        {
            public static int Main()
            {
                global::System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += static (context, name) =>
                {
                    var path = global::System.IO.Path.Combine(@"{{productDirectory.Replace("\"", "\"\"", StringComparison.Ordinal)}}", name.Name + ".dll");
                    return global::System.IO.File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
                };
                return Run() ? 0 : 1;
            }
            [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            private static bool Run()
            {
                global::RpfResourceRegistry.Register();
                var source = new Uri("Dictionary.xaml", UriKind.Relative);
                var receiver = new global::System.Windows.ResourceDictionary();
                Exception? first = null;
                try { receiver.Source = source; } catch (Exception error) { first = error; }
                if (!ReferenceEquals(first, Probe.Body) || Probe.Ends != 1 || receiver.Count != 0 || receiver.Source is not null) return false;
                Probe.ThrowBody = false;
                Probe.ThrowEnd = false;
                receiver.Source = source;
                var second = new global::System.Windows.ResourceDictionary { Source = source };
                return receiver.Count == 1 && second.Count == 1 && Probe.Begins == 3 && Probe.Ends == 3 && Probe.Created.Count == 3 &&
                    ReferenceEquals(receiver["entry"], Probe.Created[1]) && ReferenceEquals(second["entry"], Probe.Created[2]) &&
                    !ReferenceEquals(receiver["entry"], second["entry"]) && ReferenceEquals(receiver.Source, source);
            }
        }
        public sealed class Probe : global::System.ComponentModel.ISupportInitialize
        {
            internal static readonly Exception Body = new InvalidOperationException("registry-body");
            internal static readonly Exception End = new InvalidOperationException("registry-end");
            internal static readonly List<Probe> Created = new();
            internal static bool ThrowBody = true;
            internal static bool ThrowEnd = true;
            internal static int Begins;
            internal static int Ends;
            public Probe() { Created.Add(this); }
            public double Value { set { if (ThrowBody) throw Body; } }
            public void BeginInit() { Begins++; }
            public void EndInit() { Ends++; if (ThrowEnd) throw End; }
        }
        """;
}
