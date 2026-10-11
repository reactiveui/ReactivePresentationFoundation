// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Completes committed lifecycle callbacks while preserving their first failure.</summary>
internal static class SceneCallbacks
{
    /// <summary>Executes every committed owner notification.</summary>
    /// <param name="callbacks">The lifecycle notifications in committed order.</param>
    internal static void Run(params Action[] callbacks)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var callback in callbacks)
        {
            try
            {
                callback();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }
}
