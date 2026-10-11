// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/GestureRecognizer/NativeRecognizer.cs.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>
/// Reads the results of the Tablet PC gesture recognizer: the list of alternatives of the first character, or the best result of the lattice that is read at the offsets of
/// the native structures.
/// </summary>
internal static unsafe class NativeGestureResults
{
    /// <summary>The HRESULT that stands for an unspecified failure (E_FAIL).</summary>
    internal const int Failure = unchecked((int)0x8000_0008);

    /// <summary>The number of alternatives that are asked for.</summary>
    private const int AlternateCount = 10;

    /// <summary>The type of a lattice element that holds one character (RECO_TYPE_WCHAR).</summary>
    private const ushort CharacterType = 1;

    /// <summary>The highest value of a confidence level.</summary>
    private const uint LowestConfidence = (uint)RecognitionConfidence.Poor;

    /// <summary>The identifier of the property of an element that holds its confidence level (GUID_CONFIDENCELEVEL).</summary>
    private static readonly Guid ConfidenceLevelId = new("7DFE11A7-FB5D-4958-8765-154ADF0D833F");

    /// <summary>Reads the alternatives of the first character of the result.</summary>
    /// <param name="api">The functions of the library.</param>
    /// <param name="context">The handle of the context.</param>
    /// <returns>The gestures with their confidence, in the order of the recognizer.</returns>
    internal static GestureRecognitionResult[] ReadAlternates(IMshwgstApi api, nint context)
    {
        var range = new GestureRecoRange { Begin = 0, Count = 1 };
        var count = (uint)AlternateCount;
        var alternates = new nint[AlternateCount];
        try
        {
            if (api.GetAlternateList(context, ref range, ref count, alternates, 0) < 0 || count == 0)
            {
                return [];
            }

            count = Math.Min(count, (uint)alternates.Length);
            var results = new List<GestureRecognitionResult>((int)count);
            Span<char> text = stackalloc char[1];
            for (var index = 0; index < count; index++)
            {
                var size = 1U;
                if (api.GetString(alternates[index], out _, ref size, text) < 0 || api.GetConfidenceLevel(alternates[index], out _, out var level) < 0)
                {
                    continue;
                }

                var gesture = (ApplicationGesture)text[0];
                if (Enum.IsDefined(gesture))
                {
                    results.Add(new(ConfidenceOf((uint)level), gesture));
                }
            }

            return results.ToArray();
        }
        finally
        {
            for (var index = 0; index < alternates.Length; index++)
            {
                if (alternates[index] != 0)
                {
                    _ = api.DestroyAlternate(alternates[index]);
                }
            }
        }
    }

    /// <summary>Reads the lattice of the result: every character of every column of the best result.</summary>
    /// <param name="api">The functions of the library.</param>
    /// <param name="context">The handle of the context.</param>
    /// <returns>The gestures with their confidence, in the order of the lattice.</returns>
    internal static GestureRecognitionResult[] ReadLattice(IMshwgstApi api, nint context)
    {
        if (api.GetLatticePtr(context, out var address) < 0 || address == 0)
        {
            return [];
        }

        var lattice = (GestureLattice*)address;
        if (lattice->BestResultColumnCount == 0 || lattice->Columns == 0 || lattice->BestResultColumns == 0)
        {
            return [];
        }

        var columns = (GestureLatticeColumn*)lattice->Columns;
        var best = (ulong*)lattice->BestResultColumns;
        var results = new List<GestureRecognitionResult>();
        for (var index = 0U; index < lattice->BestResultColumnCount; index++)
        {
            ReadColumn(columns + best[index], results);
        }

        return results.ToArray();
    }

    /// <summary>Reads the characters of a column.</summary>
    /// <param name="column">The column.</param>
    /// <param name="results">Receives the gestures.</param>
    private static void ReadColumn(GestureLatticeColumn* column, List<GestureRecognitionResult> results)
    {
        if (column->Elements == 0)
        {
            return;
        }

        var elements = (GestureLatticeElement*)column->Elements;
        for (var index = 0U; index < column->ElementCount; index++)
        {
            var element = elements + index;
            if (element->Type != CharacterType)
            {
                continue;
            }

            var gesture = (ApplicationGesture)(char)element->Data;
            if (Enum.IsDefined(gesture))
            {
                results.Add(new(ConfidenceOfElement(element), gesture));
            }
        }
    }

    /// <summary>Finds the confidence level in the properties of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The confidence, or the lowest confidence when the element has none.</returns>
    private static RecognitionConfidence ConfidenceOfElement(GestureLatticeElement* element)
    {
        var properties = element->Properties;
        if (properties.Items == 0)
        {
            return RecognitionConfidence.Poor;
        }

        var items = (GestureLatticeProperty**)properties.Items;
        for (var index = 0U; index < properties.Count; index++)
        {
            var property = items[index];
            if (property->Id == ConfidenceLevelId)
            {
                return property->ValueSize == sizeof(uint) && property->Value != 0 ? ConfidenceOf(*(uint*)property->Value) : RecognitionConfidence.Poor;
            }
        }

        return RecognitionConfidence.Poor;
    }

    /// <summary>Converts the confidence level of the recognizer to a confidence.</summary>
    /// <param name="level">The level, zero for strong to two for poor.</param>
    /// <returns>The confidence, or poor for a level that is not defined.</returns>
    private static RecognitionConfidence ConfidenceOf(uint level) => level <= LowestConfidence ? (RecognitionConfidence)level : RecognitionConfidence.Poor;
}
