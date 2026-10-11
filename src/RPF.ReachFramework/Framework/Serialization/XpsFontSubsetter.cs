// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/XpsFontSubsetter.cs.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Xps.Packaging;

namespace System.Windows.Xps.Serialization;

/// <summary>
/// Writes the fonts a serialized document uses as font parts. A font is reduced to the glyphs that are used, and the subset is written
/// when the commit policy says the font is complete: after a number of pages or documents, or at the end of the sequence.
/// </summary>
/// <param name="policy">The packaging policy the font parts are written through.</param>
internal sealed class XpsFontSubsetter(BasePackagingPolicy policy)
{
    /// <summary>The fonts in use since the last commit, by the location of the font file.</summary>
    private readonly Dictionary<Uri, FontItem> _fonts = [];

    /// <summary>Stores the part boundary at which the font subsets are committed.</summary>
    private FontSubsetterCommitPolicies _commitPolicy = FontSubsetterCommitPolicies.CommitEntireSequence;

    /// <summary>Stores the number of pages or documents after which the font subsets are committed.</summary>
    private int _commitCountPolicy = 1;

    /// <summary>Stores the number of boundaries passed since the last commit.</summary>
    private int _currentCommitCount;

    /// <summary>What the embedding rights of a font allow.</summary>
    private enum EmbeddingAction
    {
        /// <summary>The used glyphs are written as an obfuscated font.</summary>
        ObfuscateSubset,

        /// <summary>The whole font is written as an obfuscated font.</summary>
        ObfuscateOnly,

        /// <summary>The font must not be written; its text is drawn without a font.</summary>
        NoFont,
    }

    /// <summary>Sets the part boundary at which the font subsets are committed.</summary>
    /// <param name="commitPolicy">The boundary.</param>
    /// <exception cref="ArgumentOutOfRangeException">The whole sequence is chosen while the count is not one.</exception>
    internal void SetSubsetCommitPolicy(FontSubsetterCommitPolicies commitPolicy)
    {
        if (commitPolicy == FontSubsetterCommitPolicies.CommitEntireSequence && _commitCountPolicy != 1)
        {
            throw new ArgumentOutOfRangeException(nameof(commitPolicy), XpsSerializationMessages.SequenceCountMustBeOne);
        }

        _commitPolicy = commitPolicy;
    }

    /// <summary>Sets the number of pages or documents after which the font subsets are committed.</summary>
    /// <param name="commitCount">The number of boundaries.</param>
    /// <exception cref="ArgumentOutOfRangeException">The count is less than one, or not one while the whole sequence is chosen.</exception>
    internal void SetSubsetCommitCountPolicy(int commitCount)
    {
        if (_commitPolicy == FontSubsetterCommitPolicies.CommitEntireSequence && commitCount != 1)
        {
            throw new ArgumentOutOfRangeException(nameof(commitCount), XpsSerializationMessages.SequenceCountMustBeOne);
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(commitCount, 1);
        _commitCountPolicy = commitCount;
    }

    /// <summary>Records that a glyph run uses its font on the current page.</summary>
    /// <param name="glyphRun">The glyph run.</param>
    /// <returns>The part name of the font, or null for a font whose embedding rights do not allow a font part.</returns>
    internal Uri? ComputeFontSubset(GlyphRun glyphRun)
    {
        ArgumentNullException.ThrowIfNull(glyphRun);
        var typeface = glyphRun.GlyphTypeface;
        var action = ActionOf(typeface.EmbeddingRights);
        if (action == EmbeddingAction.NoFont)
        {
            return null;
        }

        ref var item = ref CollectionsMarshal.GetValueRefOrAddDefault(_fonts, typeface.FontUri, out _);
        item ??= new(typeface, policy, action == EmbeddingAction.ObfuscateSubset);
        item.MarkUsedOnCurrentPage();
        if (_commitPolicy == FontSubsetterCommitPolicies.None)
        {
            // Without a commit boundary the whole font is written at its first use.
            item.Commit(false);
        }
        else
        {
            item.AddUsage(glyphRun);
        }

        return item.Uri;
    }

    /// <summary>Reports that a page, a document or the sequence is complete, while its part is still open.</summary>
    /// <param name="signal">The boundary that was reached.</param>
    /// <returns>Whether the font subsets are complete at this boundary.</returns>
    internal bool CommitFontSubsetsSignal(FontSubsetterCommitPolicies signal)
    {
        RelateFonts(signal);
        if (signal < _commitPolicy)
        {
            return false;
        }

        if (signal == _commitPolicy)
        {
            _currentCommitCount++;
            if (_currentCommitCount % _commitCountPolicy != 0)
            {
                return false;
            }
        }

        if (_commitPolicy != FontSubsetterCommitPolicies.None)
        {
            foreach (var item in _fonts.Values)
            {
                item.Commit(true);
                if (signal != FontSubsetterCommitPolicies.CommitEntireSequence)
                {
                    item.AddRestrictedRelationship();
                }
            }
        }

        _fonts.Clear();
        _currentCommitCount = 0;
        return true;
    }

    /// <summary>Decides what the embedding rights of a font allow.</summary>
    /// <param name="rights">The embedding rights.</param>
    /// <returns>The action.</returns>
    private static EmbeddingAction ActionOf(FontEmbeddingRight rights) => rights switch
    {
        FontEmbeddingRight.PreviewAndPrint or FontEmbeddingRight.Editable or FontEmbeddingRight.Installable => EmbeddingAction.ObfuscateSubset,
        FontEmbeddingRight.EditableButNoSubsetting or FontEmbeddingRight.PreviewAndPrintButNoSubsetting or FontEmbeddingRight.InstallableButNoSubsetting =>
            EmbeddingAction.ObfuscateOnly,
        _ => EmbeddingAction.NoFont,
    };

    /// <summary>Relates the open page or document to the fonts in use.</summary>
    /// <param name="signal">The boundary that was reached.</param>
    private void RelateFonts(FontSubsetterCommitPolicies signal)
    {
        if (signal == FontSubsetterCommitPolicies.CommitPerPage)
        {
            foreach (var item in _fonts.Values)
            {
                item.AddPageRelationship();
            }

            return;
        }

        if (signal != FontSubsetterCommitPolicies.CommitPerDocument || _commitPolicy != FontSubsetterCommitPolicies.CommitEntireSequence)
        {
            return;
        }

        foreach (var item in _fonts.Values)
        {
            item.AddRestrictedRelationship();
        }
    }

    /// <summary>A font in use, with the font part it is written to.</summary>
    private sealed class FontItem
    {
        /// <summary>The font.</summary>
        private readonly GlyphTypeface _typeface;

        /// <summary>The packaging policy the font part is written through.</summary>
        private readonly BasePackagingPolicy _policy;

        /// <summary>The name the font part is acquired and released by.</summary>
        private readonly string _resourceId;

        /// <summary>The stream of the font part.</summary>
        private readonly Stream _stream;

        /// <summary>The glyphs in use, or null for a font that is written whole.</summary>
        private readonly HashSet<ushort>? _glyphs;

        /// <summary>Stores whether the font part has been written.</summary>
        private bool _isWritten;

        /// <summary>Stores whether the current page uses the font.</summary>
        private bool _isUsedOnCurrentPage;

        /// <summary>Stores whether the current page is already related to the font part, which holds for the page the part was added on.</summary>
        private bool _isRelatedToCurrentPage = true;

        /// <summary>Initializes a new instance of the <see cref="FontItem"/> class and adds a font part to the current page.</summary>
        /// <param name="typeface">The font.</param>
        /// <param name="policy">The packaging policy.</param>
        /// <param name="isSubset">Whether only the used glyphs are written.</param>
        internal FontItem(GlyphTypeface typeface, BasePackagingPolicy policy, bool isSubset)
        {
            _typeface = typeface;
            _policy = policy;
            _resourceId = typeface.FontUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);
            var resource = policy.AcquireResourceStreamForXpsFont(_resourceId);
            _stream = resource.Stream;
            Uri = resource.Uri;
            _glyphs = isSubset ? [] : null;
        }

        /// <summary>Gets the part name of the font.</summary>
        internal Uri Uri { get; }

        /// <summary>Records that the current page uses the font.</summary>
        internal void MarkUsedOnCurrentPage() => _isUsedOnCurrentPage = true;

        /// <summary>Records the glyphs of a run as used.</summary>
        /// <param name="glyphRun">The glyph run.</param>
        internal void AddUsage(GlyphRun glyphRun)
        {
            if (_glyphs is null)
            {
                return;
            }

            foreach (var glyph in glyphRun.GlyphIndices)
            {
                _ = _glyphs.Add(glyph);
            }
        }

        /// <summary>Writes the font part once and releases it.</summary>
        /// <param name="subset">True to write only the used glyphs of a font that may be subset; false to write the whole font.</param>
        internal void Commit(bool subset)
        {
            if (_isWritten)
            {
                return;
            }

            var data = subset && _glyphs is { Count: > 0 } ? _typeface.ComputeSubset(_glyphs) : ReadFont();

            // An obfuscated font part is named by the GUID that scrambles its first bytes.
            if (Guid.TryParse(Path.GetFileNameWithoutExtension(Uri.OriginalString), out var guid))
            {
                XpsFont.ObfuscateFontData(data, guid);
            }

            _stream.Write(data);
            _policy.ReleaseResourceStreamForXpsFont(_resourceId);
            _isWritten = true;
        }

        /// <summary>Relates the page that is ending to the font part when the page uses the font, then starts the next page.</summary>
        internal void AddPageRelationship()
        {
            if (!_isRelatedToCurrentPage && _isUsedOnCurrentPage)
            {
                _policy.RelateResourceToCurrentPage(Uri, XpsNames.ResourceRelationship);
            }

            _isRelatedToCurrentPage = false;
            _isUsedOnCurrentPage = false;
        }

        /// <summary>Marks the font as restricted for the current document when its rights allow only preview and print.</summary>
        internal void AddRestrictedRelationship()
        {
            if (_typeface.EmbeddingRights is not (FontEmbeddingRight.PreviewAndPrint or FontEmbeddingRight.PreviewAndPrintButNoSubsetting))
            {
                return;
            }

            _policy.RelateRestrictedFontToCurrentDocument(Uri);
        }

        /// <summary>Reads the whole font file.</summary>
        /// <returns>The font data.</returns>
        private byte[] ReadFont()
        {
            using var source = _typeface.GetFontStream();
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}
