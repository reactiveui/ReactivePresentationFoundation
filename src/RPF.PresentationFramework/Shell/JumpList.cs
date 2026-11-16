// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Markup;

namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Describes the jump list of an application, which holds its tasks and recent items.</summary>
/// <remarks>The taskbar integration reads the list when it is applied. Where no taskbar jump list is available, applying the list records it without changing the taskbar.</remarks>
[ContentProperty("JumpItems")]
public sealed class JumpList : ISupportInitialize
{
    /// <summary>The recent items added to the recent category of every application.</summary>
    private static readonly List<JumpItem> RecentCategory = [];

    /// <summary>Synchronizes access to the recent category.</summary>
    private static readonly Lock RecentLock = new();

    /// <summary>Stores the jump list that each application uses.</summary>
    private static readonly ConditionalWeakTable<Application, JumpList> ApplicationLists = new();

    /// <summary>Stores the handlers for the event raised when items are rejected.</summary>
    private EventHandler<JumpItemsRejectedEventArgs> _jumpItemsRejected;

    /// <summary>Stores the handlers for the event raised when the user removes items.</summary>
    private EventHandler<JumpItemsRemovedEventArgs> _jumpItemsRemovedByUser;

    /// <summary>Initializes a new instance of the <see cref="JumpList"/> class with no items.</summary>
    public JumpList()
    {
        JumpItems = [];
    }

    /// <summary>Initializes a new instance of the <see cref="JumpList"/> class.</summary>
    /// <param name="items">The jump items to start with.</param>
    /// <param name="showFrequent">Whether the frequent category is shown.</param>
    /// <param name="showRecent">Whether the recent category is shown.</param>
    public JumpList(IEnumerable<JumpItem> items, bool showFrequent, bool showRecent)
    {
        JumpItems = new(items);
        ShowFrequentCategory = showFrequent;
        ShowRecentCategory = showRecent;
    }

    /// <summary>Occurs when the taskbar rejects some of the jump items.</summary>
    public event EventHandler<JumpItemsRejectedEventArgs> JumpItemsRejected
    {
        add => _jumpItemsRejected += value;
        remove => _jumpItemsRejected -= value;
    }

    /// <summary>Occurs when the user removes jump items from the list.</summary>
    public event EventHandler<JumpItemsRemovedEventArgs> JumpItemsRemovedByUser
    {
        add => _jumpItemsRemovedByUser += value;
        remove => _jumpItemsRemovedByUser -= value;
    }

    /// <summary>Gets the jump items in the list.</summary>
    public List<JumpItem> JumpItems { get; }

    /// <summary>Gets or sets whether the frequent category is shown.</summary>
    public bool ShowFrequentCategory { get; set; }

    /// <summary>Gets or sets whether the recent category is shown.</summary>
    public bool ShowRecentCategory { get; set; }

    /// <summary>Gets whether the list has been applied.</summary>
    internal bool IsApplied { get; private set; }

    /// <summary>Gets whether the list is being initialized.</summary>
    internal bool IsInitializing { get; private set; }

    /// <summary>Adds a file path to the recent category.</summary>
    /// <param name="itemPath">The path of the file to add.</param>
    public static void AddToRecentCategory(string itemPath)
    {
        ArgumentNullException.ThrowIfNull(itemPath);
        AddToRecentCategory(new JumpPath { Path = itemPath });
    }

    /// <summary>Adds a path item to the recent category.</summary>
    /// <param name="jumpPath">The path item to add.</param>
    public static void AddToRecentCategory(JumpPath jumpPath)
    {
        ArgumentNullException.ThrowIfNull(jumpPath);
        AddRecent(jumpPath);
    }

    /// <summary>Adds a task to the recent category.</summary>
    /// <param name="jumpTask">The task to add.</param>
    public static void AddToRecentCategory(JumpTask jumpTask)
    {
        ArgumentNullException.ThrowIfNull(jumpTask);
        AddRecent(jumpTask);
    }

    /// <summary>Gets the jump list that an application uses.</summary>
    /// <param name="application">The application.</param>
    /// <returns>The application's jump list, or null when none was set.</returns>
    public static JumpList GetJumpList(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        return ApplicationLists.TryGetValue(application, out var list) ? list : null;
    }

    /// <summary>Sets the jump list that an application uses.</summary>
    /// <param name="application">The application.</param>
    /// <param name="value">The jump list to use.</param>
    public static void SetJumpList(Application application, JumpList value)
    {
        ArgumentNullException.ThrowIfNull(application);
        ApplicationLists.AddOrUpdate(application, value);
    }

    /// <summary>Applies the list. The list is recorded as applied, so the platform integration can publish it.</summary>
    public void Apply() => IsApplied = true;

    /// <summary>Starts initializing the list.</summary>
    public void BeginInit() => IsInitializing = true;

    /// <summary>Ends initializing the list.</summary>
    public void EndInit() => IsInitializing = false;

    /// <summary>Adds a jump item to the shared recent category.</summary>
    /// <param name="item">The item to add.</param>
    private static void AddRecent(JumpItem item)
    {
        lock (RecentLock)
        {
            RecentCategory.Add(item);
        }
    }
}

#nullable restore annotations
