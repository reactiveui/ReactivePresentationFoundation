// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>The part of the backend that keeps the custom dictionaries.</summary>
internal sealed partial class MacSpellCheckBackend
{
    /// <summary>A custom dictionary whose words the spell document accepts until the dictionary is taken out.</summary>
    private sealed class CustomDictionary : IDisposable
    {
        /// <summary>The backend the dictionary belongs to.</summary>
        private readonly MacSpellCheckBackend _owner;

        /// <summary>Whether the dictionary was taken out.</summary>
        private bool _isDisposed;

        /// <summary>Initializes a new instance of the <see cref="CustomDictionary"/> class.</summary>
        /// <param name="owner">The backend.</param>
        /// <param name="languageTag">The language the dictionary is limited to, or an empty text.</param>
        /// <param name="words">The words.</param>
        internal CustomDictionary(MacSpellCheckBackend owner, string languageTag, IReadOnlyCollection<string> words)
        {
            _owner = owner;
            LanguageTag = languageTag;
            Words = words;
        }

        /// <summary>Gets the language the dictionary is limited to, or an empty text when it applies to every language.</summary>
        internal string LanguageTag { get; }

        /// <summary>Gets the words of the dictionary.</summary>
        internal IReadOnlyCollection<string> Words { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            if (_owner._dictionaries.Remove(this) && !_owner._isDisposed)
            {
                _owner.PushIgnoredWords();
            }
        }
    }
}
