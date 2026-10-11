// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks that the compiler registers every compiled root, whatever its type, for navigation and component loading.</summary>
public sealed class CompiledRootRegistrationTests
{
    /// <summary>The folder of the nested pages.</summary>
    private const string PagesFolder = "Pages";

    /// <summary>The namespace declarations of the test pages.</summary>
    private const string Declarations = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";

    /// <summary>Pages, user controls, windows and dictionaries with a class are registered under their resource paths; the application is not.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    public async Task EveryCompiledRootIsRegisteredByTheApplicationInitialization()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(Path.Combine(directory, PagesFolder));
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "App.xaml"), $"<Application {Declarations} x:Class=\"Test.App\" StartupUri=\"Pages/Start.xaml\" />");
            await File.WriteAllTextAsync(Path.Combine(directory, PagesFolder, "Start.xaml"), $"<Page {Declarations} x:Class=\"Test.Pages.Start\" />");
            await File.WriteAllTextAsync(Path.Combine(directory, PagesFolder, "Part.xaml"), $"<UserControl {Declarations} x:Class=\"Test.Pages.Part\" />");
            await File.WriteAllTextAsync(Path.Combine(directory, "Main.xaml"), $"<Window {Declarations} x:Class=\"Test.Main\" />");
            await File.WriteAllTextAsync(Path.Combine(directory, "Manual.xaml"), $"<FlowDocument {Declarations} x:Class=\"Test.Manual\" />");
            var output = Path.Combine(directory, "obj");

            RPF.Xaml.Compiler.Compiler.Compile(directory, output, "Test.Assembly");
            var registration = await File.ReadAllTextAsync(Path.Combine(output, "Test.App.g.cs"));

            await Assert.That(File.Exists(Path.Combine(output, "RpfCompiledRoots.g.cs"))).IsFalse();
            await Assert.That(registration).Contains(
                "global::RPF.Presentation.CompiledRoots.Register(\"Test.Assembly\", \"Pages/Start.xaml\", "
                + "static () => { var root = new global::Test.Pages.Start(); root.InitializeComponent(); return root; }, "
                + "static root => ((global::Test.Pages.Start)root).InitializeComponent());");
            await Assert.That(registration).Contains("\"Pages/Part.xaml\"");
            await Assert.That(registration).Contains("new global::Test.Main()");
            await Assert.That(registration).Contains("new global::Test.Manual()");
            await Assert.That(registration).DoesNotContain("new global::Test.App()");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
