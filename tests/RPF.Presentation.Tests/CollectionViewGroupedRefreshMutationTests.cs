// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native callback-visible grouped refresh stages and accepted reentrancy.</summary>
public sealed class CollectionViewGroupedRefreshMutationTests
{
    /// <summary>Checks the native reset-remove callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshResetRemove()
    {
        var scenario = new Scenario("reset-remove");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
mutation-return|0:::-1:A2:False:False:True:B1,A2
root:Add|0::B:0/0[]:-1:A2:False:False:True:B1,A2
new[B]:count|0::B:1/0[]:-1:A2:False:False:True:B1,A2
new[B]:Add|1:B1:B:1/1[B1]:-1:A2:False:False:False:B1,A2
root:Add|1:B1:B:1/1[B1];A:0/0[]:-1:A2:False:False:False:B1,A2
new[A]:count|1:B1:B:1/1[B1];A:1/0[]:-1:A2:False:False:False:B1,A2
new[A]:Add|2:B1,A2:B:1/1[B1];A:1/1[A2]:-1:A2:False:False:False:B1,A2
view:Reset|2:B1,A2:B:1/1[B1];A:1/1[A2]:1:A2:False:False:False:B1,A2
prop:Count|2:B1,A2:B:1/1[B1];A:1/1[A2]:1:A2:False:False:False:B1,A2
changed|2:B1,A2:B:1/1[B1];A:1/1[A2]:1:A2:False:False:False:B1,A2
after|2:B1,A2:B:1/1[B1];A:1/1[A2]:1:A2:False:False:False:B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native reset-replace callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshResetReplace()
    {
        var scenario = new Scenario("reset-replace");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
prop:CanAddNew|0:::-1:A2:False:False:True:D1,B1,A2
root:Add|1:D1:RAW:D1:-1:A2:False:False:False:D1,B1,A2
view:Add|1:D1:RAW:D1:-1::True:False:False:D1,B1,A2
prop:Count|1:D1:RAW:D1:-1::True:False:False:D1,B1,A2
prop:IsCurrentBeforeFirst|1:D1:RAW:D1:-1::True:False:False:D1,B1,A2
prop:CurrentItem|1:D1:RAW:D1:-1::True:False:False:D1,B1,A2
mutation-return|1:D1:RAW:D1:-1::True:False:False:D1,B1,A2
root:Add|1:D1:RAW:D1;D:0/0[]:-1::True:False:False:D1,B1,A2
new[D]:count|1:D1:RAW:D1;D:1/0[]:-1::True:False:False:D1,B1,A2
new[D]:Add|2:D1,D1:RAW:D1;D:1/1[D1]:-1::True:False:False:D1,B1,A2
root:Add|2:D1,D1:RAW:D1;D:1/1[D1];B:0/0[]:-1::True:False:False:D1,B1,A2
new[B]:count|2:D1,D1:RAW:D1;D:1/1[D1];B:1/0[]:-1::True:False:False:D1,B1,A2
new[B]:Add|3:D1,D1,B1:RAW:D1;D:1/1[D1];B:1/1[B1]:-1::True:False:False:D1,B1,A2
root:Add|3:D1,D1,B1:RAW:D1;D:1/1[D1];B:1/1[B1];A:0/0[]:-1::True:False:False:D1,B1,A2
new[A]:count|3:D1,D1,B1:RAW:D1;D:1/1[D1];B:1/1[B1];A:1/0[]:-1::True:False:False:D1,B1,A2
new[A]:Add|4:D1,D1,B1,A2:RAW:D1;D:1/1[D1];B:1/1[B1];A:1/1[A2]:-1::True:False:False:D1,B1,A2
view:Reset|4:D1,D1,B1,A2:RAW:D1;D:1/1[D1];B:1/1[B1];A:1/1[A2]:3:A2:False:False:False:D1,B1,A2
prop:Count|4:D1,D1,B1,A2:RAW:D1;D:1/1[D1];B:1/1[B1];A:1/1[A2]:3:A2:False:False:False:D1,B1,A2
changed|4:D1,D1,B1,A2:RAW:D1;D:1/1[D1];B:1/1[B1];A:1/1[A2]:3:A2:False:False:False:D1,B1,A2
prop:CurrentPosition|4:D1,D1,B1,A2:RAW:D1;D:1/1[D1];B:1/1[B1];A:1/1[A2]:3:A2:False:False:False:D1,B1,A2
after|4:D1,D1,B1,A2:RAW:D1;D:1/1[D1];B:1/1[B1];A:1/1[A2]:3:A2:False:False:False:D1,B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native reset-move callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshResetMove()
    {
        var scenario = new Scenario("reset-move");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
mutation-return|0:::-1:A2:False:False:True:B1,A2,A1
root:Add|0::B:0/0[]:-1:A2:False:False:True:B1,A2,A1
new[B]:count|0::B:1/0[]:-1:A2:False:False:True:B1,A2,A1
new[B]:Add|1:B1:B:1/1[B1]:-1:A2:False:False:False:B1,A2,A1
root:Add|1:B1:B:1/1[B1];A:0/0[]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|1:B1:B:1/1[B1];A:1/0[]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|2:B1,A2:B:1/1[B1];A:1/1[A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|2:B1,A2:B:1/1[B1];A:2/1[A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:-1:A2:False:False:False:B1,A2,A1
view:Reset|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
prop:Count|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
changed|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
after|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native reset-clear callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshResetClear()
    {
        var scenario = new Scenario("reset-clear");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
prop:CanAddNew|0:::-1:A2:False:False:True:
changing:False|0:::-1:A2:False:False:True:
root:Reset|0:::-1:A2:False:False:True:
view:Reset|0:::-1::True:True:True:
prop:Count|0:::-1::True:True:True:
prop:IsEmpty|0:::-1::True:True:True:
changed|0:::-1::True:True:True:
prop:IsCurrentAfterLast|0:::-1::True:True:True:
prop:IsCurrentBeforeFirst|0:::-1::True:True:True:
prop:CurrentItem|0:::-1::True:True:True:
mutation-return|0:::-1::True:True:True:
view:Reset|0:::-1::True:True:True:
prop:Count|0:::-1::True:True:True:
changed|0:::-1::True:True:True:
prop:IsCurrentAfterLast|0:::-1::True:True:True:
prop:IsCurrentBeforeFirst|0:::-1::True:True:True:
prop:CurrentPosition|0:::-1::True:True:True:
prop:CurrentItem|0:::-1::True:True:True:
after|0:::-1::True:True:True:
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native add-remove callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshAddRemove()
    {
        var scenario = new Scenario("add-remove");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
mutation-return|0::A:0/0[]:-1:A2:False:False:True:B1,A2
new[A]:count|0::A:1/0[]:-1:A2:False:False:True:B1,A2
new[A]:Add|1:A1:A:1/1[A1]:-1:A2:False:False:False:B1,A2
new[A]:count|1:A1:A:2/1[A1]:-1:A2:False:False:False:B1,A2
new[A]:Add|2:A1,A2:A:2/2[A1,A2]:-1:A2:False:False:False:B1,A2
ERROR:ArgumentOutOfRangeException
after|2:A1,A2:A:2/2[A1,A2]:-1:A2:False:False:False:B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native add-replace callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshAddReplace()
    {
        var scenario = new Scenario("add-replace");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
prop:CanAddNew|0::A:0/0[]:-1:A2:False:False:True:D1,B1,A2
root:Add|0::A:0/0[];D:0/0[]:-1:A2:False:False:True:D1,B1,A2
new[D]:count|0::A:0/0[];D:1/0[]:-1:A2:False:False:True:D1,B1,A2
new[D]:Add|1:D1:A:0/0[];D:1/1[D1]:-1:A2:False:False:False:D1,B1,A2
view:Add|1:D1:A:0/0[];D:1/1[D1]:-1::True:False:False:D1,B1,A2
prop:Count|1:D1:A:0/0[];D:1/1[D1]:-1::True:False:False:D1,B1,A2
prop:IsCurrentBeforeFirst|1:D1:A:0/0[];D:1/1[D1]:-1::True:False:False:D1,B1,A2
prop:CurrentItem|1:D1:A:0/0[];D:1/1[D1]:-1::True:False:False:D1,B1,A2
mutation-return|1:D1:A:0/0[];D:1/1[D1]:-1::True:False:False:D1,B1,A2
new[A]:count|1:D1:A:1/0[];D:1/1[D1]:-1::True:False:False:D1,B1,A2
new[A]:Add|2:A1,D1:A:1/1[A1];D:1/1[D1]:-1::True:False:False:D1,B1,A2
root:Add|2:A1,D1:A:1/1[A1];D:1/1[D1];B:0/0[]:-1::True:False:False:D1,B1,A2
new[B]:count|2:A1,D1:A:1/1[A1];D:1/1[D1];B:1/0[]:-1::True:False:False:D1,B1,A2
new[B]:Add|3:A1,D1,B1:A:1/1[A1];D:1/1[D1];B:1/1[B1]:-1::True:False:False:D1,B1,A2
new[A]:count|3:A1,D1,B1:A:2/1[A1];D:1/1[D1];B:1/1[B1]:-1::True:False:False:D1,B1,A2
new[A]:Add|4:A1,A2,D1,B1:A:2/2[A1,A2];D:1/1[D1];B:1/1[B1]:-1::True:False:False:D1,B1,A2
view:Reset|4:A1,A2,D1,B1:A:2/2[A1,A2];D:1/1[D1];B:1/1[B1]:1:A2:False:False:False:D1,B1,A2
prop:Count|4:A1,A2,D1,B1:A:2/2[A1,A2];D:1/1[D1];B:1/1[B1]:1:A2:False:False:False:D1,B1,A2
changed|4:A1,A2,D1,B1:A:2/2[A1,A2];D:1/1[D1];B:1/1[B1]:1:A2:False:False:False:D1,B1,A2
after|4:A1,A2,D1,B1:A:2/2[A1,A2];D:1/1[D1];B:1/1[B1]:1:A2:False:False:False:D1,B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native add-move callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshAddMove()
    {
        var scenario = new Scenario("add-move");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
mutation-return|0::A:0/0[]:-1:A2:False:False:True:B1,A2,A1
new[A]:count|0::A:1/0[]:-1:A2:False:False:True:B1,A2,A1
new[A]:Add|1:A1:A:1/1[A1]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|1:A1:A:2/1[A1]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|2:A1,A2:A:2/2[A1,A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|2:A1,A2:A:3/2[A1,A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|3:A1,A2,A1:A:3/3[A1,A2,A1]:-1:A2:False:False:False:B1,A2,A1
view:Reset|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
prop:Count|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
changed|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
after|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native add-clear callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshAddClear()
    {
        var scenario = new Scenario("add-clear");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
prop:CanAddNew|0::A:0/0[]:-1:A2:False:False:True:
changing:False|0::A:0/0[]:-1:A2:False:False:True:
new[A]:count|0::A:0/0[]:-1:A2:False:False:True:
new[A]:Reset|0::A:0/0[]:-1:A2:False:False:True:
root:Reset|0:::-1:A2:False:False:True:
view:Reset|0:::-1::True:True:True:
prop:Count|0:::-1::True:True:True:
prop:IsEmpty|0:::-1::True:True:True:
changed|0:::-1::True:True:True:
prop:IsCurrentAfterLast|0:::-1::True:True:True:
prop:IsCurrentBeforeFirst|0:::-1::True:True:True:
prop:CurrentItem|0:::-1::True:True:True:
mutation-return|0:::-1::True:True:True:
new[A]:count|0:::-1::True:True:True:
new[A]:Add|1:::-1::True:True:False:
ERROR:ArgumentOutOfRangeException
after|1:::-1::True:True:False:
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native oldcount-remove callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshOldcountRemove()
    {
        var scenario = new Scenario("oldcount-remove");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:-1/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:B1,A2
old[A]:Remove|-1:A2,B1:A:-1/1[A2];B:1/1[B1]:-1:A2:False:False:False:B1,A2
view:Remove|-1:A2,B1:A:-1/1[A2];B:1/1[B1]:-1:A2:False:False:False:B1,A2
prop:Count|-1:A2,B1:A:-1/1[A2];B:1/1[B1]:-1:A2:False:False:False:B1,A2
mutation-return|-1:A2,B1:A:-1/1[A2];B:1/1[B1]:-1:A2:False:False:False:B1,A2
old[A]:Reset|-1:B1:A:-1/0[];B:1/1[B1]:-1:A2:False:False:False:B1,A2
old[B]:count|-1:B1:A:-1/0[];B:0/1[B1]:-1:A2:False:False:False:B1,A2
old[B]:Reset|-1::A:-1/0[];B:0/0[]:-1:A2:False:False:False:B1,A2
root:Reset|-1:::-1:A2:False:False:False:B1,A2
root:Add|-1::B:0/0[]:-1:A2:False:False:False:B1,A2
new[B]:count|-1::B:1/0[]:-1:A2:False:False:False:B1,A2
ERROR:NullReferenceException
after|0::B:1/0[]:-1:A2:False:False:True:B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native oldcount-replace callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshOldcountReplace()
    {
        var scenario = new Scenario("oldcount-replace");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
prop:CanAddNew|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:D1,B1,A2
old[A]:count|0:A1,A2,B1:A:-1/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:D1,B1,A2
old[A]:Remove|-1:A2,B1:A:-1/1[A2];B:1/1[B1]:-1:A2:False:False:False:D1,B1,A2
view:Remove|-1:A2,B1:A:-1/1[A2];B:1/1[B1]:-1:A2:False:False:False:D1,B1,A2
prop:Count|-1:A2,B1:A:-1/1[A2];B:1/1[B1]:-1:A2:False:False:False:D1,B1,A2
MUTATION-ERROR:NullReferenceException
old[A]:Reset|0:B1:A:-1/0[];B:1/1[B1]:-1:A2:False:False:True:D1,B1,A2
old[B]:count|0:B1:A:-1/0[];B:0/1[B1]:-1:A2:False:False:True:D1,B1,A2
old[B]:Reset|0::A:-1/0[];B:0/0[]:-1:A2:False:False:True:D1,B1,A2
root:Reset|0:::-1:A2:False:False:True:D1,B1,A2
root:Add|0::D:0/0[]:-1:A2:False:False:True:D1,B1,A2
new[D]:count|0::D:1/0[]:-1:A2:False:False:True:D1,B1,A2
new[D]:Add|1:D1:D:1/1[D1]:-1:A2:False:False:False:D1,B1,A2
root:Add|1:D1:D:1/1[D1];B:0/0[]:-1:A2:False:False:False:D1,B1,A2
new[B]:count|1:D1:D:1/1[D1];B:1/0[]:-1:A2:False:False:False:D1,B1,A2
new[B]:Add|2:D1,B1:D:1/1[D1];B:1/1[B1]:-1:A2:False:False:False:D1,B1,A2
root:Add|2:D1,B1:D:1/1[D1];B:1/1[B1];A:0/0[]:-1:A2:False:False:False:D1,B1,A2
new[A]:count|2:D1,B1:D:1/1[D1];B:1/1[B1];A:1/0[]:-1:A2:False:False:False:D1,B1,A2
new[A]:Add|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:-1:A2:False:False:False:D1,B1,A2
view:Reset|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
prop:Count|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
changed|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
prop:CurrentPosition|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
after|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native oldcount-move callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshOldcountMove()
    {
        var scenario = new Scenario("oldcount-move");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
mutation-return|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:B1,A2,A1
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:B1,A2,A1
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:B1,A2,A1
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:B1,A2,A1
root:Reset|0:::-1:A2:False:False:True:B1,A2,A1
root:Add|0::B:0/0[]:-1:A2:False:False:True:B1,A2,A1
new[B]:count|0::B:1/0[]:-1:A2:False:False:True:B1,A2,A1
new[B]:Add|1:B1:B:1/1[B1]:-1:A2:False:False:False:B1,A2,A1
root:Add|1:B1:B:1/1[B1];A:0/0[]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|1:B1:B:1/1[B1];A:1/0[]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|2:B1,A2:B:1/1[B1];A:1/1[A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|2:B1,A2:B:1/1[B1];A:2/1[A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:-1:A2:False:False:False:B1,A2,A1
view:Reset|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
prop:Count|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
changed|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
after|3:B1,A2,A1:B:1/1[B1];A:2/2[A2,A1]:1:A2:False:False:False:B1,A2,A1
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native oldcount-clear callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshOldcountClear()
    {
        var scenario = new Scenario("oldcount-clear");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
prop:CanAddNew|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:
changing:False|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:
root:Reset|0:::-1:A2:False:False:True:
view:Reset|0:::-1::True:True:True:
prop:Count|0:::-1::True:True:True:
prop:IsEmpty|0:::-1::True:True:True:
changed|0:::-1::True:True:True:
prop:IsCurrentAfterLast|0:::-1::True:True:True:
prop:IsCurrentBeforeFirst|0:::-1::True:True:True:
prop:CurrentItem|0:::-1::True:True:True:
mutation-return|0:::-1::True:True:True:
old[A]:Reset|0:::-1::True:True:True:
ERROR:ArgumentOutOfRangeException
after|0:::-1::True:True:True:
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native newitems-remove callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshNewitemsRemove()
    {
        var scenario = new Scenario("newitems-remove");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:count|0::A:1/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:Add|1:A1:A:1/1[A1]:-1:A2:False:False:False:A1,B1,A2
new[A]:count|1:A1:A:0/1[A1]:-1:A2:False:False:False:B1,A2
new[A]:count|0:A1:A:0/1[A1]:-1:A2:False:False:True:B1,A2
new[A]:Reset|0::A:0/0[]:-1:A2:False:False:True:B1,A2
root:Remove|0:::-1:A2:False:False:True:B1,A2
view:Remove|0:::-1:A2:False:False:True:B1,A2
prop:Count|0:::-1:A2:False:False:True:B1,A2
prop:IsEmpty|0:::-1:A2:False:False:True:B1,A2
mutation-return|0:::-1:A2:False:False:True:B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:B1,A2
new[A]:count|0::A:1/0[]:-1:A2:False:False:True:B1,A2
new[A]:Add|1:A2:A:1/1[A2]:-1:A2:False:False:False:B1,A2
ERROR:ArgumentOutOfRangeException
after|1:A2:A:1/1[A2]:-1:A2:False:False:False:B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native newitems-replace callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshNewitemsReplace()
    {
        var scenario = new Scenario("newitems-replace");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:count|0::A:1/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:Add|1:A1:A:1/1[A1]:-1:A2:False:False:False:A1,B1,A2
prop:CanAddNew|1:A1:A:1/1[A1]:-1:A2:False:False:False:D1,B1,A2
new[A]:count|1:A1:A:0/1[A1]:-1:A2:False:False:False:D1,B1,A2
new[A]:count|0:A1:A:0/1[A1]:-1:A2:False:False:True:D1,B1,A2
new[A]:Reset|0::A:0/0[]:-1:A2:False:False:True:D1,B1,A2
root:Remove|0:::-1:A2:False:False:True:D1,B1,A2
view:Remove|0:::-1:A2:False:False:True:D1,B1,A2
prop:Count|0:::-1:A2:False:False:True:D1,B1,A2
prop:IsEmpty|0:::-1:A2:False:False:True:D1,B1,A2
root:Add|0::D:0/0[]:-1:A2:False:False:True:D1,B1,A2
new[D]:count|0::D:1/0[]:-1:A2:False:False:True:D1,B1,A2
new[D]:Add|1:D1:D:1/1[D1]:-1:A2:False:False:False:D1,B1,A2
view:Add|1:D1:D:1/1[D1]:-1::True:False:False:D1,B1,A2
prop:Count|1:D1:D:1/1[D1]:-1::True:False:False:D1,B1,A2
prop:IsEmpty|1:D1:D:1/1[D1]:-1::True:False:False:D1,B1,A2
prop:IsCurrentBeforeFirst|1:D1:D:1/1[D1]:-1::True:False:False:D1,B1,A2
prop:CurrentItem|1:D1:D:1/1[D1]:-1::True:False:False:D1,B1,A2
mutation-return|1:D1:D:1/1[D1]:-1::True:False:False:D1,B1,A2
root:Add|1:D1:D:1/1[D1];B:0/0[]:-1::True:False:False:D1,B1,A2
new[B]:count|1:D1:D:1/1[D1];B:1/0[]:-1::True:False:False:D1,B1,A2
new[B]:Add|2:D1,B1:D:1/1[D1];B:1/1[B1]:-1::True:False:False:D1,B1,A2
root:Add|2:D1,B1:D:1/1[D1];B:1/1[B1];A:0/0[]:-1::True:False:False:D1,B1,A2
new[A]:count|2:D1,B1:D:1/1[D1];B:1/1[B1];A:1/0[]:-1::True:False:False:D1,B1,A2
new[A]:Add|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:-1::True:False:False:D1,B1,A2
view:Reset|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
prop:Count|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
changed|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
prop:CurrentPosition|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
after|3:D1,B1,A2:D:1/1[D1];B:1/1[B1];A:1/1[A2]:2:A2:False:False:False:D1,B1,A2
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native newitems-move callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshNewitemsMove()
    {
        var scenario = new Scenario("newitems-move");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:count|0::A:1/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:Add|1:A1:A:1/1[A1]:-1:A2:False:False:False:A1,B1,A2
mutation-return|1:A1:A:1/1[A1]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|1:A1:A:2/1[A1]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|2:A1,A2:A:2/2[A1,A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:count|2:A1,A2:A:3/2[A1,A2]:-1:A2:False:False:False:B1,A2,A1
new[A]:Add|3:A1,A2,A1:A:3/3[A1,A2,A1]:-1:A2:False:False:False:B1,A2,A1
view:Reset|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
prop:Count|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
changed|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
after|3:A1,A2,A1:A:3/3[A1,A2,A1]:1:A2:False:False:False:B1,A2,A1
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Checks the native newitems-clear callback trace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshNewitemsClear()
    {
        var scenario = new Scenario("newitems-clear");
        try
        {
            scenario.View.Refresh();
        }
        catch (Exception exception)
        {
            scenario.Trace.Add($"ERROR:{exception.GetType().Name}");
        }

        scenario.Trace.Add($"after|{scenario.Snapshot()}");
        const string expected = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False:False:A1,B1,A2
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False:True:A1,B1,A2
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False:True:A1,B1,A2
root:Reset|0:::-1:A2:False:False:True:A1,B1,A2
root:Add|0::A:0/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:count|0::A:1/0[]:-1:A2:False:False:True:A1,B1,A2
new[A]:Add|1:A1:A:1/1[A1]:-1:A2:False:False:False:A1,B1,A2
prop:CanAddNew|1:A1:A:1/1[A1]:-1:A2:False:False:False:
changing:False|1:A1:A:1/1[A1]:-1:A2:False:False:False:
new[A]:count|0:A1:A:0/1[A1]:-1:A2:False:False:True:
new[A]:Reset|0::A:0/0[]:-1:A2:False:False:True:
root:Reset|0:::-1:A2:False:False:True:
view:Reset|0:::-1::True:True:True:
prop:Count|0:::-1::True:True:True:
prop:IsEmpty|0:::-1::True:True:True:
changed|0:::-1::True:True:True:
prop:IsCurrentAfterLast|0:::-1::True:True:True:
prop:IsCurrentBeforeFirst|0:::-1::True:True:True:
prop:CurrentItem|0:::-1::True:True:True:
mutation-return|0:::-1::True:True:True:
ERROR:ArgumentOutOfRangeException
after|0:::-1::True:True:True:
""";
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(expected);
    }

    /// <summary>Owns an independent grouped view and records callback snapshots.</summary>
    private sealed class Scenario
    {
        /// <summary>The callback mutation mode.</summary>
        private readonly string _mode;

        /// <summary>The mutable source.</summary>
        private readonly ObservableCollection<Item> _source = [new("A1", "A"), new("B1", "B"), new("A2", "A")];

        /// <summary>Whether the one-shot mutation is still pending.</summary>
        private bool _armed = true;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="mode">The callback mutation mode.</param>
        public Scenario(string mode)
        {
            _mode = mode;
            View = new(_source);
            View.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Key)));
            _ = View.MoveCurrentToPosition(1);
            foreach (var item in View.Groups!)
            {
                Watch((CollectionViewGroup)item, "old");
            }

            ((INotifyCollectionChanged)View.Groups!).CollectionChanged += (_, args) =>
            {
                Record($"root:{args.Action}");
                if (args.NewItems is not null)
                {
                    foreach (var item in args.NewItems)
                    {
                        if (item is CollectionViewGroup group)
                        {
                            Watch(group, "new");
                        }
                    }
                }

                Mutate(args.Action == NotifyCollectionChangedAction.Reset ? "reset" : "add");
            };
            ((INotifyCollectionChanged)View).CollectionChanged += (_, args) => Record($"view:{args.Action}");
            View.CurrentChanging += (_, args) => Record($"changing:{args.IsCancelable}");
            View.CurrentChanged += (_, _) => Record("changed");
            ((INotifyPropertyChanged)View).PropertyChanged += (_, args) => Record($"prop:{args.PropertyName}");
        }

        /// <summary>Gets the observed view.</summary>
        public ListCollectionView View { get; }

        /// <summary>Gets the ordered callback snapshots.</summary>
        public List<string> Trace { get; } = [];

        /// <summary>Gets the state immediately after the one-shot mutation.</summary>
        public string? MutationState { get; private set; }

        /// <summary>Captures count, enumeration, tree, and currency independently.</summary>
        /// <returns>The native callback snapshot.</returns>
        public string Snapshot()
        {
            var groups = new List<string>();
            foreach (var item in View.Groups!)
            {
                groups.Add(item is CollectionViewGroup group
                    ? $"{group.Name}:{group.ItemCount}/{group.Items.Count}[{string.Join(',', group.Items)}]"
                    : $"RAW:{item}");
            }

            var items = new List<object>();
            foreach (var item in View)
            {
                items.Add(item);
            }

            return $"{View.Count}:{string.Join(',', items)}:{string.Join(';', groups)}:{View.CurrentPosition}:{View.CurrentItem}:{View.IsCurrentBeforeFirst}:{View.IsCurrentAfterLast}"
                + $":{View.IsEmpty}:{string.Join(',', _source)}";
        }

        /// <summary>Subscribes to the independently published group counters and item collections.</summary>
        /// <param name="group">The group to observe.</param>
        /// <param name="age">Whether the group predates refresh.</param>
        private void Watch(CollectionViewGroup group, string age)
        {
            ((INotifyPropertyChanged)group).PropertyChanged += (_, args) =>
            {
                if (args.PropertyName != nameof(CollectionViewGroup.ItemCount))
                {
                    return;
                }

                Record($"{age}[{group.Name}]:count");
                Mutate($"{age}count");
            };
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, args) =>
            {
                Record($"{age}[{group.Name}]:{args.Action}");
                Mutate($"{age}items");
            };
        }

        /// <summary>Runs the selected mutation once inside the selected callback.</summary>
        /// <param name="stage">The callback currently running.</param>
        private void Mutate(string stage)
        {
            if (!_armed || !_mode.StartsWith($"{stage}-", StringComparison.Ordinal))
            {
                return;
            }

            _armed = false;
            try
            {
                if (_mode.EndsWith("-remove", StringComparison.Ordinal))
                {
                    _source.RemoveAt(0);
                }
                else if (_mode.EndsWith("-replace", StringComparison.Ordinal))
                {
                    _source[0] = new("D1", "D");
                }
                else if (_mode.EndsWith("-move", StringComparison.Ordinal))
                {
                    const int targetIndex = 2;
                    _source.Move(0, targetIndex);
                }
                else
                {
                    _source.Clear();
                }

                Record("mutation-return");
            }
            catch (Exception exception)
            {
                Trace.Add($"MUTATION-ERROR:{exception.GetType().Name}");
            }

            MutationState = Snapshot();
        }

        /// <summary>Records an event and its complete callback-visible state.</summary>
        /// <param name="name">The callback name.</param>
        private void Record(string name) => Trace.Add($"{name}|{Snapshot()}");
    }

    /// <summary>A named source item with a stable grouping key.</summary>
    /// <param name="Name">The display name.</param>
    /// <param name="Key">The grouping key.</param>
    private sealed record Item(string Name, string Key)
    {
        /// <summary>Returns the source item's display name.</summary>
        /// <returns>The display name.</returns>
        public override string ToString() => Name;
    }
}
