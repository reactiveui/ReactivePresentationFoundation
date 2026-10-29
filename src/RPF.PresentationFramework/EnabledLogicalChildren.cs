// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows;

/// <summary>Snapshots logical enumerators outside admission predicates and stops on their first failure.</summary>
internal static class EnabledLogicalChildren
{
    /// <summary>Captures current logical child routes and preserves the first enumeration or disposal failure.</summary>
    /// <param name="parent">The expected logical owner.</param>
    /// <param name="iterator">The logical child enumerator.</param>
    /// <param name="children">The destination route snapshot.</param>
    /// <param name="sourceCurrent">The callback-free source validity check.</param>
    internal static void Capture(DependencyObject parent, IEnumerator? iterator, List<EnabledConstraintRoute> children, Func<bool> sourceCurrent)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            while (sourceCurrent() && iterator?.MoveNext() == true)
            {
                if (!sourceCurrent())
                {
                    break;
                }

                var child = iterator.Current;
                if (!sourceCurrent())
                {
                    break;
                }

                CaptureChild(parent, child, children);
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            (iterator as IDisposable)?.Dispose();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Adds a framework child only while its captured ownership revision is current.</summary>
    /// <param name="parent">The expected logical owner.</param>
    /// <param name="child">The enumerated child.</param>
    /// <param name="children">The destination route snapshot.</param>
    private static void CaptureChild(DependencyObject parent, object? child, List<EnabledConstraintRoute> children)
    {
        switch (child)
        {
            case FrameworkElement element:
            {
                var version = element.LogicalOwnershipVersion;
                if (element.IsEnabledLogicalOwnershipCurrent(parent, version))
                {
                    children.Add(new(element, () => element.IsEnabledLogicalOwnershipCurrent(parent, version)));
                }

                break;
            }

            case FrameworkContentElement content:
            {
                var version = content.LogicalParentVersion;
                if (content.IsEnabledLogicalOwnershipCurrent(parent, version))
                {
                    children.Add(new(content, () => content.IsEnabledLogicalOwnershipCurrent(parent, version)));
                }

                break;
            }
        }
    }
}
