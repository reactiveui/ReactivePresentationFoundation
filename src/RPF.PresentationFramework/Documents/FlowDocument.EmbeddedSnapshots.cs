// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Keeps editor history independent of live embedded-element ownership.</summary>
public partial class FlowDocument
{
    /// <summary>Records inert placeholders in an editor snapshot.</summary>
    private readonly Dictionary<InlineUIContainer, EmbeddedSnapshot> _embeddedSnapshots = new();

    /// <summary>Shares deferred deletion payloads while an embedded element remains live.</summary>
    private readonly Dictionary<InlineUIContainer, EmbeddedSnapshot> _liveEmbeddedSnapshots = new();

    /// <summary>Copies an embedded visual for an independent document fragment.</summary>
    /// <param name="container">The source inline.</param>
    /// <returns>An inline owning an independent embedded element.</returns>
    private static InlineUIContainer CloneEmbeddedInline(InlineUIContainer container) => container.Child is { } child
        ? new InlineUIContainer(EmbeddedElementPayload.Capture(child).CreateElement())
        : new InlineUIContainer();

    /// <summary>Captures inherited formatting before an edited text tree is rebuilt.</summary>
    /// <param name="element">The retained fragment element.</param>
    /// <param name="retainEmbedded">Whether the fragment retains live embedded content.</param>
    /// <returns>An inert formatting carrier, or null for independent fragments.</returns>
    private static InlineUIContainer? CaptureRetainedEmbeddedFormatting(TextElement element, bool retainEmbedded)
    {
        if (!retainEmbedded || element is not InlineUIContainer)
        {
            return null;
        }

        var formatting = new InlineUIContainer();
        element.CopyFormattingTo(formatting);
        return formatting;
    }

    /// <summary>Reads a serialized embedded element through the WPF object loader.</summary>
    /// <param name="xaml">The serialized element.</param>
    /// <returns>The independently instantiated embedded element.</returns>
    private static UIElement ReadEmbeddedElement(string xaml) => Markup.XamlReader.Parse(xaml) as UIElement
        ?? throw new InvalidOperationException("The embedded-object payload did not produce a UIElement.");

    /// <summary>Removes an inline from its former text parent before moving it.</summary>
    /// <param name="container">The inline being moved.</param>
    private static void DetachEmbeddedInline(InlineUIContainer container)
    {
        if (container.Parent is Paragraph paragraph)
        {
            _ = paragraph.Inlines.Remove(container);
        }
        else if (container.Parent is Span span)
        {
            _ = span.Inlines.Remove(container);
        }
        else if (container.Parent is not null)
        {
            throw new InvalidOperationException("The embedded inline has an unsupported text parent.");
        }
    }

    /// <summary>Records an embedded identity without creating a second owning container.</summary>
    /// <param name="container">The live inline or an existing history placeholder.</param>
    /// <param name="snapshot">The new history document.</param>
    /// <returns>An empty placeholder whose payload lives outside the logical tree.</returns>
    private InlineUIContainer CaptureEmbeddedInline(InlineUIContainer container, FlowDocument snapshot)
    {
        if (!_embeddedSnapshots.TryGetValue(container, out var payload) &&
            (!_liveEmbeddedSnapshots.TryGetValue(container, out payload) || !ReferenceEquals(payload.Child, container.Child)))
        {
            payload = new(container, container.Child);
            _liveEmbeddedSnapshots[container] = payload;
        }

        var placeholder = new InlineUIContainer();
        snapshot._embeddedSnapshots.Add(placeholder, payload);
        return placeholder;
    }

    /// <summary>Freezes deleted content when a completed document change publishes.</summary>
    private void FreezeRemovedEmbeddedSnapshots()
    {
        var entries = new KeyValuePair<InlineUIContainer, EmbeddedSnapshot>[_liveEmbeddedSnapshots.Count];
        ((ICollection<KeyValuePair<InlineUIContainer, EmbeddedSnapshot>>)_liveEmbeddedSnapshots).CopyTo(entries, 0);
        foreach (var pair in entries)
        {
            if (ReferenceEquals(pair.Key.RootDocument, this) && ReferenceEquals(pair.Key.Child, pair.Value.Child))
            {
                continue;
            }

            pair.Value.Freeze();
            if (_liveEmbeddedSnapshots.TryGetValue(pair.Key, out var current) && ReferenceEquals(current, pair.Value) &&
                (!ReferenceEquals(pair.Key.RootDocument, this) || !ReferenceEquals(pair.Key.Child, pair.Value.Child)))
            {
                _ = _liveEmbeddedSnapshots.Remove(pair.Key);
            }
        }
    }

    /// <summary>Restores retained live content or recreates deleted content from its payload.</summary>
    /// <param name="placeholder">The snapshot inline.</param>
    /// <param name="destination">The document being restored.</param>
    /// <returns>The single owning inline inserted in the restored document.</returns>
    private InlineUIContainer RestoreEmbeddedInline(InlineUIContainer placeholder, FlowDocument destination)
    {
        if (!_embeddedSnapshots.TryGetValue(placeholder, out var payload))
        {
            return CloneEmbeddedInline(placeholder);
        }

        if (ReferenceEquals(payload.Original.RootDocument, destination) && ReferenceEquals(payload.Original.Child, payload.Child))
        {
            DetachEmbeddedInline(payload.Original);
            return payload.Original;
        }

        return payload.CreateInline();
    }

    /// <summary>Stores supported in-memory images without depending on URI-only XAML image conversion.</summary>
    private sealed class EmbeddedElementPayload
    {
        /// <summary>Stores an ordinary element's serialized object graph.</summary>
        private string? _xaml;

        /// <summary>Stores an exact Image element's local values, including cloned bitmap data.</summary>
        private List<KeyValuePair<DependencyProperty, object?>>? _imageValues;

        /// <summary>Captures independent element data while leaving the source owner unchanged.</summary>
        /// <param name="child">The source element.</param>
        /// <returns>The independent payload.</returns>
        internal static EmbeddedElementPayload Capture(UIElement child)
        {
            if (child.GetType() != typeof(Image))
            {
                return new() { _xaml = System.Xaml.XamlServices.Save(child) };
            }

            var payload = new EmbeddedElementPayload { _imageValues = new() };
            var values = child.GetLocalValueEnumerator();
            while (values.MoveNext())
            {
                var property = values.Current.Property;
                if (!property.ReadOnly)
                {
                    payload._imageValues.Add(new(property, CopyValue(child.GetValue(property))));
                }
            }

            return payload;
        }

        /// <summary>Creates an element without sharing mutable image resource snapshots.</summary>
        /// <returns>The new embedded element.</returns>
        internal UIElement CreateElement()
        {
            if (_imageValues is null)
            {
                return ReadEmbeddedElement(_xaml ?? throw new InvalidOperationException("The embedded-object payload is empty."));
            }

            var image = new Image();
            foreach (var value in _imageValues)
            {
                image.SetValue(value.Key, CopyValue(value.Value));
            }

            return image;
        }

        /// <summary>Copies a mutable dependency-property resource using its public clone contract.</summary>
        /// <param name="value">The captured effective local value.</param>
        /// <returns>An independent resource or the immutable/shared CLR value.</returns>
        private static object? CopyValue(object? value) => value is Freezable resource ? resource.CloneCurrentValue() : value;
    }

    /// <summary>Retains an identity while live and immutable serialized data after deletion.</summary>
    /// <param name="original">The original owning inline.</param>
    /// <param name="child">The embedded element retained for its image resources.</param>
    private sealed class EmbeddedSnapshot(InlineUIContainer original, UIElement? child)
    {
        /// <summary>Stores the independent deletion payload.</summary>
        private EmbeddedElementPayload? _payload;

        /// <summary>Prevents serializer callbacks from recursively serializing the same payload.</summary>
        private bool _capturing;

        /// <summary>Gets the inline whose identity survives unrelated text edits.</summary>
        internal InlineUIContainer Original { get; } = original;

        /// <summary>Gets the original embedded element without claiming logical ownership.</summary>
        internal UIElement? Child { get; } = child;

        /// <summary>Serializes a deleted visual once, before later history restoration.</summary>
        internal void Freeze()
        {
            if (Child is null || _payload is not null || _capturing)
            {
                return;
            }

            _capturing = true;
            try
            {
                _payload = EmbeddedElementPayload.Capture(Child);
            }
            finally
            {
                _capturing = false;
            }
        }

        /// <summary>Creates an independently owned visual for deleted-content undo.</summary>
        /// <returns>The restored inline.</returns>
        internal InlineUIContainer CreateInline()
        {
            Freeze();
            if (Child is not null && _payload is null)
            {
                throw new InvalidOperationException("The embedded-object deletion payload is still being captured.");
            }

            return _payload is null ? new InlineUIContainer() : new InlineUIContainer(_payload.CreateElement());
        }
    }
}
