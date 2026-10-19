// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves nonvisual bindings through their framework inheritance-context mentor.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Resolves the captured explicit source or the current framework mentor's DataContext.</summary>
    /// <returns>The current root source.</returns>
    private object? ResolveNonvisualSource()
    {
        if (!_usesNonvisualContext)
        {
            return _nonvisualSource;
        }

        var current = FrameworkMentorResolver.Find(_target);
        if (current is FrameworkElement element)
        {
            SetNonvisualMentor(element);
            return element.DataContext;
        }

        if (current is FrameworkContentElement contentElement)
        {
            SetNonvisualMentor(contentElement);
            return contentElement.DataContext;
        }

        return _nonvisualMentor switch
        {
            FrameworkElement previousElement => previousElement.DataContext,
            FrameworkContentElement previousContentElement => previousContentElement.DataContext,
            _ => null,
        };
    }

    /// <summary>Moves DataContext observation to the currently resolved framework mentor.</summary>
    /// <param name="mentor">The new mentor, or null while detached.</param>
    private void SetNonvisualMentor(DependencyObject? mentor)
    {
        if (ReferenceEquals(_nonvisualMentor, mentor))
        {
            return;
        }

        if (_nonvisualMentor is FrameworkElement previousElement)
        {
            previousElement.DataContextChanged -= ContextChanged;
        }
        else if (_nonvisualMentor is FrameworkContentElement previousContentElement)
        {
            previousContentElement.DataContextChanged -= ContextChanged;
        }

        _nonvisualMentor = mentor;
        if (mentor is FrameworkElement element)
        {
            element.DataContextChanged += ContextChanged;
        }
        else if (mentor is FrameworkContentElement contentElement)
        {
            contentElement.DataContextChanged += ContextChanged;
        }
    }
}
