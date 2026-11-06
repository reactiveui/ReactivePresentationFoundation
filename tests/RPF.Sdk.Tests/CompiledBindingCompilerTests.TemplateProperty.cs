// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Sdk.Tests;

/// <summary>Exercises compiled-bound object properties during template construction.</summary>
public sealed partial class CompiledBindingCompilerTests
{
    /// <summary>The independent model, probe, and property hosts for the generated consumer.</summary>
    private const string TemplatePropertySupport = """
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
            public sealed class Model { public string Name { get; set; } = "item"; }
            public sealed class Probe : global::System.Windows.Controls.TextBlock
            {
                public static Probe? Last { get; private set; }
                public object? ContextAtInitialization { get; private set; }
                public global::System.Windows.DependencyObject? ParentAtInitialization { get; private set; }
                public global::System.Windows.DependencyObject? OwnerAtInitialization { get; private set; }
                protected override void OnInitialized(global::System.EventArgs e)
                {
                    Last = this;
                    ContextAtInitialization = DataContext;
                    ParentAtInitialization = global::System.Windows.Media.VisualTreeHelper.GetParent(this);
                    OwnerAtInitialization = TemplatedParent;
                    base.OnInitialized(e);
                }
            }
            public sealed class AdoptingHost : global::System.Windows.Controls.Border
            {
                public bool ChildWasInitialized { get; private set; }
                public global::System.Windows.UIElement? Hosted
                {
                    get => Child;
                    set { ChildWasInitialized = ((Probe)value!).IsInitialized; Child = value; }
                }
            }
            public sealed class PassiveHost : global::System.Windows.Controls.Border
            {
                private global::System.Windows.UIElement? _hosted;
                public bool ChildWasInitialized { get; private set; }
                public global::System.Windows.UIElement? Hosted
                {
                    get => _hosted;
                    set { ChildWasInitialized = ((Probe)value!).IsInitialized; _hosted = value; }
                }
            }
            """;

    /// <summary>A template property setter runs before its framework child finishes initialization.</summary>
    /// <param name="adopt">Whether the property setter adopts the visual into its owner.</param>
    /// <returns>The generated consumer's native-matched observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompiledBoundTemplateObjectPropertyIsAssignedBeforeChildInitialization(bool adopt)
    {
        var hostType = adopt ? "AdoptingHost" : "PassiveHost";
        var content = $$"""
            <UserControl.Resources>
              <DataTemplate q:Key="Card" q:DataType="vm:Model">
                <vm:{{hostType}}><vm:{{hostType}}.Hosted><vm:Probe Text="{q:Bind Name}" /></vm:{{hostType}}.Hosted></vm:{{hostType}}>
              </DataTemplate>
            </UserControl.Resources>
            <ContentPresenter q:Name="Host" ContentTemplate="{StaticResource Card}" />
            """;
        var source = TemplatePropertySource(hostType, adopt);
        using var fixture = new Fixture(content, source);
        var generated = fixture.Compile();
        var compilation = CSharpCompilation.Create(
            $"CompiledTemplateProperty{Guid.NewGuid():N}",
            [CSharpSyntaxTree.ParseText(source), CSharpSyntaxTree.ParseText(generated)],
            fixture.References,
            new(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));
        await using (var output = File.Create(fixture.AssemblyPath))
        {
            var result = compilation.Emit(output);
            await Assert.That(result.Success).IsTrue().Because(string.Join(Environment.NewLine, result.Diagnostics));
        }

        var execution = await fixture.ExecuteAsync();
        await Assert.That(execution.ExitCode).IsEqualTo(0).Because(execution.Output);
    }

    /// <summary>Creates the generated consumer with the requested property ownership behavior.</summary>
    /// <param name="hostType">The property owner type.</param>
    /// <param name="adopt">Whether the property owner adopts the child.</param>
    /// <returns>The independently authored consumer source.</returns>
    private static string TemplatePropertySource(string hostType, bool adopt) =>
        TemplatePropertySupport.Replace("\"__REFERENCE_DIRECTORY__\"", JsonSerializer.Serialize(AppContext.BaseDirectory), StringComparison.Ordinal) + Environment.NewLine + $$"""
            public partial class View : global::System.Windows.Controls.UserControl
            {
                public static bool Verify()
                {
                    var model = new Model();
                    var view = new View(); view.InitializeComponent(); view.Host.Content = model;
                    if (!view.Host.ApplyTemplate()) return false;
                    var root = ({{hostType}})global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
                    var child = Probe.Last;
                    return child is not null && !root.ChildWasInitialized && global::System.Object.ReferenceEquals(root.Hosted, child) &&
                        global::System.Object.ReferenceEquals(child.OwnerAtInitialization, view.Host) &&
                        global::System.Object.ReferenceEquals(child.ParentAtInitialization, {{(adopt ? "root" : "null")}}) &&
                        global::System.Object.ReferenceEquals(child.ContextAtInitialization, {{(adopt ? "model" : "null")}});
                }
            }
            """;
}
