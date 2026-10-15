// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Owns one seal operation, including shared definitions and failure cleanup.</summary>
internal sealed class StyleSealContext
{
    /// <summary>Retains guarded definitions in their preparation order.</summary>
    private readonly List<IStyleSealable> _definitions = [];

    /// <summary>Visits shared definitions once.</summary>
    private readonly HashSet<IStyleSealable> _visited = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Detects cycles on the active BasedOn path.</summary>
    private readonly HashSet<Style> _ancestors = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Seals an entire definition graph after all validation succeeds.</summary>
    /// <param name="style">The root style.</param>
    internal void Seal(Style style)
    {
        var success = false;
        try
        {
            VisitStyle(style);
            foreach (var definition in _definitions)
            {
                definition.ValidateSeal();
            }

            success = true;
        }
        finally
        {
            for (var index = _definitions.Count - 1; index >= 0; index--)
            {
                _definitions[index].FinishSeal(success);
            }
        }
    }

    /// <summary>Visits inheritance while distinguishing shared nodes from cycles.</summary>
    /// <param name="style">The inherited style.</param>
    internal void VisitStyle(Style style)
    {
        if (!_ancestors.Add(style))
        {
            throw new InvalidOperationException("Style inheritance contains a cycle.");
        }

        Visit(style);
        _ = _ancestors.Remove(style);
    }

    /// <summary>Guards a mutable definition before any user callback can run.</summary>
    /// <param name="definition">The definition to prepare.</param>
    internal void Visit(IStyleSealable definition)
    {
        if (definition.IsSealed || !_visited.Add(definition))
        {
            return;
        }

        definition.PrepareSeal(this);
    }

    /// <summary>Retains a definition immediately after its mutation guard is installed.</summary>
    /// <param name="definition">The guarded definition.</param>
    internal void Track(IStyleSealable definition) => _definitions.Add(definition);
}
