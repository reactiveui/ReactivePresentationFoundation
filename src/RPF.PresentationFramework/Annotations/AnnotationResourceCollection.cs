// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/AnnotationResourceCollection.cs.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Annotations;

namespace MS.Internal.Annotations;

/// <summary>The anchors or cargos of an annotation: reports each removed resource when it is cleared and forwards changes of its resources.</summary>
internal sealed class AnnotationResourceCollection : AnnotationObservableCollection<AnnotationResource>
{
    /// <summary>Occurs when a resource of the collection changes.</summary>
    internal event EventHandler<PropertyChangedEventArgs>? ItemChanged;

    /// <summary>Clears the collection and reports a removal for each resource.</summary>
    protected override void ProtectedClearItems()
    {
        List<AnnotationResource> list = [.. this];
        Items.Clear();
        OnPropertyChanged(new(CountString));
        OnPropertyChanged(new(IndexerName));
        foreach (var item in list)
        {
            OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, item, 0));
        }
    }

    /// <summary>Replaces a resource and reports a replace.</summary>
    /// <param name="index">The index of the resource.</param>
    /// <param name="item">The new resource.</param>
    protected override void ProtectedSetItem(int index, AnnotationResource item) => ObservableCollectionSetItem(index, item);

    /// <summary>Forwards the change of a resource.</summary>
    /// <param name="sender">The resource.</param>
    /// <param name="e">The change.</param>
    protected override void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e) => ItemChanged?.Invoke(sender, e);
}
