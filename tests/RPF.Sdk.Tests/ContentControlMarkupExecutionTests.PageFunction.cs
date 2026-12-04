// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Compiles and executes generic navigation function roots, which declare their return type with <c>x:TypeArguments</c>.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>The namespace declarations of the function roots.</summary>
    private const string FunctionDeclarations = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
        + "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:sys=\"clr-namespace:System;assembly=mscorlib\" "
        + "xmlns:coll=\"clr-namespace:System.Collections.Generic;assembly=System.Collections\" "
        + "xmlns:local=\"clr-namespace:ContentControlMarkupFixture\" x:Class=\"ContentControlMarkupFixture.View\"";

    /// <summary>A function root with <c>sys:String</c> compiles against <c>PageFunction&lt;string&gt;</c>, takes its content and names.</summary>
    /// <returns>The real generated compiler and process observations.</returns>
    [Test]
    public async Task PageFunctionRootWithStringArgumentCompilesAndExecutes()
    {
        const string markup = $"<PageFunction {FunctionDeclarations} x:TypeArguments=\"sys:String\" Title=\"Pick\"><TextBlock x:Name=\"Label\" Text=\"Hello\"/></PageFunction>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Title == "Pick" && ReferenceEquals(view.Content, view.Label) && ReferenceEquals(view.FindName("Label"), view.Label);
            """;
        await ExecuteNamedPageAsync(markup, verify, rootBase: "global::System.Windows.Navigation.PageFunction<string>");
    }

    /// <summary>A function root whose argument is an application type with a namespace compiles against that type.</summary>
    /// <returns>The real generated compiler and process observations.</returns>
    [Test]
    public async Task PageFunctionRootWithClrTypeArgumentCompilesAndExecutes()
    {
        const string markup = $"<PageFunction {FunctionDeclarations} x:TypeArguments=\"local:PageResult\"><Border x:Name=\"Frame\"/></PageFunction>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return ReferenceEquals(view.Content, view.Frame) && view is global::System.Windows.Navigation.PageFunction<global::ContentControlMarkupFixture.PageResult>;
            """;
        await ExecuteNamedPageAsync(markup, verify, rootBase: "global::System.Windows.Navigation.PageFunction<global::ContentControlMarkupFixture.PageResult>");
    }

    /// <summary>A function root whose argument is itself generic, written with parentheses, compiles against the constructed type.</summary>
    /// <returns>The real generated compiler and process observations.</returns>
    [Test]
    public async Task PageFunctionRootWithGenericArgumentCompilesAndExecutes()
    {
        const string markup = $"<PageFunction {FunctionDeclarations} x:TypeArguments=\"coll:List(sys:String)\"><Border x:Name=\"Frame\"/></PageFunction>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return ReferenceEquals(view.Content, view.Frame) && view is global::System.Windows.Navigation.PageFunction<global::System.Collections.Generic.List<string>>;
            """;
        await ExecuteNamedPageAsync(markup, verify, rootBase: "global::System.Windows.Navigation.PageFunction<global::System.Collections.Generic.List<string>>");
    }

    /// <summary>A function root without type arguments, or with a prefix that is not declared, is reported with its line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageFunctionRootWithoutValidTypeArgumentsIsRejected()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "PageFunctionRoots", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), $"<PageFunction {FunctionDeclarations}/>");
            var missing = await Assert.That(() => Compiler.Compile(directory, Path.Combine(directory, "generated"))).Throws<InvalidDataException>();
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), $"<PageFunction {FunctionDeclarations} x:TypeArguments=\"nope:String\"/>");
            var unknown = await Assert.That(() => Compiler.Compile(directory, Path.Combine(directory, "generated"))).Throws<InvalidDataException>();

            await Assert.That(missing?.Message).Contains("PageFunction requires x:TypeArguments");
            await Assert.That(unknown?.Message).Contains("The prefix 'nope' of x:TypeArguments is not declared");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A function root is registered for navigation and component loading like every other compiled root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageFunctionRootIsRegisteredAsACompiledRoot()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "PageFunctionRoots", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(directory, "App.xaml"),
                "<Application xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Test.App\"/>");
            await File.WriteAllTextAsync(
                Path.Combine(directory, "Pick.xaml"),
                "<PageFunction xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                + "xmlns:sys=\"clr-namespace:System\" x:Class=\"Test.Pick\" x:TypeArguments=\"sys:Int32\"/>");
            var output = Path.Combine(directory, "obj");

            Compiler.Compile(directory, output, "Test.Assembly");
            var registration = await File.ReadAllTextAsync(Path.Combine(output, "Test.App.g.cs"));

            await Assert.That(registration).Contains("\"Pick.xaml\"");
            await Assert.That(registration).Contains("new global::Test.Pick()");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
