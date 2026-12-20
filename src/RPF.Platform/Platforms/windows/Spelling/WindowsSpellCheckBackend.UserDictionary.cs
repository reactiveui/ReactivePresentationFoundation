// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/WinRTSpellerInterop.cs.
using System.Text;

namespace RPF.Platform.Windows.Spelling;

/// <summary>The part of the backend that keeps the custom dictionaries.</summary>
internal sealed partial class WindowsSpellCheckBackend
{
    /// <summary>A custom dictionary that is a temporary file registered with the service for one or more languages.</summary>
    private sealed class UserDictionary : IDisposable
    {
        /// <summary>The backend the dictionary belongs to.</summary>
        private readonly WindowsSpellCheckBackend _owner;

        /// <summary>The path of the temporary file.</summary>
        private readonly string _path;

        /// <summary>The words of the dictionary.</summary>
        private readonly IReadOnlyCollection<string> _words;

        /// <summary>The languages the file is registered for.</summary>
        private readonly List<string> _registered = [];

        /// <summary>Whether the dictionary was taken out.</summary>
        private bool _isDisposed;

        /// <summary>Initializes a new instance of the <see cref="UserDictionary"/> class.</summary>
        /// <param name="owner">The backend.</param>
        /// <param name="languageTag">The language the dictionary is limited to, or an empty text.</param>
        /// <param name="path">The path of the temporary file.</param>
        /// <param name="words">The words.</param>
        internal UserDictionary(WindowsSpellCheckBackend owner, string languageTag, string path, IReadOnlyCollection<string> words)
        {
            _owner = owner;
            LanguageTag = languageTag;
            _path = path;
            _words = words;
        }

        /// <summary>Gets the language the dictionary is limited to, or an empty text when it applies to every language.</summary>
        internal string LanguageTag { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _ = _owner._dictionaries.Remove(this);
            foreach (var language in _registered)
            {
                _owner._service.UnregisterUserDictionary(_path, language);
            }

            _registered.Clear();
            Delete();
        }

        /// <summary>Writes the temporary file: one word on each line, in UTF-16 with the byte order mark the service needs.</summary>
        /// <returns>Whether the file was written.</returns>
        internal bool Write()
        {
            try
            {
                _ = Directory.CreateDirectory(_owner._directory);
                using var writer = new StreamWriter(_path, false, Encoding.Unicode);
                foreach (var word in _words)
                {
                    writer.WriteLine(word);
                }

                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>Registers the file for a language, unless it is registered for it already.</summary>
        /// <param name="languageTag">The IETF language tag.</param>
        internal void Register(string languageTag)
        {
            if (_isDisposed || _owner._isDisposed || IsRegisteredFor(languageTag))
            {
                return;
            }

            if (_owner._service.RegisterUserDictionary(_path, languageTag))
            {
                _registered.Add(languageTag);
            }
        }

        /// <summary>Checks whether the file is registered for a language.</summary>
        /// <param name="language">The IETF language tag.</param>
        /// <returns>Whether the file is registered for the language.</returns>
        private bool IsRegisteredFor(string language)
        {
            foreach (var registered in _registered)
            {
                if (string.Equals(registered, language, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Deletes the temporary file; a file that cannot be deleted stays in the temporary folder.</summary>
        private void Delete()
        {
            try
            {
                File.Delete(_path);
            }
            catch (IOException)
            {
                // The service may still hold the file; the operating system cleans the temporary folder.
            }
            catch (UnauthorizedAccessException)
            {
                // Same as above.
            }
        }
    }
}
