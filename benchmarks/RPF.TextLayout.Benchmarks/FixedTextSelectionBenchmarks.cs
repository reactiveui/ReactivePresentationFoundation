// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Measures the range, the selection and the insertion positions of the text container of a fixed document, with deterministic character measurement. The
/// container and its positions are internal, so the benchmark reaches them through the service provider of the document and binds delegates to their
/// members. The members that a build does not have make a benchmark return zero, so the same workload runs before and after a change.
/// </summary>
[MemoryDiagnoser]
public class FixedTextSelectionBenchmarks
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 20;

    /// <summary>The top of the first line.</summary>
    private const double FirstTop = 20;

    /// <summary>The distance between the tops of two lines of one paragraph.</summary>
    private const double LinePitch = 14;

    /// <summary>The namespace of the internal types of the text object model.</summary>
    private const string Namespace = "System.Windows.Documents.";

    /// <summary>The flags of the internal members of the text object model.</summary>
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The paths of the font files that the glyph runs of the pages name, the first one that exists is used.</summary>
    private static readonly string[] FontPaths =
    [
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
        "/Library/Fonts/Arial.ttf",
        @"C:\Windows\Fonts\arial.ttf",
    ];

    /// <summary>The type of the interface of the positions.</summary>
    private static readonly Type PointerType = typeof(FixedPage).Assembly.GetType($"{Namespace}ITextPointer", true)!;

    /// <summary>The type of the interface of the containers.</summary>
    private static readonly Type ContainerType = typeof(FixedPage).Assembly.GetType($"{Namespace}ITextContainer", true)!;

    /// <summary>The type of the text container of a fixed document.</summary>
    private static readonly Type FlowContainerType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextContainer", true)!;

    /// <summary>The property that gives the first position of a container.</summary>
    private static readonly PropertyInfo StartProperty = ContainerType.GetProperty("Start", Members)!;

    /// <summary>The method that gives the range of all text.</summary>
    private static readonly MethodInfo AllRangeMethod = FlowContainerType.GetMethod("GetAllRange", Members)!;

    /// <summary>The method that reads the text of a range, which the container has once for the range type.</summary>
    private static readonly MethodInfo? TextMethod = FindTextMethod();

    /// <summary>The method that selects a range or clears the selection.</summary>
    private static readonly MethodInfo? SelectMethod = FindSelectMethod();

    /// <summary>The method that moves a position to the closest insertion position; null where the interface has none.</summary>
    private static readonly MethodInfo? MoveToInsertionMethod = PointerType.GetMethod("MoveToInsertionPosition", Members);

    /// <summary>The method that moves a position to the next insertion position; null where the interface has none.</summary>
    private static readonly MethodInfo? MoveToNextInsertionMethod = PointerType.GetMethod("MoveToNextInsertionPosition", Members);

    /// <summary>The method that creates a movable position at the same place.</summary>
    private static readonly MethodInfo CreatePointerMethod = PointerType.GetMethod("CreatePointer", Members, Type.EmptyTypes)!;

    /// <summary>The text container of the document.</summary>
    private object? _container;

    /// <summary>The range of all text, boxed.</summary>
    private object? _range;

    /// <summary>Gets or sets the number of lines of the page.</summary>
    [Params(10, 40)]
    public int Lines { get; set; }

    /// <summary>Creates the document and reads its text.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        for (var line = 0; line < Lines; line++)
        {
            _ = page.Children.Add(Label(font, $"Line {line} of the document", FirstTop + (line * LinePitch)));
        }

        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
        _container = ((IServiceProvider)document).GetService(FlowContainerType);
        _range = AllRangeMethod.Invoke(_container, null);
        _ = ReadAllText();
    }

    /// <summary>Gives the range of all text and reads its text.</summary>
    /// <returns>The number of characters.</returns>
    [Benchmark(Baseline = true)]
    public int ReadAllText() => TextMethod?.Invoke(_container, [AllRangeMethod.Invoke(_container, null)]) is string text ? text.Length : 0;

    /// <summary>Selects all text and clears the selection, which updates the highlights of the page.</summary>
    /// <returns>The number of characters of the selection.</returns>
    [Benchmark]
    public int SelectAllAndClear()
    {
        _ = SelectMethod?.Invoke(_container, [_range]);
        var length = TextMethod?.Invoke(_container, [_range]) is string text ? text.Length : 0;
        _ = SelectMethod?.Invoke(_container, [null]);
        return length;
    }

    /// <summary>Walks a position over all caret units of the page.</summary>
    /// <returns>The number of caret units; zero where the interface has no insertion positions.</returns>
    [Benchmark]
    public int WalkInsertionPositions()
    {
        if (_container is null || MoveToInsertionMethod is null || MoveToNextInsertionMethod is null)
        {
            return 0;
        }

        var pointer = CreatePointerMethod.Invoke(StartProperty.GetValue(_container), null)!;
        _ = MoveToInsertionMethod.Invoke(pointer, [LogicalDirection.Forward]);
        var count = 0;
        while ((bool)MoveToNextInsertionMethod.Invoke(pointer, [LogicalDirection.Forward])!)
        {
            count++;
        }

        return count;
    }

    /// <summary>Finds the method of the container that reads the text of a range, which takes the one argument that is not a place span.</summary>
    /// <returns>The method; null when there is none.</returns>
    private static MethodInfo? FindTextMethod()
    {
        foreach (var method in FlowContainerType.GetMethods(Members))
        {
            if (method.Name == "GetText" && method.GetParameters() is [{ ParameterType.Name: "FixedTextRange" }])
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Finds the method of the container that selects a range.</summary>
    /// <returns>The method; null when there is none.</returns>
    private static MethodInfo? FindSelectMethod()
    {
        foreach (var method in FlowContainerType.GetMethods(Members))
        {
            if (method.Name == "Select" && method.GetParameters() is [{ ParameterType.Name: "Nullable`1" }])
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Finds the font of the glyph runs.</summary>
    /// <returns>The URI of the font file.</returns>
    private static Uri FindFont()
    {
        for (var index = 0; index < FontPaths.Length; index++)
        {
            if (File.Exists(FontPaths[index]))
            {
                return new(FontPaths[index]);
            }
        }

        throw new FileNotFoundException("No font file for the glyph runs was found.");
    }

    /// <summary>Creates a glyph run element of a page.</summary>
    /// <param name="font">The URI of the font file.</param>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Label(Uri font, string text, double top)
    {
        var glyphs = new Glyphs { FontUri = font, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
