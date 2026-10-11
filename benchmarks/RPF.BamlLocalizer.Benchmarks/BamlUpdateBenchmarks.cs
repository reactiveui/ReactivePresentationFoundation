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

    /// <summary>The text that replaces the content, which WPF's writer records with the converter of the property.</summary>
    private const string ChangedText = "World";

    /// <summary>The system resource key that replaces the content, which WPF's writer records with a negative identifier.</summary>
    private const string ChangedSystemKey = "{x:Static SystemColors.ControlBrushKey}";

    /// <summary>The static resource that replaces the content of every value of the dictionary.</summary>
    private const string ChangedStaticResource = "{StaticResource Brush}";

    /// <summary>The full name of the type of the dictionary.</summary>
    private const string DictionaryClass = "System.Windows.ResourceDictionary";

    /// <summary>The localizer of the document.</summary>
    private BamlLocalizer _localizer = null!;

    /// <summary>The resources as extracted, so that no value is changed.</summary>
    private BamlLocalizationDictionary _unchanged = null!;

    /// <summary>The resources with a new boolean, enumeration value and brush on every button.</summary>
    private BamlLocalizationDictionary _changed = null!;

    /// <summary>The resources with a markup extension that compiles to several records as the content of every button.</summary>
    private BamlLocalizationDictionary _extensions = null!;

    /// <summary>The resources with a plain text as the content of every button.</summary>
    private BamlLocalizationDictionary _text = null!;

    /// <summary>The resources with a system resource key as the content of every button.</summary>
    private BamlLocalizationDictionary _systemKeys = null!;

    /// <summary>The localizer of the dictionary.</summary>
    private BamlLocalizer _dictionaryLocalizer = null!;

    /// <summary>The resources of the dictionary with a static resource as the content of every value.</summary>
    private BamlLocalizationDictionary _staticResources = null!;

    /// <summary>The stream that holds the BAML of the dictionary.</summary>
    private MemoryStream _dictionaryInput = null!;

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

        _text = _localizer.ExtractResources();
        _systemKeys = _localizer.ExtractResources();
        for (var index = 0; index < ButtonCount; index++)
        {
            _text[new(Uid(index), ContentOwner, ContentProperty)].Content = ChangedText;
            _systemKeys[new(Uid(index), ContentOwner, ContentProperty)].Content = ChangedSystemKey;
        }

        _dictionaryInput = new(BuildDictionary(ButtonCount));
        _dictionaryLocalizer = new(_dictionaryInput);
        _staticResources = _dictionaryLocalizer.ExtractResources();
        for (var index = 0; index < ButtonCount; index++)
        {
            _staticResources[new(Uid(index), ContentOwner, ContentProperty)].Content = ChangedStaticResource;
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

    /// <summary>Updates the document with a plain text as the content of every button, which has the converter of the content property.</summary>
    /// <returns>The length of the BAML.</returns>
    [Benchmark]
    public long UpdateChangedText()
    {
        _output.SetLength(0);
        _localizer.UpdateBaml(_output, _text);
        return _output.Length;
    }

    /// <summary>Updates the document with a system resource key as the content of every button.</summary>
    /// <returns>The length of the BAML.</returns>
    [Benchmark]
    public long UpdateChangedSystemResourceKeys()
    {
        _output.SetLength(0);
        _localizer.UpdateBaml(_output, _systemKeys);
        return _output.Length;
    }

    /// <summary>Updates a dictionary of deferred content with a static resource as the content of every value.</summary>
    /// <returns>The length of the BAML.</returns>
    [Benchmark]
    public long UpdateChangedDeferredStaticResources()
    {
        _output.SetLength(0);
        _dictionaryLocalizer.UpdateBaml(_output, _staticResources);
        return _output.Length;
    }

    /// <summary>Releases the streams.</summary>
    /// <param name="disposing">Whether the managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _input?.Dispose();
            _dictionaryInput?.Dispose();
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

    /// <summary>Builds a dictionary of deferred content: a key for each button, then the buttons, whose offsets the writer sets.</summary>
    /// <param name="count">The number of buttons.</param>
    /// <returns>The BAML.</returns>
    private static byte[] BuildDictionary(int count)
    {
        var document = new BamlTestDocument().Start();
        _ = document.Add(BamlRecordType.AssemblyInfo, [FrameworkAssembly], typeof(Button).Assembly.FullName!);
        _ = document.Add(BamlRecordType.AssemblyInfo, [CoreAssembly], typeof(System.Windows.Media.Brush).Assembly.FullName!);
        _ = document.Add(BamlRecordType.StringInfo, [0], "Key");
        document.Add(BamlRecordType.XmlnsProperty, [], string.Empty, PresentationNamespace).SetIds([(short)FrameworkAssembly, (short)CoreAssembly]);
        document.Add(BamlRecordType.XmlnsProperty, [], "x", DefinitionNamespace).SetIds([]);
        _ = document.Element(DictionaryClass);
        var content = document.Add(BamlRecordType.DeferableContentStart, [0]);
        var keys = new BamlRecord[count];
        for (var index = 0; index < count; index++)
        {
            keys[index] = document.Add(BamlRecordType.DefAttributeKeyString, [0, 0, 1, 1]);
        }

        var values = new BamlRecord[count];
        for (var index = 0; index < count; index++)
        {
            var first = document.Records.Count;
            _ = document.Element(ButtonClass, Uid(index));
            values[index] = document.Records[first];
            _ = document.Property("ContentControl_Content", "Hello");
            _ = document.EndElement();
        }

        var end = document.Add(BamlRecordType.ElementEnd, []);
        _ = document.End();
        content.AnchorBase = content;
        content.Anchor = end;
        for (var index = 0; index < count; index++)
        {
            keys[index].AnchorBase = values[0];
            keys[index].Anchor = values[index];
        }

        return document.ToBytes();
    }

    /// <summary>Gets the identifier of the type of a serializer, without the sign that marks a known type.</summary>
    /// <param name="name">The name of the type.</param>
    /// <returns>The identifier.</returns>
    private static long Serializer(string name) => -BamlTestDocument.KnownType(name);
}
