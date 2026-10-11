// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native reentrant completion after a pending source occurrence was replaced.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingCompletionReentrancyTests
{
    /// <summary>Records complete callback-visible native WPF traces for each completion shape.</summary>
    private static readonly (string Operation, string Callback, string Shape, NewItemPlaceholderPosition Placeholder, string Expected)[] NativeCases =
    [
        ("commit", "new", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "new", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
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
        ("commit", "source", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>2:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
property:IsCurrentAfterLast:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentPosition:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentItem:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
callback-end:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>3:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
property:Count:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
callback-end:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>2:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentPosition:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentItem:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
callback-end:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>2:[a,r,extra,b];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,r,extra,b];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentPosition:[a,r,extra,b];cur=b@3;new=;adding=False;source=[a,b,r,extra]
callback-end:[a,r,extra,b];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[a,r,extra,b];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[a,r,extra,b];cur=b@3;new=;adding=False;source=[a,b,r,extra]
collection:Remove:2>-1:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>4:[PH,a,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:Count:[PH,a,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
callback-end:[PH,a,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[PH,a,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[PH,a,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
collection:Remove:1>-1:[PH,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:Count:[PH,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[PH,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[PH,b,r,extra];cur=a@1;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>2:[a,r,extra,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,r,extra,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentPosition:[a,r,extra,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra]
callback-end:[a,r,extra,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[a,r,extra,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[a,r,extra,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra]
collection:Remove:2>-1:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>2:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentPosition:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
callback-end:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
collection:Remove:2>-1:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>3:[PH,a,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:Count:[PH,a,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
callback-end:[PH,a,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[PH,a,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[PH,a,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
collection:Remove:1>-1:[PH,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:Count:[PH,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[PH,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[PH,b,extra,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
"""),
        ("commit", "source", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
collection:Add:-1>2:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:CurrentPosition:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
callback-end:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:IsAddingNew:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
property:CanRemove:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra]
collection:Remove:2>-1:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:Count:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
exception:InvalidOperationException
after:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
"""),
        ("cancel", "new", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,fresh]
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
        ("cancel", "new", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,fresh]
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
        ("cancel", "new", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,fresh]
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
        ("cancel", "new", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=b@1;new=;adding=False;source=[a,b,fresh]
property:CurrentAddItem:[a,b];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>2:[a,b,fresh];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,fresh];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
after:[a,b,fresh];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "new", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,fresh]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,a,b];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,a,b];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>1:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
after:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "new", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,fresh]
property:CurrentAddItem:[a,b,PH];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,PH];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,PH];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>2:[a,b,fresh,PH];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[a,b,fresh,PH];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
changing:[a,b,fresh,PH];cur=b@1;new=fresh;adding=True;source=[a,b,fresh]
changed:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
after:[a,b,fresh,PH];cur=fresh@2;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "new", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,fresh]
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
        ("cancel", "new", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,fresh]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,a,b];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,a,b];cur=a@1;new=fresh;adding=True;source=[a,b,fresh]
collection:Add:-1>1:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:Count:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changing:[PH,fresh,a,b];cur=a@2;new=fresh;adding=True;source=[a,b,fresh]
changed:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentPosition:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CurrentItem:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
callback-end:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:IsAddingNew:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
property:CanRemove:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
after:[PH,fresh,a,b];cur=fresh@1;new=fresh;adding=True;source=[a,b,fresh]
"""),
        ("cancel", "new", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,fresh]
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
        ("cancel", "source", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Add:-1>2:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
property:IsCurrentAfterLast:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
property:CurrentPosition:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
property:CurrentItem:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
callback-end:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
property:CanRemove:[a,b,extra];cur=@3;new=;adding=False;source=[a,b,extra]
collection:Remove:2>-1:[a,b,extra];cur=@2;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra];cur=@2;new=;adding=False;source=[a,b,extra]
property:IsCurrentAfterLast:[a,b,extra];cur=@2;new=;adding=False;source=[a,b,extra]
property:CurrentPosition:[a,b,extra];cur=@2;new=;adding=False;source=[a,b,extra]
after:[a,b,extra];cur=@2;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,extra]
collection:Add:-1>3:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,extra]
property:Count:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,extra]
callback-end:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,extra]
property:CanRemove:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,extra]
collection:Remove:1>-1:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,extra]
property:Count:[PH,a,b,extra];cur=pending@1;new=;adding=False;source=[a,b,extra]
changing:[PH,a,b,extra];cur=pending@-1;new=;adding=False;source=[a,b,extra]
changed:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
property:CurrentItem:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
after:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Add:-1>2:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
property:CurrentPosition:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
property:CurrentItem:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
callback-end:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
property:CanRemove:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
collection:Remove:2>-1:[a,b,extra,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b,extra]
property:CurrentPosition:[a,b,extra,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b,extra]
after:[a,b,extra,PH];cur={NewItemPlaceholder}@2;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=b@1;new=;adding=False;source=[a,b,extra]
collection:Add:-1>2:[a,b,extra];cur=b@1;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra];cur=b@1;new=;adding=False;source=[a,b,extra]
callback-end:[a,b,extra];cur=b@1;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[a,b,extra];cur=b@1;new=;adding=False;source=[a,b,extra]
property:CanRemove:[a,b,extra];cur=b@1;new=;adding=False;source=[a,b,extra]
after:[a,b,extra];cur=b@1;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
collection:Add:-1>3:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
property:Count:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
callback-end:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
property:CanRemove:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
after:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
collection:Add:-1>2:[a,b,extra,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
callback-end:[a,b,extra,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[a,b,extra,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
property:CanRemove:[a,b,extra,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
after:[a,b,extra,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Add:-1>2:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:CurrentPosition:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,extra]
callback-end:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:CanRemove:[a,b,extra,pending];cur=pending@3;new=;adding=False;source=[a,b,extra]
collection:Remove:3>-1:[a,b,extra];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra];cur=pending@3;new=;adding=False;source=[a,b,extra]
changing:[a,b,extra];cur=pending@-1;new=;adding=False;source=[a,b,extra]
changed:[a,b,extra];cur=extra@2;new=;adding=False;source=[a,b,extra]
property:CurrentPosition:[a,b,extra];cur=extra@2;new=;adding=False;source=[a,b,extra]
property:CurrentItem:[a,b,extra];cur=extra@2;new=;adding=False;source=[a,b,extra]
after:[a,b,extra];cur=extra@2;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
collection:Add:-1>3:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
property:Count:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
callback-end:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
property:CanRemove:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
after:[PH,a,b,extra];cur=a@1;new=;adding=False;source=[a,b,extra]
"""),
        ("cancel", "source", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
collection:Add:-1>2:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:CurrentPosition:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
callback-end:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:IsAddingNew:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:CanRemove:[a,b,extra,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
collection:Remove:3>-1:[a,b,extra,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
property:Count:[a,b,extra,PH];cur=pending@3;new=;adding=False;source=[a,b,extra]
changing:[a,b,extra,PH];cur=pending@-1;new=;adding=False;source=[a,b,extra]
changed:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
property:CurrentItem:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
after:[a,b,extra,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra]
"""),
    ];

    /// <summary>Gets the native completion, callback, shaping and placeholder matrix.</summary>
    /// <returns>The cases and complete native callback observations.</returns>
    public static IEnumerable<(string Operation, string Callback, string Shape, NewItemPlaceholderPosition Placeholder, string Expected)> Cases() => NativeCases;

    /// <summary>Matches native completion callbacks, nested mutations, currency and transaction state.</summary>
    /// <param name="operation">The transaction completion operation.</param>
    /// <param name="callback">The mutation initiated by CurrentAddItem notification.</param>
    /// <param name="shape">The sort and group configuration.</param>
    /// <param name="placeholder">The placeholder location.</param>
    /// <param name="expected">The native callback observations.</param>
    /// <returns>The asynchronous native trace assertion.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task PendingCompletionReentrancyMatchesNative(string operation, string callback, string shape, NewItemPlaceholderPosition placeholder, string expected)
    {
        var scenario = new Scenario(callback, shape, placeholder);
        await Assert.That(scenario.Run(operation)).IsEqualTo(expected);
    }

    /// <summary>Owns one independently shaped source and observes a reentrant completion.</summary>
    private sealed class Scenario
    {
        /// <summary>The original pending occurrence's positioned source slot.</summary>
        private const int PendingSourceIndex = 2;

        /// <summary>The mutation to initiate from the end-transaction callback.</summary>
        private readonly string _callback;

        /// <summary>The source whose pending occurrence is replaced before completion.</summary>
        private readonly ObservableCollection<Row> _source = [new("a", "A"), new("b", "B")];

        /// <summary>The new pending item started by the reentrant callback.</summary>
        private readonly Row _fresh = new("fresh", "F");

        /// <summary>The observed shaped view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The complete ordered native callback snapshots.</summary>
        private readonly List<string> _trace = [];

        /// <summary>Whether the end-transaction callback has already initiated its mutation.</summary>
        private bool _callbackFired;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="callback">The mutation initiated by the completion notification.</param>
        /// <param name="shape">The sort and group configuration.</param>
        /// <param name="placeholder">The placeholder location.</param>
        public Scenario(string callback, string shape, NewItemPlaceholderPosition placeholder)
        {
            _callback = callback;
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
            if (_callbackFired || args.PropertyName != nameof(ListCollectionView.CurrentAddItem) || _view.IsAddingNew)
            {
                return;
            }

            _callbackFired = true;
            Record("callback-start");
            try
            {
                if (_callback == "new")
                {
                    _ = _view.AddNewItem(_fresh);
                }
                else
                {
                    _source.Add(new("extra", "E"));
                }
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
