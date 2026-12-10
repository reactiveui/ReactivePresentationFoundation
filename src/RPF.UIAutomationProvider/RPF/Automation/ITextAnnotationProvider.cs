// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace RPF.UiaCore;

/// <summary>Lets a text provider find the text that an annotation element covers, as <c>ITextProvider2::RangeFromAnnotation</c> of Windows UI Automation does.</summary>
/// <remarks>This additive RPF capability has no WPF counterpart. A text provider that does not implement it reports that annotations are not supported.</remarks>
public interface ITextAnnotationProvider
{
    /// <summary>Gets the range that an annotation covers.</summary>
    /// <param name="annotation">The provider of the annotation element.</param>
    /// <returns>The range of the annotated text.</returns>
    ITextRangeProvider? RangeFromAnnotation(IRawElementProviderSimple annotation);
}
