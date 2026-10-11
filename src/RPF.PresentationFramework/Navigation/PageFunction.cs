// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Navigation;

/// <summary>A page that returns a result of type <typeparamref name="T"/> to the page that navigated to it.</summary>
/// <typeparam name="T">The type of the return value.</typeparam>
public class PageFunction<T> : PageFunctionBase
{
    /// <summary>Occurs when the page function returns.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0 declares Return with ReturnEventHandler<T>.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares Return with ReturnEventHandler<T>.")]
    public event ReturnEventHandler<T>? Return;

    /// <summary>Raises <see cref="Return"/> and navigates back to the caller.</summary>
    /// <param name="e">The returned value.</param>
    protected virtual void OnReturn(ReturnEventArgs<T> e)
    {
        Return?.Invoke(this, e);
        if (NavigationService is not { CanGoBack: true } service || !ReferenceEquals(service.Content, this))
        {
            return;
        }

        service.GoBack();
    }
}
