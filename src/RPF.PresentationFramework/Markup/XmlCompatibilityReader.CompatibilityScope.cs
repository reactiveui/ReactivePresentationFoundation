// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <summary>Tracks compatibility declarations and alternate-content state at one reader depth.</summary>
    private sealed class CompatibilityScope
    {
        /// <summary>The reader used to report compatibility errors.</summary>
        private readonly XmlCompatibilityReader _reader;

        /// <summary>The namespaces explicitly marked ignorable at this scope.</summary>
        private Dictionary<string, object?>? _ignorables;

        /// <summary>The process-content declarations indexed by namespace.</summary>
        private Dictionary<string, ProcessContentSet>? _processContents;

        /// <summary>The preserved-element declarations indexed by namespace.</summary>
        private Dictionary<string, PreserveItemSet>? _preserveElements;

        /// <summary>The preserved-attribute declarations indexed by namespace.</summary>
        private Dictionary<string, PreserveItemSet>? _preserveAttributes;

        /// <summary>Initializes a new instance of the <see cref="CompatibilityScope"/> class.</summary>
        /// <param name="previous">The enclosing scope, or null for the root scope.</param>
        /// <param name="depth">The reader depth.</param>
        /// <param name="reader">The reader reporting errors.</param>
        public CompatibilityScope(CompatibilityScope? previous, int depth, XmlCompatibilityReader reader)
        {
            Previous = previous;
            Depth = depth;
            _reader = reader;
        }

        /// <summary>Gets the enclosing compatibility scope.</summary>
        public CompatibilityScope? Previous { get; }

        /// <summary>Gets the reader depth at which this scope was created.</summary>
        public int Depth { get; }

        /// <summary>Gets or sets whether a fallback has been encountered in the effective alternate-content scope.</summary>
        public bool FallbackSeen
        {
            get => InProcessContent && Previous is not null ? Previous.FallbackSeen : field;
            set
            {
                if (InProcessContent && Previous is not null)
                {
                    Previous.FallbackSeen = value;
                }
                else
                {
                    field = value;
                }
            }
        }

        /// <summary>Gets or sets whether this scope is inside alternate content.</summary>
        public bool InAlternateContent
        {
            get => InProcessContent && Previous is not null ? Previous.InAlternateContent : field;
            set => field = value;
        }

        /// <summary>Gets or sets whether this scope forwards alternate-content state to its parent.</summary>
        public bool InProcessContent { private get; set; }

        /// <summary>Gets or sets whether the effective alternate-content scope has selected a choice.</summary>
        public bool ChoiceTaken
        {
            get => InProcessContent && Previous is not null ? Previous.ChoiceTaken : field;
            set
            {
                if (InProcessContent && Previous is not null)
                {
                    Previous.ChoiceTaken = value;
                }
                else
                {
                    field = value;
                }
            }
        }

        /// <summary>Gets or sets whether the effective alternate-content scope has encountered a choice.</summary>
        public bool ChoiceSeen
        {
            get => InProcessContent && Previous is not null ? Previous.ChoiceSeen : field;
            set
            {
                if (InProcessContent && Previous is not null)
                {
                    Previous.ChoiceSeen = value;
                }
                else
                {
                    field = value;
                }
            }
        }

        /// <summary>Determines whether this scope or an enclosing scope permits ignoring a namespace.</summary>
        /// <param name="namespaceName">The namespace name.</param>
        /// <returns>Whether the namespace is ignorable.</returns>
        public bool CanIgnore(string namespaceName) => IsIgnorableAtCurrentScope(namespaceName) || Previous?.CanIgnore(namespaceName) == true;

        /// <summary>Determines whether the effective namespace declaration permits processing an element's contents.</summary>
        /// <param name="namespaceName">The namespace name.</param>
        /// <param name="elementName">The element name.</param>
        /// <returns>Whether the element contents should be processed.</returns>
        public bool ShouldProcessContent(string namespaceName, string elementName) =>
            _processContents is not null && _processContents.TryGetValue(namespaceName, out var set)
                ? set.ShouldProcessContent(elementName)
                : Previous?.ShouldProcessContent(namespaceName, elementName) == true;

        /// <summary>Declares a namespace ignorable at this scope.</summary>
        /// <param name="namespaceName">The namespace name.</param>
        public void Ignorable(string namespaceName)
        {
            _ignorables ??= [];
            _ignorables[namespaceName] = null;
        }

        /// <summary>Declares that an element's contents must be processed.</summary>
        /// <param name="namespaceName">The namespace name.</param>
        /// <param name="elementName">The element name or wildcard.</param>
        public void ProcessContent(string namespaceName, string elementName)
        {
            _processContents ??= [];
            ref var set = ref CollectionsMarshal.GetValueRefOrAddDefault(_processContents, namespaceName, out _);
            set ??= new(namespaceName, _reader);
            set.Add(elementName);
        }

        /// <summary>Declares an element to be preserved.</summary>
        /// <param name="namespaceName">The namespace name.</param>
        /// <param name="elementName">The element name or wildcard.</param>
        public void PreserveElement(string namespaceName, string elementName)
        {
            _preserveElements ??= [];
            ref var set = ref CollectionsMarshal.GetValueRefOrAddDefault(_preserveElements, namespaceName, out _);
            set ??= new(namespaceName, _reader);
            set.Add(elementName);
        }

        /// <summary>Declares an attribute to be preserved.</summary>
        /// <param name="namespaceName">The namespace name.</param>
        /// <param name="attributeName">The attribute name or wildcard.</param>
        public void PreserveAttribute(string namespaceName, string attributeName)
        {
            _preserveAttributes ??= [];
            ref var set = ref CollectionsMarshal.GetValueRefOrAddDefault(_preserveAttributes, namespaceName, out _);
            set ??= new(namespaceName, _reader);
            set.Add(attributeName);
        }

        /// <summary>Verifies that process and preservation declarations target namespaces ignorable at this scope.</summary>
        public void Verify()
        {
            VerifyNamespaces(_processContents, XmlCompatibilityMessages.XCRNSProcessContentNotIgnorable);
            VerifyNamespaces(_preserveElements, XmlCompatibilityMessages.XCRNSPreserveNotIgnorable);
            VerifyNamespaces(_preserveAttributes, XmlCompatibilityMessages.XCRNSPreserveNotIgnorable);
        }

        /// <summary>Determines whether the namespace was explicitly declared ignorable at this depth.</summary>
        /// <param name="namespaceName">The namespace name.</param>
        /// <returns>Whether this scope declares the namespace ignorable.</returns>
        private bool IsIgnorableAtCurrentScope(string namespaceName) => _ignorables?.ContainsKey(namespaceName) == true;

        /// <summary>Checks declarations in dictionary order against the current scope's ignorable namespaces.</summary>
        /// <typeparam name="TSet">The declaration-set type.</typeparam>
        /// <param name="sets">The declarations, or null if none exist.</param>
        /// <param name="message">The error message for non-ignorable namespaces.</param>
        private void VerifyNamespaces<TSet>(Dictionary<string, TSet>? sets, string message)
        {
            if (sets is null)
            {
                return;
            }

            foreach (var key in sets.Keys)
            {
                if (!IsIgnorableAtCurrentScope(key))
                {
                    _reader.Error(message, key);
                }
            }
        }
    }
}
