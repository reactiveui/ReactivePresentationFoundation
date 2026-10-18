// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Automation;

/// <summary>Specifies the order in which to process a notification when calling AutomationPeer.RaiseNotificationEvent.</summary>
public enum AutomationNotificationProcessing
{
    /// <summary>Present these notifications as soon as possible and deliver all notifications from this source.</summary>
    ImportantAll = 0,

    /// <summary>Present these notifications as soon as possible and deliver the most recent notification from this source.</summary>
    ImportantMostRecent = 1,

    /// <summary>Present these notifications when possible and deliver all notifications from this source.</summary>
    All = 2,

    /// <summary>Present these notifications when possible and deliver the most recent notification from this source.</summary>
    MostRecent = 3,

    /// <summary>Do not interrupt the current notification; keep the most recent notification from this source for delivery afterward.</summary>
    CurrentThenMostRecent = 4,
}
