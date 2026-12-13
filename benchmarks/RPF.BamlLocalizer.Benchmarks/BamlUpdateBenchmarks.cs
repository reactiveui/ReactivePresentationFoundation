// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup.Localizer;
using BenchmarkDotNet.Attributes;
using RPF.Baml;
using RPF.Baml.Tests;

namespace RPF.BamlLocalization.Benchmarks;

/// <summary>Measures <c>BamlLocalizer.UpdateBaml</c> for a document of buttons whose custom values are changed.</summary>
[MemoryDiagnoser(false)]
public class BamlUpdateBenchmarks : IDisposable
{
    /// <summary>The namespace of the presentation elements.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The namespace of the definitions.</summary>
    private const string DefinitionNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The identifier of the framework assembly in the document.</summary>
    private const long FrameworkAssembly = 0;

    /// <summary>The identifier of the core assembly in the document.</summary>
    private const long CoreAssembly = 1;

    /// <summary>The full name of the type of the buttons.</summary>
    private const string ButtonClass = "System.Windows.Controls.Button";

    /// <summary>The first byte of the packed color of a brush.</summary>
    private const byte PackedBrushTag = 1;

    /// <summary>The value of the right alignment.</summary>
    private const byte RightAlignment = 2;

    /// <summary>The number of bytes of a packed color with its tag.</summary>
    private const int PackedBrushLength = 5;

    /// <summary>The color of the brush that the document has, as ARGB.</summary>
    private const uint BrushColor = 0xFF336699;

    /// <summary>The full name of the type that declares the enabled flag.</summary>
    private const string EnabledOwner = "System.Windows.UIElement";

    /// <summary>The full name of the type that declares the alignment.</summary>
    private const string AlignmentOwner = "System.Windows.FrameworkElement";

    /// <summary>The full name of the type that declares the background.</summary>
    private const string BackgroundOwner = "System.Windows.Controls.Control";

    /// <summary>The full name of the type that declares the content.</summary>
    private const string ContentOwner = "System.Windows.Controls.ContentControl";

    /// <summary>The name of the content property in a resource key.</summary>
    private const string ContentProperty = "Content";

    /// <summary>The markup extension that replaces the content, which has a named parameter and an enumeration value.</summary>
    private const string ChangedExtension = "{Binding Path=Name, Mode=TwoWay}";

    /// <summary>The localizer of the document.</summary>
    private BamlLocalizer _localizer = null!;

    /// <summary>The resources as extracted, so that no value is changed.</summary>
    private BamlLocalizationDictionary _unchanged = null!;

    /// <summary>The resources with a new boolean, enumeration value and brush on every button.</summary>
    private BamlLocalizationDictionary _changed = null!;

    /// <summary>The resources with a markup extension that compiles to several records as the content of every button.</summary>
    private BamlLocalizationDictionary _extensions = null!;

    /// <summary>The stream that holds the BAML that is localized.</summary>
    private MemoryStream _input = null!;

    /// <summary>The stream that receives the BAML.</summary>
    private MemoryStream _output = null!;

    /// <summary>Gets or sets the number of buttons in the document.</summary>
    [Params(10, 200)]
    public int ButtonCount { get; set; }

    /// <summary>Builds the document and the two sets of resources.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var bytes = BuildDocument(ButtonCount);
        _input = new(bytes);
        _localizer = new(_input);
        _unchanged = _localizer.ExtractResources();
        _changed = _localizer.ExtractResources();
        for (var index = 0; index < ButtonCount; index++)
        {
            var uid = Uid(index);
            _changed[new(uid, EnabledOwner, "IsEnabled")].Content = "False";
            _changed[new(uid, AlignmentOwner, nameof(HorizontalAlignment))].Content = "Center";
            _changed[new(uid, BackgroundOwner, "Background")].Content = "Blue";
        }

        _extensions = _localizer.ExtractResources();
        for (var index = 0; index < ButtonCount; index++)
        {
            _extensions[new(Uid(index), ContentOwner, ContentProperty)].Content = ChangedExtension;
        }

        _output = new();
        _localizer.UpdateBaml(_output, _changed);
        if (_output.Length == 0)
        {
            throw new InvalidOperationException("The update wrote nothing.");
        }
    }

    /// <summary>Releases the streams.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

    /// <summary>Releases the streams.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Updates the document without a change, which copies the records.</summary>
    /// <returns>The length of the BAML.</returns>
    [Benchmark(Baseline = true)]
    public long UpdateUnchanged()
    {
        _output.SetLength(0);
        _localizer.UpdateBaml(_output, _unchanged);
        return _output.Length;
    }

    /// <summary>Updates the document with a changed boolean, enumeration value and brush on every button.</summary>
    /// <returns>The length of the BAML.</returns>
    [Benchmark]
    public long UpdateChangedCustomValues()
    {
        _output.SetLength(0);
        _localizer.UpdateBaml(_output, _changed);
        return _output.Length;
    }

    /// <summary>Updates the document with a markup extension that compiles to several records as the content of every button.</summary>
    /// <returns>The length of the BAML.</returns>
    [Benchmark]
    public long UpdateChangedExtensions()
    {
        _output.SetLength(0);
        _localizer.UpdateBaml(_output, _extensions);
        return _output.Length;
    }

    /// <summary>Releases the streams.</summary>
    /// <param name="disposing">Whether the managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _input?.Dispose();
            _output?.Dispose();
        }
    }

    /// <summary>Gets the x:Uid of a button.</summary>
    /// <param name="index">The position of the button.</param>
    /// <returns>The Uid.</returns>
    private static string Uid(int index) => $"Button_{index}";

    /// <summary>Builds a document of buttons with a boolean, an enumeration value and a brush that are stored as custom records.</summary>
    /// <param name="count">The number of buttons.</param>
    /// <returns>The BAML.</returns>
    private static byte[] BuildDocument(int count)
    {
        var document = new BamlTestDocument().Start();
        _ = document.Add(BamlRecordType.AssemblyInfo, [FrameworkAssembly], typeof(Button).Assembly.FullName!);
        _ = document.Add(BamlRecordType.AssemblyInfo, [CoreAssembly], typeof(System.Windows.Media.Brush).Assembly.FullName!);
        document.Add(BamlRecordType.XmlnsProperty, [], string.Empty, PresentationNamespace).SetIds([(short)FrameworkAssembly, (short)CoreAssembly]);
        document.Add(BamlRecordType.XmlnsProperty, [], "x", DefinitionNamespace).SetIds([]);
        _ = document.Element("System.Windows.Controls.StackPanel");
        var brush = new byte[PackedBrushLength];
        brush[0] = PackedBrushTag;
        _ = BitConverter.TryWriteBytes(brush.AsSpan(1), BrushColor);
        for (var index = 0; index < count; index++)
        {
            _ = document.Element(ButtonClass, Uid(index));
            _ = document.Property("ContentControl_Content", "Hello");
            document.Add(BamlRecordType.PropertyCustom, [BamlTestDocument.KnownProperty("UIElement_IsEnabled"), Serializer(nameof(BooleanConverter))]).SetData([1]);
            document.Add(BamlRecordType.PropertyCustom, [BamlTestDocument.KnownProperty("FrameworkElement_HorizontalAlignment"), Serializer(nameof(EnumConverter))])
                .SetData([RightAlignment, 0, 0, 0]);
            document.Add(BamlRecordType.PropertyCustom, [BamlTestDocument.KnownProperty("Control_Background"), Serializer("XamlBrushSerializer")]).SetData(brush);
            _ = document.EndElement();
        }

        return document.EndElement().End().ToBytes();
    }

    /// <summary>Gets the identifier of the type of a serializer, without the sign that marks a known type.</summary>
    /// <param name="name">The name of the type.</param>
    /// <returns>The identifier.</returns>
    private static long Serializer(string name) => -BamlTestDocument.KnownType(name);
}
