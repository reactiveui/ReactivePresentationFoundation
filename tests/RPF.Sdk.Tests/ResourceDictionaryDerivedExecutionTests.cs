// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Exercises real generated derived dictionaries and reference-identity lookup paths.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>The ordinary classed dictionary consumed by every derived-dictionary executable.</summary>
    private const string DerivedDictionaryMarkup = """
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                            x:Class="ContentControlMarkupFixture.View">
          <SolidColorBrush x:Key="Accent" Color="Red"/>
          <Border x:Key="Card" x:Name="Card" Width="17" Height="11"/>
        </ResourceDictionary>
        """;

    /// <summary>Supplies hostile dictionary equality and actual resource-value observation without product hooks or forced GC.</summary>
    private const string DerivedDictionaryApplicationTypes = """

        public sealed class EqualDictionary : global::System.Windows.ResourceDictionary
        {
            public int EqualityCalls { get; private set; }
            public int HashCalls { get; private set; }
            public override bool Equals(object? other) { EqualityCalls++; return other is EqualDictionary; }
            public override int GetHashCode() { HashCalls++; return 0; }
        }
        public sealed class ResourceObservation : global::System.IObserver<object?>
        {
            public object? Last { get; private set; }
            public void OnNext(object? value) => Last = value;
            public void OnError(global::System.Exception error) => throw error;
            public void OnCompleted() { }
        }
        """;

    /// <summary>Generated class fields, keyed objects and source factories preserve actual instance ownership.</summary>
    /// <returns>The actual generated consumer observation.</returns>
    [Test]
    public async Task DerivedDictionaryInitializationOwnsItsKeysFieldsAndIndependentSourceInstances()
    {
        const string verify = """
            var first = new View(); first.InitializeComponent(); first.InitializeComponent();
            var second = new View(); second.InitializeComponent();
            if (first.Count != 2 || second.Count != 2 || !ReferenceEquals(first["Card"], first.Card)) return false;
            if (!ReferenceEquals(second["Card"], second.Card) || ReferenceEquals(first.Card, second.Card)) return false;
            if (ReferenceEquals(first["Accent"], second["Accent"])) return false;
            var sourceA = new global::System.Windows.ResourceDictionary { Source = new global::System.Uri("View.xaml", global::System.UriKind.Relative) };
            var sourceB = new global::System.Windows.ResourceDictionary { Source = new global::System.Uri("View.xaml", global::System.UriKind.Relative) };
            if (sourceA.Count != 2 || sourceB.Count != 2 || ReferenceEquals(sourceA["Card"], sourceB["Card"])) return false;
            if (ReferenceEquals(sourceA["Card"], first.Card) || ReferenceEquals(sourceA["Accent"], sourceB["Accent"])) return false;
            var sourceCard = (global::System.Windows.Controls.Border)sourceA["Card"];
            return sourceCard.Name == "Card";
            """;
        await ExecuteDerivedDictionaryAsync(verify);
    }

    /// <summary>A real merged derived dictionary supplies dynamic resources without changing another independent instance.</summary>
    /// <returns>The actual lookup and resource-expression observation.</returns>
    [Test]
    public async Task DerivedDictionaryUpdatesReachActualResourceConsumersAndRemoval()
    {
        const string verify = """
            var first = new View(); first.InitializeComponent();
            var second = new View(); second.InitializeComponent();
            var original = first["Accent"];
            var consumer = new global::System.Windows.Controls.Border();
            consumer.Resources.MergedDictionaries.Add(first);
            consumer.SetResourceReference(global::System.Windows.Controls.Border.BackgroundProperty, "Accent");
            var observer = new ResourceObservation();
            using var subscription = consumer.ObserveValue(global::System.Windows.Controls.Border.BackgroundProperty).Subscribe(observer);
            if (!ReferenceEquals(observer.Last, original) || !ReferenceEquals(consumer.FindResource("Accent"), original)) return false;
            var replacement = new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Colors.Blue);
            first["Accent"] = replacement;
            if (!ReferenceEquals(observer.Last, replacement) || !ReferenceEquals(consumer.FindResource("Accent"), replacement)) return false;
            if (ReferenceEquals(second["Accent"], replacement)) return false;
            consumer.Resources["Accent"] = original;
            if (!ReferenceEquals(observer.Last, original)) return false;
            consumer.Resources.Remove("Accent");
            if (!ReferenceEquals(observer.Last, replacement)) return false;
            first.Remove("Accent");
            return observer.Last is null && consumer.TryFindResource("Accent") is null;
            """;
        await ExecuteDerivedDictionaryAsync(verify);
    }

    /// <summary>Distinct derived dictionaries with hostile value equality cannot become false active-ancestor cycles.</summary>
    /// <param name="depth">The real chain depth across inline and overflow membership boundaries.</param>
    /// <returns>The actual independently executed lookup result.</returns>
    [Test]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(17)]
    public async Task DerivedDictionaryLookupKeepsReferenceIdentityAcrossDepths(int depth)
    {
        var verify = $$"""
            var chain = new EqualDictionary[{{depth}}];
            for (var index = 0; index < chain.Length; index++) chain[index] = new EqualDictionary();
            for (var index = 0; index < chain.Length - 1; index++) chain[index].MergedDictionaries.Add(chain[index + 1]);
            var expected = new object(); chain[^1]["present"] = expected;
            if (!chain[0].TryGetValue("present", out var found) || !ReferenceEquals(found, expected)) return false;
            if (chain[0].TryGetValue("missing", out _)) return false;
            foreach (var dictionary in chain) if (dictionary.EqualityCalls != 0 || dictionary.HashCalls != 0) return false;
            return true;
            """;
        await ExecuteDerivedDictionaryAsync(verify);
    }

    /// <summary>A true reference cycle still rejects while a later repaired lookup gets an independent active path.</summary>
    /// <returns>The real cycle rejection and recovery observation.</returns>
    [Test]
    public async Task DerivedDictionaryRealOverflowCycleRejectsAndARepairedLookupRecovers()
    {
        const string verify = """
            var chain = new EqualDictionary[9];
            for (var index = 0; index < chain.Length; index++) chain[index] = new EqualDictionary();
            for (var index = 0; index < chain.Length - 1; index++) chain[index].MergedDictionaries.Add(chain[index + 1]);
            chain[^1].MergedDictionaries.Add(chain[0]);
            bool rejected = false;
            try { chain[0].TryGetValue("missing", out _); }
            catch (global::System.InvalidOperationException) { rejected = true; }
            if (!rejected) return false;
            chain[^1].MergedDictionaries.RemoveAt(0);
            var expected = new object(); chain[^1]["present"] = expected;
            if (!chain[0].TryGetValue("present", out var found) || !ReferenceEquals(found, expected)) return false;
            foreach (var dictionary in chain) if (dictionary.EqualityCalls != 0 || dictionary.HashCalls != 0) return false;
            return true;
            """;
        await ExecuteDerivedDictionaryAsync(verify);
    }

    /// <summary>Compiles and executes the actual dictionary root with the existing bounded process harness.</summary>
    /// <param name="verify">The independently stated real consumer operations.</param>
    /// <returns>The actual compiler and executable outcome.</returns>
    private static async Task ExecuteDerivedDictionaryAsync(string verify)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "DerivedDictionary", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            var result = await BuildDerivedDictionaryAsync(directory, verify);
            await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Diagnostics);
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (Exception cleanup) when (failure is not null)
        {
            throw new AggregateException("The original dictionary fixture and directory cleanup both failed.", failure.SourceException, cleanup);
        }

        failure?.Throw();
    }

    /// <summary>Uses every real generated static factory and the actual ordinary derived class.</summary>
    /// <param name="directory">The owned external directory.</param>
    /// <param name="verify">The actual consumer operations.</param>
    /// <returns>The compiler or child-process result.</returns>
    private static async Task<FixtureResult> BuildDerivedDictionaryAsync(string directory, string verify)
    {
        await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), DerivedDictionaryMarkup);
        var generated = Path.Combine(directory, "generated");
        Compiler.Compile(directory, generated);
        var sourceText = FixtureSource(verify).Replace(
            "public partial class View : global::System.Windows.Controls.UserControl",
            "public partial class View : global::System.Windows.ResourceDictionary",
            StringComparison.Ordinal) + DerivedDictionaryApplicationTypes;
        var source = Path.Combine(directory, "View.cs");
        await File.WriteAllTextAsync(source, sourceText);
        var sources = new List<string>(Directory.GetFiles(generated, "*.g.cs")) { source };
        var output = Path.Combine(directory, "DerivedDictionaryFixture.dll");
        using var compiler = CreateCompilerProcess(output, strict: true, [.. sources]);
        var compiled = await RunFixtureProcessAsync(compiler);
        if (compiled.ExitCode != 0)
        {
            return compiled;
        }

        var tests = typeof(ContentControlMarkupExecutionTests).Assembly.Location;
        File.Copy(Path.ChangeExtension(tests, ".runtimeconfig.json"), Path.ChangeExtension(output, ".runtimeconfig.json"));
        File.Copy(Path.ChangeExtension(tests, ".deps.json"), Path.ChangeExtension(output, ".deps.json"));
        CopyNativeRuntimeAssets(directory);
        using var process = new Process { StartInfo = new("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true } };
        process.StartInfo.ArgumentList.Add(output);
        return await RunFixtureProcessAsync(process);
    }
}
