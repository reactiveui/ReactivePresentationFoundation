// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the buttons that are displayed on a message box. Used as an argument of the <c>System.Windows.MessageBox.Show</c> method.</summary>
public enum MessageBoxButton
{
    /// <summary>The message box displays an OK button.</summary>
    OK = 0,

    /// <summary>The message box displays OK and Cancel buttons.</summary>
    OKCancel = 1,

    /// <summary>The message box displays Abort, Retry, and Ignore buttons.</summary>
    AbortRetryIgnore = 2,

    /// <summary>The message box displays Yes, No, and Cancel buttons.</summary>
    YesNoCancel = 3,

    /// <summary>The message box displays Yes and No buttons.</summary>
    YesNo = 4,

    /// <summary>The message box displays Retry and Cancel** buttons.</summary>
    RetryCancel = 5,

    /// <summary>The message box displays Cancel, Retry, and Continue buttons.</summary>
    CancelTryContinue = 6,
}
