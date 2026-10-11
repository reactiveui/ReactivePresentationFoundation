// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Provides real application-owned inherited and overridden content contracts.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>The ordinary application classes used by the generated executable.</summary>
    private const string ApplicationTypes = """
        public sealed class PlainView : global::System.Windows.Controls.UserControl { }
        public sealed class PlainContent : global::System.Windows.Controls.ContentControl { }
        [global::System.Windows.Markup.TrimSurroundingWhitespace]
        public class TrimItem : global::System.Windows.Controls.Border { }
        public sealed class DerivedTrimItem : TrimItem { }
        public sealed class TrackingView : global::System.Windows.Controls.UserControl
        {
            public global::System.Collections.Generic.List<object?> ChildValues { get; } = new();
            public global::System.Collections.Generic.List<string?> TextValues { get; } = new();
            protected override void AddChild(object value) { ChildValues.Add(value); base.AddChild(value); }
            protected override void AddText(string text) { TextValues.Add(text); base.AddText(text); }
        }
        public sealed class TrackingContent : global::System.Windows.Controls.ContentControl
        {
            public global::System.Collections.Generic.List<object?> ChildValues { get; } = new();
            public global::System.Collections.Generic.List<string?> TextValues { get; } = new();
            protected override void AddChild(object value) { ChildValues.Add(value); base.AddChild(value); }
            protected override void AddText(string text) { TextValues.Add(text); base.AddText(text); }
        }
        public sealed class GatheringView : global::System.Windows.Controls.UserControl
        {
            public global::System.Collections.Generic.List<object> Sequence { get; } = new();
            public global::System.Windows.Controls.StackPanel ItemsPanel { get; } = new();
            protected override void AddChild(object value)
            {
                Sequence.Add(value);
                Append((global::System.Windows.UIElement)value);
            }
            protected override void AddText(string text)
            {
                Sequence.Add(text);
                Append(new global::System.Windows.Controls.TextBlock { Text = text });
            }
            private void Append(global::System.Windows.UIElement value)
            {
                if (Content is null) base.AddChild(ItemsPanel);
                _ = ItemsPanel.Children.Add(value);
            }
        }
        public sealed class Impostor : global::System.Windows.FrameworkElement
        {
            public object? Content { get; set; }
        }
        """;

    /// <summary>Emits a real executable whose observations exercise current portable products.</summary>
    /// <param name="verify">The independent consumer observations.</param>
    /// <returns>The complete ordinary application source.</returns>
    private static string FixtureSource(string verify) => $$"""
        #nullable enable
        namespace ContentControlMarkupFixture;
        internal static class Program
        {
            private static int Main()
            {
                global::System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += static (context, name) =>
                {
                    var directory = @"{{Path.GetDirectoryName(typeof(System.Windows.FrameworkElement).Assembly.Location)?.Replace("\"", "\"\"", StringComparison.Ordinal)}}";
                    var path = global::System.IO.Path.Combine(directory, name.Name + ".dll");
                    return global::System.IO.File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
                };
                return Run();
            }
            [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            private static int Run()
            {
                global::System.Windows.Media.TextServices.Measurer = new global::RPF.Wpf.Skia.SkiaTextMeasurer();
                return View.Verify() ? 0 : 1;
            }
        }
        public partial class View : global::System.Windows.Controls.UserControl
        {
            public static bool Verify()
            {
                {{verify}}
            }
        }
        {{ApplicationTypes}}
        """;
}
