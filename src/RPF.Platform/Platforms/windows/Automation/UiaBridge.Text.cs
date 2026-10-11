// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/TextRangeProviderWrapper.cs.

using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The native objects of text ranges, arrays of numbers, and the way back from an interface pointer to a managed provider.</summary>
internal sealed partial class UiaBridge
{
    /// <summary>Gets an interface pointer of the native object of a text range and adds a reference for the caller.</summary>
    /// <param name="range">The managed range, or null.</param>
    /// <returns>The <c>ITextRangeProvider</c> pointer, which the caller releases, or zero for null; the managed view of a native range gives the native range itself.</returns>
    internal nint RangePointer(ITextRangeProvider? range) => range switch
    {
        null => 0,
        UiaNativeTextRange native => native.Acquire(),
        _ => UiaTextRangePattern.Create(this, range).Acquire(UiaTextRangePattern.Iid),
    };

    /// <summary>Creates a <c>SAFEARRAY</c> of the native objects of text ranges.</summary>
    /// <param name="ranges">The managed ranges, or null.</param>
    /// <returns>The array, which the receiver frees, or zero for null.</returns>
    internal nint RangeArray(ITextRangeProvider[]? ranges)
    {
        if (ranges is null)
        {
            return 0;
        }

        var array = Services.CreateVector(UiaConstants.VtUnknown, ranges.Length);
        for (var index = 0; index < ranges.Length && array != 0; index++)
        {
            var pointer = RangePointer(ranges[index]);
            if (pointer == 0)
            {
                continue;
            }

            _ = Services.PutUnknown(array, index, pointer);
            _ = ComClient.Release(pointer);
        }

        return array;
    }

    /// <summary>Creates a <c>SAFEARRAY</c> of floating point numbers.</summary>
    /// <param name="values">The numbers, or null.</param>
    /// <returns>The array, which the receiver frees, or zero for null.</returns>
    internal nint DoubleArray(double[]? values) => NumberArray(UiaConstants.VtDouble, values);

    /// <summary>Finds the managed provider behind an interface pointer that native code passed in.</summary>
    /// <param name="pointer">The <c>IRawElementProviderSimple</c> pointer, or zero.</param>
    /// <returns>The provider: the managed one when the pointer is the native object of one, otherwise a managed view of the native provider; null for zero.</returns>
    internal IRawElementProviderSimple? ProviderOf(nint pointer)
    {
        if (pointer == 0)
        {
            return null;
        }

        if (UiaComObject.IsOwned(pointer))
        {
            return UiaComObject.Resolve<UiaElement>(pointer)?.Provider;
        }

        _ = ComClient.AddRef(pointer);
        return UiaNativeProvider.Wrap(Services, pointer);
    }

    /// <summary>Creates the view of the root bridge for a thread.</summary>
    /// <param name="thread">The thread of the providers.</param>
    /// <returns>The view.</returns>
    private UiaBridge CreateView(IUiaThread thread) => new(_root, thread);
}
