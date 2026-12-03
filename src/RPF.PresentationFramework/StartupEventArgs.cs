// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort StartupEventArgsParityV1570); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for application startup.</summary>
public class StartupEventArgs : EventArgs
{
    /// <summary>Stores the lazily initialized command-line arguments.</summary>
    private string[] _args;

    /// <summary>Stores whether startup should perform its default action.</summary>
    private bool _performDefaultAction;

    /// <summary>Initializes a new instance of the <see cref="StartupEventArgs"/> class.</summary>
    internal StartupEventArgs()
    {
        _performDefaultAction = true;
    }

    /// <summary>Gets the command-line arguments excluding the executable name.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2200", Justification = "Preserves the canonical backing field and explicit getter metadata.")]
    public string[] Args
    {
        get
        {
            _args ??= GetCmdLineArgs();

            return _args;
        }
    }

    /// <summary>Gets or sets whether startup should perform its default action.</summary>
    internal bool PerformDefaultAction
    {
        get => _performDefaultAction;
        set => _performDefaultAction = value;
    }

    /// <summary>Gets the command-line arguments excluding the executable name.</summary>
    /// <returns>The arguments following the executable name.</returns>
    private static string[] GetCmdLineArgs()
    {
        string[] args = Environment.GetCommandLineArgs();
        int newLength = args.Length - 1;
        newLength = Math.Max(newLength, 0);
        string[] retValue = new string[newLength];
        for (int i = 1; i < args.Length; i++)
        {
            retValue[i - 1] = args[i];
        }

        return retValue;
    }
}

#nullable restore annotations
