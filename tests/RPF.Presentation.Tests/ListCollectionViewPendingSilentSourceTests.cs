// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native completion callbacks against sources without collection notifications.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingSilentSourceTests
{
    /// <summary>Retains complete native WPF observations, verified on both desktop frameworks.</summary>
    private static readonly (string Operation, string Shape, NewItemPlaceholderPosition Placeholder, bool Fail, string Expected)[] NativeCases =
    [
        ("cancel", "both", NewItemPlaceholderPosition.AtBeginning, false, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>1:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
after:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.AtBeginning, true, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
property:CanRemove:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
after:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtBeginning, false, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>1:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Remove:1>-1:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanAddNew:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtBeginning, true, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanRemove:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
collection:Remove:1>-1:[PH,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:Count:[PH,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[PH,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:IsAddingNew:[PH,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CanRemove:[PH,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Add:-1>1:[PH,pending,b,r];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:Count:[PH,pending,b,r];cur=b@2;new=pending;adding=True;source=[a,b,r]
changing:[PH,pending,b,r];cur=b@-1;new=pending;adding=True;source=[a,b,r]
changed:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentPosition:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentItem:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
after:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.AtEnd, false, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,pending,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,pending,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>3:[a,b,pending,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,pending,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,pending,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
collection:Remove:2>-1:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
after:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.AtEnd, true, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:IsAddingNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanRemove:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
collection:Remove:2>-1:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:Count:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
changing:[a,b,PH];cur=pending@-1;new=;adding=False;source=[a,b]
changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b]
property:CurrentItem:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b]
after:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtEnd, false, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,pending,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,pending,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>3:[a,b,pending,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,b,pending,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[a,b,pending,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,pending,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Remove:2>-1:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanAddNew:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtEnd, true, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanRemove:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
collection:Remove:2>-1:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:Count:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:IsAddingNew:[a,b,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CanRemove:[a,b,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
collection:Add:-1>2:[a,b,pending,PH];cur={NewItemPlaceholder}@3;new=pending;adding=True;source=[a,b,r]
property:Count:[a,b,pending,PH];cur={NewItemPlaceholder}@3;new=pending;adding=True;source=[a,b,r]
changing:[a,b,pending,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True;source=[a,b,r]
changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentPosition:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentItem:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
after:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.None, false, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,pending];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,pending];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>3:[a,b,pending,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,pending,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,pending,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
collection:Remove:2>-1:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
after:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.None, true, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:IsAddingNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:CanRemove:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
collection:Remove:2>-1:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:Count:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
changing:[a,b];cur=pending@-1;new=;adding=False;source=[a,b]
changed:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CurrentPosition:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CurrentItem:[a,b];cur=b@1;new=;adding=False;source=[a,b]
after:[a,b];cur=b@1;new=;adding=False;source=[a,b]
"""),
        ("commit", "both", NewItemPlaceholderPosition.None, false, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,pending];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,pending];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>3:[a,b,pending,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,b,pending,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[a,b,pending,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,pending,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Remove:2>-1:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanAddNew:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "both", NewItemPlaceholderPosition.None, true, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanRemove:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
collection:Remove:2>-1:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:Count:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:IsAddingNew:[a,b];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CanRemove:[a,b];cur=pending@2;new=pending;adding=True;source=[a,b,r]
collection:Add:-1>2:[a,b,pending];cur=@3;new=pending;adding=True;source=[a,b,r]
property:Count:[a,b,pending];cur=@3;new=pending;adding=True;source=[a,b,r]
changing:[a,b,pending];cur=@-1;new=pending;adding=True;source=[a,b,r]
changed:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:IsCurrentAfterLast:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentPosition:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentItem:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
after:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtBeginning, false, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>1:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
after:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtBeginning, true, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
property:CanRemove:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
after:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtBeginning, false, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[PH,a,b,r];cur=a@1;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>1:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[PH,fresh,a,b,r];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[PH,fresh,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Remove:1>-1:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanAddNew:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[PH,a,b,r];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtBeginning, true, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanRemove:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
collection:Remove:1>-1:[PH,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:Count:[PH,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[PH,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:IsAddingNew:[PH,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CanRemove:[PH,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Add:-1>1:[PH,pending,b,r];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:Count:[PH,pending,b,r];cur=b@2;new=pending;adding=True;source=[a,b,r]
changing:[PH,pending,b,r];cur=b@-1;new=pending;adding=True;source=[a,b,r]
changed:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentPosition:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentItem:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
after:[PH,pending,b,r];cur=pending@1;new=pending;adding=True;source=[a,b,r]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtEnd, false, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,r,b,PH];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,r,b,PH];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>3:[a,r,b,fresh,PH];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,r,b,fresh,PH];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,r,b,fresh,PH];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
after:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtEnd, true, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
property:IsAddingNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
property:CanRemove:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
after:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtEnd, false, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,r,b,PH];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,r,b,PH];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>3:[a,r,b,fresh,PH];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,r,b,fresh,PH];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[a,r,b,fresh,PH];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,r,b,fresh,PH];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Remove:2>-1:[a,r,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,r,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanAddNew:[a,r,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[a,r,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtEnd, true, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanRemove:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
collection:Remove:2>-1:[a,r,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:Count:[a,r,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,r,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:IsAddingNew:[a,r,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CanRemove:[a,r,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Add:-1>2:[a,r,pending,PH];cur={NewItemPlaceholder}@3;new=pending;adding=True;source=[a,b,r]
property:Count:[a,r,pending,PH];cur={NewItemPlaceholder}@3;new=pending;adding=True;source=[a,b,r]
changing:[a,r,pending,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True;source=[a,b,r]
changed:[a,r,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentPosition:[a,r,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentItem:[a,r,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
after:[a,r,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.None, false, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
property:CurrentAddItem:[a,r,b];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,r,b];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,r,b];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>3:[a,r,b,fresh];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,r,b,fresh];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,r,b,fresh];cur=b@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
after:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.None, true, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
property:IsAddingNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
property:CanRemove:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
after:[a,r,b];cur=b@2;new=;adding=False;source=[a,b]
"""),
        ("commit", "group", NewItemPlaceholderPosition.None, false, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,r,b];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,r,b];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>3:[a,r,b,fresh];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,r,b,fresh];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[a,r,b,fresh];cur=b@2;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,r,b,fresh];cur=fresh@3;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Remove:2>-1:[a,r,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,r,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanAddNew:[a,r,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[a,r,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "group", NewItemPlaceholderPosition.None, true, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanRemove:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
collection:Remove:2>-1:[a,r];cur=b@2;new=;adding=False;source=[a,b,r]
property:Count:[a,r];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r];cur=b@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,r];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:IsAddingNew:[a,r];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CanRemove:[a,r];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Add:-1>2:[a,r,pending];cur=@3;new=pending;adding=True;source=[a,b,r]
property:Count:[a,r,pending];cur=@3;new=pending;adding=True;source=[a,b,r]
changing:[a,r,pending];cur=@-1;new=pending;adding=True;source=[a,b,r]
changed:[a,r,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:IsCurrentAfterLast:[a,r,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentPosition:[a,r,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentItem:[a,r,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
after:[a,r,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtBeginning, false, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:CurrentAddItem:[PH,fresh,a,b];cur=pending@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,fresh,a,b];cur=pending@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,fresh,a,b];cur=pending@1;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>1:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
exception:ArgumentOutOfRangeException
after:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtBeginning, true, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:IsAddingNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:CanRemove:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
collection:Remove:1>-1:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:Count:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
changing:[PH,a,b];cur=pending@-1;new=;adding=False;source=[a,b]
changed:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CurrentItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
after:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtBeginning, false, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[PH,fresh,a,b];cur=pending@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[PH,fresh,a,b];cur=pending@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[PH,fresh,a,b];cur=pending@1;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>1:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtBeginning, true, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:CanRemove:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
exception:InvalidOperationException
after:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtEnd, false, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CurrentAddItem:[a,b,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>2:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Remove:2>-1:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,fresh,PH];cur=fresh@-1;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
after:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtEnd, true, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:IsAddingNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanRemove:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
collection:Remove:2>-1:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:Count:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
changing:[a,b,PH];cur=pending@-1;new=;adding=False;source=[a,b]
changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b]
property:CurrentItem:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b]
after:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtEnd, false, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,b,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,fresh,PH];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>2:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[a,b,fresh,PH];cur={NewItemPlaceholder}@3;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtEnd, true, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanRemove:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
exception:InvalidOperationException
after:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.None, false, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:CurrentAddItem:[a,b,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>2:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,fresh]
property:IsCurrentAfterLast:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsCurrentAfterLast:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
collection:Remove:2>-1:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,fresh];cur=fresh@-1;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
after:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.None, true, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-exception:InvalidOperationException
callback-end:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:IsAddingNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:CanRemove:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
collection:Remove:2>-1:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:Count:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
changing:[a,b];cur=pending@-1;new=;adding=False;source=[a,b]
changed:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CurrentPosition:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CurrentItem:[a,b];cur=b@1;new=;adding=False;source=[a,b]
after:[a,b];cur=b@1;new=;adding=False;source=[a,b]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.None, false, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CurrentAddItem:[a,b,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,fresh];cur=pending@2;new=fresh;adding=True;source=[a,b,r,fresh]
collection:Add:-1>2:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:Count:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsCurrentAfterLast:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,r,fresh]
changing:[a,b,fresh];cur=@3;new=fresh;adding=True;source=[a,b,r,fresh]
changed:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsCurrentAfterLast:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentPosition:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CurrentItem:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
callback-end:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:IsAddingNew:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
property:CanRemove:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
exception:InvalidOperationException
after:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,r,fresh]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.None, true, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-exception:InvalidOperationException
callback-end:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:IsAddingNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanRemove:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
exception:InvalidOperationException
after:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
"""),
    ];

    /// <summary>Gets completion, shaping, placeholder and insertion-failure cases.</summary>
    /// <returns>The complete native trace matrix.</returns>
    public static IEnumerable<(string Operation, string Shape, NewItemPlaceholderPosition Placeholder, bool Fail, string Expected)> Cases() => NativeCases;

    /// <summary>Checks silent-source callback state, notifications and insertion failures.</summary>
    /// <param name="operation">The completion operation.</param>
    /// <param name="shape">The sorting and grouping configuration.</param>
    /// <param name="placeholder">The placeholder position.</param>
    /// <param name="fail">Whether the nested insertion throws.</param>
    /// <param name="expected">The complete native observations.</param>
    /// <returns>The asynchronous trace assertion.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task SilentSourceCompletionMatchesNative(string operation, string shape, NewItemPlaceholderPosition placeholder, bool fail, string expected)
    {
        var scenario = new Scenario(fail, shape, placeholder);
        await Assert.That(scenario.Run(operation)).IsEqualTo(expected);
    }

    /// <summary>Provides a non-notifying source with a controlled insertion failure.</summary>
    private sealed class SilentSource : Collection<Row>
    {
        /// <summary>Gets or sets whether source insertion fails before changing the list.</summary>
        public bool ThrowAdds { get; set; }

        /// <inheritdoc/>
        protected override void InsertItem(int index, Row item)
        {
            if (ThrowAdds)
            {
                throw new InvalidOperationException("Native probe insertion failed.");
            }

            base.InsertItem(index, item);
        }
    }

    /// <summary>Owns one independently shaped source and observes a reentrant completion.</summary>
    private sealed class Scenario
    {
        /// <summary>The original pending occurrence's positioned source slot.</summary>
        private const int PendingSourceIndex = 2;

        /// <summary>Whether the nested source insertion throws.</summary>
        private readonly bool _fail;

        /// <summary>The source whose pending occurrence is replaced before completion.</summary>
        private readonly SilentSource _source = [new("a", "A"), new("b", "B")];

        /// <summary>The new pending item started by the reentrant callback.</summary>
        private readonly Row _fresh = new("fresh", "F");

        /// <summary>The observed shaped view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The complete ordered native callback snapshots.</summary>
        private readonly List<string> _trace = [];

        /// <summary>Whether the end-transaction callback has already initiated its mutation.</summary>
        private bool _callbackFired;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="fail">Whether the nested source insertion throws.</param>
        /// <param name="shape">The sort and group configuration.</param>
        /// <param name="placeholder">The placeholder location.</param>
        public Scenario(bool fail, string shape, NewItemPlaceholderPosition placeholder)
        {
            _fail = fail;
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

        /// <summary>Delivers the positioned replacement explicitly for a source that does not notify.</summary>
        /// <param name="view">The source view.</param>
        /// <param name="args">The positioned replacement.</param>
        private static void NotifySourceReplacement(ListCollectionView view, NotifyCollectionChangedEventArgs args)
        {
            try
            {
                _ = typeof(ListCollectionView).GetMethod("ProcessCollectionChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(view, [args]);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            }
        }

        /// <summary>Replaces the positioned pending occurrence while retaining native index failures.</summary>
        private void ReplacePendingSource()
        {
            try
            {
                var previous = _source[PendingSourceIndex];
                _source[PendingSourceIndex] = new("r", "R");
                NotifySourceReplacement(_view, new(NotifyCollectionChangedAction.Replace, _source[PendingSourceIndex], previous, PendingSourceIndex));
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
            if (_callbackFired || args.PropertyName != nameof(ListCollectionView.CurrentAddItem) || _view.IsAddingNew)
            {
                return;
            }

            _callbackFired = true;
            Record("callback-start");
            try
            {
                _source.ThrowAdds = _fail;
                _ = _view.AddNewItem(_fresh);
            }
            catch (Exception exception)
            {
                _trace.Add($"callback-exception:{exception.GetType().Name}");
            }

            Record("callback-end");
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
