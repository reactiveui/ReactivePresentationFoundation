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
/// Walks and measures the text object model of a document sequence, with deterministic character measurement. The containers and positions are internal,
/// so the benchmark reaches them through the service provider of the sequence and binds delegates to the members of the internal interfaces. The container
/// that spans the documents through one flow order exists before and after the sequence container; the benchmarks of the sequence container find no
/// container, and return zero, where the service does not exist.
/// </summary>
[MemoryDiagnoser]
public class FixedDocumentTextBenchmarks
{
    /// <summary>The number of lines of the page of a document, which make one paragraph.</summary>
    private const int LinesPerPage = 40;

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

    /// <summary>The divisor that gives the middle of a distance.</summary>
    private const int MiddleDivisor = 2;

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

    /// <summary>The type of the container that spans the documents through one flow order.</summary>
    private static readonly Type FlowContainerType = typeof(FixedPage).Assembly.GetType($"{Namespace}FixedTextContainer", true)!;

    /// <summary>The property that gives the first position of a container.</summary>
    private static readonly PropertyInfo StartProperty = ContainerType.GetProperty("Start", Members)!;

    /// <summary>The property that gives the last position of a container.</summary>
    private static readonly PropertyInfo EndProperty = ContainerType.GetProperty("End", Members)!;

    /// <summary>The method that gives the distance to another position.</summary>
    private static readonly MethodInfo OffsetMethod = PointerType.GetMethod("GetOffsetToPosition", Members)!;

    /// <summary>The method that compares two positions.</summary>
    private static readonly MethodInfo CompareMethod = PointerType.GetMethod("CompareTo", Members, [PointerType])!;

    /// <summary>The method that forgets the flow order of the container that spans the documents.</summary>
    private static readonly MethodInfo InvalidateMethod = FlowContainerType.GetMethod("Invalidate", Members)!;

    /// <summary>The method that creates a position some symbols away.</summary>
    private static readonly MethodInfo CreateAtMethod = PointerType.GetMethod("CreatePointer", Members, [typeof(int), typeof(LogicalDirection)])!;

    /// <summary>The sequence that holds the documents.</summary>
    private FixedDocumentSequence _sequence = new();

    /// <summary>The text container that spans the documents through one flow order.</summary>
    private object? _flowContainer;

    /// <summary>The text container that walks across the text containers of the documents; null where the sequence has none.</summary>
    private object? _sequenceContainer;

    /// <summary>Gets or sets the number of documents of the sequence.</summary>
    [Params(1, 8)]
    public int Documents { get; set; }

    /// <summary>Creates the documents and reaches the text containers of the sequence.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var font = FindFont();
        _sequence = new();
        for (var index = 0; index < Documents; index++)
        {
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            for (var line = 0; line < LinesPerPage; line++)
            {
                _ = page.Children.Add(Label(font, $"Line {line} of document {index}", FirstTop + (line * LinePitch)));
            }

            var document = new FixedDocument();
            _ = document.Pages.Add(new PageContent { Child = page });
            DocumentReference reference = new();
            reference.SetDocument(document);
            _sequence.References.Add(reference);
        }

        var provider = (IServiceProvider)_sequence;
        _flowContainer = provider.GetService(FlowContainerType);
        _sequenceContainer = provider.GetService(ContainerType);
        _ = Walk(_flowContainer);
        _ = Walk(_sequenceContainer);
    }

    /// <summary>Walks the container that spans the documents context by context.</summary>
    /// <returns>The number of contexts.</returns>
    [Benchmark(Baseline = true)]
    public int WalkFlowContainer() => Walk(_flowContainer);

    /// <summary>Walks the container of the sequence context by context, across the documents.</summary>
    /// <returns>The number of contexts; zero where the sequence has no such container.</returns>
    [Benchmark]
    public int WalkSequenceContainer() => Walk(_sequenceContainer);

    /// <summary>Measures the distance from the start to the end of the container that spans the documents.</summary>
    /// <returns>The distance in symbols.</returns>
    [Benchmark]
    public int DistanceFlowContainer() => Distance(_flowContainer);

    /// <summary>Forgets the flow order of the container that spans the documents and reads the pages again, which makes the nodes of the text runs.</summary>
    /// <returns>The distance in symbols.</returns>
    [Benchmark]
    public int ReadFlowOrder()
    {
        _ = InvalidateMethod.Invoke(_flowContainer, null);
        return Distance(_flowContainer);
    }

    /// <summary>Measures the distance from the start to the end of the container of the sequence.</summary>
    /// <returns>The distance in symbols; zero where the sequence has no such container.</returns>
    [Benchmark]
    public int DistanceSequenceContainer() => Distance(_sequenceContainer);

    /// <summary>Creates a position half way into the container of the sequence and compares it with the end.</summary>
    /// <returns>The result of the comparison; zero where the sequence has no such container.</returns>
    [Benchmark]
    public int MiddleOfSequenceContainer()
    {
        if (_sequenceContainer is null)
        {
            return 0;
        }

        var start = StartProperty.GetValue(_sequenceContainer)!;
        var end = EndProperty.GetValue(_sequenceContainer)!;
        var count = (int)OffsetMethod.Invoke(start, [end])!;
        var middle = CreateAtMethod.Invoke(start, [count / MiddleDivisor, LogicalDirection.Forward])!;
        return (int)CompareMethod.Invoke(middle, [end])!;
    }

    /// <summary>Walks a container context by context from its start.</summary>
    /// <param name="container">The container; null for none.</param>
    /// <returns>The number of contexts.</returns>
    private static int Walk(object? container)
    {
        if (container is null)
        {
            return 0;
        }

        var start = StartProperty.GetValue(container)!;
        var pointer = PointerType.GetMethod("CreatePointer", Members, Type.EmptyTypes)!.Invoke(start, null)!;
        var context = (Func<LogicalDirection, TextPointerContext>)Delegate.CreateDelegate(
            typeof(Func<LogicalDirection, TextPointerContext>),
            pointer,
            PointerType.GetMethod("GetPointerContext", Members)!);
        var move = (Func<LogicalDirection, bool>)Delegate.CreateDelegate(typeof(Func<LogicalDirection, bool>), pointer, PointerType.GetMethod("MoveToNextContextPosition", Members)!);
        var count = 0;
        do
        {
            count += (int)context(LogicalDirection.Forward);
        }
        while (move(LogicalDirection.Forward));

        return count;
    }

    /// <summary>Measures the distance from the start to the end of a container.</summary>
    /// <param name="container">The container; null for none.</param>
    /// <returns>The distance in symbols.</returns>
    private static int Distance(object? container)
    {
        if (container is null)
        {
            return 0;
        }

        var start = StartProperty.GetValue(container)!;
        var end = EndProperty.GetValue(container)!;
        return (int)OffsetMethod.Invoke(start, [end])!;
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
