// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wpf.Skia;

/// <summary>Shares bounded Linux fallback faces and ranked grapheme matches.</summary>
internal static partial class SkiaFontProvider
{
    /// <summary>Retains Linux matches and faces under the provider's synchronization gate.</summary>
    internal sealed class LinuxFallbackCache
    {
        /// <summary>Bounds retained Linux request and grapheme matches.</summary>
        internal const int MatchCapacity = 1024;

        /// <summary>Bounds retained physical faces.</summary>
        internal const int FaceCapacity = FallbackFaceCapacity;

        /// <summary>Limits the UTF-16 length of a retained grapheme.</summary>
        private const int MatchTextLimit = 64;

        /// <summary>Limits the UTF-16 length of a retained family name.</summary>
        private const int MatchFamilyLimit = 128;

        /// <summary>Retains installed Linux faces by physical file and complete face index.</summary>
        private readonly Dictionary<(string Path, int Index), SKTypeface> _faces = [];

        /// <summary>Tracks the oldest physical faces for bounded eviction.</summary>
        private readonly Queue<(string Path, int Index)> _faceOrder = new();

        /// <summary>Retains ranked Linux matches and misses for repeated graphemes.</summary>
        private readonly Dictionary<(FontFaceKey Request, string Text, string? Language), SkiaResolvedFont?> _matches = [];

        /// <summary>Tracks the oldest grapheme matches for bounded eviction.</summary>
        private readonly Queue<(FontFaceKey Request, string Text, string? Language)> _matchOrder = new();

        /// <summary>Gets the number of retained physical faces.</summary>
        internal int FaceCount => _faces.Count;

        /// <summary>Gets the number of retained grapheme matches.</summary>
        internal int MatchCount => _matches.Count;

        /// <summary>Resolves a Linux grapheme, preserving priority for the known fallback files.</summary>
        /// <param name="request">The requested family and style.</param>
        /// <param name="grapheme">The complete grapheme.</param>
        /// <param name="config">A borrowed Fontconfig configuration, kept constant across this cache's use.</param>
        /// <param name="language">The BCP 47 language of the text, which ranks the faces of that language first, or null.</param>
        /// <returns>The resolved face, or null when coverage is unavailable.</returns>
        internal SkiaResolvedFont? Resolve(Typeface request, ReadOnlySpan<char> grapheme, nint config = 0, string? language = null)
        {
            lock (Gate)
            {
                return ResolveUnderLock(request, grapheme, config, language);
            }
        }

        /// <summary>Looks up and records the exact ranked result for one grapheme.</summary>
        /// <param name="request">The requested family and style.</param>
        /// <param name="grapheme">The complete grapheme.</param>
        /// <param name="config">The borrowed Fontconfig configuration.</param>
        /// <param name="language">The language of the text, or null.</param>
        /// <returns>The resolved face, or null when coverage is unavailable.</returns>
        private SkiaResolvedFont? ResolveUnderLock(Typeface request, ReadOnlySpan<char> grapheme, nint config, string? language)
        {
            if (grapheme.Length > MatchTextLimit || request.FontFamily.Source.Length > MatchFamilyLimit)
            {
                return LoadMatch(request, grapheme, config, language);
            }

            var key = (FontFaceKey.Requested(request), grapheme.ToString(), language);
            if (_matches.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var result = LoadMatch(request, grapheme, config, language);
            if (_matches.Count >= MatchCapacity)
            {
                _ = _matches.Remove(_matchOrder.Dequeue());
            }

            _matches.Add(key, result);
            _matchOrder.Enqueue(key);
            return result;
        }

        /// <summary>Searches known files, then admits a ranked Fontconfig face to the physical cache.</summary>
        /// <param name="request">The requested family and style.</param>
        /// <param name="grapheme">The complete grapheme.</param>
        /// <param name="config">The borrowed Fontconfig configuration.</param>
        /// <param name="language">The language of the text, or null.</param>
        /// <returns>The matched face, or null.</returns>
        private SkiaResolvedFont? LoadMatch(Typeface request, ReadOnlySpan<char> grapheme, nint config, string? language)
        {
            // A text with a language asks Fontconfig first, which ranks the faces of that language before the known files.
            var known = language is null ? LoadLinuxFallback(request, grapheme) : null;
            if (known is not null)
            {
                return known;
            }

            var result = LinuxFontConfig.TryLoadFallback(request, grapheme, _faces, out var identity, config, language);
            if (result is null && language is not null)
            {
                return LoadLinuxFallback(request, grapheme);
            }

            if (result is not { } installed || _faces.ContainsKey(identity))
            {
                return result;
            }

            if (_faces.Count >= FaceCapacity)
            {
                // Cached matches may reference the evicted face. Existing layouts still own
                // their references and release them through normal managed lifetime.
                _ = _faces.Remove(_faceOrder.Dequeue());
                _matches.Clear();
                _matchOrder.Clear();
            }

            _faces.Add(identity, installed.Face);
            _faceOrder.Enqueue(identity);
            return installed;
        }
    }
}
