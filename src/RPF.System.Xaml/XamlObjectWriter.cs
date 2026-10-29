// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Builds an object graph from a stream of XAML nodes.</summary>
public partial class XamlObjectWriter : XamlWriter, IXamlLineInfoConsumer
{
    /// <summary>The schema context shared with the caller.</summary>
    private readonly XamlSchemaContext _schemaContext;

    /// <summary>The independent settings snapshot.</summary>
    private readonly XamlObjectWriterSettings _settings;

    /// <summary>The open object frames in node order.</summary>
    private readonly List<ObjectFrame> _frames = [new(null)];

    /// <summary>The namespace mappings visible to value services.</summary>
    private readonly Dictionary<string, string> _namespaces = [with(comparer: StringComparer.Ordinal)];

    /// <summary>The base scope and provided scope adapter retained across graph resets.</summary>
    private readonly WriterNameScope _externalNameScope;

    /// <summary>The assignments waiting for name resolution.</summary>
    private readonly List<NameFixup> _fixups = new();

    /// <summary>The root scope and optional external scope adapter.</summary>
    private WriterNameScope _nameScope;

    /// <summary>The ordered subscriptions and scope references retained across graph resets.</summary>
    private List<NameScopeCompletionSubscriber> _scopeCompleteSubscribers;

    /// <summary>The runtime callback dispatcher, released only after successful disposal.</summary>
    private InitializationRuntime _initializationRuntime = new();

    /// <summary>The namescope captured by a completed live root before its scope is popped.</summary>
    private INameScope _completedRootNameScope;

    /// <summary>The signed logical stack depth, independent of physical frames during LiftScope.</summary>
    private int _scopeDepth = 1;

    /// <summary>The physical base frame below the initial or cleared sentinel.</summary>
    private ObjectFrame _emptyFrame = new(null);

    /// <summary>The context base URI, initially null and retained through Clear independently of settings.</summary>
    private Uri _baseUri;

    /// <summary>The namespace snapshot preceding pending declarations.</summary>
    private Dictionary<string, string> _pendingNamespaceRestore;

    /// <summary>The last successfully published scalar or object result.</summary>
    private object _result;

    /// <summary>The first non-null depth-one instance observed by this writer, retained across Clear.</summary>
    private object _rootInstance;

    /// <summary>Whether a root has started since the last clear.</summary>
    private bool _hasRoot;

    /// <summary>Whether the scalar node boundary requires EndMember independently of the current scope.</summary>
    private bool _nextNodeMustBeEndMember;

    /// <summary>The current source line supplied by the caller.</summary>
    private int _lineNumber;

    /// <summary>The current source position supplied by the caller.</summary>
    private int _linePosition;

    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriter"/> class.</summary>
    /// <param name="schemaContext">The schema context.</param>
    public XamlObjectWriter(XamlSchemaContext schemaContext)
        : this(schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriter"/> class.</summary>
    /// <param name="schemaContext">The schema context.</param>
    /// <param name="settings">Settings copied by this writer.</param>
    public XamlObjectWriter(XamlSchemaContext schemaContext, XamlObjectWriterSettings settings)
    {
        _schemaContext = schemaContext ?? throw new ArgumentNullException(nameof(schemaContext));
        _settings = settings is null ? new() : new(settings);
        _externalNameScope = _settings.ExternalNameScope is null ? new(null, false) : new(_settings.ExternalNameScope, true);
        _nameScope = CreateGraphNameScope();
        ResetNamespaces();
        _frames[0].NamespaceRestore = new(_namespaces, StringComparer.Ordinal);
        _emptyFrame.NamespaceRestore = new(_namespaces, StringComparer.Ordinal);
    }

    /// <summary>Gets the last value published by the writer.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical metadata without a compiler-generated accessor attribute.")]
    public virtual object Result
    {
        get => _result;
    }

    /// <summary>Gets the namescope associated with the root object.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201", Justification = "The canonical RootNameScope getter throws NullReferenceException before a root is started.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2409", Justification = "The canonical RootNameScope getter throws NullReferenceException before a root is started.")]
    public INameScope RootNameScope
    {
        get
        {
            ThrowIfDisposed();
            if (_completedRootNameScope is not null)
            {
                return _completedRootNameScope;
            }

            if (!_hasRoot)
            {
                throw new NullReferenceException();
            }

            return _nameScope.RootScope;
        }
    }

    /// <summary>Gets the schema context.</summary>
    public override XamlSchemaContext SchemaContext
    {
        get
        {
            ThrowIfDisposed();
            return _schemaContext;
        }
    }

    /// <summary>Gets whether this writer accepts source line information.</summary>
    public bool ShouldProvideLineInfo
    {
        get
        {
            ThrowIfDisposed();
            return true;
        }
    }

    /// <summary>Gets the innermost open object frame.</summary>
    private ObjectFrame Current => _frames.Count == 0 ? _emptyFrame : _frames[^1];

    /// <summary>Sets the source coordinates used in subsequent errors.</summary>
    /// <param name="lineNumber">The line number.</param>
    /// <param name="linePosition">The position within the line.</param>
    public void SetLineInfo(int lineNumber, int linePosition)
    {
        ThrowIfDisposed();
        _lineNumber = lineNumber;
        _linePosition = linePosition;
    }

    /// <summary>Resets the current node stream while retaining the published result.</summary>
    public void Clear()
    {
        ThrowIfDisposed();
        _deferredNodes = null;
        _deferredScopes.Clear();
        _deferredLoader = null;
        while (_scopeDepth > 0)
        {
            PopCurrentFrame();
        }

        PushFrame(new(null) { NamespaceRestore = new(_namespaces, StringComparer.Ordinal) });
        _fixups.Clear();
        _nameScope = CreateGraphNameScope();
        _hasRoot = false;
        _completedRootNameScope = null;
        _nextNodeMustBeEndMember = false;
        _pendingNamespaceRestore = null;
    }

    /// <summary>Rejects operations after successful disposal.</summary>
    private void ThrowIfDisposed()
    {
        if (!IsDisposed)
        {
            return;
        }

        throw new ObjectDisposedException("System.Xaml.XamlObjectWriter");
    }

    /// <summary>Restores the initial namespace scope.</summary>
    private void ResetNamespaces()
    {
        _pendingNamespaceRestore = null;
        _namespaces.Clear();
        if (_savedAmbientContext is not null)
        {
            _savedAmbientContext.RestoreNamespaces(_namespaces);
            return;
        }

        _namespaces.Add("xml", "http://www.w3.org/XML/1998/namespace");
    }
}
