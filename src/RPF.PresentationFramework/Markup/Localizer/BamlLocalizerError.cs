// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup.Localizer;

/// <summary>Identifies an error encountered while localizing BAML resources.</summary>
public enum BamlLocalizerError
{
    /// <summary>Multiple elements have the same unique identifier.</summary>
    DuplicateUid = 0,
    /// <summary>A translated resource repeats an element.</summary>
    DuplicateElement = 1,
    /// <summary>An element placeholder is incomplete.</summary>
    IncompleteElementPlaceholder = 2,
    /// <summary>The localization comments contain invalid XML.</summary>
    InvalidCommentingXml = 3,
    /// <summary>The localization attributes are invalid.</summary>
    InvalidLocalizationAttributes = 4,
    /// <summary>The localization comments are invalid.</summary>
    InvalidLocalizationComments = 5,
    /// <summary>An element identifier is invalid.</summary>
    InvalidUid = 6,
    /// <summary>The translated elements do not match the source elements.</summary>
    MismatchedElements = 7,
    /// <summary>A substitution is treated as plain text.</summary>
    SubstitutionAsPlaintext = 8,
    /// <summary>A child element has no unique identifier.</summary>
    UidMissingOnChildElement = 9,
    /// <summary>A formatting tag is unknown.</summary>
    UnknownFormattingTag = 10,
}
