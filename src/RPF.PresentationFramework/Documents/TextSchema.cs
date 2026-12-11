// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextSchema.cs.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>
/// The element content model that the text pointers of the fixed text model need to find insertion positions: which element types may hold text or other
/// elements, and which inline elements only format text. It is the part of the <c>TextSchema</c> of WPF that <c>TextPointerBase</c> asks.
/// </summary>
internal static class TextSchema
{
    /// <summary>The editing metadata of the element types, which is read once for each type without keeping a collectible type alive.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<Type, TextElementEditingBehaviorAttribute> EditingBehaviors = new();

    /// <summary>
    /// What each kind of element may hold, in the order that the kinds are asked: a kind that derives from an earlier one (a hyperlink is a span) comes
    /// first. Text is held by runs and by text controls only.
    /// </summary>
    private static readonly ChildRule[] ChildRules =
    [
        new([typeof(Run), typeof(TextBox), typeof(PasswordBox)], typeof(string), []),
        new([typeof(TextBlock)], typeof(Inline), [typeof(AnchoredBlock)]),
        new([typeof(Hyperlink)], typeof(Inline), [typeof(Hyperlink), typeof(AnchoredBlock)]),
        new([typeof(Span), typeof(Paragraph), typeof(AccessText)], typeof(Inline), []),
        new([typeof(InlineUIContainer), typeof(BlockUIContainer)], typeof(UIElement), []),
        new([typeof(List)], typeof(ListItem), []),
        new([typeof(Table)], typeof(TableRowGroup), []),
        new([typeof(TableRowGroup)], typeof(TableRow), []),
        new([typeof(TableRow)], typeof(TableCell), []),
        new([typeof(Section), typeof(ListItem), typeof(TableCell), typeof(Floater), typeof(Figure), typeof(FlowDocument)], typeof(Block), []),
    ];

    /// <summary>Gets whether the element that holds a position may hold a child of a type.</summary>
    /// <param name="position">The position.</param>
    /// <param name="childType">The type of the child: a text element type or <see cref="string"/> for text.</param>
    /// <returns>True when the child is allowed there.</returns>
    internal static bool IsValidChild(ITextPointer position, Type childType)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(childType);
        return !IsNestedHyperlink(position, childType) && IsValidChild(position.ParentType, childType);
    }

    /// <summary>Gets whether an element type only formats the text that it holds, so a caret never stops at its edge alone.</summary>
    /// <param name="elementType">The type, or null for no element.</param>
    /// <returns>True for a run or a span.</returns>
    internal static bool IsFormattingType(Type? elementType) => typeof(Run).IsAssignableFrom(elementType) || typeof(Span).IsAssignableFrom(elementType);

    /// <summary>Gets whether an element type is an inline that is not a formatting type, such as an inline container or a line break.</summary>
    /// <param name="elementType">The type.</param>
    /// <returns>True for an inline that does not format text.</returns>
    internal static bool IsNonFormattingInline(Type elementType) => typeof(Inline).IsAssignableFrom(elementType) && !IsFormattingType(elementType);

    /// <summary>Gets whether an element type is a formatting type that adjacent elements of the same formatting may join.</summary>
    /// <param name="elementType">The type, or null for no element.</param>
    /// <returns>True for a formatting type that is mergeable.</returns>
    internal static bool IsMergeableInline(Type? elementType) => elementType is not null && IsFormattingType(elementType) && !IsNonMergeableInline(elementType);

    /// <summary>Gets whether the editing behavior of an element type forbids joining it with its neighbours, as a hyperlink does.</summary>
    /// <param name="elementType">The type.</param>
    /// <returns>True when the type is declared not mergeable.</returns>
    internal static bool IsNonMergeableInline(Type elementType) => !EditingBehaviors.GetValue(
        elementType,
        static type => Attribute.GetCustomAttribute(type, typeof(TextElementEditingBehaviorAttribute), true) as TextElementEditingBehaviorAttribute ?? new() { IsMergeable = true }).IsMergeable;

    /// <summary>Gets whether a hyperlink or an anchored block would be put inside a hyperlink, which is not allowed.</summary>
    /// <param name="position">The position.</param>
    /// <param name="childType">The type of the child.</param>
    /// <returns>True when the child would nest.</returns>
    private static bool IsNestedHyperlink(ITextPointer position, Type childType) =>
        (typeof(Hyperlink).IsAssignableFrom(childType) || typeof(AnchoredBlock).IsAssignableFrom(childType))
        && typeof(TextElement).IsAssignableFrom(position.ParentType)
        && TextPointerBase.IsInHyperlinkScope(position);

    /// <summary>Gets whether an element type that holds a position may hold a child of a type.</summary>
    /// <param name="parentType">The type of the element.</param>
    /// <param name="childType">The type of the child.</param>
    /// <returns>True when the child is allowed.</returns>
    private static bool IsValidChild(Type parentType, Type childType)
    {
        for (var index = 0; index < ChildRules.Length; index++)
        {
            if (ChildRules[index].Applies(parentType))
            {
                return ChildRules[index].Allows(childType);
            }
        }

        return false;
    }

    /// <summary>What one kind of element may hold.</summary>
    /// <param name="Parents">The element types that the rule is for.</param>
    /// <param name="Allowed">The type that a child must derive from.</param>
    /// <param name="Excluded">The types that a child may not derive from.</param>
    private readonly record struct ChildRule(Type[] Parents, Type Allowed, Type[] Excluded)
    {
        /// <summary>Gets whether the rule is for an element type.</summary>
        /// <param name="parentType">The type of the element.</param>
        /// <returns>True when the element derives from one of the types of the rule.</returns>
        internal bool Applies(Type parentType)
        {
            for (var index = 0; index < Parents.Length; index++)
            {
                if (Parents[index].IsAssignableFrom(parentType))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets whether the rule allows a child.</summary>
        /// <param name="childType">The type of the child.</param>
        /// <returns>True when the child derives from the allowed type and from none of the excluded ones.</returns>
        internal bool Allows(Type childType)
        {
            if (!Allowed.IsAssignableFrom(childType))
            {
                return false;
            }

            for (var index = 0; index < Excluded.Length; index++)
            {
                if (Excluded[index].IsAssignableFrom(childType))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
