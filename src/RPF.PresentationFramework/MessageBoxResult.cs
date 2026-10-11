// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies which message box button that a user clicks. <c>System.Windows.MessageBoxResult</c> is returned by the <c>System.Windows.MessageBox.Show</c> method.</summary>
public enum MessageBoxResult
{
    /// <summary>The message box returns no result.</summary>
    None = 0,

    /// <summary>The result value of the message box is OK.</summary>
    OK = 1,

    /// <summary>The result value of the message box is Cancel.</summary>
    Cancel = 2,

    /// <summary>The result value of the message box is Abort (usually sent from a button labeled Abort).</summary>
    Abort = 3,

    /// <summary>The result value of the message box is Retry (usually sent from a button labeled Retry).</summary>
    Retry = 4,

    /// <summary>The result value of the message box is Ignore (usually sent from a button labeled Ignore).</summary>
    Ignore = 5,

    /// <summary>The result value of the message box is Yes.</summary>
    Yes = 6,

    /// <summary>The result value of the message box is No.</summary>
    No = 7,

    /// <summary>The result value of the message box is TryAgain (usually sent from a button labeled Try Again).</summary>
    TryAgain = 10,

    /// <summary>The result value of the message box is Continue (usually sent from a button labeled Continue).</summary>
    Continue = 11,
}
