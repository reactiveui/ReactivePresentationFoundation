// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks page loading, including the parallel path used for larger projects.</summary>
public sealed class CompilerInputsTests
{
    /// <summary>The presentation namespace written into generated sample pages.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XAML language namespace written into generated sample pages.</summary>
    private const string Language = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The assembly identity passed to the loader.</summary>
    private const string Assembly = "Demo";

    /// <summary>A page count above the threshold where pages are read in parallel.</summary>
    private const int ManyPages = CompilerInputs.ParallelPageThreshold + 4;

    /// <summary>The first page that is malformed in the failure-order tests.</summary>
    private const int FirstBrokenPage = 3;

    /// <summary>The second page that is malformed in the failure-order tests.</summary>
    private const int SecondBrokenPage = 9;

    /// <summary>Reads many pages in parallel and still returns them in logical-path order with their content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParallelLoadReturnsEveryPageInLogicalOrder()
    {
        using var project = new TemporaryProject();
        for (var index = 0; index < ManyPages; index++)
        {
            project.Write(index, Page(index));
        }

        var pages = CompilerInputs.Load(project.Directory, null, Assembly);

        await Assert.That(pages.Count).IsEqualTo(ManyPages);
        for (var index = 0; index < ManyPages; index++)
        {
            await Assert.That(pages[index].LogicalPath).IsEqualTo(PageName(index));
            await Assert.That(pages[index].Root.Attribute(XamlSyntax.Language + "Class")?.Value).IsEqualTo(ClassName(index));
        }
    }

    /// <summary>Reports the first malformed page in page order even though later pages are also read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParallelLoadReportsFirstMalformedPageInPageOrder()
    {
        using var project = new TemporaryProject();
        for (var index = 0; index < ManyPages; index++)
        {
            var broken = index is FirstBrokenPage or SecondBrokenPage;
            project.Write(index, broken ? "<Page><Unclosed></Page>" : Page(index));
        }

        var failure = await Assert.That(() => CompilerInputs.Load(project.Directory, null, Assembly)).Throws<InvalidDataException>();

        await Assert.That(failure?.Message).Contains(PageName(FirstBrokenPage));
        await Assert.That(failure?.Message).DoesNotContain(PageName(SecondBrokenPage));
        await Assert.That(failure?.Message).Contains("error RPF1001");
    }

    /// <summary>Lets a duplicate class on an earlier page win over a parse error on a later page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DuplicateClassOnEarlierPageWinsOverLaterParseError()
    {
        using var project = new TemporaryProject();
        for (var index = 0; index < ManyPages; index++)
        {
            project.Write(index, Page(index));
        }

        project.Write(1, Page(0));
        project.Write(FirstBrokenPage, "<Page><Unclosed></Page>");

        var failure = await Assert.That(() => CompilerInputs.Load(project.Directory, null, Assembly)).Throws<InvalidDataException>();

        await Assert.That(failure?.Message).Contains("Duplicate x:Class");
        await Assert.That(failure?.Message).Contains(PageName(1));
    }

    /// <summary>Applies dictionary rebasing while pages are read in parallel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParallelLoadRebasesDictionaryReferences()
    {
        using var project = new TemporaryProject();
        for (var index = 0; index < ManyPages; index++)
        {
            project.Write(
                index,
                $"<UserControl xmlns=\"{Presentation}\" xmlns:x=\"{Language}\" x:Class=\"{ClassName(index)}\">" +
                $"<UserControl.Resources><ResourceDictionary Source=\"{PageName(0)}\" /></UserControl.Resources></UserControl>");
        }

        foreach (var page in CompilerInputs.Load(project.Directory, null, Assembly))
        {
            await Assert.That(page.Root.Elements()[0].Elements()[0].Attribute("Source")?.Value).IsEqualTo($"/{Assembly};component/{PageName(0)}");
        }
    }

    /// <summary>Returns the file name of a generated page.</summary>
    /// <param name="index">The page number.</param>
    /// <returns>The page file name, which is also its logical path.</returns>
    private static string PageName(int index) => $"Page{index:D2}.xaml";

    /// <summary>Returns the class declared by a generated page.</summary>
    /// <param name="index">The page number.</param>
    /// <returns>The qualified class name.</returns>
    private static string ClassName(int index) => $"Demo.Page{index:D2}";

    /// <summary>Creates a small valid page with its own class.</summary>
    /// <param name="index">The page number.</param>
    /// <returns>The page XAML.</returns>
    private static string Page(int index) =>
        $"<UserControl xmlns=\"{Presentation}\" xmlns:x=\"{Language}\" x:Class=\"{ClassName(index)}\"><Button Content=\"{index}\" /></UserControl>";

    /// <summary>A scratch project directory that is deleted when disposed.</summary>
    private sealed class TemporaryProject : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TemporaryProject"/> class.</summary>
        internal TemporaryProject()
        {
            Directory = Path.Combine(Path.GetTempPath(), "RPF", "Inputs", Guid.NewGuid().ToString("N"));
            _ = System.IO.Directory.CreateDirectory(Directory);
        }

        /// <summary>Gets the project directory.</summary>
        internal string Directory { get; }

        /// <inheritdoc/>
        public void Dispose() => System.IO.Directory.Delete(Directory, recursive: true);

        /// <summary>Writes one generated page.</summary>
        /// <param name="index">The page number.</param>
        /// <param name="xaml">The page content.</param>
        internal void Write(int index, string xaml) => File.WriteAllText(Path.Combine(Directory, PageName(index)), xaml);
    }
}
