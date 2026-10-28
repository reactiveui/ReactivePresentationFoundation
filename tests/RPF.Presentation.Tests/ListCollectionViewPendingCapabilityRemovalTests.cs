// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native source removal during a retired transaction completion's CanAddNew callback.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingCapabilityRemovalTests
{
    /// <summary>Retains native WPF complete traces, verified on both desktop frameworks.</summary>
    private static readonly (string Operation, string Shape, NewItemPlaceholderPosition Placeholder, string Expected)[] NativeCases =
    [
        ("cancel", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
clear-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
collection:Remove:1>-1:[PH,b];cur=a@1;new=;adding=False;source=[b,extra]
property:Count:[PH,b];cur=a@1;new=;adding=False;source=[b,extra]
changing:[PH,b];cur=a@-1;new=;adding=False;source=[b,extra]
changed:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:CurrentItem:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
clear-end:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:IsAddingNew:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:CanRemove:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
after:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
clear-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
collection:Remove:1>-1:[PH,b,r];cur=a@1;new=;adding=False;source=[b,r,extra]
property:Count:[PH,b,r];cur=a@1;new=;adding=False;source=[b,r,extra]
changing:[PH,b,r];cur=a@-1;new=;adding=False;source=[b,r,extra]
changed:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CurrentItem:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
clear-end:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
collection:Remove:1>-1:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:Count:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanAddNew:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
exception:InvalidOperationException
after:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Remove:0>-1:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:CurrentPosition:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,extra]
clear-end:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:IsAddingNew:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:CanRemove:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,extra]
collection:Remove:1>-1:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
changing:[b,PH];cur=pending@-1;new=;adding=False;source=[b,extra]
changed:[b,PH];cur={NewItemPlaceholder}@1;new=;adding=False;source=[b,extra]
property:CurrentItem:[b,PH];cur={NewItemPlaceholder}@1;new=;adding=False;source=[b,extra]
after:[b,PH];cur={NewItemPlaceholder}@1;new=;adding=False;source=[b,extra]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Remove:0>-1:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:Count:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CurrentPosition:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
clear-end:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[b,pending,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
collection:Remove:2>-1:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:Count:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CanAddNew:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
exception:InvalidOperationException
after:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Remove:0>-1:[b,pending];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b,pending];cur=pending@1;new=;adding=False;source=[b,extra]
property:CurrentPosition:[b,pending];cur=pending@1;new=;adding=False;source=[b,extra]
clear-end:[b,pending];cur=pending@1;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b,pending];cur=pending@1;new=;adding=False;source=[b,extra]
property:IsAddingNew:[b,pending];cur=pending@1;new=;adding=False;source=[b,extra]
property:CanRemove:[b,pending];cur=pending@1;new=;adding=False;source=[b,extra]
collection:Remove:1>-1:[b];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b];cur=pending@1;new=;adding=False;source=[b,extra]
changing:[b];cur=pending@-1;new=;adding=False;source=[b,extra]
changed:[b];cur=b@0;new=;adding=False;source=[b,extra]
property:CurrentPosition:[b];cur=b@0;new=;adding=False;source=[b,extra]
property:CurrentItem:[b];cur=b@0;new=;adding=False;source=[b,extra]
after:[b];cur=b@0;new=;adding=False;source=[b,extra]
"""),
        ("commit", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Remove:0>-1:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:Count:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CurrentPosition:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
clear-end:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
exception:ArgumentOutOfRangeException
after:[b,pending];cur=pending@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
clear-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
collection:Remove:1>-1:[PH,b];cur=a@1;new=;adding=False;source=[b,extra]
property:Count:[PH,b];cur=a@1;new=;adding=False;source=[b,extra]
changing:[PH,b];cur=a@-1;new=;adding=False;source=[b,extra]
changed:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:CurrentItem:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
clear-end:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:IsAddingNew:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:CanRemove:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
after:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
clear-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
collection:Remove:1>-1:[PH,b,r];cur=a@1;new=;adding=False;source=[b,r,extra]
property:Count:[PH,b,r];cur=a@1;new=;adding=False;source=[b,r,extra]
changing:[PH,b,r];cur=a@-1;new=;adding=False;source=[b,r,extra]
changed:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CurrentItem:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
clear-end:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[PH,b,r];cur=b@1;new=;adding=False;source=[b,r,extra]
collection:Remove:1>-1:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:Count:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanAddNew:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
exception:InvalidOperationException
after:[PH,r];cur=b@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
collection:Remove:0>-1:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
property:Count:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
property:CurrentPosition:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
clear-end:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
property:IsAddingNew:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
property:CanRemove:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
after:[b,PH];cur=b@0;new=;adding=False;source=[b,extra]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
collection:Remove:0>-1:[r,b,PH];cur=b@1;new=;adding=False;source=[b,r,extra]
property:Count:[r,b,PH];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CurrentPosition:[r,b,PH];cur=b@1;new=;adding=False;source=[b,r,extra]
clear-end:[r,b,PH];cur=b@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[r,b,PH];cur=b@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[r,b,PH];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[r,b,PH];cur=b@1;new=;adding=False;source=[b,r,extra]
collection:Remove:2>-1:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:Count:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanAddNew:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
exception:InvalidOperationException
after:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=b@1;new=;adding=False;source=[a,b,extra]
clear-start:[a,b];cur=b@1;new=;adding=False;source=[a,b,extra]
collection:Remove:0>-1:[b];cur=b@0;new=;adding=False;source=[b,extra]
property:Count:[b];cur=b@0;new=;adding=False;source=[b,extra]
property:CurrentPosition:[b];cur=b@0;new=;adding=False;source=[b,extra]
clear-end:[b];cur=b@0;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b];cur=b@0;new=;adding=False;source=[b,extra]
property:IsAddingNew:[b];cur=b@0;new=;adding=False;source=[b,extra]
property:CanRemove:[b];cur=b@0;new=;adding=False;source=[b,extra]
after:[b];cur=b@0;new=;adding=False;source=[b,extra]
"""),
        ("commit", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
collection:Remove:0>-1:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:Count:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CurrentPosition:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
clear-end:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
exception:ArgumentOutOfRangeException
after:[r,b];cur=b@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,extra]
clear-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,extra]
collection:Remove:1>-1:[PH,b];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[PH,b];cur=pending@1;new=;adding=False;source=[b,extra]
changing:[PH,b];cur=pending@-1;new=;adding=False;source=[b,extra]
changed:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:CurrentItem:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
clear-end:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:IsAddingNew:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:CanRemove:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
collection:Remove:1>-1:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
property:Count:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
changing:[PH,b];cur=b@-1;new=;adding=False;source=[b,extra]
changed:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
after:[PH,b];cur=b@1;new=;adding=False;source=[b,extra]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
clear-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
collection:Remove:1>-1:[PH,b];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:Count:[PH,b];cur=pending@1;new=;adding=False;source=[b,r,extra]
changing:[PH,b];cur=pending@-1;new=;adding=False;source=[b,r,extra]
changed:[PH,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CurrentItem:[PH,b];cur=b@1;new=;adding=False;source=[b,r,extra]
clear-end:[PH,b];cur=b@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[PH,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[PH,b];cur=b@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[PH,b];cur=b@1;new=;adding=False;source=[b,r,extra]
exception:InvalidOperationException
after:[PH,b];cur=b@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Remove:0>-1:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:CurrentPosition:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
clear-end:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:IsAddingNew:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:CanRemove:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
collection:Remove:2>-1:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
after:[b,PH];cur=pending@1;new=;adding=False;source=[b,extra]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Remove:0>-1:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:Count:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CurrentPosition:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
clear-end:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
exception:InvalidOperationException
after:[b,PH];cur=pending@1;new=;adding=False;source=[b,r,extra]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Remove:0>-1:[b];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b];cur=pending@1;new=;adding=False;source=[b,extra]
property:CurrentPosition:[b];cur=pending@1;new=;adding=False;source=[b,extra]
clear-end:[b];cur=pending@1;new=;adding=False;source=[b,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b];cur=pending@1;new=;adding=False;source=[b,extra]
property:IsAddingNew:[b];cur=pending@1;new=;adding=False;source=[b,extra]
property:CanRemove:[b];cur=pending@1;new=;adding=False;source=[b,extra]
collection:Remove:2>-1:[b];cur=pending@1;new=;adding=False;source=[b,extra]
property:Count:[b];cur=pending@1;new=;adding=False;source=[b,extra]
after:[b];cur=pending@1;new=;adding=False;source=[b,extra]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Remove:0>-1:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:Count:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CurrentPosition:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
clear-end:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
callback-exception:ArgumentOutOfRangeException
callback-end:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:IsAddingNew:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
property:CanRemove:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
exception:InvalidOperationException
after:[b];cur=pending@1;new=;adding=False;source=[b,r,extra]
"""),
    ];

    /// <summary>Gets completion, shaping and placeholder cases with a nested source removal.</summary>
    /// <returns>The complete native source-callback matrix.</returns>
    public static IEnumerable<(string Operation, string Shape, NewItemPlaceholderPosition Placeholder, string Expected)> Cases() => NativeCases;

    /// <summary>Checks append timing, nested continuation, exceptions and native currency.</summary>
    /// <param name="operation">The transaction completion operation.</param>
    /// <param name="shape">The sorting and grouping configuration.</param>
    /// <param name="placeholder">The placeholder location.</param>
    /// <param name="expected">The complete native observations.</param>
    /// <returns>The asynchronous complete-trace assertion.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task CapabilityRemovalMatchesNative(string operation, string shape, NewItemPlaceholderPosition placeholder, string expected)
    {
        var scenario = new Scenario(shape, placeholder);
        await Assert.That(scenario.Run(operation)).IsEqualTo(expected);
    }

    /// <summary>Owns one independently shaped source and observes a reentrant completion.</summary>
    private sealed class Scenario
    {
        /// <summary>The original pending occurrence's positioned source slot.</summary>
        private const int PendingSourceIndex = 2;

        /// <summary>The source whose pending occurrence is replaced before completion.</summary>
        private readonly ObservableCollection<Row> _source = [new("a", "A"), new("b", "B")];

        /// <summary>The observed shaped view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The complete ordered native callback snapshots.</summary>
        private readonly List<string> _trace = [];

        /// <summary>Whether CanAddNew has already removed an earlier source item.</summary>
        private bool _removed;

        /// <summary>Whether the end-transaction callback has already initiated its mutation.</summary>
        private bool _callbackFired;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="shape">The sort and group configuration.</param>
        /// <param name="placeholder">The placeholder location.</param>
        public Scenario(string shape, NewItemPlaceholderPosition placeholder)
        {
            _view = new(_source);
            if (shape != "group")
            {
                _view.SortDescriptions.Add(new(nameof(Row.Name), ListSortDirection.Ascending));
            }

            if (shape != "sort")
            {
                _view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
            }

            _view.NewItemPlaceholderPosition = placeholder;
            _ = _view.AddNewItem(new Row("pending", "P"));
            ReplacePendingSource();
            Record("before");
            ((INotifyPropertyChanged)_view).PropertyChanged += OnPropertyChanged;
            ((INotifyCollectionChanged)_view).CollectionChanged += (_, args) => Record($"collection:{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}");
            _view.CurrentChanging += (_, _) => Record("changing");
            _view.CurrentChanged += (_, _) => Record("changed");
        }

        /// <summary>Completes the original transaction and returns all callback observations.</summary>
        /// <param name="operation">The commit or cancellation operation.</param>
        /// <returns>The complete callback snapshots, including native exceptions.</returns>
        public string Run(string operation)
        {
            try
            {
                if (operation == "commit")
                {
                    _view.CommitNew();
                }
                else
                {
                    _view.CancelNew();
                }
            }
            catch (Exception exception)
            {
                _trace.Add($"exception:{exception.GetType().Name}");
            }

            Record("after");
            return string.Join('\n', _trace);
        }

        /// <summary>Replaces the positioned pending occurrence while retaining native index failures.</summary>
        private void ReplacePendingSource()
        {
            try
            {
                _source[PendingSourceIndex] = new("r", "R");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Native sorted paths preserve the active transaction after this failed replacement.
            }
        }

        /// <summary>Observes transaction properties and starts a fresh transaction or ordinary source addition.</summary>
        /// <param name="sender">The observed view.</param>
        /// <param name="args">The property notification.</param>
        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            Record($"property:{args.PropertyName}");
            RemovalSourceDuringAddNotification(args);
            if (_callbackFired || args.PropertyName != nameof(ListCollectionView.CurrentAddItem) || _view.IsAddingNew)
            {
                return;
            }

            _callbackFired = true;
            Record("callback-start");
            try
            {
                _source.Add(new("extra", "E"));
            }
            catch (Exception exception)
            {
                _trace.Add($"callback-exception:{exception.GetType().Name}");
            }

            Record("callback-end");
        }

        /// <summary>Removals a follow-up item from the nested addition's capability notification.</summary>
        /// <param name="args">The property notification raised by the view.</param>
        private void RemovalSourceDuringAddNotification(PropertyChangedEventArgs args)
        {
            if (!_callbackFired || _removed || args.PropertyName != nameof(ListCollectionView.CanAddNew))
            {
                return;
            }

            _removed = true;
            Record("clear-start");
            _source.RemoveAt(0);
            Record("clear-end");
        }

        /// <summary>Records the current callback alongside independently readable public state.</summary>
        /// <param name="name">The callback name.</param>
        private void Record(string name)
        {
            var items = new List<string?>();
            foreach (var item in _view)
            {
                items.Add(ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : item?.ToString());
            }

            var current = $"cur={_view.CurrentItem}@{_view.CurrentPosition};new={_view.CurrentAddItem};adding={_view.IsAddingNew}";
            _trace.Add($"{name}:[{string.Join(',', items)}];{current};source=[{string.Join(',', _source)}]");
        }
    }

    /// <summary>Provides stable display and grouping payloads.</summary>
    /// <param name="Name">The displayed sort key.</param>
    /// <param name="Group">The grouping key.</param>
    private sealed record Row(string Name, string Group)
    {
        /// <summary>Returns the displayed source payload.</summary>
        /// <returns>The source payload.</returns>
        public override string ToString() => Name;
    }
}
