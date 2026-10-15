// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Supplies ordinary application types and independently stated generated-consumer observations.</summary>
public sealed partial class DecoratorContentExecutionTests
{
    /// <summary>Writes a real executable and application-owned IAddChild/virtual-property implementations.</summary>
    /// <param name="verify">The independent real-object observations.</param>
    /// <returns>The complete application source.</returns>
    private static string FixtureSource(string verify) => $$"""
        #nullable enable
        namespace DecoratorContentFixture;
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
            private static int Run() => View.Verify() ? 0 : 1;
        }
        public partial class View : global::System.Windows.Controls.UserControl
        {
            public static bool Verify()
            {
                {{verify}}
            }
        }
        public sealed class VirtualCard : global::System.Windows.Controls.Decorator
        {
            public int Writes { get; private set; }
            public override global::System.Windows.UIElement? Child
            {
                get => base.Child;
                set { Writes++; base.Child = value; }
            }
        }
        public sealed class VirtualBorder : global::System.Windows.Controls.Border
        {
            public int Writes { get; private set; }
            public override global::System.Windows.UIElement? Child
            {
                get => base.Child;
                set { Writes++; base.Child = value; }
            }
        }
        public sealed class Grid : global::System.Windows.FrameworkElement, global::System.Windows.Markup.IAddChild
        {
            public global::System.Collections.Generic.List<object> Values { get; } = new();
            void global::System.Windows.Markup.IAddChild.AddChild(object value) => Values.Add(value);
            void global::System.Windows.Markup.IAddChild.AddText(string text) => Values.Add(text);
        }
        public sealed class Impostor : global::System.Windows.FrameworkElement
        {
            public global::System.Windows.UIElement? Child { get; set; }
        }
        """;
}
