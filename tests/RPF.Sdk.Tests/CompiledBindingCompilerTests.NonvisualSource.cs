// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Provides the independent nonvisual generated consumer source.</summary>
public sealed partial class CompiledBindingCompilerTests
{
    /// <summary>The independent source compiled alongside the generated initialization method.</summary>
    private const string NonvisualConsumerSource = """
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
            public static int Main()
            {
                try { View.Verify(); return 0; }
                catch (global::System.Exception exception) { global::System.Console.Error.WriteLine(exception); return 1; }
            }
        }
        public sealed class Model : global::System.ComponentModel.INotifyPropertyChanged
        {
            private string _name = "initial";
            private global::System.Windows.Media.Color _accent = global::System.Windows.Media.Colors.Red;
            public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            public string Name { get => _name; set { _name = value; PropertyChanged?.Invoke(this, new(nameof(Name))); } }
            public global::System.Windows.Media.Color Accent { get => _accent; set { _accent = value; PropertyChanged?.Invoke(this, new(nameof(Accent))); } }
        }
        public sealed class ColorConverter : global::System.Windows.Data.IValueConverter
        {
            public int Calls { get; private set; }
            public object Convert(object value, global::System.Type type, object parameter, global::System.Globalization.CultureInfo culture) { Calls++; return value; }
            public object ConvertBack(object value, global::System.Type type, object parameter, global::System.Globalization.CultureInfo culture) => value;
        }
        public partial class View : global::System.Windows.Controls.UserControl
        {
            private static void Check(bool condition, string message)
            {
                if (!condition) throw new global::System.InvalidOperationException(message);
            }
            public static void Verify()
            {
                var source = new Model();
                var view = new View { DataContext = source };
                view.InitializeComponent();
                var resourceSource = (Model)view.Resources["Other"]!;
                var resourceBrush = (global::System.Windows.Media.SolidColorBrush)view.Resources["ResourceBrush"]!;
                var inlineBrush = (global::System.Windows.Media.SolidColorBrush)view.InlineBorder.Background!;
                Check(view.ContextRun.Text == "initial", "Run inherited context");
                Check(view.TextBlockRun.Text == "initial" && view.ExplicitRun.Text == "initial", "TextBlock inline Run context");
                Check(view.SourceRun.Text == "resource", "Run resource source");
                Check(view.NullRun.Text == "no-source", "Run explicit null source");
                Check(inlineBrush.Color == global::System.Windows.Media.Colors.Red, "inline brush inherited context");
                Check(resourceBrush.Color == global::System.Windows.Media.Colors.Red, "resource brush source");
                source.Name = "changed";
                source.Accent = global::System.Windows.Media.Colors.Blue;
                Check(view.ContextRun.Text == "changed", "Run source notification");
                Check(view.TextBlockRun.Text == "changed" && view.ExplicitRun.Text == "changed", "TextBlock inline Run notification");
                Check(inlineBrush.Color == global::System.Windows.Media.Colors.Blue, "inline brush source notification");
                var contextTemplate = (global::System.Windows.DataTemplate)view.Resources["ContextCard"]!;
                var first = (global::System.Windows.Controls.Border)contextTemplate.LoadContent();
                var second = (global::System.Windows.Controls.Border)contextTemplate.LoadContent();
                first.DataContext = source;
                second.DataContext = new Model();
                var firstBrush = (global::System.Windows.Media.SolidColorBrush)first.Background!;
                var secondBrush = (global::System.Windows.Media.SolidColorBrush)second.Background!;
                Check(!global::System.Object.ReferenceEquals(firstBrush, secondBrush), "template brush identity");
                Check(firstBrush.Color == global::System.Windows.Media.Colors.Blue && secondBrush.Color == global::System.Windows.Media.Colors.Red, "independent template contexts");
                source.Accent = global::System.Windows.Media.Colors.Green;
                Check(firstBrush.Color == global::System.Windows.Media.Colors.Green && secondBrush.Color == global::System.Windows.Media.Colors.Red, "independent template notifications");
                var resourceTemplate = (global::System.Windows.DataTemplate)view.Resources["ResourceCard"]!;
                var resourceFirst = (global::System.Windows.Controls.Border)resourceTemplate.LoadContent();
                var resourceSecond = (global::System.Windows.Controls.Border)resourceTemplate.LoadContent();
                var resourceFirstBrush = (global::System.Windows.Media.SolidColorBrush)resourceFirst.Background!;
                var resourceSecondBrush = (global::System.Windows.Media.SolidColorBrush)resourceSecond.Background!;
                Check(!global::System.Object.ReferenceEquals(resourceFirstBrush, resourceSecondBrush), "resource template brush identity");
                var runTemplate = (global::System.Windows.DataTemplate)view.Resources["RunCard"]!;
                var runFirst = (global::System.Windows.Controls.TextBlock)runTemplate.LoadContent();
                var runSecond = (global::System.Windows.Controls.TextBlock)runTemplate.LoadContent();
                var firstRun = (global::System.Windows.Documents.Run)runFirst.Inlines[0];
                var secondRun = (global::System.Windows.Documents.Run)runSecond.Inlines[0];
                Check(!global::System.Object.ReferenceEquals(firstRun, secondRun), "template Run identity");
                Check(firstRun.Text == "resource" && secondRun.Text == "resource", "template Run source and converter resources");
                resourceSource.Name = "resource-updated";
                resourceSource.Accent = global::System.Windows.Media.Colors.Blue;
                Check(view.SourceRun.Text == "resource-updated", "resource Run notification");
                Check(firstRun.Text == "resource-updated" && secondRun.Text == "resource-updated", "template Run resource notification");
                global::System.Windows.Data.BindingOperations.ClearBinding(firstRun, global::System.Windows.Documents.Run.TextProperty);
                resourceSource.Name = "resource-next";
                Check(firstRun.Text != "resource-next" && secondRun.Text == "resource-next", "template Run independent lifetime");
                Check(resourceBrush.Color == global::System.Windows.Media.Colors.Blue, "resource brush notification");
                Check(resourceFirstBrush.Color == global::System.Windows.Media.Colors.Blue && resourceSecondBrush.Color == global::System.Windows.Media.Colors.Blue, "template resource options");
                Check(((ColorConverter)view.Resources["ColorConverter"]!).Calls >= 2, "template converter resource");
                view.DataContext = new Model { Name = "replacement" };
                source.Name = "retired";
                Check(view.ContextRun.Text == "replacement", "Run context replacement");
                Check(view.TextBlockRun.Text == "replacement" && view.ExplicitRun.Text == "replacement", "TextBlock inline Run context replacement");
                Check(inlineBrush.Color == global::System.Windows.Media.Colors.Red, "brush context replacement");
            }
        }
        """;
}
