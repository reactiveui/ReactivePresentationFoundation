// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Xaml;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Supplies canonical metadata and runtime factories for implemented framework known types.</summary>
internal static class WpfKnownTypes
{
    /// <summary>The exact CLR identities represented by this slice of the WPF known-type table.</summary>
    private static readonly Dictionary<Type, string> _contentProperties = new()
    {
        [typeof(FrameworkTemplate)] = nameof(FrameworkTemplate.Template),
        [typeof(ControlTemplate)] = nameof(FrameworkTemplate.Template),
        [typeof(DataTemplate)] = nameof(FrameworkTemplate.Template),
        [typeof(Run)] = nameof(Run.Text),
        [typeof(TextBlock)] = nameof(TextBlock.Inlines),
        [typeof(Paragraph)] = nameof(Paragraph.Inlines),
        [typeof(FlowDocument)] = nameof(FlowDocument.Blocks),
        [typeof(Span)] = nameof(Span.Inlines),
        [typeof(Bold)] = nameof(Span.Inlines),
        [typeof(Italic)] = nameof(Span.Inlines),
        [typeof(Underline)] = nameof(Span.Inlines),
        [typeof(Section)] = nameof(Section.Blocks),
    };

    /// <summary>The directly callable default constructors for the supported runtime XAML cohort.</summary>
    private static readonly Dictionary<Type, Func<object>> _runtimeFactories = new()
    {
        [typeof(TextBlock)] = static () => new TextBlock(),
        [typeof(FlowDocument)] = static () => new FlowDocument(),
        [typeof(Paragraph)] = static () => new Paragraph(),
        [typeof(Run)] = static () => new Run(),
        [typeof(Span)] = static () => new Span(),
        [typeof(Bold)] = static () => new Bold(),
        [typeof(Italic)] = static () => new Italic(),
        [typeof(Underline)] = static () => new Underline(),
        [typeof(Section)] = static () => new Section(),
    };

    /// <summary>Looks up content metadata without applying known metadata to custom derived types.</summary>
    /// <param name="type">The validated runtime CLR type.</param>
    /// <param name="contentPropertyName">The canonical content member name, when present.</param>
    /// <returns>Whether the exact type has known content metadata.</returns>
    internal static bool TryGetContentProperty(Type type, out string contentPropertyName) =>
        _contentProperties.TryGetValue(type, out contentPropertyName);

    /// <summary>Looks up a direct constructor without substituting a framework instance for a custom derived type.</summary>
    /// <param name="type">The exact runtime CLR type.</param>
    /// <param name="factory">The direct default constructor, when present.</param>
    /// <returns>Whether the exact type has a runtime factory.</returns>
    internal static bool TryGetRuntimeFactory(Type type, out Func<object> factory) =>
        _runtimeFactories.TryGetValue(type, out factory);

    /// <summary>Supplies a canonical writable CLR member when its reflection metadata is unavailable.</summary>
    /// <param name="declaringType">The exact framework schema type.</param>
    /// <param name="name">The requested regular member name.</param>
    /// <returns>The known member, or null when this cohort does not describe it.</returns>
    internal static XamlMember GetRuntimeClrMember(XamlType declaringType, string name) =>
        declaringType.UnderlyingType == typeof(Section) && name == nameof(Section.HasTrailingParagraphBreakOnPaste)
            ? new WpfRuntimeFactoryBooleanMember(
                declaringType,
                name,
                static instance => ((Section)instance).HasTrailingParagraphBreakOnPaste,
                static (instance, value) => ((Section)instance).HasTrailingParagraphBreakOnPaste = value)
            : null;

    /// <summary>Supplies a canonical collection member when its CLR reflection metadata is unavailable.</summary>
    /// <param name="declaringType">The exact framework schema type.</param>
    /// <param name="name">The requested regular member name.</param>
    /// <returns>The known member, or null when this cohort does not describe it.</returns>
    internal static XamlMember GetRuntimeContentMember(XamlType declaringType, string name)
    {
        if (declaringType.UnderlyingType == typeof(TextBlock) && name == nameof(TextBlock.Inlines))
        {
            return new WpfRuntimeFactoryContentMember(declaringType, name, typeof(InlineCollection), static instance => ((TextBlock)instance).Inlines);
        }

        if (declaringType.UnderlyingType == typeof(Paragraph) && name == nameof(Paragraph.Inlines))
        {
            return new WpfRuntimeFactoryContentMember(declaringType, name, typeof(InlineCollection), static instance => ((Paragraph)instance).Inlines);
        }

        if (IsSpanContentMember(declaringType.UnderlyingType, name))
        {
            return new WpfRuntimeFactoryContentMember(declaringType, name, typeof(InlineCollection), GetSpanContentGetter(declaringType.UnderlyingType));
        }

        if (declaringType.UnderlyingType == typeof(Section) && name == nameof(Section.Blocks))
        {
            return new WpfRuntimeFactoryContentMember(declaringType, name, typeof(BlockCollection), static instance => ((Section)instance).Blocks);
        }

        return declaringType.UnderlyingType == typeof(FlowDocument) && name == nameof(FlowDocument.Blocks)
            ? new WpfRuntimeFactoryContentMember(declaringType, name, typeof(BlockCollection), static instance => ((FlowDocument)instance).Blocks)
            : null;
    }

    /// <summary>Identifies the exact known owners of the span content getter.</summary>
    /// <param name="type">The requested framework schema type.</param>
    /// <param name="name">The requested regular member name.</param>
    /// <returns>Whether the request describes a canonical span collection member.</returns>
    private static bool IsSpanContentMember(Type type, string name) =>
        name == nameof(Span.Inlines) &&
        (type == typeof(Span) || type == typeof(Bold) || type == typeof(Italic) || type == typeof(Underline));

    /// <summary>Selects the generated known member's exact owner cast.</summary>
    /// <param name="type">The canonical span owner type.</param>
    /// <returns>The directly callable getter for that owner.</returns>
    private static Func<object, object> GetSpanContentGetter(Type type)
    {
        if (type == typeof(Bold))
        {
            return static instance => ((Bold)instance).Inlines;
        }

        if (type == typeof(Italic))
        {
            return static instance => ((Italic)instance).Inlines;
        }

        return type == typeof(Underline)
            ? static instance => ((Underline)instance).Inlines
            : static instance => ((Span)instance).Inlines;
    }
}
