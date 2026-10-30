// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Baml2006;
using System.Windows.Markup;
using System.Xaml;

namespace System.Windows;

/// <summary>Consumes bounded compiled resource sections through their document reader.</summary>
public partial class ResourceDictionary : IUriContext
{
    /// <summary>The URI used to resolve dictionary-relative compiled references.</summary>
    private Uri? _baseUri;

    /// <summary>Retains the active reader until every counted shared inflation succeeds.</summary>
    private CompiledContentLease? _compiledContentLease;

    /// <summary>The current writer factory, updated even by a rejected content assignment.</summary>
    private IXamlObjectWriterFactory? _compiledObjectWriterFactory;

    /// <summary>The current parent settings, updated before reading the new key table.</summary>
    private XamlObjectWriterSettings? _compiledObjectWriterSettings;

    /// <summary>The current enclosing root supplied by binary content conversion.</summary>
    private object? _compiledRootObject;

    /// <summary>Decodes a bounded compiled section with its original document metadata.</summary>
    internal interface IBamlDeferredContentReader
    {
        /// <summary>Reads keys and retains independent readers without constructing resources.</summary>
        /// <param name="stream">The bounded deferred section, positioned at its first key.</param>
        /// <returns>The validated compiled entries.</returns>
        IReadOnlyList<BamlDeferredResource> ReadKeys(Stream stream);
    }

#nullable disable annotations

    /// <summary>Gets or sets the base URI through the canonical explicit URI context.</summary>
    Uri IUriContext.BaseUri
    {
        get => _baseUri;
        set => _baseUri = value;
    }

    /// <summary>Gets or sets deferred compiled content; the getter always returns null.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DeferrableContent DeferrableContent
    {
        get => null;
        set => SetDeferrableContent(value);
    }

#nullable restore annotations

    /// <summary>Connects the optional compiled reader without exposing internal schema types across assemblies.</summary>
    /// <param name="localAssembly">The assembly containing the component root.</param>
    /// <param name="readerFactory">The bounded compiled section decoder.</param>
    /// <returns>The actual BAML schema consumed by binary conversion.</returns>
    internal static XamlSchemaContext CreateCompiledSchema(
        Assembly localAssembly,
        Func<Stream, IReadOnlyList<(object Key, bool Shared, Func<System.Xaml.XamlReader?> Reader)>> readerFactory)
    {
        ArgumentNullException.ThrowIfNull(readerFactory);
        return new Baml2006SchemaContext(localAssembly)
        {
            DeferredContentReader = new CompiledReaderAdapter(readerFactory),
        };
    }

    /// <summary>Marks a compiled key node list for evaluation during dictionary insertion.</summary>
    /// <param name="nodes">The unevaluated key nodes.</param>
    /// <returns>An opaque compiled key descriptor.</returns>
    internal static object CreateCompiledKey(XamlNodeList nodes) => new CompiledKey(nodes);

    /// <summary>Reads compiled keys before validating dictionary assignment and retaining lazy factories.</summary>
    /// <param name="content">The original binary content and conversion context.</param>
    private void SetDeferrableContent(DeferrableContent content)
    {
        // WPF dereferences the content before inspecting dictionary state.
        var provider = content.SchemaContext.DeferredContentReader
            ?? throw new NotSupportedException("The BAML schema has no compiled fragment reader.");
        _compiledObjectWriterFactory = content.ObjectWriterFactory;
        _compiledObjectWriterSettings = content.ObjectWriterParentSettings;
        _compiledRootObject = content.RootObject;
        foreach (var entry in GetEntriesSnapshot())
        {
            if (entry.Value is DeferredResource deferred)
            {
                deferred.ResetCompiledLocation();
            }
        }

        var entries = provider.ReadKeys(content.Stream);
        if (Source is not null)
        {
            if (entries.Count != 0)
            {
                throw new InvalidOperationException("Cannot add content directly to this ResourceDictionary because its Source property has already been set.");
            }

            return;
        }

        if (_compiledContentLease is not null)
        {
            throw new InvalidOperationException("Cannot re-initialize ResourceDictionary instance.");
        }

        var lease = new CompiledContentLease(this, content.Stream.Dispose, entries.Count);
        lock (_gate)
        {
            _compiledContentLease = lease;
        }

        foreach (var entry in entries)
        {
            var key = GetCompiledKey(entry.Key, content.ServiceProvider);
            lock (_gate)
            {
                _values.Add(key, new DeferredResource(() => ReadCompiledResource(entry, lease), entry.Shared, lease.OnSharedInflated, retainSharedValue: false));
            }
        }

        // Native additionally updates implicit-style/template owner flags with a
        // non-invalidating payload. That metadata path remains unimplemented here.
        // general Add/Changed publication would introduce different user callbacks.
    }

    /// <summary>Evaluates a compiled key using the original writer factory and conversion services.</summary>
    /// <param name="key">The literal key or unevaluated key descriptor.</param>
    /// <param name="serviceProvider">The enclosing conversion service provider.</param>
    /// <returns>The evaluated dictionary key.</returns>
    private object GetCompiledKey(object key, IServiceProvider serviceProvider)
    {
        if (key is not CompiledKey compiledKey)
        {
            return key;
        }

        var reader = compiledKey.Nodes.GetReader();
        var writer = _compiledObjectWriterFactory!.GetXamlObjectWriter(null!);
        XamlServices.Transform(reader, writer);
        var value = writer.Result;
        return value is MarkupExtension extension ? extension.ProvideValue(serviceProvider) : value;
    }

    /// <summary>Replays compiled nodes through the exact writer factory supplied by conversion.</summary>
    /// <param name="entry">The retained compiled entry.</param>
    /// <param name="lease">The original reader lifetime, independent of current storage.</param>
    /// <returns>The independently constructed resource.</returns>
    private object? ReadCompiledResource(BamlDeferredResource entry, CompiledContentLease lease)
    {
        using var reader = lease.Read(entry);
        if (reader is null)
        {
            return null;
        }

        var root = _compiledRootObject;
        var baseUri = root is IUriContext uriContext ? uriContext.BaseUri : _baseUri;
        WpfXamlLoaderState state = new(reader, root!, false, _compiledObjectWriterFactory!, _compiledObjectWriterSettings!);
        var writer = state.Writer;
        try
        {
            state.TransformAllNodes();
            writer.Close();
            return writer.Result;
        }
        catch (Exception exception) when (PresentationXamlErrors.IsCritical(exception) || !PresentationXamlErrors.ShouldRewrap(exception, baseUri))
        {
            throw;
        }
        catch (Exception exception)
        {
            throw PresentationXamlErrors.Wrap(exception, state.LineInfo, baseUri);
        }
    }

    /// <summary>Retains a decoded key and an independent compiled node reader factory.</summary>
    /// <param name="key">The compiled resource key.</param>
    /// <param name="shared">Whether successful realization may be cached.</param>
    /// <param name="readerFactory">The independent node reader factory.</param>
    internal sealed class BamlDeferredResource(object key, bool shared, Func<System.Xaml.XamlReader?> readerFactory)
    {
        /// <summary>Gets the compiled resource key.</summary>
        internal object Key { get; } = key;

        /// <summary>Gets whether the resource is shared.</summary>
        internal bool Shared { get; } = shared;

        /// <summary>Creates a reader before its first node.</summary>
        /// <returns>The independent compiled node reader.</returns>
        internal System.Xaml.XamlReader? CreateReader() => readerFactory();
    }

    /// <summary>Retains unevaluated XAML nodes for one compiled resource key.</summary>
    /// <param name="nodes">The compiled key nodes.</param>
    private sealed class CompiledKey(XamlNodeList nodes)
    {
        /// <summary>Gets the unevaluated key nodes.</summary>
        internal XamlNodeList Nodes { get; } = nodes;
    }

    /// <summary>Owns the native reader count, including entries that are removed or never shared.</summary>
    /// <param name="owner">The dictionary retaining this active reader.</param>
    /// <param name="closeStream">The original reader's stream closure operation.</param>
    /// <param name="resourceCount">The complete key count, including nonshared resources.</param>
    private sealed class CompiledContentLease(ResourceDictionary owner, Action closeStream, int resourceCount)
    {
        /// <summary>The native outstanding inflation count, independent of live dictionary storage.</summary>
        private int _remaining = resourceCount;

        /// <summary>The active reader operation, cleared when the original reader closes.</summary>
        private Func<BamlDeferredResource, System.Xaml.XamlReader?>? _createReader = static entry => entry.CreateReader();

        /// <summary>Reads a retained key location through the active reader.</summary>
        /// <param name="entry">The retained compiled key record.</param>
        /// <returns>The independent value reader.</returns>
        internal System.Xaml.XamlReader? Read(BamlDeferredResource entry) => _createReader!(entry);

        /// <summary>Closes the retained reader after the last successful shared preparation.</summary>
        internal void OnSharedInflated()
        {
            if (Interlocked.Decrement(ref _remaining) != 0)
            {
                return;
            }

            // Keep the active reader on a closure exception, as native CloseReader does.
            closeStream();
            _createReader = null;
            if (!ReferenceEquals(owner._compiledContentLease, this))
            {
                return;
            }

            owner._compiledContentLease = null;
        }
    }

    /// <summary>Adapts statically typed framework primitives to the internal schema provider.</summary>
    /// <param name="readerFactory">The actual bounded section decoder.</param>
    private sealed class CompiledReaderAdapter(
        Func<Stream, IReadOnlyList<(object Key, bool Shared, Func<System.Xaml.XamlReader?> Reader)>> readerFactory) : IBamlDeferredContentReader
    {
        /// <inheritdoc/>
        public IReadOnlyList<BamlDeferredResource> ReadKeys(Stream stream)
        {
            var decoded = readerFactory(stream);
            List<BamlDeferredResource> entries = [];
            foreach (var entry in decoded)
            {
                entries.Add(new(entry.Key, entry.Shared, entry.Reader));
            }

            return entries;
        }
    }
}
