// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Xaml;

/// <summary>Projects construction state into independent ambient ancestry.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The immutable inherited context, separate from construction frames.</summary>
    private SavedAmbientContext _savedAmbientContext;

    /// <summary>The document root supplied by an enclosing compiled-content factory.</summary>
    private object _rootObjectContext;

    /// <summary>The scalar frame present only during conversion or deferred loading.</summary>
    private AmbientFrame _ambientValueFrame;

    /// <summary>Retains the enclosing document root independently of the constructed value.</summary>
    /// <param name="root">The original document root supplied by the built-in compiled-content factory.</param>
    internal void SetRootObjectContext(object root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _rootObjectContext = root;
    }

    /// <summary>Reads the active depth-one frame, including the sentinel before a root or after Clear.</summary>
    /// <returns>The active root frame, or null after the root scope has ended.</returns>
    private ObjectFrame ReadRootFrame()
    {
        if (_scopeDepth == 0)
        {
            return null;
        }

        return _frames.Count == 0 ? _emptyFrame : _frames[0];
    }

    /// <summary>Reads the inherited or active depth-one instance and caches only a non-null result.</summary>
    /// <returns>The explicitly supplied document root or this context's lazily observed root.</returns>
    private object ReadRootObjectContext() => _savedAmbientContext is { } context
        ? _rootInstance ??= context.RootObject
        : _rootObjectContext ?? (_rootInstance ??= ReadRootFrame().Instance);

    /// <summary>Builds an outer-to-inner view without exposing mutable object frames.</summary>
    /// <returns>The independent structural projection of the logical ancestry.</returns>
    private List<AmbientFrame> ProjectAmbientFrames()
    {
        var frames = new List<AmbientFrame>();
        _savedAmbientContext?.AppendTo(frames);
        foreach (var frame in _frames)
        {
            frames.Add(new(frame.Type, frame.Instance, frame.Member));
        }

        if (_ambientValueFrame is not null)
        {
            if (Current?.Type is null && _frames.Count != 0)
            {
                frames[^1] = _ambientValueFrame;
            }
            else
            {
                frames.Add(_ambientValueFrame);
            }
        }
        else if (_frames.Count == 0)
        {
            frames.Add(new(_emptyFrame.Type, _emptyFrame.Instance, _emptyFrame.Member));
        }

        return frames;
    }

    /// <summary>Owns structural snapshots without retaining the originating writer.</summary>
    private sealed class SavedAmbientContext
    {
        /// <summary>The immutable outer-to-inner logical ancestry.</summary>
        private readonly AmbientFrame[] _frames;

        /// <summary>The namespace bindings captured with the ancestry.</summary>
        private readonly Dictionary<string, string> _namespaces;

        /// <summary>The base URI captured with the ancestry.</summary>
        private readonly Uri _baseUri;

        /// <summary>The compiled-content root explicitly supplied by an enclosing factory.</summary>
        private readonly object _rootObjectContext;

        /// <summary>Initializes a new instance of the <see cref="SavedAmbientContext"/> class.</summary>
        /// <param name="provider">The context whose logical ancestry is captured.</param>
        /// <param name="template">Whether to clear the current instance and isolate child parsing.</param>
        internal SavedAmbientContext(WriterServiceProvider provider, bool template)
        {
            var frames = provider.ProjectFrames();
            if (template)
            {
                frames[^1] = frames[^1] with { Instance = null };

                // Isolate child values from enclosing saved members.
                frames.Add(new(null, null, null));
            }

            _frames = frames.ToArray();
            _namespaces = [with(comparer: StringComparer.Ordinal)];
            foreach (var declaration in provider.GetNamespacePrefixes())
            {
                _namespaces.Add(declaration.Prefix, declaration.Namespace);
            }

            _baseUri = provider.BaseUri;
            _rootObjectContext = provider.RootObjectContext;
        }

        /// <summary>Gets the captured frame count, including a template's isolation separator.</summary>
        internal int Count => _frames.Length;

        /// <summary>Gets the namespace bindings captured for a reparse context.</summary>
        internal IEnumerable<KeyValuePair<string, string>> Namespaces => _namespaces;

        /// <summary>Gets the captured context base URI.</summary>
        internal Uri BaseUri => _baseUri;

        /// <summary>Gets the explicit compiled-content bridge captured with these frames.</summary>
        internal object RootObjectContext => _rootObjectContext;

        /// <summary>Gets the explicit bridge root or the depth-one instance from the cloned frames.</summary>
        internal object RootObject => _rootObjectContext ?? _frames[0].Instance;

        /// <summary>Appends the saved ancestry to a private logical projection.</summary>
        /// <param name="frames">The destination projection.</param>
        internal void AppendTo(List<AmbientFrame> frames) => frames.AddRange(_frames);

        /// <summary>Restores the captured namespace bindings after a writer reset.</summary>
        /// <param name="namespaces">The cleared destination namespace map.</param>
        internal void RestoreNamespaces(Dictionary<string, string> namespaces)
        {
            foreach (var pair in _namespaces)
            {
                namespaces.Add(pair.Key, pair.Value);
            }
        }

        /// <summary>Initializes a child writer with the captured context.</summary>
        /// <param name="writer">The child writer.</param>
        internal void Initialize(XamlObjectWriter writer)
        {
            writer._savedAmbientContext = this;
            writer._baseUri = _baseUri;
            writer.ResetNamespaces();
            writer._frames[0].NamespaceRestore = new(writer._namespaces, StringComparer.Ordinal);
            writer._emptyFrame.NamespaceRestore = new(writer._namespaces, StringComparer.Ordinal);
        }
    }

    /// <summary>Restores the prior logical value frame when an operation exits.</summary>
    private sealed class AmbientValueScope : IDisposable
    {
        /// <summary>The writer whose active logical frame is scoped.</summary>
        private readonly XamlObjectWriter _writer;

        /// <summary>The enclosing operation's logical value frame, if any.</summary>
        private readonly AmbientFrame _previous;

        /// <summary>Initializes a new instance of the <see cref="AmbientValueScope"/> class.</summary>
        /// <param name="writer">The writer executing the value operation.</param>
        /// <param name="value">The scalar value or deferred reader.</param>
        internal AmbientValueScope(XamlObjectWriter writer, object value)
        {
            _writer = writer;
            _previous = writer._ambientValueFrame;
            writer._ambientValueFrame = new(null, value, null);
        }

        /// <inheritdoc/>
        public void Dispose() => _writer._ambientValueFrame = _previous;
    }

    /// <summary>Projects live services or an independently captured reparse context.</summary>
    private sealed partial class WriterServiceProvider
    {
        /// <summary>Gets the explicit compiled-content bridge without observing a root instance.</summary>
        internal object RootObjectContext
        {
            get
            {
                if (_reparseContext is { } reparse)
                {
                    return reparse.RootObjectContext;
                }

                return _writer._savedAmbientContext is { } saved
                    ? saved.RootObjectContext
                    : _writer._rootObjectContext;
            }
        }

        /// <summary>Gets the boundary between saved ancestry and the current operation.</summary>
        internal int SavedFrameCount => _reparseContext is null
            ? _writer._savedAmbientContext?.Count ?? 0
            : _reparseContext.Count - 1;

        /// <summary>Builds the logical ancestry used by ambient queries and factories.</summary>
        /// <returns>A private outer-to-inner projection including the current frame.</returns>
        internal List<AmbientFrame> ProjectFrames()
        {
            if (_reparseContext is null)
            {
                return _writer.ProjectAmbientFrames();
            }

            var frames = new List<AmbientFrame>();
            _reparseContext.AppendTo(frames);
            return frames;
        }

        /// <summary>Captures the current logical frame and ancestry for a delayed reparse.</summary>
        /// <returns>A separate provider whose context survives writer progress.</returns>
        internal WriterServiceProvider CreateReparseProvider()
        {
            var target = ReadServiceTarget();
            if (_useLiveParent && target is not null)
            {
                target = new(target.Type, target.Retrieved) { Instance = target.Instance, Member = target.Member };
            }

            var provider = Create(_writer, target, ReadServiceMember());
            provider._reparseContext = new(this, false);
            provider._reparseBaseUri = provider._reparseContext.BaseUri;
            provider._reparseNameScope = ContextNameScope;
            return provider;
        }
    }

    /// <summary>A shallow immutable projection of one logical frame.</summary>
    /// <param name="Type">The logical frame's schema type.</param>
    /// <param name="Instance">The shallow instance reference.</param>
    /// <param name="Member">The logical frame's current member.</param>
    private sealed record AmbientFrame(XamlType Type, object Instance, XamlMember Member);
}
