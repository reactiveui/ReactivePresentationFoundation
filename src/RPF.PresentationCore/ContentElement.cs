// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Provides dependency properties for nonvisual content.</summary>
public partial class ContentElement : DependencyObject, IInputElement, IAnimatable
{
    /// <summary>Gets or sets the nonvisual parent association owned by this element.</summary>
    internal DependencyObject? ContentParent
    {
        get
        {
            VerifyAccess();
            return field;
        }

        set
        {
            VerifyAccess();
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            Input.Mouse.ScheduleProviderCaptureReevaluation();
            using var scope = Input.Keyboard.BeginDetachedFocusCancellation(this);
            Input.Keyboard.ReevaluateFocus();
        }
    }

    /// <summary>Gets the element above this one on the route of input events: the content parent, otherwise the parent the framework reports.</summary>
    internal DependencyObject? InputParent => ContentOperations.GetParent(this) ?? GetRoutedEventParent();
}
