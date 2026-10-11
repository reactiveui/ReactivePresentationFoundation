// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Windows.Baml2006;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Maintains one reader and writer session while translating WPF-specific nodes.</summary>
internal sealed partial class WpfXamlLoaderState
{
    /// <summary>The presentation options namespace used by Freeze.</summary>
    private const string PresentationOptionsNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation/options";

    /// <summary>The frame offset used to locate the parent of the current frame.</summary>
    private const int PreviousFrameOffset = 2;

    /// <summary>The source-defined presentation Freeze descriptor.</summary>
    private static readonly XamlDirective FreezeDirective = new(PresentationOptionsNamespace, "Freeze");

    /// <summary>The dependency-property descriptor used for attached XML whitespace metadata.</summary>
    private static readonly XamlMember AttachedXmlSpace = new WpfXamlMember(
        XmlAttributeProperties.XmlSpaceProperty,
        true,
        WpfSharedXamlSchemaContext.Instance,
        true);

    /// <summary>The current object and namespace frames.</summary>
    private readonly List<WpfXamlFrame> _frames = [new()];

    /// <summary>The style connector supplied by an existing root object.</summary>
    private readonly IStyleConnector _styleConnector;

    /// <summary>Whether dictionaries created in this session retain restrictive source loading.</summary>
    private readonly bool _isUnsafe;

    /// <summary>Whether line information capability has been checked.</summary>
    private bool _lineInfoInitialized;

    /// <summary>Whether line information should be forwarded.</summary>
    private bool _shouldPassLineInfo;

    /// <summary>The next persistence identifier to assign.</summary>
    private int _persistId = 1;

    /// <summary>Initializes a new instance of the <see cref="WpfXamlLoaderState"/> class.</summary>
    /// <param name="reader">The XAML node reader.</param>
    /// <param name="styleConnector">The connector supplied by an existing root object.</param>
    internal WpfXamlLoaderState(System.Xaml.XamlReader reader, IStyleConnector styleConnector = null)
        : this(reader, styleConnector, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WpfXamlLoaderState"/> class.</summary>
    /// <param name="reader">The XAML node reader.</param>
    /// <param name="styleConnector">The connector supplied by an existing root object.</param>
    /// <param name="skipJournaledProperties">Whether to skip journaled dependency properties.</param>
    /// <param name="isUnsafe">Whether the trusted caller supplied a restrictive reader.</param>
    internal WpfXamlLoaderState(System.Xaml.XamlReader reader, IStyleConnector styleConnector, bool skipJournaledProperties, bool isUnsafe = false)
    {
        Reader = reader;
        _styleConnector = styleConnector;
        _skipJournaledProperties = skipJournaledProperties;
        _isUnsafe = isUnsafe;
        LineInfo = reader as IXamlLineInfo;
        XamlObjectWriterSettings settings = new()
        {
            IgnoreCanConvert = true,
            PreferUnconvertedDictionaryKeys = true,
            AfterBeginInitHandler = OnAfterBeginInit
        };
        Writer = new(reader.SchemaContext, settings);
    }

    /// <summary>Initializes a new instance of the <see cref="WpfXamlLoaderState"/> class for a deferred load.</summary>
    /// <param name="reader">The deferred XAML node reader.</param>
    /// <param name="rootObject">The root object that may supply a style connector.</param>
    /// <param name="skipJournaledProperties">Whether to skip journaled dependency properties.</param>
    /// <param name="writerFactory">The captured writer factory.</param>
    /// <param name="parentSettings">The captured parent writer settings.</param>
    internal WpfXamlLoaderState(System.Xaml.XamlReader reader, object rootObject, bool skipJournaledProperties, IXamlObjectWriterFactory writerFactory, XamlObjectWriterSettings parentSettings)
    {
        Reader = reader;
        _styleConnector = rootObject as IStyleConnector;
        _skipJournaledProperties = skipJournaledProperties;
        LineInfo = reader as IXamlLineInfo;

        // The copy constructor retains AccessLevel without requiring the optional permissions assembly here.
        // Reset everything except the four settings copied by WPF's deferred-load helper.
        XamlObjectWriterSettings settings = parentSettings is null ? new() : new(parentSettings);
        settings.AfterEndInitHandler = null;
        settings.AfterPropertiesHandler = null;
        settings.BeforePropertiesHandler = null;
        settings.ExternalNameScope = null;
        settings.IgnoreCanConvert = true;
        settings.PreferUnconvertedDictionaryKeys = true;
        settings.RegisterNamesOnExternalNamescope = false;
        settings.RootObjectInstance = null;
        settings.XamlSetValueHandler = null;
        settings.AfterBeginInitHandler = OnAfterBeginInit;
        Writer = writerFactory.GetXamlObjectWriter(settings);
    }

    /// <summary>Gets the reader associated with this load session.</summary>
    internal System.Xaml.XamlReader Reader { get; }

    /// <summary>Gets the object writer associated with this load session.</summary>
    internal XamlObjectWriter Writer { get; }

    /// <summary>Gets the first object the writer created, which is the root of the document, or null before it exists.</summary>
    internal object RootInstance { get; private set; }

    /// <summary>Gets the reader's current line information provider.</summary>
    internal IXamlLineInfo LineInfo { get; }

    /// <summary>Gets the active frame.</summary>
    private WpfXamlFrame CurrentFrame => _frames[_frames.Count - 1];

    /// <summary>Gets the parent frame.</summary>
    private WpfXamlFrame PreviousFrame => _frames[_frames.Count - PreviousFrameOffset];

    /// <summary>Reads and transforms one node, preserving state for the next call.</summary>
    /// <returns>True when a node was read; otherwise false at end of input.</returns>
    internal bool ReadAndTransformOneNode()
    {
        if (!_lineInfoInitialized)
        {
            _shouldPassLineInfo = LineInfo is { HasLineInfo: true } && Writer is not null &&
                ((IXamlLineInfoConsumer)Writer).ShouldProvideLineInfo;
            _lineInfoInitialized = true;
        }

        if (!Reader.Read())
        {
            return false;
        }

        if (_shouldPassLineInfo && LineInfo.LineNumber != 0 && Writer is IXamlLineInfoConsumer consumer)
        {
            consumer.SetLineInfo(LineInfo.LineNumber, LineInfo.LinePosition);
        }

        TransformCurrentNode();
        return true;
    }

    /// <summary>Reads and transforms nodes until the reader reaches the end of input.</summary>
    internal void TransformAllNodes()
    {
        do
        {
            if (!ReadAndTransformOneNode())
            {
                return;
            }
        }
        while (true);
    }

    /// <summary>Determines whether a member is the presentation options Freeze directive.</summary>
    /// <param name="member">The member to inspect.</param>
    /// <returns>True when it is the Freeze directive.</returns>
    private static bool IsFreezeDirective(XamlMember member) => member.IsDirective && member == FreezeDirective;

    /// <summary>Determines whether a member represents xml:space.</summary>
    /// <param name="member">The member to inspect.</param>
    /// <returns>True when it is xml:space.</returns>
    private static bool IsXmlSpaceMember(XamlMember member) => member == XamlLanguage.Space || member == AttachedXmlSpace;

    /// <summary>Applies initialization metadata to each object as it enters the graph.</summary>
    /// <param name="sender">The object writer raising the callback.</param>
    /// <param name="args">The object instance that began initialization.</param>
    private void OnAfterBeginInit(object sender, XamlObjectEventArgs args)
    {
        if (_isUnsafe && args.Instance is ResourceDictionary resourceDictionary)
        {
            resourceDictionary.IsUnsafe = true;
        }

        if (args.Instance is UIElement uiElement)
        {
            int persistId = _persistId;
            _persistId++;
            uiElement.SetPersistId(persistId);
        }

        if (args.Instance is DependencyObject dependencyObject && CurrentFrame.XmlnsDictionary is not null)
        {
            XmlnsDictionary dictionary = CurrentFrame.XmlnsDictionary;
            dictionary.Seal();
            XmlAttributeProperties.SetXmlnsDictionary(dependencyObject, dictionary);
        }

        RootInstance ??= args.Instance;
        CurrentFrame.Instance = args.Instance;
        _ = sender;
    }

    /// <summary>Dispatches the reader's current node to its WPF-specific handler.</summary>
    private void TransformCurrentNode()
    {
        if (Reader.NodeType == XamlNodeType.NamespaceDeclaration)
        {
            WriteNamespace();
        }
        else if (Reader.NodeType == XamlNodeType.StartObject)
        {
            WriteStartObject();
        }
        else if (Reader.NodeType == XamlNodeType.GetObject)
        {
            WriteGetObject();
        }
        else if (Reader.NodeType == XamlNodeType.EndObject)
        {
            WriteEndObject();
        }
        else if (Reader.NodeType == XamlNodeType.StartMember)
        {
            WriteStartMember();
        }
        else if (Reader.NodeType == XamlNodeType.EndMember)
        {
            WriteEndMember();
        }
        else if (Reader.NodeType == XamlNodeType.Value)
        {
            WriteValue();
        }
        else
        {
            Writer.WriteNode(Reader);
        }
    }

    /// <summary>Forwards a namespace and records it in the current scoped namespace dictionary.</summary>
    private void WriteNamespace()
    {
        Writer.WriteNode(Reader);
        if (_frames.Count == 1 || CurrentFrame.Type is not null)
        {
            PushFrame();
            CurrentFrame.XmlnsDictionary = CloneNamespaceDictionary();
        }

        CurrentFrame.XmlnsDictionary.Add(Reader.Namespace.Prefix, Reader.Namespace.Namespace);
    }

    /// <summary>Forwards an object start and establishes its type and inherited freeze state.</summary>
    private void WriteStartObject()
    {
        Writer.WriteNode(Reader);
        if (_frames.Count > 1 && CurrentFrame.Type is null)
        {
            CurrentFrame.Type = Reader.Type;
            return;
        }

        bool inheritFreeze = CurrentFrame.FreezeFreezable;
        PushFrame();
        CurrentFrame.Type = Reader.Type;
        CurrentFrame.FreezeFreezable = inheritFreeze;
    }

    /// <summary>Forwards a get-object node and assigns its collection type.</summary>
    private void WriteGetObject()
    {
        Writer.WriteNode(Reader);
        if (CurrentFrame.Type is not null)
        {
            PushFrame();
        }

        CurrentFrame.Type = PreviousFrame.Property.Type;
    }

    /// <summary>Completes the current object and applies freeze and xml:space metadata.</summary>
    private void WriteEndObject()
    {
        Writer.WriteNode(Reader);
        if (CurrentFrame.FreezeFreezable && Writer.Result is Freezable freezable && freezable.CanFreeze)
        {
            freezable.Freeze();
        }

        if (Writer.Result is DependencyObject dependencyObject && CurrentFrame.XmlSpace.HasValue)
        {
            XmlAttributeProperties.SetXmlSpace(dependencyObject, CurrentFrame.XmlSpace.Value ? "default" : "preserve");
        }

        PopFrame();
    }

    /// <summary>Records the active member and suppresses WPF-only directives from the writer.</summary>
    private void WriteStartMember()
    {
        if (!IsFreezeDirective(Reader.Member) && !IsXmlSpaceMember(Reader.Member))
        {
            Writer.WriteNode(Reader);
        }

        CurrentFrame.Property = Reader.Member;
        TrySkipJournaledProperty();
    }

    /// <summary>Ends the active member and omits WPF-only directives from the writer.</summary>
    private void WriteEndMember()
    {
        XamlMember property = CurrentFrame.Property;
        if (!IsFreezeDirective(property) && !IsXmlSpaceMember(property))
        {
            Writer.WriteNode(Reader);
        }

        CurrentFrame.Property = null;
    }

    /// <summary>Handles WPF directives and forwards ordinary values.</summary>
    private void WriteValue()
    {
        XamlMember property = CurrentFrame.Property;
        if (property.IsDirective && property == XamlLanguage.Shared)
        {
            CheckSharedValue();
        }

        if (IsFreezeDirective(property))
        {
            CurrentFrame.FreezeFreezable = Convert.ToBoolean(Reader.Value, System.Globalization.CultureInfo.GetCultureInfo("en-US"));
            return;
        }

        if (IsXmlSpaceMember(property))
        {
            RecordXmlSpace();
            return;
        }

        ConnectStyleIfNeeded(property);
        Writer.WriteNode(Reader);
    }

    /// <summary>Throws for an explicit loose-XAML request to disable resource sharing.</summary>
    private void CheckSharedValue()
    {
        if (!bool.TryParse(Reader.Value as string, out bool isShared) || isShared)
        {
            return;
        }

        throw new XamlParseException("The Shared attribute is not supported in loose XAML.");
    }

    /// <summary>Records xml:space only when the current object is a dependency object.</summary>
    private void RecordXmlSpace()
    {
        if (CurrentFrame.Type is null || !typeof(DependencyObject).IsAssignableFrom(CurrentFrame.Type.UnderlyingType))
        {
            return;
        }

        CurrentFrame.XmlSpace = (string)Reader.Value == "default";
    }

    /// <summary>Connects a style's connection identifier to an existing style connector.</summary>
    /// <param name="property">The current member.</param>
    private void ConnectStyleIfNeeded(XamlMember property)
    {
        if (_styleConnector is null
            || CurrentFrame.Instance is null
            || property != XamlLanguage.ConnectionId
            || CurrentFrame.Type is null
            || !typeof(Style).IsAssignableFrom(CurrentFrame.Type.UnderlyingType))
        {
            return;
        }

        _styleConnector.Connect((int)Reader.Value, CurrentFrame.Instance);
    }

    /// <summary>Creates a new namespace declaration frame.</summary>
    private void PushFrame()
    {
        _frames.Add(new());
    }

    /// <summary>Removes the current object frame after its end node is processed.</summary>
    private void PopFrame()
    {
        if (_frames.Count == 0)
        {
            return;
        }

        _frames.RemoveAt(_frames.Count - 1);
    }

    /// <summary>Creates a copy of the nearest namespace dictionary already built in the active frames.</summary>
    /// <returns>A copy of the nearest dictionary, or a new empty dictionary when none exists.</returns>
    private XmlnsDictionary CloneNamespaceDictionary()
    {
        for (int index = _frames.Count - 1; index >= 0; index--)
        {
            XmlnsDictionary dictionary = _frames[index].XmlnsDictionary;
            if (dictionary is not null)
            {
                return new(dictionary);
            }
        }

        return new();
    }

    /// <summary>Stores the frame state needed by WPF node loading.</summary>
    private sealed class WpfXamlFrame
    {
        /// <summary>Gets or sets the current XAML type.</summary>
        internal XamlType Type { get; set; }

        /// <summary>Gets or sets the current member.</summary>
        internal XamlMember Property { get; set; }

        /// <summary>Gets or sets the instantiated object for this frame.</summary>
        internal object Instance { get; set; }

        /// <summary>Gets or sets the scoped XML namespace dictionary.</summary>
        internal XmlnsDictionary XmlnsDictionary { get; set; }

        /// <summary>Gets or sets whether this object inherits freezing.</summary>
        internal bool FreezeFreezable { get; set; }

        /// <summary>Gets or sets the effective xml:space default value.</summary>
        internal bool? XmlSpace { get; set; }
    }
}
