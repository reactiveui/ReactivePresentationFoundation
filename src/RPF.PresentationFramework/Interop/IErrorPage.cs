// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows.Interop;

/// <summary>Describes the page that a deployed application shows when it fails to start.</summary>
public interface IErrorPage
{
    /// <summary>Gets or sets the path of the deployment that failed.</summary>
    Uri DeploymentPath { get; set; }

    /// <summary>Gets or sets whether an error occurred.</summary>
    bool ErrorFlag { get; set; }

    /// <summary>Gets or sets the error message.</summary>
    string ErrorText { get; set; }

    /// <summary>Gets or sets the title of the error message.</summary>
    string ErrorTitle { get; set; }

    /// <summary>Gets or sets the callback that gets the Windows presentation callback.</summary>
    DispatcherOperationCallback GetWinFxCallback { get; set; }

    /// <summary>Gets or sets the path of the log file that holds the error details.</summary>
    string LogFilePath { get; set; }

    /// <summary>Gets or sets the callback that refreshes the deployment.</summary>
    DispatcherOperationCallback RefreshCallback { get; set; }

    /// <summary>Gets or sets the URI of the support page.</summary>
    Uri SupportUri { get; set; }
}
