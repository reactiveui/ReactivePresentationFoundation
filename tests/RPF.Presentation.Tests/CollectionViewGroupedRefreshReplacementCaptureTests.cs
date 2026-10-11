// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native replacement payload capture across grouped refresh removal callbacks.</summary>
public sealed class CollectionViewGroupedRefreshReplacementCaptureTests
{
    /// <summary>The remove callback or action selector.</summary>
    private const string RemoveAction = "remove";

    /// <summary>The replace callback or action selector.</summary>
    private const string ReplaceAction = "replace";

    /// <summary>The view-remove callback or action selector.</summary>
    private const string ViewRemoveStage = "view-remove";

    /// <summary>The root-remove callback or action selector.</summary>
    private const string RootRemoveStage = "root-remove";

    /// <summary>The group-reset callback or action selector.</summary>
    private const string GroupResetStage = "group-reset";

    /// <summary>Preserves the captured replacement through group-reset and nested replace.</summary>
    /// <returns>The asynchronous trace assertion.</returns>
    [Test]
    public async Task GroupResetReplace()
    {
        var actual = new Scenario(GroupResetStage, ReplaceAction).Run();
        const string expected = """
changing:False|3|False|A1,A2,B1|A:2/2[A1,A2];B:1/1[B1]|-1:A2:False:False|A1,B1,A2
root:Reset|0|True|||-1:A2:False:False|A1,B1,A2
root:Add|0|True||A:0/0[]|-1:A2:False:False|A1,B1,A2
group[A]:ItemCount:1/0|0|True||A:1/0[]|-1:A2:False:False|A1,B1,A2
group[A]:Add:1/1|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
replace-start|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
prop:CanAddNew|1|False|A1|A:1/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|1|False|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|0|True|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:Reset:0/0|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
mutate:group-reset:replace|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
prop:CanAddNew|0|True||A:0/0[]|-1:A2:False:False|E1,B1,A2
root:Add|0|True||A:0/0[];E:0/0[]|-1:A2:False:False|E1,B1,A2
group[E]:ItemCount:1/0|0|True||A:0/0[];E:1/0[]|-1:A2:False:False|E1,B1,A2
group[E]:Add:1/1|1|False|E1|A:0/0[];E:1/1[E1]|-1:A2:False:False|E1,B1,A2
view:Add:-1>0:E1:|1|False|E1|A:0/0[];E:1/1[E1]|-1::True:False|E1,B1,A2
prop:Count|1|False|E1|A:0/0[];E:1/1[E1]|-1::True:False|E1,B1,A2
prop:IsCurrentBeforeFirst|1|False|E1|A:0/0[];E:1/1[E1]|-1::True:False|E1,B1,A2
prop:CurrentItem|1|False|E1|A:0/0[];E:1/1[E1]|-1::True:False|E1,B1,A2
mutate-return|1|False|E1|A:0/0[];E:1/1[E1]|-1::True:False|E1,B1,A2
root:Remove|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
view:Remove:0>-1::A1|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:Count|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
root:Add|1|False|E1|E:1/1[E1];D:0/0[]|-1::True:False|E1,B1,A2
group[D]:ItemCount:1/0|1|False|E1|E:1/1[E1];D:1/0[]|-1::True:False|E1,B1,A2
group[D]:Add:1/1|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
view:Add:-1>1:D1:|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:Count|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:IsCurrentBeforeFirst|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:CurrentItem|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
replace-return|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
root:Add|2|False|E1,D1|E:1/1[E1];D:1/1[D1];B:0/0[]|-1::True:False|E1,B1,A2
group[B]:ItemCount:1/0|2|False|E1,D1|E:1/1[E1];D:1/1[D1];B:1/0[]|-1::True:False|E1,B1,A2
group[B]:Add:1/1|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1]|-1::True:False|E1,B1,A2
root:Add|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:0/0[]|-1::True:False|E1,B1,A2
group[A]:ItemCount:1/0|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/0[]|-1::True:False|E1,B1,A2
group[A]:Add:1/1|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|-1::True:False|E1,B1,A2
view:Reset:-1>-1::|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
prop:Count|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
changed|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
prop:CurrentPosition|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
after|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
""";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Preserves the captured replacement through group-reset and nested remove.</summary>
    /// <returns>The asynchronous trace assertion.</returns>
    [Test]
    public async Task GroupResetRemove()
    {
        var actual = new Scenario(GroupResetStage, RemoveAction).Run();
        const string expected = """
changing:False|3|False|A1,A2,B1|A:2/2[A1,A2];B:1/1[B1]|-1:A2:False:False|A1,B1,A2
root:Reset|0|True|||-1:A2:False:False|A1,B1,A2
root:Add|0|True||A:0/0[]|-1:A2:False:False|A1,B1,A2
group[A]:ItemCount:1/0|0|True||A:1/0[]|-1:A2:False:False|A1,B1,A2
group[A]:Add:1/1|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
replace-start|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
prop:CanAddNew|1|False|A1|A:1/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|1|False|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|0|True|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:Reset:0/0|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
mutate:group-reset:remove|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
mutate-return|0|True||A:0/0[]|-1:A2:False:False|B1,A2
root:Remove|0|True|||-1:A2:False:False|B1,A2
view:Remove:0>-1::A1|0|True|||-1:A2:False:False|B1,A2
prop:Count|0|True|||-1:A2:False:False|B1,A2
prop:IsEmpty|0|True|||-1:A2:False:False|B1,A2
root:Add|0|True||D:0/0[]|-1:A2:False:False|B1,A2
group[D]:ItemCount:1/0|0|True||D:1/0[]|-1:A2:False:False|B1,A2
group[D]:Add:1/1|1|False|D1|D:1/1[D1]|-1:A2:False:False|B1,A2
view:Add:-1>0:D1:|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:Count|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:IsEmpty|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:IsCurrentBeforeFirst|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:CurrentItem|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
replace-return|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
root:Add|1|False|D1|D:1/1[D1];A:0/0[]|-1::True:False|B1,A2
group[A]:ItemCount:1/0|1|False|D1|D:1/1[D1];A:1/0[]|-1::True:False|B1,A2
group[A]:Add:1/1|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
outer-error:ArgumentOutOfRangeException|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
after|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
""";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Preserves the captured replacement through root-remove and nested replace.</summary>
    /// <returns>The asynchronous trace assertion.</returns>
    [Test]
    public async Task RootRemoveReplace()
    {
        var actual = new Scenario(RootRemoveStage, ReplaceAction).Run();
        const string expected = """
changing:False|3|False|A1,A2,B1|A:2/2[A1,A2];B:1/1[B1]|-1:A2:False:False|A1,B1,A2
root:Reset|0|True|||-1:A2:False:False|A1,B1,A2
root:Add|0|True||A:0/0[]|-1:A2:False:False|A1,B1,A2
group[A]:ItemCount:1/0|0|True||A:1/0[]|-1:A2:False:False|A1,B1,A2
group[A]:Add:1/1|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
replace-start|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
prop:CanAddNew|1|False|A1|A:1/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|1|False|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|0|True|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:Reset:0/0|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
root:Remove|0|True|||-1:A2:False:False|D1,B1,A2
mutate:root-remove:replace|0|True|||-1:A2:False:False|D1,B1,A2
prop:CanAddNew|0|True|||-1:A2:False:False|E1,B1,A2
root:Add|0|True||E:0/0[]|-1:A2:False:False|E1,B1,A2
group[E]:ItemCount:1/0|0|True||E:1/0[]|-1:A2:False:False|E1,B1,A2
group[E]:Add:1/1|1|False|E1|E:1/1[E1]|-1:A2:False:False|E1,B1,A2
view:Add:-1>0:E1:|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:Count|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:IsCurrentBeforeFirst|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:CurrentItem|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
mutate-return|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
view:Remove:0>-1::A1|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:Count|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
root:Add|1|False|E1|E:1/1[E1];D:0/0[]|-1::True:False|E1,B1,A2
group[D]:ItemCount:1/0|1|False|E1|E:1/1[E1];D:1/0[]|-1::True:False|E1,B1,A2
group[D]:Add:1/1|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
view:Add:-1>1:D1:|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:Count|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:IsCurrentBeforeFirst|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:CurrentItem|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
replace-return|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
root:Add|2|False|E1,D1|E:1/1[E1];D:1/1[D1];B:0/0[]|-1::True:False|E1,B1,A2
group[B]:ItemCount:1/0|2|False|E1,D1|E:1/1[E1];D:1/1[D1];B:1/0[]|-1::True:False|E1,B1,A2
group[B]:Add:1/1|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1]|-1::True:False|E1,B1,A2
root:Add|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:0/0[]|-1::True:False|E1,B1,A2
group[A]:ItemCount:1/0|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/0[]|-1::True:False|E1,B1,A2
group[A]:Add:1/1|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|-1::True:False|E1,B1,A2
view:Reset:-1>-1::|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
prop:Count|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
changed|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
prop:CurrentPosition|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
after|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
""";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Preserves the captured replacement through root-remove and nested remove.</summary>
    /// <returns>The asynchronous trace assertion.</returns>
    [Test]
    public async Task RootRemoveRemove()
    {
        var actual = new Scenario(RootRemoveStage, RemoveAction).Run();
        const string expected = """
changing:False|3|False|A1,A2,B1|A:2/2[A1,A2];B:1/1[B1]|-1:A2:False:False|A1,B1,A2
root:Reset|0|True|||-1:A2:False:False|A1,B1,A2
root:Add|0|True||A:0/0[]|-1:A2:False:False|A1,B1,A2
group[A]:ItemCount:1/0|0|True||A:1/0[]|-1:A2:False:False|A1,B1,A2
group[A]:Add:1/1|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
replace-start|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
prop:CanAddNew|1|False|A1|A:1/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|1|False|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|0|True|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:Reset:0/0|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
root:Remove|0|True|||-1:A2:False:False|D1,B1,A2
mutate:root-remove:remove|0|True|||-1:A2:False:False|D1,B1,A2
mutate-return|0|True|||-1:A2:False:False|B1,A2
view:Remove:0>-1::A1|0|True|||-1:A2:False:False|B1,A2
prop:Count|0|True|||-1:A2:False:False|B1,A2
prop:IsEmpty|0|True|||-1:A2:False:False|B1,A2
root:Add|0|True||D:0/0[]|-1:A2:False:False|B1,A2
group[D]:ItemCount:1/0|0|True||D:1/0[]|-1:A2:False:False|B1,A2
group[D]:Add:1/1|1|False|D1|D:1/1[D1]|-1:A2:False:False|B1,A2
view:Add:-1>0:D1:|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:Count|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:IsEmpty|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:IsCurrentBeforeFirst|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:CurrentItem|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
replace-return|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
root:Add|1|False|D1|D:1/1[D1];A:0/0[]|-1::True:False|B1,A2
group[A]:ItemCount:1/0|1|False|D1|D:1/1[D1];A:1/0[]|-1::True:False|B1,A2
group[A]:Add:1/1|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
outer-error:ArgumentOutOfRangeException|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
after|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
""";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Preserves the captured replacement through view-remove and nested replace.</summary>
    /// <returns>The asynchronous trace assertion.</returns>
    [Test]
    public async Task ViewRemoveReplace()
    {
        var actual = new Scenario(ViewRemoveStage, ReplaceAction).Run();
        const string expected = """
changing:False|3|False|A1,A2,B1|A:2/2[A1,A2];B:1/1[B1]|-1:A2:False:False|A1,B1,A2
root:Reset|0|True|||-1:A2:False:False|A1,B1,A2
root:Add|0|True||A:0/0[]|-1:A2:False:False|A1,B1,A2
group[A]:ItemCount:1/0|0|True||A:1/0[]|-1:A2:False:False|A1,B1,A2
group[A]:Add:1/1|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
replace-start|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
prop:CanAddNew|1|False|A1|A:1/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|1|False|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|0|True|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:Reset:0/0|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
root:Remove|0|True|||-1:A2:False:False|D1,B1,A2
view:Remove:0>-1::A1|0|True|||-1:A2:False:False|D1,B1,A2
mutate:view-remove:replace|0|True|||-1:A2:False:False|D1,B1,A2
prop:CanAddNew|0|True|||-1:A2:False:False|E1,B1,A2
root:Add|0|True||E:0/0[]|-1:A2:False:False|E1,B1,A2
group[E]:ItemCount:1/0|0|True||E:1/0[]|-1:A2:False:False|E1,B1,A2
group[E]:Add:1/1|1|False|E1|E:1/1[E1]|-1:A2:False:False|E1,B1,A2
view:Add:-1>0:E1:|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:Count|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:IsCurrentBeforeFirst|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:CurrentItem|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
mutate-return|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
prop:Count|1|False|E1|E:1/1[E1]|-1::True:False|E1,B1,A2
root:Add|1|False|E1|E:1/1[E1];D:0/0[]|-1::True:False|E1,B1,A2
group[D]:ItemCount:1/0|1|False|E1|E:1/1[E1];D:1/0[]|-1::True:False|E1,B1,A2
group[D]:Add:1/1|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
view:Add:-1>1:D1:|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:Count|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:IsCurrentBeforeFirst|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
prop:CurrentItem|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
replace-return|2|False|E1,D1|E:1/1[E1];D:1/1[D1]|-1::True:False|E1,B1,A2
root:Add|2|False|E1,D1|E:1/1[E1];D:1/1[D1];B:0/0[]|-1::True:False|E1,B1,A2
group[B]:ItemCount:1/0|2|False|E1,D1|E:1/1[E1];D:1/1[D1];B:1/0[]|-1::True:False|E1,B1,A2
group[B]:Add:1/1|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1]|-1::True:False|E1,B1,A2
root:Add|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:0/0[]|-1::True:False|E1,B1,A2
group[A]:ItemCount:1/0|3|False|E1,D1,B1|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/0[]|-1::True:False|E1,B1,A2
group[A]:Add:1/1|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|-1::True:False|E1,B1,A2
view:Reset:-1>-1::|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
prop:Count|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
changed|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
prop:CurrentPosition|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
after|4|False|E1,D1,B1,A2|E:1/1[E1];D:1/1[D1];B:1/1[B1];A:1/1[A2]|3:A2:False:False|E1,B1,A2
""";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Preserves the captured replacement through view-remove and nested remove.</summary>
    /// <returns>The asynchronous trace assertion.</returns>
    [Test]
    public async Task ViewRemoveRemove()
    {
        var actual = new Scenario(ViewRemoveStage, RemoveAction).Run();
        const string expected = """
changing:False|3|False|A1,A2,B1|A:2/2[A1,A2];B:1/1[B1]|-1:A2:False:False|A1,B1,A2
root:Reset|0|True|||-1:A2:False:False|A1,B1,A2
root:Add|0|True||A:0/0[]|-1:A2:False:False|A1,B1,A2
group[A]:ItemCount:1/0|0|True||A:1/0[]|-1:A2:False:False|A1,B1,A2
group[A]:Add:1/1|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
replace-start|1|False|A1|A:1/1[A1]|-1:A2:False:False|A1,B1,A2
prop:CanAddNew|1|False|A1|A:1/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|1|False|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:ItemCount:0/1|0|True|A1|A:0/1[A1]|-1:A2:False:False|D1,B1,A2
group[A]:Reset:0/0|0|True||A:0/0[]|-1:A2:False:False|D1,B1,A2
root:Remove|0|True|||-1:A2:False:False|D1,B1,A2
view:Remove:0>-1::A1|0|True|||-1:A2:False:False|D1,B1,A2
mutate:view-remove:remove|0|True|||-1:A2:False:False|D1,B1,A2
mutate-return|0|True|||-1:A2:False:False|B1,A2
prop:Count|0|True|||-1:A2:False:False|B1,A2
prop:IsEmpty|0|True|||-1:A2:False:False|B1,A2
root:Add|0|True||D:0/0[]|-1:A2:False:False|B1,A2
group[D]:ItemCount:1/0|0|True||D:1/0[]|-1:A2:False:False|B1,A2
group[D]:Add:1/1|1|False|D1|D:1/1[D1]|-1:A2:False:False|B1,A2
view:Add:-1>0:D1:|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:Count|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:IsEmpty|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:IsCurrentBeforeFirst|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
prop:CurrentItem|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
replace-return|1|False|D1|D:1/1[D1]|-1::True:False|B1,A2
root:Add|1|False|D1|D:1/1[D1];A:0/0[]|-1::True:False|B1,A2
group[A]:ItemCount:1/0|1|False|D1|D:1/1[D1];A:1/0[]|-1::True:False|B1,A2
group[A]:Add:1/1|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
outer-error:ArgumentOutOfRangeException|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
after|2|False|D1,A2|D:1/1[D1];A:1/1[A2]|-1::True:False|B1,A2
""";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Owns one independent source and records every subscribed callback state.</summary>
    private sealed class Scenario
    {
        /// <summary>The callback selected for nested source mutation.</summary>
        private readonly string _phase;

        /// <summary>The nested mutation selected for this scenario.</summary>
        private readonly string _action;

        /// <summary>The unshaped mutable source.</summary>
        private readonly ObservableCollection<Item> _source = [new("A1", "A"), new("B1", "B"), new("A2", "A")];

        /// <summary>The view whose initial refresh is interrupted.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The captured callback snapshots.</summary>
        private readonly List<string> _trace = [];

        /// <summary>Whether the outer source replacement has begun.</summary>
        private bool _replacementStarted;

        /// <summary>Whether the one nested source mutation has begun.</summary>
        private bool _nestedMutationStarted;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="phase">The callback selected for nested mutation.</param>
        /// <param name="action">The nested source mutation.</param>
        public Scenario(string phase, string action)
        {
            _phase = phase;
            _action = action;
            _view = new(_source);
            _view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Key)));
            _ = _view.MoveCurrentToPosition(1);
            ((INotifyCollectionChanged)_view.Groups!).CollectionChanged += OnRootChanged;
            ((INotifyCollectionChanged)_view).CollectionChanged += OnViewChanged;
            _view.CurrentChanging += (_, args) => Record($"changing:{args.IsCancelable}");
            _view.CurrentChanged += (_, _) => Record("changed");
            ((INotifyPropertyChanged)_view).PropertyChanged += (_, args) => Record($"prop:{args.PropertyName}");
        }

        /// <summary>Executes the interrupted refresh and returns its complete native trace.</summary>
        /// <returns>The callback snapshots, including swallowed and outer failures.</returns>
        public string Run()
        {
            try
            {
                _view.Refresh();
            }
            catch (Exception exception)
            {
                Record($"outer-error:{exception.GetType().Name}");
            }

            Record("after");
            return string.Join('\n', _trace);
        }

        /// <summary>Formats one native collection notification payload.</summary>
        /// <param name="items">The affected native payload.</param>
        /// <returns>The readable payload.</returns>
        private static string Payload(IList? items)
        {
            if (items is null)
            {
                return string.Empty;
            }

            var payload = new List<object>();
            foreach (var item in items)
            {
                payload.Add(item);
            }

            return string.Join(',', payload);
        }

        /// <summary>Observes root changes and attaches observers before initial leaf admission.</summary>
        /// <param name="sender">The root collection.</param>
        /// <param name="args">The root notification.</param>
        private void OnRootChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            Record($"root:{args.Action}");
            if (args.NewItems is not null)
            {
                foreach (var item in args.NewItems)
                {
                    if (item is CollectionViewGroup group)
                    {
                        Watch(group);
                    }
                }
            }

            if (args.Action != NotifyCollectionChangedAction.Remove)
            {
                return;
            }

            Mutate(RootRemoveStage);
        }

        /// <summary>Records each view notification and optionally mutates during removal.</summary>
        /// <param name="sender">The observed view.</param>
        /// <param name="args">The view notification.</param>
        private void OnViewChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            Record($"view:{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}:{Payload(args.NewItems)}:{Payload(args.OldItems)}");
            if (args.Action != NotifyCollectionChangedAction.Remove)
            {
                return;
            }

            Mutate(ViewRemoveStage);
        }

        /// <summary>Observes newly attached group counters and item notifications.</summary>
        /// <param name="group">The new group.</param>
        private void Watch(CollectionViewGroup group)
        {
            ((INotifyPropertyChanged)group).PropertyChanged += (_, args) =>
                Record($"group[{group.Name}]:{args.PropertyName}:{group.ItemCount}/{group.Items.Count}");
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, args) => OnGroupItemsChanged(group, args);
        }

        /// <summary>Starts source replacement only after the first A leaf has been published.</summary>
        /// <param name="group">The notifying group.</param>
        /// <param name="args">Its item collection notification.</param>
        private void OnGroupItemsChanged(CollectionViewGroup group, NotifyCollectionChangedEventArgs args)
        {
            Record($"group[{group.Name}]:{args.Action}:{group.ItemCount}/{group.Items.Count}");
            if (args.Action == NotifyCollectionChangedAction.Reset)
            {
                Mutate(GroupResetStage);
            }

            if (_replacementStarted || args.Action != NotifyCollectionChangedAction.Add || !Equals(group.Name, "A"))
            {
                return;
            }

            _replacementStarted = true;
            Record("replace-start");
            try
            {
                _source[0] = new("D1", "D");
                Record("replace-return");
            }
            catch (Exception exception)
            {
                Record($"replace-error:{exception.GetType().Name}");
            }
        }

        /// <summary>Changes the source slot after the enclosing replacement has captured D1.</summary>
        /// <param name="phase">The current callback stage.</param>
        private void Mutate(string phase)
        {
            if (!_replacementStarted || _nestedMutationStarted || !string.Equals(phase, _phase, StringComparison.Ordinal))
            {
                return;
            }

            _nestedMutationStarted = true;
            Record($"mutate:{phase}:{_action}");
            try
            {
                if (_action == ReplaceAction)
                {
                    _source[0] = new("E1", "E");
                }
                else
                {
                    _source.RemoveAt(0);
                }

                Record("mutate-return");
            }
            catch (Exception exception)
            {
                Record($"mutate-error:{exception.GetType().Name}");
            }
        }

        /// <summary>Records independent counts, flat enumeration, group contents, currency and source.</summary>
        /// <param name="name">The current callback name.</param>
        private void Record(string name)
        {
            var groups = new List<string>();
            foreach (var item in _view.Groups!)
            {
                groups.Add(item is CollectionViewGroup group
                    ? $"{group.Name}:{group.ItemCount}/{group.Items.Count}[{string.Join(',', group.Items)}]"
                    : $"RAW:{item}");
            }

            var flat = new List<object>();
            foreach (var item in _view)
            {
                flat.Add(item);
            }

            var currency = $"{_view.CurrentPosition}:{_view.CurrentItem}:{_view.IsCurrentBeforeFirst}:{_view.IsCurrentAfterLast}";
            _trace.Add($"{name}|{_view.Count}|{_view.IsEmpty}|{string.Join(',', flat)}|{string.Join(';', groups)}|{currency}|{string.Join(',', _source)}");
        }
    }

    /// <summary>Provides stable display and grouping payloads.</summary>
    /// <param name="Name">The display payload.</param>
    /// <param name="Key">The grouping payload.</param>
    private sealed record Item(string Name, string Key)
    {
        /// <summary>Returns the stable display payload.</summary>
        /// <returns>The display payload.</returns>
        public override string ToString() => Name;
    }
}
