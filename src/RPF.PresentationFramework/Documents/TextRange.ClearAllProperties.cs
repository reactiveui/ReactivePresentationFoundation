// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Resets selected inline formatting while retaining block properties.</summary>
public partial class TextRange
{
    /// <summary>Removes local inline formatting from the selected content.</summary>
    public void ClearAllProperties()
    {
        var document = Start.Document;
        document.VerifyAccess();
        if (IsEmpty)
        {
            return;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document.BeginChange();
        try
        {
            var start = Start.SplitResetFormattingBoundary();
            var end = End.SplitResetFormattingBoundary();
            ResetInlineProperties(document, start, end);
            MergeResetRuns(document, start, end);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            throw;
        }
        finally
        {
            try
            {
                document.EndChange();
            }
            catch (Exception) when (failure is not null)
            {
                failure.Throw();
            }
        }
    }

    /// <summary>Visits connected children before removing a selected formatting shell.</summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="start">The start value.</param>
    /// <param name="end">The end value.</param>
    private static void ResetInlineProperties(TextElement owner, TextPointer start, TextPointer end)
    {
        foreach (var child in CaptureResetChildren(owner))
        {
            if (child.ElementEnd.CompareTo(start) <= 0 || child.ElementStart.CompareTo(end) >= 0)
            {
                continue;
            }

            var selected = child.ContentStart.CompareTo(start) >= 0 && child.ContentEnd.CompareTo(end) <= 0;
            ResetInlineProperties(child, start, end);
            if (child is Inline inline && selected)
            {
                ResetSelectedInline(inline);
            }
        }
    }

    /// <summary>Resets one selected inline.</summary>
    /// <param name="inline">The inline value.</param>
    private static void ResetSelectedInline(Inline inline)
    {
        if (inline is Span span && IsResetFormattingSpan(span))
        {
            ExtractResetSpan(span);
            return;
        }

        var properties = inline.GetLocalValueEnumerator();
        List<DependencyProperty> clear = [];
        while (properties.MoveNext())
        {
            var property = properties.Current.Property;
            if (!property.ReadOnly && !IsResetPreservedProperty(property))
            {
                clear.Add(property);
            }
        }

        foreach (var property in clear)
        {
            inline.ClearValue(property);
        }
    }

    /// <summary>Removes a selected shell while retaining structural properties.</summary>
    /// <param name="span">The span value.</param>
    private static void ExtractResetSpan(Span span)
    {
        var collection = span.Parent switch
        {
            Paragraph paragraph => paragraph.Inlines,
            Span parent => parent.Inlines,
            _ => throw new InvalidOperationException("The selected span has no inline owner."),
        };
        var replacement = CreateResetStructuralSpan(span);
        var index = collection.IndexOf(span);
        if (replacement is null)
        {
            collection.ExtractEditingSpan(index);
            return;
        }

        collection.WrapEditingRange(index, 1, replacement);
        replacement.Inlines.ExtractEditingSpan(0);
    }

    /// <summary>Captures structural properties that differ from the outer scope.</summary>
    /// <param name="span">The span value.</param>
    /// <returns>The operation result.</returns>
    private static Span? CreateResetStructuralSpan(Span span)
    {
        Span? replacement = null;
        var values = span.GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            var property = values.Current.Property;
            if (!property.ReadOnly && IsResetPreservedProperty(property)
                && !Equals(span.GetValue(property), span.Parent!.GetValue(property)))
            {
                replacement ??= new Span();
                replacement.SetValue(property, span.GetValue(property));
            }
        }

        return replacement;
    }

    /// <summary>Retains child identities while their collections are edited.</summary>
    /// <param name="owner">The owner value.</param>
    /// <returns>The operation result.</returns>
    private static List<TextElement> CaptureResetChildren(TextElement owner)
    {
        return new(owner.Children);
    }

    /// <summary>Identifies native formatting shells whose identity is disposable.</summary>
    /// <param name="span">The span value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsResetFormattingSpan(Span span)
        => span.GetType() == typeof(Span) || span.GetType() == typeof(Bold)
            || span.GetType() == typeof(Italic) || span.GetType() == typeof(Underline)
            || span.GetType() == typeof(Hyperlink);

    /// <summary>Preserves content and the native non-formatting character properties.</summary>
    /// <param name="property">The property value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsResetPreservedProperty(DependencyProperty property)
        => property == Run.TextProperty || property == Inline.FlowDirectionProperty;

    /// <summary>Coalesces adjacent native runs at the affected formatting boundaries.</summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="start">The start value.</param>
    /// <param name="end">The end value.</param>
    private static void MergeResetRuns(TextElement owner, TextPointer start, TextPointer end)
    {
        foreach (var child in CaptureResetChildren(owner))
        {
            MergeResetRuns(child, start, end);
        }

        var collection = owner switch
        {
            Paragraph paragraph => paragraph.Inlines,
            Span span => span.Inlines,
            _ => null,
        };
        if (collection is null)
        {
            return;
        }

        for (var index = 0; index + 1 < collection.Count; index++)
        {
            if (!CanMergeResetRuns(collection[index], collection[index + 1], start, end))
            {
                continue;
            }

            collection.MergeResetRuns(index);
            index--;
        }
    }

    /// <summary>Checks whether adjoining runs belong to the affected formatting boundary.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <param name="start">The start value.</param>
    /// <param name="end">The end value.</param>
    /// <returns>The operation result.</returns>
    private static bool CanMergeResetRuns(Inline first, Inline second, TextPointer start, TextPointer end)
        => first.GetType() == typeof(Run) && second.GetType() == typeof(Run)
            && first.ElementEnd.CompareTo(start) >= 0 && second.ElementStart.CompareTo(end) <= 0
            && HaveEqualResetFormatting((Run)first, (Run)second);

    /// <summary>Compares known character formatting before a native run coalescence.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <returns>The operation result.</returns>
    private static bool HaveEqualResetFormatting(Run first, Run second)
    {
        foreach (var property in TextElement.ResetFormattingProperties)
        {
            if (!FormattingEquals(first.GetValue(property), second.GetValue(property)))
            {
                return false;
            }
        }

        return HaveEqualResetTextEffects(first, second)
            && Equals(first.GetValue(Inline.FlowDirectionProperty), second.GetValue(Inline.FlowDirectionProperty))
            && first.ReadLocalValue(Inline.FlowDirectionProperty) == DependencyProperty.UnsetValue
            && second.ReadLocalValue(Inline.FlowDirectionProperty) == DependencyProperty.UnsetValue;
    }

    /// <summary>Compares effects without treating independent empty defaults as formatting differences.</summary>
    /// <param name="first">The first run.</param>
    /// <param name="second">The second run.</param>
    /// <returns>Whether the effects are equivalent for coalescence.</returns>
    private static bool HaveEqualResetTextEffects(Run first, Run second)
    {
        var firstEffects = first.TextEffects;
        var secondEffects = second.TextEffects;
        return ReferenceEquals(firstEffects, secondEffects) || (firstEffects.Count == 0 && secondEffects.Count == 0);
    }
}
