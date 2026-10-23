// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace RPF.Sdk.Tests;

/// <summary>Provides actual source and reference compiler inputs for compiled-binding tests.</summary>
public sealed partial class CompiledBindingCompilerTests
{
    /// <summary>Owns an isolated XAML and C# source fixture.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The independent consumer model and runtime observations.</summary>
        internal const string Source = """
            #nullable enable
            namespace Fixture;
            internal static class Entry
            {
                [global::System.Runtime.CompilerServices.ModuleInitializer]
                internal static void Initialize()
                {
                    global::System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += static (context, name) =>
                    {
                        var path = global::System.IO.Path.Combine("__REFERENCE_DIRECTORY__", name.Name + ".dll");
                        return global::System.IO.File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
                    };
                }
                public static int Main() => View.Verify() ? 0 : 1;
            }
            public sealed class Address { public string City { get; set; } = "London"; }
            public sealed class Model : global::System.Windows.DependencyObject, global::System.ComponentModel.INotifyPropertyChanged
            {
                public static readonly global::System.Windows.DependencyProperty TitleProperty = global::System.Windows.DependencyProperty.Register(
                    "Title", typeof(string), typeof(Model), new global::System.Windows.PropertyMetadata("title"));
                public string Title { get => (string)GetValue(TitleProperty)!; set => SetValue(TitleProperty, value); }
                private string _name = "initial";
                public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
                public string Name { get => _name; set { _name = value; PropertyChanged?.Invoke(this, new(nameof(Name))); } }
                public string DisplayName => "readonly";
                public dynamic Dynamic { get; } = new object();
                private Address? _address;
                public Address? Address { get => _address; set { _address = value; PropertyChanged?.Invoke(this, new(nameof(Address))); } }
                public int[] Values { get; } = [3, 5];
                public global::System.Collections.ObjectModel.ObservableCollection<Address> People { get; } = [new Address()];
                public global::System.Collections.Generic.Dictionary<string, Address> Map { get; } = new() { ["active"] = new Address() };
            }
            public sealed class Badge : global::System.Windows.Controls.TextBlock
            {
                public static readonly global::System.Windows.DependencyProperty CaptionProperty = global::System.Windows.DependencyProperty.Register(
                    "Caption", typeof(string), typeof(Badge), new global::System.Windows.PropertyMetadata(""));
                public string Caption { get => (string)GetValue(CaptionProperty)!; set => SetValue(CaptionProperty, value); }
            }
            public static class Attached
            {
                public static readonly global::System.Windows.DependencyProperty LabelProperty = global::System.Windows.DependencyProperty.RegisterAttached(
                    "Label", typeof(string), typeof(Attached), new global::System.Windows.PropertyMetadata(""));
            }
            public sealed class FormattingConverter : global::System.Windows.Data.IValueConverter
            {
                public object Convert(object value, global::System.Type targetType, object parameter, global::System.Globalization.CultureInfo culture)
                    => $"{value}|{parameter}|{culture.Name}";
                public object ConvertBack(object value, global::System.Type targetType, object parameter, global::System.Globalization.CultureInfo culture) => value;
            }
            public partial class View : global::System.Windows.Controls.UserControl
            {
                public static bool Verify()
                {
                    var model = new Model();
                    var view = new View { DataContext = model };
                    view.InitializeComponent();
                    if (view.Edit.Text != "initial" || view.Display.Text != "initial" || view.ReadOnly.Text != "readonly") return false;
                    if (view.Nested.Text != "missing" || view.Legacy.Text != "initial") return false;
                    if (global::System.Windows.Controls.Grid.GetRow(view.GridRow) != 3) return false;
                    if (view.MissingKey.Text != "unknown" || view.NullLeaf.Text != "no-address" || view.IndexEdit.Text != "5") return false;
                    view.IndexEdit.SetCurrentValue(global::System.Windows.Controls.TextBox.TextProperty, "7");
                    if (model.Values[1] != 7) return false;
                    model.Address = new Address { City = "Tokyo" };
                    if (view.Nested.Text != "Tokyo") return false;
                    model.Address = null;
                    if (view.Nested.Text != "missing") return false;
                    if (view.Indexed.Text != "London" || view.Keyed.Text != "London") return false;
                    model.People[0] = new Address { City = "Paris" };
                    if (view.Indexed.Text != "Paris") return false;
                    model.People.Clear();
                    if (view.Indexed.Text != "empty") return false;
                    model.People.Add(new Address { City = "Rome" });
                    if (view.Indexed.Text != "Rome") return false;
                    _ = view.Edit.Focus();
                    view.Edit.SetCurrentValue(global::System.Windows.Controls.TextBox.TextProperty, "edited");
                    if (model.Name != "initial") return false;
                    _ = new global::System.Windows.Controls.TextBox().Focus();
                    if (model.Name != "edited" || view.Display.Text != "edited") return false;
                    model.Name = "replacement";
                    if (view.StaticSource.Text != "initial" || view.NullSource.Text != "no-source") return false;
                    if (view.Converted.Text != "value:replacement|suffix|fr-FR") return false;
                    if (view.Custom.Caption != "replacement" || (string)view.Attached.GetValue(global::Fixture.Attached.LabelProperty)! != "replacement") return false;
                    model.Title = "changed title";
                    if (view.DependencySource.Text != "changed title") return false;
                    var template = (global::System.Windows.DataTemplate)view.Resources["Card"]!;
                    var first = (global::System.Windows.Controls.TextBlock)template.LoadContent();
                    var second = (global::System.Windows.Controls.TextBlock)template.LoadContent();
                    first.DataContext = model;
                    var other = new Model();
                    second.DataContext = other;
                    if (global::System.Object.ReferenceEquals(first, second) || first.Text != "Rome" || second.Text != "London") return false;
                    model.People[0] = new Address { City = "Berlin" };
                    if (first.Text != "Berlin" || second.Text != "London") return false;
                    view.DataContext = new Model { Name = "new-context" };
                    model.Name = "detached";
                    return view.Edit.Text == "new-context" && view.Display.Text == "new-context" && view.StaticSource.Text == "initial";
                }
            }
            """;

        /// <summary>The isolated source directory.</summary>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "RPF", "CompiledBindings", Guid.NewGuid().ToString("N"));

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="content">The XAML body.</param>
        /// <param name="consumerSource">The optional independently authored consumer source.</param>
        internal Fixture(string content, string? consumerSource = null)
        {
            _ = Directory.CreateDirectory(_directory);
            const string prefix = """
                <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:q="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:vm="clr-namespace:Fixture"
                q:Class="Fixture.View" q:DataType="vm:Model">
                """;
            File.WriteAllText(Path.Combine(_directory, "View.xaml"), $"{prefix}{content}</UserControl>");
            var source = Path.Combine(_directory, "View.cs");
            File.WriteAllText(source, consumerSource ?? CodeBehind);
            var lines = new List<string> { $"S|{source}" };
            foreach (var path in ReferencePaths())
            {
                lines.Add($"R|{path}");
                References.Add(MetadataReference.CreateFromFile(path));
            }

            File.WriteAllLines(Path.Combine(_directory, "symbols.inputs"), lines);
        }

        /// <summary>Gets the trusted independently authored consumer source.</summary>
        internal static string CodeBehind => Source.Replace("\"__REFERENCE_DIRECTORY__\"", JsonSerializer.Serialize(AppContext.BaseDirectory), StringComparison.Ordinal);

        /// <summary>Gets the compiled consumer output path.</summary>
        internal string AssemblyPath => Path.Combine(_directory, "Execution.dll");

        /// <summary>Gets the actual compile references.</summary>
        internal List<MetadataReference> References { get; } = [];

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(_directory, recursive: true);

        /// <summary>Compiles the fixture through the production entry point.</summary>
        /// <param name="semanticManifest">The optional semantic input override.</param>
        /// <returns>The generated source.</returns>
        internal string Compile(string? semanticManifest = null)
        {
            var output = Path.Combine(_directory, "generated");
            RPF.Xaml.Compiler.Compiler.Compile(_directory, output, "CompiledFixture", semanticManifest: semanticManifest ?? Path.Combine(_directory, "symbols.inputs"));
            return File.ReadAllText(Path.Combine(output, "Fixture.View.g.cs"));
        }

        /// <summary>Executes the generated consumer in its own bounded process.</summary>
        /// <returns>The process outcome.</returns>
        internal async Task<(int ExitCode, string Output)> ExecuteAsync()
        {
            using var process = new Process { StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
            GeneratedFixtureRuntime.AddHostArguments(process.StartInfo.ArgumentList, typeof(CompiledBindingCompilerTests).Assembly, AssemblyPath);
            return await RunProcessAsync(process);
        }

        /// <summary>Collects the framework and actual current portable references.</summary>
        /// <returns>The unique reference file paths.</returns>
        private static Dictionary<string, string>.ValueCollection ReferencePaths()
        {
            var trusted = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?.Split(Path.PathSeparator)
                ?? throw new InvalidOperationException("Trusted platform assemblies are unavailable.");
            var references = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in trusted)
            {
                references[Path.GetFileName(path)] = path;
            }

            _ = references.Remove("WindowsBase.dll");
            foreach (var path in Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll"))
            {
                references[Path.GetFileName(path)] = path;
            }

            return references.Values;
        }
    }
}
