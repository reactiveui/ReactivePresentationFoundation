// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace CollectionViewWorkspaceSample;

/// <summary>Owns a replaceable source consumed by a declarative collection-view resource.</summary>
public sealed class BoundSourceWorkspaceModel : INotifyPropertyChanged
{
    /// <summary>The first initial row identity.</summary>
    private const int InitialFirstId = 201;

    /// <summary>The second initial row identity.</summary>
    private const int InitialSecondId = 202;

    /// <summary>The first replacement row identity.</summary>
    private const int ReplacementFirstId = 301;

    /// <summary>The second replacement row identity.</summary>
    private const int ReplacementSecondId = 302;

    /// <summary>The third replacement row identity.</summary>
    private const int ReplacementThirdId = 303;

    /// <summary>The first priority used by each source.</summary>
    private const int FirstPriority = 2;

    /// <summary>The second priority used by each source.</summary>
    private const int SecondPriority = 4;

    /// <summary>The third priority used by the replacement source.</summary>
    private const int ThirdPriority = 3;

    /// <summary>The active mutable source.</summary>
    private ObservableCollection<WorkItem> _source = CreateInitialSource();

    /// <summary>Notifies the resource binding when its source object is replaced.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the active source through its portable enumerable contract.</summary>
    public IEnumerable Source => _source;

    /// <summary>Gets the number of source-object replacements performed since the last reset.</summary>
    public int ReplacementCount { get; private set; }

    /// <summary>Replaces the entire collection so the resource binding must create and publish a new view.</summary>
    public void ReplaceSource()
    {
        ReplacementCount++;
        SetSource(
        [
            new(ReplacementFirstId, "Replacement plan", "Platform", FirstPriority),
            new(ReplacementSecondId, "Replacement verify", "Quality", SecondPriority),
            new(ReplacementThirdId, "Replacement ship", "Operations", ThirdPriority),
        ]);
    }

    /// <summary>Restores a fresh deterministic initial collection.</summary>
    public void Reset()
    {
        ReplacementCount = 0;
        SetSource(CreateInitialSource());
    }

    /// <summary>Creates the initial source used by each independent workspace.</summary>
    /// <returns>A fresh mutable collection.</returns>
    private static ObservableCollection<WorkItem> CreateInitialSource() =>
    [
        new(InitialFirstId, "Bound plan", "Architecture", FirstPriority),
        new(InitialSecondId, "Bound implement", "Engineering", SecondPriority),
    ];

    /// <summary>Publishes an active source replacement.</summary>
    /// <param name="source">The new mutable source.</param>
    private void SetSource(ObservableCollection<WorkItem> source)
    {
        _source = source;
        PropertyChanged?.Invoke(this, new(nameof(Source)));
        PropertyChanged?.Invoke(this, new(nameof(ReplacementCount)));
    }
}
