// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks actionable XAML diagnostics before generated code compilation.</summary>
public sealed class CompilerTests
{
    /// <summary>Ensures the compiler generates a supported application and its startup window.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    public async Task SupportedApplicationRegistersWindowAndInitializesContent()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string declarations = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";
            await File.WriteAllTextAsync(Path.Combine(directory, "App.xaml"), $"<Application {declarations} x:Class=\"Test.App\" StartupUri=\"View.xaml\" />");
            const string content = "<Grid><TextBlock x:Name=\"Label\" Text=\"{Binding Title}\" Margin=\"1,2\" /></Grid>";
            await File.WriteAllTextAsync(
                Path.Combine(directory, "View.xaml"),
                $"<Window {declarations} x:Class=\"Test.View\" Width=\"480\">{content}</Window>");
            var output = Path.Combine(directory, "obj");
            RPF.Xaml.Compiler.Compiler.Compile(directory, output);
            var application = await File.ReadAllTextAsync(Path.Combine(output, "Test.App.g.cs"));
            var window = await File.ReadAllTextAsync(Path.Combine(output, "Test.View.g.cs"));
            await Assert.That(application).Contains("RegisterPage(\"View.xaml\", static () => new global::Test.View())");
            await Assert.That(application).Contains("static app => ((App)app).InitializeComponent());");
            await Assert.That(application).Contains("public static global::System.Threading.Tasks.Task<int> RunPortable() => global::RPF.Sdk.Internal.WpfBootstrap.RunAsync(static () => new App(),");
            await Assert.That(application).Contains("internal static class RpfApplicationLauncher");
            await Assert.That(application).Contains("WpfCompatibilityHost.LaunchAsync(global::System.Reflection.Assembly.GetExecutingAssembly(), \"Test.App\", \"RunPortable\")");
            await Assert.That(window).Contains("internal global::System.Windows.Controls.TextBlock Label");
            await Assert.That(window).Contains("new global::System.Windows.Thickness(1d, 2d, 1d, 2d)");
            await Assert.That(window).Contains("SetBinding(\"Text\", new global::System.Windows.Data.Binding(\"Title\"))");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Ensures unsupported syntax reports its source location.</summary>
    /// <param name="xaml">The invalid XAML to compile.</param>
    /// <param name="diagnostic">The expected diagnostic text.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    [Arguments("<Window", "RPF1001")]
    [Arguments("<Window xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" />", "x:Class")]
    [Arguments(
        "<Window xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Test.Window\" Width=\"NaN\" />", "finite number")]
    [Arguments(
        "<Window xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Test.Window\" x:Name=\"a-b\" />", "valid identifier")]
    [Arguments(
        "<Window xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Test.Window\" Title=\"{Binding Path=Title, Mode=Sometimes}\" />", "Unsupported Binding Mode")]
    public async Task InvalidXamlReportsDiagnostic(string xaml, string diagnostic)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var file = Path.Combine(directory, "View.xaml");
            await File.WriteAllTextAsync(file, xaml);
            var exception = await Assert.That(() => RPF.Xaml.Compiler.Compiler.Compile(directory, Path.Combine(directory, "obj"))).Throws<InvalidDataException>();
            ArgumentNullException.ThrowIfNull(exception);
            await Assert.That(exception.Message).Contains(diagnostic);
            ArgumentNullException.ThrowIfNull(exception);
            await Assert.That(exception.Message).Contains("View.xaml(");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
