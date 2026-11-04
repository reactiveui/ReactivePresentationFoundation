// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation MIT-licensed WPF ParserContext.
#nullable disable annotations
using System.Globalization;
using System.Xaml;
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Provides namespace, language, whitespace, and URI information to XAML parsers.</summary>
public class ParserContext : IUriContext
{
    /// <summary>The invariant English culture used by the WPF XML space converter.</summary>
    private static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>The actual mapper-owned resolution context, refreshed when the mapper changes.</summary>
    private XamlSchemaContext _schemaContext;

    /// <summary>The lazily created namespace declarations.</summary>
    private XmlnsDictionary _xmlnsDictionary;

    /// <summary>The active XML language.</summary>
    private string _xmlLang = string.Empty;

    /// <summary>The active XML whitespace setting.</summary>
    private string _xmlSpace = string.Empty;

    /// <summary>The saved language, whitespace, and target type frames.</summary>
    private Stack _langSpaceStack;

    /// <summary>The scope count since the last language or whitespace change.</summary>
    private int _repeat;

    /// <summary>The style or template target type in the active scope.</summary>
    private Type _targetType;

    /// <summary>The current freezable setting and unchanged scope count.</summary>
    private FreezeStackFrame _currentFreezeStackFrame;

    /// <summary>The saved freezable setting frames.</summary>
    private Stack<FreezeStackFrame> _freezeStack;

    /// <summary>Initializes a new instance of the <see cref="ParserContext"/> class.</summary>
    public ParserContext()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ParserContext"/> class from XML context information.</summary>
    /// <param name="xmlParserContext">The XML context to copy.</param>
    public ParserContext(XmlParserContext xmlParserContext)
    {
        ArgumentNullException.ThrowIfNull(xmlParserContext);
        _xmlLang = xmlParserContext.XmlLang;
        var converter = RPF.RuntimeTypeRegistry.GetConverter(typeof(XmlSpace));
        _xmlSpace = converter is null ? string.Empty : converter.ConvertToString(null, EnglishCulture, xmlParserContext.XmlSpace);
        _xmlnsDictionary = new();
        if (!string.IsNullOrEmpty(xmlParserContext.BaseURI))
        {
            BaseUri = new(xmlParserContext.BaseURI, UriKind.RelativeOrAbsolute);
        }

        var manager = xmlParserContext.NamespaceManager;
        if (manager is null)
        {
            return;
        }

        foreach (string prefix in manager)
        {
            _xmlnsDictionary.Add(prefix, manager.LookupNamespace(prefix));
        }
    }

    /// <summary>Gets or sets the document base URI.</summary>
    public Uri BaseUri { get; set; }

    /// <summary>Gets or sets the mapper used to resolve XAML types.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "CA2201", Justification = "WPF exposes NullReferenceException after this mapper transition.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST2409", Justification = "WPF exposes NullReferenceException after this mapper transition.")]
    public XamlTypeMapper XamlTypeMapper
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            _schemaContext = value?.CreateSchemaContext();
            if (value is not null)
            {
                return;
            }

            throw new NullReferenceException();
        }
    }

    /// <summary>Gets or sets the current XML language, normalizing null to an empty string.</summary>
    public string XmlLang
    {
        get => _xmlLang;
        set
        {
            EndRepeat();
            _xmlLang = value ?? string.Empty;
        }
    }

    /// <summary>Gets the namespace declarations for the current parsing scope.</summary>
    public XmlnsDictionary XmlnsDictionary => _xmlnsDictionary ??= new XmlnsDictionary();

    /// <summary>Gets or sets the current XML whitespace setting.</summary>
    public string XmlSpace
    {
        get => _xmlSpace;
        set
        {
            EndRepeat();
            _xmlSpace = value;
        }
    }

    /// <summary>Gets the actual resolution context shared with the assigned mapper.</summary>
    internal XamlSchemaContext SchemaContext => _schemaContext;

    /// <summary>Gets or sets the style or template target type for the current scope.</summary>
    internal Type TargetType
    {
        get => _targetType;
        set
        {
            EndRepeat();
            _targetType = value;
        }
    }

    /// <summary>Gets or sets a value indicating whether journaled dependency properties should be skipped.</summary>
    internal bool SkipJournaledProperties { get; set; }

    /// <summary>Gets or sets a value indicating whether freezables in this scope should be frozen.</summary>
    internal bool FreezeFreezables
    {
        get => _currentFreezeStackFrame.FreezeFreezables;
        set
        {
            if (value == _currentFreezeStackFrame.FreezeFreezables)
            {
                return;
            }

            _ = _currentFreezeStackFrame.DecrementRepeatCount();
            _freezeStack ??= new Stack<FreezeStackFrame>();
            _freezeStack.Push(_currentFreezeStackFrame);
            _currentFreezeStackFrame.Reset(value);
        }
    }

    /// <summary>Converts parser context information to an XML parser context.</summary>
    /// <param name="parserContext">The context to convert.</param>
    /// <returns>A new XML context containing the active declarations and settings.</returns>
    public static implicit operator XmlParserContext(ParserContext parserContext) => ToXmlParserContext(parserContext);

    /// <summary>Copies parser context information into a new XML parser context.</summary>
    /// <param name="parserContext">The context to convert.</param>
    /// <returns>The resulting XML context.</returns>
    public static XmlParserContext ToXmlParserContext(ParserContext parserContext)
    {
        ArgumentNullException.ThrowIfNull(parserContext);
        var manager = new XmlNamespaceManager(new NameTable());
        XmlSpace xmlSpace = ConvertXmlSpace(parserContext.XmlSpace);
        if (parserContext._xmlnsDictionary is not null)
        {
            foreach (string prefix in parserContext._xmlnsDictionary.Keys)
            {
                manager.AddNamespace(prefix, parserContext._xmlnsDictionary[prefix]);
            }
        }

        var context = new XmlParserContext(null, manager, parserContext.XmlLang, xmlSpace);
        if (parserContext.BaseUri is null)
        {
            context.BaseURI = null;
        }
        else
        {
            string serializedSafe = parserContext.BaseUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.SafeUnescaped);
            var sameUri = new Uri(serializedSafe);
            context.BaseURI = sameUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);
        }

        return context;
    }

    /// <summary>Begins a nested parsing scope.</summary>
    internal void PushScope()
    {
        _repeat++;
        _currentFreezeStackFrame.IncrementRepeatCount();
        _xmlnsDictionary?.PushScope();
    }

    /// <summary>Restores the language, whitespace, target type, namespaces, and freeze setting of the parent scope.</summary>
    internal void PopScope()
    {
        if (_repeat > 0)
        {
            _repeat--;
        }
        else if (_langSpaceStack is { Count: > 0 })
        {
            _repeat = (int)_langSpaceStack.Pop()!;
            _targetType = (Type)_langSpaceStack.Pop();
            _xmlSpace = (string)_langSpaceStack.Pop();
            _xmlLang = (string)_langSpaceStack.Pop();
        }

        if (!_currentFreezeStackFrame.DecrementRepeatCount())
        {
            _currentFreezeStackFrame = _freezeStack.Pop();
        }

        _xmlnsDictionary?.PopScope();
    }

    /// <summary>Converts a whitespace name using the same converter and fallback as WPF.</summary>
    /// <param name="value">The whitespace name.</param>
    /// <returns>The converted whitespace mode, or None for an invalid format.</returns>
    private static XmlSpace ConvertXmlSpace(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return System.Xml.XmlSpace.None;
        }

        var converter = RPF.RuntimeTypeRegistry.GetConverter(typeof(XmlSpace));
        if (converter is null)
        {
            return System.Xml.XmlSpace.None;
        }

        try
        {
            return (XmlSpace)converter.ConvertFromString(null, EnglishCulture, value)!;
        }
        catch (FormatException)
        {
            return System.Xml.XmlSpace.None;
        }
    }

    /// <summary>Saves scope-sensitive language and whitespace state before the first change in a scope.</summary>
    private void EndRepeat()
    {
        if (_repeat <= 0)
        {
            return;
        }

        _langSpaceStack ??= new Stack(1);
        _langSpaceStack.Push(XmlLang);
        _langSpaceStack.Push(XmlSpace);
        _langSpaceStack.Push(TargetType);
        _langSpaceStack.Push(_repeat);
        _repeat = 0;
    }

    /// <summary>Tracks the freeze setting between nested scope changes.</summary>
    private struct FreezeStackFrame
    {
        /// <summary>The number of scopes sharing this setting.</summary>
        private int _repeatCount;

        /// <summary>Gets the current freeze setting.</summary>
        internal bool FreezeFreezables { get; private set; }

        /// <summary>Records a nested scope that shares this setting.</summary>
        internal void IncrementRepeatCount() => _repeatCount++;

        /// <summary>Leaves an unchanged nested scope when one exists.</summary>
        /// <returns>Whether an unchanged scope existed.</returns>
        internal bool DecrementRepeatCount()
        {
            if (_repeatCount <= 0)
            {
                return false;
            }

            _repeatCount--;
            return true;
        }

        /// <summary>Starts a frame with a changed freeze setting.</summary>
        /// <param name="freezeFreezables">The new freeze setting.</param>
        internal void Reset(bool freezeFreezables)
        {
            FreezeFreezables = freezeFreezables;
            _repeatCount = 0;
        }
    }
}
