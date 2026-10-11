// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>The text options of a document that its viewer sets by inheritance, and that change the metrics of the text of its pages.</summary>
/// <param name="Mode">The metrics mode of the text.</param>
/// <param name="CultureSource">The source of the culture of the number substitution.</param>
/// <param name="CultureOverride">The culture of the number substitution when the source is the override.</param>
/// <param name="Substitution">The number substitution method.</param>
/// <param name="Language">The language of the text.</param>
internal readonly record struct FlowTextOptionsKey(
    TextFormattingMode Mode,
    NumberCultureSource CultureSource,
    CultureInfo? CultureOverride,
    NumberSubstitutionMethod Substitution,
    XmlLanguage Language)
{
    /// <summary>Reads the text options that a document has, from the document itself or from the viewer that holds it.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The text options.</returns>
    internal static FlowTextOptionsKey Read(FlowDocument document) => new(
        (TextFormattingMode)FlowDocumentPaginator.ReadTextOption(document, TextOptions.TextFormattingModeProperty)!,
        (NumberCultureSource)FlowDocumentPaginator.ReadTextOption(document, NumberSubstitution.CultureSourceProperty)!,
        (CultureInfo?)FlowDocumentPaginator.ReadTextOption(document, NumberSubstitution.CultureOverrideProperty),
        (NumberSubstitutionMethod)FlowDocumentPaginator.ReadTextOption(document, NumberSubstitution.SubstitutionProperty)!,
        (XmlLanguage)FlowDocumentPaginator.ReadTextOption(document, FrameworkContentElement.LanguageProperty)!);
}
