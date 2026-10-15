// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Owns one seal operation, including shared definitions and failure cleanup.</summary>
internal sealed class StyleSealContext
{
    /// <summary>Retains ordinary definition graphs and inheritance paths without separate arrays.</summary>
    private const int InlineCapacity = 8;

    /// <summary>Continues the ordinary list's growth sizes after the inline graph fills.</summary>
    private const int OverflowListCapacity = InlineCapacity * 2;

    /// <summary>Reserves the next prime-sized identity table after the inline slots fill.</summary>
    private const int OverflowSetCapacity = OverflowListCapacity + 1;

    /// <summary>Stores guarded definitions in their preparation order.</summary>
    private InlineDefinitions _definitions;

    /// <summary>Stores the current shallow inheritance path.</summary>
    private InlineAncestors _ancestors;

    /// <summary>Counts definitions whose mutation guards must be completed.</summary>
    private int _definitionCount;

    /// <summary>Counts active shallow inheritance ancestors.</summary>
    private int _ancestorCount;

    /// <summary>Retains larger guarded graphs in preparation order.</summary>
    private List<IStyleSealable>? _overflowDefinitions;

    /// <summary>Visits larger shared graphs once using reference identity.</summary>
    private HashSet<IStyleSealable>? _overflowVisited;

    /// <summary>Detects cycles after the inheritance path outgrows the inline slots.</summary>
    private HashSet<Style>? _overflowAncestors;

    /// <summary>Seals an entire definition graph after all validation succeeds.</summary>
    /// <param name="style">The root style.</param>
    internal void Seal(Style style)
    {
        var success = false;
        try
        {
            VisitStyle(style);
            for (var index = 0; index < _definitionCount; index++)
            {
                GetDefinition(index).ValidateSeal();
            }

            success = true;
        }
        finally
        {
            for (var index = _definitionCount - 1; index >= 0; index--)
            {
                GetDefinition(index).FinishSeal(success);
            }
        }
    }

    /// <summary>Visits inheritance while distinguishing shared nodes from cycles.</summary>
    /// <param name="style">The inherited style.</param>
    internal void VisitStyle(Style style)
    {
        if (!EnterAncestor(style))
        {
            throw new InvalidOperationException("Style inheritance contains a cycle.");
        }

        Visit(style);
        if (_overflowAncestors is not null)
        {
            _ = _overflowAncestors.Remove(style);
        }
        else
        {
            _ancestorCount--;
            _ancestors[_ancestorCount] = null;
        }
    }

    /// <summary>Guards a mutable definition before any user callback can run.</summary>
    /// <param name="definition">The definition to prepare.</param>
    internal void Visit(IStyleSealable definition)
    {
        if (definition.IsSealed || !EnterDefinition(definition))
        {
            return;
        }

        definition.PrepareSeal(this);
    }

    /// <summary>Retains a definition immediately after its mutation guard is installed.</summary>
    /// <param name="definition">The guarded definition.</param>
    internal void Track(IStyleSealable definition)
    {
        if (_overflowDefinitions is not null)
        {
            _overflowDefinitions.Add(definition);
        }
        else
        {
            _definitions[_definitionCount] = definition;
        }

        _definitionCount++;
    }

    /// <summary>Uses the guarded preparation order for small identity membership checks.</summary>
    /// <param name="definition">The prospective definition.</param>
    /// <returns>Whether this is the first visit.</returns>
    private bool EnterDefinition(IStyleSealable definition)
    {
        if (_overflowVisited is not null)
        {
            return _overflowVisited.Add(definition);
        }

        for (var index = 0; index < _definitionCount; index++)
        {
            if (ReferenceEquals(_definitions[index], definition))
            {
                return false;
            }
        }

        if (_definitionCount < InlineCapacity)
        {
            return true;
        }

        // PrepareSeal installs its guard and tracks itself before descending into children.
        // Promotion reserves the next visit before that preparation, as the original set did.
        _overflowDefinitions = [with(capacity: OverflowListCapacity)];
        _overflowVisited = [with(capacity: OverflowSetCapacity, comparer: ReferenceEqualityComparer.Instance)];
        for (var index = 0; index < _definitionCount; index++)
        {
            var tracked = _definitions[index]!;
            _overflowDefinitions.Add(tracked);
            _ = _overflowVisited.Add(tracked);
            _definitions[index] = null;
        }

        return _overflowVisited.Add(definition);
    }

    /// <summary>Enters an inheritance ancestor using reference identity.</summary>
    /// <param name="style">The prospective ancestor.</param>
    /// <returns>Whether this style is absent from the active path.</returns>
    private bool EnterAncestor(Style style)
    {
        if (_overflowAncestors is not null)
        {
            return _overflowAncestors.Add(style);
        }

        for (var index = 0; index < _ancestorCount; index++)
        {
            if (ReferenceEquals(_ancestors[index], style))
            {
                return false;
            }
        }

        if (_ancestorCount < InlineCapacity)
        {
            _ancestors[_ancestorCount] = style;
            _ancestorCount++;
            return true;
        }

        _overflowAncestors = [with(capacity: OverflowSetCapacity, comparer: ReferenceEqualityComparer.Instance)];
        for (var index = 0; index < _ancestorCount; index++)
        {
            _ = _overflowAncestors.Add(_ancestors[index]!);
            _ancestors[index] = null;
        }

        return _overflowAncestors.Add(style);
    }

    /// <summary>Reads one guarded definition in its original preparation order.</summary>
    /// <param name="index">The guarded definition index.</param>
    /// <returns>The actual guarded definition.</returns>
    private IStyleSealable GetDefinition(int index) => _overflowDefinitions is null ? _definitions[index]! : _overflowDefinitions[index];

    /// <summary>Provides GC-tracked reference slots for ordinary definition graphs.</summary>
    [System.Runtime.CompilerServices.InlineArray(InlineCapacity)]
    private struct InlineDefinitions
    {
        /// <summary>Gets or sets the first inline array backing slot.</summary>
        internal IStyleSealable? First { readonly get; set; }
    }

    /// <summary>Provides GC-tracked reference slots for ordinary inheritance paths.</summary>
    [System.Runtime.CompilerServices.InlineArray(InlineCapacity)]
    private struct InlineAncestors
    {
        /// <summary>Gets or sets the first inline array backing slot.</summary>
        internal Style? First { readonly get; set; }
    }
}
