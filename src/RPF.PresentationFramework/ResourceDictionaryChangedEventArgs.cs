// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Keeps the commit-time publication decision inside the original collection event dispatch.</summary>
internal sealed class ResourceDictionaryChangedEventArgs : NotifyCollectionChangedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ResourceDictionaryChangedEventArgs"/> class.</summary>
    /// <param name="publish">Whether this accepted mutation permits global publication.</param>
    internal ResourceDictionaryChangedEventArgs(bool publish)
        : base(NotifyCollectionChangedAction.Reset) => Publish = publish;

    /// <summary>Initializes a new instance of the <see cref="ResourceDictionaryChangedEventArgs"/> class.</summary>
    /// <param name="action">The insertion or removal action.</param>
    /// <param name="item">The affected dictionary.</param>
    /// <param name="index">The affected index.</param>
    /// <param name="publish">Whether this accepted mutation permits global publication.</param>
    internal ResourceDictionaryChangedEventArgs(NotifyCollectionChangedAction action, ResourceDictionary item, int index, bool publish)
        : base(action, item, index) => Publish = publish;

    /// <summary>Initializes a new instance of the <see cref="ResourceDictionaryChangedEventArgs"/> class.</summary>
    /// <param name="item">The newly stored dictionary.</param>
    /// <param name="previous">The replaced dictionary.</param>
    /// <param name="index">The affected index.</param>
    /// <param name="publish">Whether this accepted mutation permits global publication.</param>
    internal ResourceDictionaryChangedEventArgs(ResourceDictionary item, ResourceDictionary previous, int index, bool publish)
        : base(NotifyCollectionChangedAction.Replace, item, previous, index) => Publish = publish;

    /// <summary>Initializes a new instance of the <see cref="ResourceDictionaryChangedEventArgs"/> class.</summary>
    /// <param name="item">The moved dictionary.</param>
    /// <param name="index">The destination index.</param>
    /// <param name="previousIndex">The prior index.</param>
    /// <param name="publish">Whether this accepted mutation permits global publication.</param>
    internal ResourceDictionaryChangedEventArgs(ResourceDictionary item, int index, int previousIndex, bool publish)
        : base(NotifyCollectionChangedAction.Move, item, index, previousIndex) => Publish = publish;

    /// <summary>Gets the publication decision captured under the storage gate before callbacks.</summary>
    internal bool Publish { get; }
}
