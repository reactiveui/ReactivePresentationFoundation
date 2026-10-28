// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native live372 filtered grouped transaction admission and publication observations.</summary>
[NotInParallel]
public sealed class ListCollectionViewFilteredGroupedTransactionTests
{
    /// <summary>The unrelated row's original rank.</summary>
    private const int UnrelatedRank = 2;

    /// <summary>The final source row's original rank.</summary>
    private const int LastRank = 3;

    /// <summary>The pending new row's original rank.</summary>
    private const int PendingRank = 4;

    /// <summary>The unrelated dirty row's new rank.</summary>
    private const int DirtyRank = -5;

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "new|accept=True|sort=False|ph=None|pump=False|live=True|hidden=False|",
        "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3|tx=True/False\nflat=a,c,b,n|groups=A:[a,c];B:[b];D:[n]|count=4|current=n@3|" +
        "tx=False/False\nflat=a,c,b,n|groups=A:[a,c];C:[b];D:[n]|count=4|current=n@3|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew;ROOT:Add:-1>2;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>n@3;P:Count;CurrentChanging:False;CurrentChanged;P:IsCurrentAfterLast;P:CurrentPosition;P:CurrentItem;ROOT:Add:-1>2;" +
        "GP:C:ItemCount;GI:C:Add:-1>0;V:Add:@-1>b@3;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:1>-1;V:Remove:b@2>@-1;P:Count",
        "V:Remove:n@3>@-1|flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=n@3|tx=False/False\nV:Add:@-1>n@3|flat=a,c,b,n|groups=A:[a,c];B:[b];D:[n]|" +
        "count=4|current=null@4|tx=False/False\nV:Add:@-1>b@3|flat=a,c,b,b,n|groups=A:[a,c];B:[b];C:[b];D:[n]|count=5|current=n@4|tx=False/False\n" +
        "V:Remove:b@2>@-1|flat=a,c,b,n|groups=A:[a,c];C:[b];D:[n]|count=4|current=n@3|tx=False/False")]
    [Arguments(
        "new|accept=True|sort=False|ph=AtBeginning|pump=True|live=True|hidden=False|",
        "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1|tx=True/False\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];C:[b]|count=5|current=n@1|" +
        "tx=True/False\nflat=PH,a,c,b,n|groups=PH;A:[a,c];C:[b];D:[n]|count=5|current=a@1|tx=False/False\nflat=PH,a,c,b,n|groups=PH;A:[a,c];C:[b];" +
        "D:[n]|count=5|current=a@1|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:1>-1;V:Remove:n@1>@-1;P:Count;P:CanAddNew;ROOT:Add:-1>3;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>n@4;P:Count;CurrentChanging:False;CurrentChanged;P:CurrentItem",
        "V:Remove:n@1>@-1|flat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=n@1|tx=False/False\nV:Add:@-1>n@4|flat=PH,a,c,b,n|groups=PH;A:[a,c];" +
        "C:[b];D:[n]|count=5|current=n@1|tx=False/False")]
    [Arguments(
        "new|accept=True|sort=False|ph=AtEnd|pump=False|live=True|hidden=False|",
        "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3|tx=True/False\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];D:[n];PH|count=5|" +
        "current=n@3|tx=False/False\nflat=a,c,b,n,PH|groups=A:[a,c];C:[b];D:[n];PH|count=5|current=n@3|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew;ROOT:Add:-1>2;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>n@3;P:Count;CurrentChanging:False;CurrentChanged;P:CurrentPosition;P:CurrentItem;ROOT:Add:-1>2;GP:C:ItemCount;GI:C:Add:-1>0;" +
        "V:Add:@-1>b@3;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:1>-1;V:Remove:b@2>@-1;P:Count",
        "V:Remove:n@3>@-1|flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=n@3|tx=False/False\nV:Add:@-1>n@3|flat=a,c,b,n,PH|groups=A:[a,c];" +
        "B:[b];D:[n];PH|count=5|current=PH@4|tx=False/False\nV:Add:@-1>b@3|flat=a,c,b,b,n,PH|groups=A:[a,c];B:[b];C:[b];D:[n];PH|count=6|current=n@4|" +
        "tx=False/False\nV:Remove:b@2>@-1|flat=a,c,b,n,PH|groups=A:[a,c];C:[b];D:[n];PH|count=5|current=n@3|tx=False/False")]
    public Task CommitNewAcceptedUnsorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "new|accept=True|sort=False|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "new|accept=True|sort=True|ph=None|pump=True|live=False|hidden=False|",
        "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3|tx=True/False\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3|tx=True/False\n" +
        "flat=n,a,c,b|groups=D:[n];A:[a,c];B:[b]|count=4|current=b@3|tx=False/False\nflat=n,a,c,b|groups=D:[n];A:[a,c];B:[b]|count=4|current=b@3|" +
        "tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>n@0;P:Count;CurrentChanging:False;CurrentChanged;P:IsCurrentAfterLast;P:CurrentPosition;P:CurrentItem",
        "V:Remove:n@3>@-1|flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=n@3|tx=False/False\nV:Add:@-1>n@0|flat=n,a,c,b|groups=D:[n];A:[a,c];B:[b]|" +
        "count=4|current=null@4|tx=False/False")]
    [Arguments(
        "new|accept=True|sort=True|ph=AtBeginning|pump=False|live=False|hidden=False|",
        "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1|tx=True/False\nflat=PH,n,a,c,b|groups=PH;D:[n];A:[a,c];B:[b]|count=5|" +
        "current=n@1|tx=False/False\nflat=PH,n,a,c,b|groups=PH;D:[n];A:[a,c];B:[b]|count=5|current=n@1|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:1>-1;V:Remove:n@1>@-1;P:Count;P:CanAddNew;ROOT:Add:-1>1;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>n@1;P:Count;CurrentChanging:False;CurrentChanged;P:CurrentPosition;P:CurrentItem",
        "V:Remove:n@1>@-1|flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=n@1|tx=False/False\nV:Add:@-1>n@1|flat=PH,n,a,c,b|groups=PH;D:[n];" +
        "A:[a,c];B:[b]|count=5|current=a@2|tx=False/False")]
    [Arguments(
        "new|accept=True|sort=True|ph=AtEnd|pump=True|live=False|hidden=False|",
        "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3|tx=True/False\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3|" +
        "tx=True/False\nflat=n,a,c,b,PH|groups=D:[n];A:[a,c];B:[b];PH|count=5|current=b@3|tx=False/False\nflat=n,a,c,b,PH|groups=D:[n];A:[a,c];B:[b];" +
        "PH|count=5|current=b@3|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>n@0;P:Count;CurrentChanging:False;CurrentChanged;P:CurrentPosition;P:CurrentItem",
        "V:Remove:n@3>@-1|flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=n@3|tx=False/False\nV:Add:@-1>n@0|flat=n,a,c,b,PH|groups=D:[n];" +
        "A:[a,c];B:[b];PH|count=5|current=PH@4|tx=False/False")]
    public Task CommitNewAcceptedSorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "new|accept=True|sort=True|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "new|accept=False|sort=False|ph=None|pump=False|live=False|hidden=False|",
        "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3|tx=True/False\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=n@3|tx=False/False\n" +
        "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=n@3|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew",
        "V:Remove:n@3>@-1|flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=n@3|tx=False/False")]
    [Arguments(
        "new|accept=False|sort=False|ph=AtBeginning|pump=True|live=False|hidden=False|",
        "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1|tx=True/False\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1|" +
        "tx=True/False\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=n@1|tx=False/False\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|" +
        "current=n@1|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:1>-1;V:Remove:n@1>@-1;P:Count;P:CanAddNew",
        "V:Remove:n@1>@-1|flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=n@1|tx=False/False")]
    [Arguments(
        "new|accept=False|sort=False|ph=AtEnd|pump=False|live=False|hidden=False|",
        "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3|tx=True/False\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=n@3|" +
        "tx=False/False\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=n@3|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew",
        "V:Remove:n@3>@-1|flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=n@3|tx=False/False")]
    public Task CommitNewRejectedUnsorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "new|accept=False|sort=False|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "new|accept=False|sort=True|ph=None|pump=True|live=True|hidden=False|",
        "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3|tx=True/False\nflat=b,a,c,n|groups=C:[b];A:[a,c];n|count=4|current=n@3|tx=True/False\n" +
        "flat=b,a,c|groups=C:[b];A:[a,c]|count=3|current=n@3|tx=False/False\nflat=b,a,c|groups=C:[b];A:[a,c]|count=3|current=n@3|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew",
        "V:Remove:n@3>@-1|flat=b,a,c|groups=C:[b];A:[a,c]|count=3|current=n@3|tx=False/False")]
    [Arguments(
        "new|accept=False|sort=True|ph=AtBeginning|pump=False|live=True|hidden=False|",
        "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1|tx=True/False\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=n@1|" +
        "tx=False/False\nflat=PH,b,a,c|groups=PH;C:[b];A:[a,c]|count=4|current=a@2|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:1>-1;V:Remove:n@1>@-1;P:Count;P:CanAddNew;ROOT:Add:-1>1;GP:C:ItemCount;GI:C:Add:-1>0;" +
        "V:Add:@-1>b@1;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:3>-1;V:Remove:b@4>@-1;P:Count",
        "V:Remove:n@1>@-1|flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=n@1|tx=False/False\nV:Add:@-1>b@1|flat=PH,b,a,c,b|groups=PH;C:[b];" +
        "A:[a,c];B:[b]|count=5|current=a@2|tx=False/False\nV:Remove:b@4>@-1|flat=PH,b,a,c|groups=PH;C:[b];A:[a,c]|count=4|current=a@2|tx=False/False")]
    [Arguments(
        "new|accept=False|sort=True|ph=AtEnd|pump=True|live=True|hidden=False|",
        "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3|tx=True/False\nflat=b,a,c,n,PH|groups=C:[b];A:[a,c];n;PH|count=5|current=n@3|" +
        "tx=True/False\nflat=b,a,c,PH|groups=C:[b];A:[a,c];PH|count=4|current=n@3|tx=False/False\nflat=b,a,c,PH|groups=C:[b];A:[a,c];PH|count=4|" +
        "current=n@3|tx=False/False",
        "P:CurrentAddItem;P:IsAddingNew;P:CanRemove;ROOT:Remove:2>-1;V:Remove:n@3>@-1;P:Count;P:CanAddNew",
        "V:Remove:n@3>@-1|flat=b,a,c,PH|groups=C:[b];A:[a,c];PH|count=4|current=n@3|tx=False/False")]
    public Task CommitNewRejectedSorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "new|accept=False|sort=True|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "edit|accept=True|sort=False|ph=None|pump=False|live=True|hidden=False|",
        "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2|tx=False/True\nflat=a,c,b|groups=D:[a];A:[c];B:[b]|count=3|current=b@2|tx=False/False\n" +
        "flat=a,b,c|groups=D:[a];C:[b];A:[c]|count=3|current=b@3|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;" +
        "P:Count;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@0;P:Count;ROOT:Add:-1>1;GP:C:ItemCount;GI:C:Add:-1>0;V:Add:@-1>b@1;P:Count;" +
        "GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:3>-1;V:Remove:b@3>@-1;P:Count",
        "V:Remove:a@0>@-1|flat=c,b|groups=A:[c];B:[b]|count=2|current=b@1|tx=False/False\nV:Add:@-1>a@0|flat=a,c,b|groups=D:[a];A:[c];B:[b]|count=3|" +
        "current=b@2|tx=False/False\nV:Add:@-1>b@1|flat=a,b,c,b|groups=D:[a];C:[b];A:[c];B:[b]|count=4|current=b@3|tx=False/False\nV:Remove:b@3>@-1|" +
        "flat=a,b,c|groups=D:[a];C:[b];A:[c]|count=3|current=b@3|tx=False/False")]
    [Arguments(
        "edit|accept=True|sort=False|ph=AtBeginning|pump=True|live=True|hidden=False|",
        "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3|tx=False/True\nflat=PH,c,a,b|groups=PH;A:[c];D:[a];C:[b]|count=4|current=b@3|" +
        "tx=False/True\nflat=PH,a,c,b|groups=PH;D:[a];A:[c];C:[b]|count=4|current=b@3|tx=False/False\nflat=PH,a,c,b|groups=PH;D:[a];A:[c];C:[b]|" +
        "count=4|current=b@3|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:D:ItemCount;GP:D:ItemCount;GI:D:Reset:-1>-1;" +
        "ROOT:Remove:2>-1;V:Remove:a@2>@-1;P:Count;ROOT:Add:-1>1;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@1;P:Count",
        "V:Remove:a@2>@-1|flat=PH,c,b|groups=PH;A:[c];C:[b]|count=3|current=b@2|tx=False/False\nV:Add:@-1>a@1|flat=PH,a,c,b|groups=PH;D:[a];A:[c];" +
        "C:[b]|count=4|current=b@3|tx=False/False")]
    [Arguments(
        "edit|accept=True|sort=False|ph=AtEnd|pump=False|live=True|hidden=False|",
        "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2|tx=False/True\nflat=a,c,b,PH|groups=D:[a];A:[c];B:[b];PH|count=4|current=b@2|" +
        "tx=False/False\nflat=a,b,c,PH|groups=D:[a];C:[b];A:[c];PH|count=4|current=b@3|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;" +
        "P:Count;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@0;P:Count;ROOT:Add:-1>1;GP:C:ItemCount;GI:C:Add:-1>0;V:Add:@-1>b@1;P:Count;" +
        "GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:3>-1;V:Remove:b@3>@-1;P:Count",
        "V:Remove:a@0>@-1|flat=c,b,PH|groups=A:[c];B:[b];PH|count=3|current=b@1|tx=False/False\nV:Add:@-1>a@0|flat=a,c,b,PH|groups=D:[a];A:[c];B:[b];" +
        "PH|count=4|current=b@2|tx=False/False\nV:Add:@-1>b@1|flat=a,b,c,b,PH|groups=D:[a];C:[b];A:[c];B:[b];PH|count=5|current=b@3|tx=False/False\n" +
        "V:Remove:b@3>@-1|flat=a,b,c,PH|groups=D:[a];C:[b];A:[c];PH|count=4|current=b@3|tx=False/False")]
    public Task CommitVisibleEditAcceptedUnsorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "edit|accept=True|sort=False|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "edit|accept=True|sort=True|ph=None|pump=True|live=False|hidden=False|",
        "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2|tx=False/True\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2|tx=False/True\n" +
        "flat=a,c,b|groups=D:[a];A:[c];B:[b]|count=3|current=b@2|tx=False/False\nflat=a,c,b|groups=D:[a];A:[c];B:[b]|count=3|current=b@2|" +
        "tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;" +
        "P:Count;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@0;P:Count",
        "V:Remove:a@0>@-1|flat=c,b|groups=A:[c];B:[b]|count=2|current=b@1|tx=False/False\nV:Add:@-1>a@0|flat=a,c,b|groups=D:[a];A:[c];B:[b]|count=3|" +
        "current=b@2|tx=False/False")]
    [Arguments(
        "edit|accept=True|sort=True|ph=AtBeginning|pump=False|live=False|hidden=False|",
        "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3|tx=False/True\nflat=PH,a,c,b|groups=PH;D:[a];A:[c];B:[b]|count=4|current=b@3|" +
        "tx=False/False\nflat=PH,a,c,b|groups=PH;D:[a];A:[c];B:[b]|count=4|current=b@3|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@1>@-1;" +
        "P:Count;ROOT:Add:-1>1;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@1;P:Count",
        "V:Remove:a@1>@-1|flat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|tx=False/False\nV:Add:@-1>a@1|flat=PH,a,c,b|groups=PH;D:[a];A:[c];" +
        "B:[b]|count=4|current=b@3|tx=False/False")]
    [Arguments(
        "edit|accept=True|sort=True|ph=AtEnd|pump=True|live=False|hidden=False|",
        "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2|tx=False/True\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2|" +
        "tx=False/True\nflat=a,c,b,PH|groups=D:[a];A:[c];B:[b];PH|count=4|current=b@2|tx=False/False\nflat=a,c,b,PH|groups=D:[a];A:[c];B:[b];PH|" +
        "count=4|current=b@2|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;" +
        "P:Count;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@0;P:Count",
        "V:Remove:a@0>@-1|flat=c,b,PH|groups=A:[c];B:[b];PH|count=3|current=b@1|tx=False/False\nV:Add:@-1>a@0|flat=a,c,b,PH|groups=D:[a];A:[c];B:[b];" +
        "PH|count=4|current=b@2|tx=False/False")]
    public Task CommitVisibleEditAcceptedSorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "edit|accept=True|sort=True|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "edit|accept=False|sort=False|ph=None|pump=False|live=False|hidden=False|",
        "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2|tx=False/True\nflat=c,b|groups=A:[c];B:[b]|count=2|current=b@1|tx=False/False\nflat=c,b|" +
        "groups=A:[c];B:[b]|count=2|current=b@1|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;" +
        "P:Count",
        "V:Remove:a@0>@-1|flat=c,b|groups=A:[c];B:[b]|count=2|current=b@1|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=False|ph=AtBeginning|pump=True|live=False|hidden=False|",
        "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3|tx=False/True\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3|" +
        "tx=False/True\nflat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|tx=False/False\nflat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|" +
        "tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@1>@-1;" +
        "P:Count",
        "V:Remove:a@1>@-1|flat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=False|ph=AtEnd|pump=False|live=False|hidden=False|",
        "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2|tx=False/True\nflat=c,b,PH|groups=A:[c];B:[b];PH|count=3|current=b@1|" +
        "tx=False/False\nflat=c,b,PH|groups=A:[c];B:[b];PH|count=3|current=b@1|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;" +
        "P:Count",
        "V:Remove:a@0>@-1|flat=c,b,PH|groups=A:[c];B:[b];PH|count=3|current=b@1|tx=False/False")]
    public Task CommitVisibleEditRejectedUnsorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "edit|accept=False|sort=False|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "edit|accept=False|sort=True|ph=None|pump=True|live=True|hidden=False|",
        "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2|tx=False/True\nflat=b,c,a|groups=C:[b];A:[c];D:[a]|count=3|current=b@2|tx=False/True\n" +
        "flat=b,c|groups=C:[b];A:[c]|count=2|current=b@2|tx=False/False\nflat=b,c|groups=C:[b];A:[c]|count=2|current=b@2|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:D:ItemCount;GP:D:ItemCount;GI:D:Reset:-1>-1;" +
        "ROOT:Remove:2>-1;V:Remove:a@2>@-1;P:Count",
        "V:Remove:a@2>@-1|flat=b,c|groups=C:[b];A:[c]|count=2|current=b@2|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=True|ph=AtBeginning|pump=False|live=True|hidden=False|",
        "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3|tx=False/True\nflat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|" +
        "tx=False/False\nflat=PH,b,a,c|groups=PH;C:[b];D:[a];A:[c]|count=4|current=b@4|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@1>@-1;" +
        "P:Count;ROOT:Add:-1>1;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@1;P:Count;ROOT:Add:-1>1;GP:C:ItemCount;GI:C:Add:-1>0;V:Add:@-1>b@1;P:Count;" +
        "GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:4>-1;V:Remove:b@4>@-1;P:Count",
        "V:Remove:a@1>@-1|flat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|tx=False/False\nV:Add:@-1>a@1|flat=PH,a,c,b|groups=PH;D:[a];A:[c];" +
        "B:[b]|count=4|current=b@3|tx=False/False\nV:Add:@-1>b@1|flat=PH,b,a,c,b|groups=PH;C:[b];D:[a];A:[c];B:[b]|count=5|current=b@4|tx=False/False\n" +
        "V:Remove:b@4>@-1|flat=PH,b,a,c|groups=PH;C:[b];D:[a];A:[c]|count=4|current=b@4|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=True|ph=AtEnd|pump=True|live=True|hidden=False|",
        "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2|tx=False/True\nflat=b,c,a,PH|groups=C:[b];A:[c];D:[a];PH|count=4|current=b@2|" +
        "tx=False/True\nflat=b,c,PH|groups=C:[b];A:[c];PH|count=3|current=b@2|tx=False/False\nflat=b,c,PH|groups=C:[b];A:[c];PH|count=3|current=b@2|" +
        "tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:D:ItemCount;GP:D:ItemCount;GI:D:Reset:-1>-1;" +
        "ROOT:Remove:2>-1;V:Remove:a@2>@-1;P:Count",
        "V:Remove:a@2>@-1|flat=b,c,PH|groups=C:[b];A:[c];PH|count=3|current=b@2|tx=False/False")]
    public Task CommitVisibleEditRejectedSorted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "edit|accept=False|sort=True|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "edit|accept=True|sort=False|ph=None|pump=False|live=False|hidden=True|",
        "flat=b,c|groups=B:[b];A:[c]|count=2|current=b@0|tx=False/True\nflat=b,c,a|groups=B:[b];A:[c];D:[a]|count=3|current=b@0|tx=False/False\n" +
        "flat=b,c,a|groups=B:[b];A:[c];D:[a]|count=3|current=b@0|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;ROOT:Add:-1>2;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>a@2;P:Count",
        "V:Add:@-1>a@2|flat=b,c,a|groups=B:[b];A:[c];D:[a]|count=3|current=b@0|tx=False/False")]
    [Arguments(
        "edit|accept=True|sort=True|ph=AtBeginning|pump=False|live=False|hidden=True|",
        "flat=PH,b,c|groups=PH;B:[b];A:[c]|count=3|current=b@1|tx=False/True\nflat=PH,b,a,c|groups=PH;B:[b];D:[a];A:[c]|count=4|current=b@1|" +
        "tx=False/False\nflat=PH,b,a,c|groups=PH;B:[b];D:[a];A:[c]|count=4|current=b@1|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;ROOT:Add:-1>2;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>a@2;P:Count",
        "V:Add:@-1>a@2|flat=PH,b,a,c|groups=PH;B:[b];D:[a];A:[c]|count=4|current=b@1|tx=False/False")]
    [Arguments(
        "edit|accept=True|sort=True|ph=AtEnd|pump=True|live=False|hidden=True|",
        "flat=b,c,PH|groups=B:[b];A:[c];PH|count=3|current=b@0|tx=False/True\nflat=b,c,PH|groups=B:[b];A:[c];PH|count=3|current=b@0|tx=False/True\n" +
        "flat=b,a,c,PH|groups=B:[b];D:[a];A:[c];PH|count=4|current=b@0|tx=False/False\nflat=b,a,c,PH|groups=B:[b];D:[a];A:[c];PH|count=4|current=b@0|" +
        "tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;ROOT:Add:-1>1;GP:D:ItemCount;GI:D:Add:-1>0;" +
        "V:Add:@-1>a@1;P:Count",
        "V:Add:@-1>a@1|flat=b,a,c,PH|groups=B:[b];D:[a];A:[c];PH|count=4|current=b@0|tx=False/False")]
    public Task CommitHiddenEditAccepted(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "edit|accept=True|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Compares admission, dirty membership, currency and narrow notifications with native WPF.</summary>
    /// <param name="scenario">The native transaction configuration.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "edit|accept=False|sort=False|ph=None|pump=False|live=True|hidden=True|",
        "flat=b,c|groups=B:[b];A:[c]|count=2|current=b@0|tx=False/True\nflat=b,c|groups=B:[b];A:[c]|count=2|current=b@0|tx=False/False\nflat=b,c|" +
        "groups=C:[b];A:[c]|count=2|current=b@0|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;ROOT:Add:-1>1;GP:C:ItemCount;GI:C:Add:-1>0;" +
        "V:Add:@-1>b@1;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:0>-1;V:Remove:b@0>@-1;P:Count",
        "V:Add:@-1>b@1|flat=b,b,c|groups=B:[b];C:[b];A:[c]|count=3|current=b@0|tx=False/False\nV:Remove:b@0>@-1|flat=b,c|groups=C:[b];A:[c]|count=2|" +
        "current=b@0|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=True|ph=AtBeginning|pump=False|live=True|hidden=True|",
        "flat=PH,b,c|groups=PH;B:[b];A:[c]|count=3|current=b@1|tx=False/True\nflat=PH,b,c|groups=PH;B:[b];A:[c]|count=3|current=b@1|tx=False/False\n" +
        "flat=PH,b,c|groups=PH;C:[b];A:[c]|count=3|current=b@1|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;ROOT:Add:-1>2;GP:C:ItemCount;GI:C:Add:-1>0;" +
        "V:Add:@-1>b@2;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:1>-1;V:Remove:b@1>@-1;P:Count",
        "V:Add:@-1>b@2|flat=PH,b,b,c|groups=PH;B:[b];C:[b];A:[c]|count=4|current=b@1|tx=False/False\nV:Remove:b@1>@-1|flat=PH,b,c|groups=PH;C:[b];" +
        "A:[c]|count=3|current=b@1|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=True|ph=AtEnd|pump=True|live=True|hidden=True|",
        "flat=b,c,PH|groups=B:[b];A:[c];PH|count=3|current=b@0|tx=False/True\nflat=b,c,PH|groups=C:[b];A:[c];PH|count=3|current=b@0|tx=False/True\n" +
        "flat=b,c,PH|groups=C:[b];A:[c];PH|count=3|current=b@0|tx=False/False\nflat=b,c,PH|groups=C:[b];A:[c];PH|count=3|current=b@0|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove",
        "")]
    public Task CommitHiddenEditRejected(
        string scenario,
        string expectedStages,
        string expectedEvents,
        string expectedCallbacks) => Verify(new(scenario), "edit|accept=False|", expectedStages, expectedEvents, expectedCallbacks);

    /// <summary>Runs and checks the native observation contract.</summary>
    /// <param name="configuration">The native transaction configuration.</param>
    /// <param name="expectedPrefix">The required transaction identity prefix.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    private static async Task Verify(Configuration configuration, string expectedPrefix, string expectedStages, string expectedEvents, string expectedCallbacks)
    {
        await Assert.That(configuration.MatchesPrefix(expectedPrefix)).IsTrue();
        var first = new Row("a", "A", 1, !configuration.Hidden);
        var second = new Row("b", "B", UnrelatedRank);
        var pending = new Row("n", "A", PendingRank);
        var filterCalls = new List<string>();
        var view = CreateView(first, second, filterCalls, configuration.Sorted, configuration.Position, configuration.Live);
        var observer = new Observer(view);
        StartTransaction(view, first, second, pending, configuration);
        var stages = new List<string> { Snapshot(view) };
        if (configuration.PumpFirst)
        {
            Pump();
            stages.Add(Snapshot(view));
        }

        filterCalls.Clear();
        observer.Capturing = true;
        if (configuration.Adding)
        {
            view.CommitNew();
        }
        else
        {
            view.CommitEdit();
        }

        stages.Add(Snapshot(view));
        Pump();
        stages.Add(Snapshot(view));
        observer.Capturing = false;
        await Assert.That(string.Join("\n", stages)).IsEqualTo(expectedStages);
        await Assert.That(string.Join(";", observer.Events)).IsEqualTo(expectedEvents);
        await Assert.That(string.Join("\n", observer.Callbacks)).IsEqualTo(expectedCallbacks);
        await Assert.That(string.Join(",", filterCalls)).IsEqualTo(configuration.Adding ? "n" : "a");
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(view.IsEditingItem).IsFalse();
    }

    /// <summary>Starts the selected transaction and changes the edited and unrelated rows.</summary>
    /// <param name="view">The observed view.</param>
    /// <param name="first">The editable source row.</param>
    /// <param name="second">The unrelated dirty row.</param>
    /// <param name="pending">The pending new row.</param>
    /// <param name="configuration">The transaction configuration.</param>
    private static void StartTransaction(ListCollectionView view, Row first, Row second, Row pending, Configuration configuration)
    {
        if (configuration.Adding)
        {
            _ = view.AddNewItem(pending);
        }
        else
        {
            view.EditItem(first);
        }

        var transactionRow = configuration.Adding ? pending : first;
        transactionRow.Group = "D";
        transactionRow.Rank = 0;
        transactionRow.Accepted = configuration.Accepted;
        second.Group = "C";
        second.Rank = DirtyRank;
        second.Accepted = false;
    }

    /// <summary>Creates the filtered native probe's source and disables live sorting and filtering.</summary>
    /// <param name="first">The transaction row.</param>
    /// <param name="second">The unrelated dirty row.</param>
    /// <param name="filterCalls">The predicate evaluation log.</param>
    /// <param name="sorted">Whether to sort by rank.</param>
    /// <param name="position">The placeholder position.</param>
    /// <param name="live">Whether to enable live grouping.</param>
    /// <returns>The configured grouped view.</returns>
    private static ListCollectionView CreateView(
        Row first,
        Row second,
        List<string> filterCalls,
        bool sorted,
        NewItemPlaceholderPosition position,
        bool live)
    {
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, new("c", "A", LastRank) });
        view.Filter = item =>
        {
            filterCalls.Add(Name(item));
            return ((Row)item).Accepted;
        };
        if (sorted)
        {
            view.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Ascending));
        }

        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.LiveGroupingProperties.Add(nameof(Row.Group));
        view.IsLiveGrouping = live;
        view.IsLiveSorting = false;
        view.IsLiveFiltering = false;
        view.NewItemPlaceholderPosition = position;
        _ = view.MoveCurrentTo(second);
        return view;
    }

    /// <summary>Records flattened order, root appearances, count, currency and transaction state.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The matching native snapshot.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var flat = new List<string>();
        foreach (var item in view)
        {
            flat.Add(Name(item));
        }

        var groups = new List<string>();
        foreach (var item in view.Groups!)
        {
            if (item is CollectionViewGroup group)
            {
                var members = new List<string>();
                foreach (var member in group.Items)
                {
                    members.Add(Name(member));
                }

                groups.Add($"{group.Name}:[{string.Join(",", members)}]");
            }
            else
            {
                groups.Add(Name(item));
            }
        }

        return $"flat={string.Join(",", flat)}|groups={string.Join(";", groups)}|count={view.Count}|current={Name(view.CurrentItem)}@{view.CurrentPosition}|tx={view.IsAddingNew}/{view.IsEditingItem}";
    }

    /// <summary>Gets a stable identity for a row, placeholder or absent current item.</summary>
    /// <param name="item">The item to describe.</param>
    /// <returns>The native trace identity.</returns>
    private static string Name(object? item) =>
        ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : (item as Row)?.Name ?? "null";

    /// <summary>Drains deferred live grouping work.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Records narrow group and view publication, including callback-visible currency.</summary>
    private sealed class Observer
    {
        /// <summary>The observed view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The group objects already subscribed.</summary>
        private readonly HashSet<CollectionViewGroup> _hooked = [];

        /// <summary>Initializes a new instance of the <see cref="Observer"/> class.</summary>
        /// <param name="view">The observed view.</param>
        public Observer(ListCollectionView view)
        {
            _view = view;
            HookGroups(view.Groups!);

            ((INotifyCollectionChanged)view.Groups).CollectionChanged += (_, args) =>
            {
                Log($"ROOT:{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}");
                if (args.NewItems is null)
                {
                    return;
                }

                HookGroups(args.NewItems);
            };
            ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
            {
                var description = $"V:{args.Action}:{Names(args.OldItems)}@{args.OldStartingIndex}>{Names(args.NewItems)}@{args.NewStartingIndex}";
                Log(description);
                if (!Capturing)
                {
                    return;
                }

                Callbacks.Add($"{description}|{Snapshot(_view)}");
            };
            view.CurrentChanging += (_, args) => Log($"CurrentChanging:{args.IsCancelable}");
            view.CurrentChanged += (_, _) => Log("CurrentChanged");
            ((INotifyPropertyChanged)view).PropertyChanged += (_, args) => Log($"P:{args.PropertyName}");
        }

        /// <summary>Gets or sets a value indicating whether commit and deferred callbacks are captured.</summary>
        public bool Capturing { get; set; }

        /// <summary>Gets the ordered event descriptions.</summary>
        public List<string> Events { get; } = [];

        /// <summary>Gets the collection callback snapshots.</summary>
        public List<string> Callbacks { get; } = [];

        /// <summary>Records identities in a collection notification.</summary>
        /// <param name="items">The notification's items.</param>
        /// <returns>The comma-separated identities or an empty string.</returns>
        private static string Names(System.Collections.IList? items)
        {
            if (items is null)
            {
                return string.Empty;
            }

            var names = new List<string>();
            foreach (var item in items)
            {
                names.Add(Name(item));
            }

            return string.Join(",", names);
        }

        /// <summary>Subscribes all group objects in a root collection.</summary>
        /// <param name="items">The root collection or newly published items.</param>
        private void HookGroups(System.Collections.IEnumerable items)
        {
            foreach (var item in items)
            {
                if (item is CollectionViewGroup group)
                {
                    Hook(group);
                }
            }
        }

        /// <summary>Subscribes a group before its first leaf appearance is published.</summary>
        /// <param name="group">The group to observe.</param>
        private void Hook(CollectionViewGroup group)
        {
            if (!_hooked.Add(group))
            {
                return;
            }

            ((INotifyPropertyChanged)group).PropertyChanged += (_, args) => Log($"GP:{group.Name}:{args.PropertyName}");
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, args) =>
                Log($"GI:{group.Name}:{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}");
        }

        /// <summary>Records one notification while capturing.</summary>
        /// <param name="description">The native notification description.</param>
        private void Log(string description)
        {
            if (!Capturing)
            {
                return;
            }

            Events.Add(description);
        }
    }

    /// <summary>Reads the native case identity without deriving expected observations.</summary>
    /// <param name="scenario">The serialized native case identity.</param>
    private sealed class Configuration(string scenario)
    {
        /// <summary>Gets a value indicating whether the transaction adds a row.</summary>
        public bool Adding => scenario.StartsWith("new|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether the transaction passes the filter.</summary>
        public bool Accepted => scenario.Contains("|accept=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether sorting is enabled.</summary>
        public bool Sorted => scenario.Contains("|sort=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether to dispatch before commit.</summary>
        public bool PumpFirst => scenario.Contains("|pump=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether live grouping is enabled.</summary>
        public bool Live => scenario.Contains("|live=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether the edited row initially fails the filter.</summary>
        public bool Hidden => scenario.Contains("|hidden=True|", StringComparison.Ordinal);

        /// <summary>Gets the placeholder position.</summary>
        public NewItemPlaceholderPosition Position
        {
            get
            {
                if (scenario.Contains("|ph=AtBeginning|", StringComparison.Ordinal))
                {
                    return NewItemPlaceholderPosition.AtBeginning;
                }

                return scenario.Contains("|ph=AtEnd|", StringComparison.Ordinal)
                    ? NewItemPlaceholderPosition.AtEnd
                    : NewItemPlaceholderPosition.None;
            }
        }

        /// <summary>Checks the transaction cohort identity.</summary>
        /// <param name="prefix">The required native identity prefix.</param>
        /// <returns>Whether this native configuration belongs to the expected cohort.</returns>
        public bool MatchesPrefix(string prefix) => scenario.StartsWith(prefix, StringComparison.Ordinal);
    }

    /// <summary>An observable editable row matching the native receipt fixture.</summary>
    /// <param name="name">The stable row identity.</param>
    /// <param name="group">The initial group.</param>
    /// <param name="rank">The initial rank.</param>
    /// <param name="accepted">Whether the predicate initially accepts the row.</param>
    private sealed class Row(string name, string group, int rank, bool accepted = true) : INotifyPropertyChanged, IEditableObject
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable row identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the grouping key.</summary>
        public string Group
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Group)));
            }
        } = group;

        /// <summary>Gets or sets the sort key.</summary>
        public int Rank
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Rank)));
            }
        } = rank;

        /// <summary>Gets or sets a value indicating whether the filter accepts the row.</summary>
        public bool Accepted
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Accepted)));
            }
        } = accepted;

        /// <inheritdoc />
        public void BeginEdit()
        {
        }

        /// <inheritdoc />
        public void EndEdit()
        {
        }

        /// <inheritdoc />
        public void CancelEdit()
        {
        }
    }
}
