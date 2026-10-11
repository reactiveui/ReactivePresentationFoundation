// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks interrupted grouped replacement against native WPF traces.</summary>
[NotInParallel]
public sealed class ListCollectionViewGroupedReplaceRemovalExceptionTests
{
    /// <summary>Checks partial removals and the following add and refresh.</summary>
    /// <param name="target">The throwing notification target.</param>
    /// <param name="occurrence">The removal notification that throws.</param>
    /// <param name="expected">The native WPF trace.</param>
    /// <returns>The assertion task.</returns>
    [Test]
[Arguments("group", 1, "before:v[a,o,z,a,o,z,a,o,z]groups[A:a,o,z;B:a,o,z;C:a,o,z]source[a,o,z]c[o@1]/gC:Remove:1>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/caught:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/replace:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/gA:Add:-1>2:v[a,o,n,z,a,o,z,a,z]groups[A:a,o,n,z;B:a,o,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>2:v[a,o,n,z,a,o,z,a,z]groups[A:a,o,n,z;B:a,o,z;C:a,z]source[a,x,z,n]c[o@1]/gB:Add:-1>2:v[a,o,n,z,a,o,n,z,a,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>6:v[a,o,n,z,a,o,n,z,a,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,z]source[a,x,z,n]c[o@1]/gC:Add:-1>1:v[a,o,n,z,a,o,n,z,a,n,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>9:v[a,o,n,z,a,o,n,z,a,n,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>11:v[a,o,n,z,a,o,n,z,a,n,z,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n]source[a,x,z,n]c[o@1]/v:Add:-1>12:v[a,o,n,z,a,o,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/add:v[a,o,n,z,a,o,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/changing:v[a,o,n,z,a,o,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gA:Reset:-1>-1:v[a,o,n,z,a,n,z,n,n]groups[A:;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gB:Reset:-1>-1:v[a,n,z,n,n]groups[A:;B:;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gC:Reset:-1>-1:v[n,n]groups[A:;B:;C:;D:n;E:n]source[a,x,z,n]c[o@-1]/v:Reset:-1>-1:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/changed:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/refresh:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]")]
[Arguments("group", 2, "before:v[a,o,z,a,o,z,a,o,z]groups[A:a,o,z;B:a,o,z;C:a,o,z]source[a,o,z]c[o@1]/gC:Remove:1>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:7>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/gB:Remove:1>-1:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/caught:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/replace:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/gA:Add:-1>2:v[a,o,n,z,a,z,a,z]groups[A:a,o,n,z;B:a,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>2:v[a,o,n,z,a,z,a,z]groups[A:a,o,n,z;B:a,z;C:a,z]source[a,x,z,n]c[o@1]/gB:Add:-1>1:v[a,o,n,z,a,n,z,a,z]groups[A:a,o,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>5:v[a,o,n,z,a,n,z,a,z]groups[A:a,o,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[o@1]/gC:Add:-1>1:v[a,o,n,z,a,n,z,a,n,z]groups[A:a,o,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>8:v[a,o,n,z,a,n,z,a,n,z]groups[A:a,o,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>10:v[a,o,n,z,a,n,z,a,n,z,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n]source[a,x,z,n]c[o@1]/v:Add:-1>11:v[a,o,n,z,a,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/add:v[a,o,n,z,a,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/changing:v[a,o,n,z,a,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gA:Reset:-1>-1:v[a,n,z,a,n,z,n,n]groups[A:;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gB:Reset:-1>-1:v[a,n,z,n,n]groups[A:;B:;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gC:Reset:-1>-1:v[n,n]groups[A:;B:;C:;D:n;E:n]source[a,x,z,n]c[o@-1]/v:Reset:-1>-1:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/changed:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/refresh:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]")]
[Arguments("group", 3, "before:v[a,o,z,a,o,z,a,o,z]groups[A:a,o,z;B:a,o,z;C:a,o,z]source[a,o,z]c[o@1]/gC:Remove:1>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:7>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/gB:Remove:1>-1:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:4>-1:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/gA:Remove:1>-1:v[a,z,a,z,a,z]groups[A:a,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/caught:v[a,z,a,z,a,z]groups[A:a,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/replace:v[a,z,a,z,a,z]groups[A:a,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/gA:Add:-1>1:v[a,n,z,a,z,a,z]groups[A:a,n,z;B:a,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>1:v[a,n,z,a,z,a,z]groups[A:a,n,z;B:a,z;C:a,z]source[a,x,z,n]c[z@2]/gB:Add:-1>1:v[a,n,z,a,n,z,a,z]groups[A:a,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[z@2]/v:Add:-1>4:v[a,n,z,a,n,z,a,z]groups[A:a,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[z@2]/gC:Add:-1>1:v[a,n,z,a,n,z,a,n,z]groups[A:a,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[z@2]/v:Add:-1>7:v[a,n,z,a,n,z,a,n,z]groups[A:a,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[z@2]/v:Add:-1>9:v[a,n,z,a,n,z,a,n,z,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n]source[a,x,z,n]c[z@2]/v:Add:-1>10:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[z@2]/add:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[z@2]/changing:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[z@-1]/gA:Reset:-1>-1:v[a,n,z,a,n,z,n,n]groups[A:;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[z@-1]/gB:Reset:-1>-1:v[a,n,z,n,n]groups[A:;B:;C:a,n,z;D:n;E:n]source[a,x,z,n]c[z@-1]/gC:Reset:-1>-1:v[n,n]groups[A:;B:;C:;D:n;E:n]source[a,x,z,n]c[z@-1]/v:Reset:-1>-1:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[z@2]/changed:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[z@2]/refresh:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[z@2]")]
[Arguments("view", 1, "before:v[a,o,z,a,o,z,a,o,z]groups[A:a,o,z;B:a,o,z;C:a,o,z]source[a,o,z]c[o@1]/gC:Remove:1>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:7>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/caught:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/replace:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/gA:Add:-1>2:v[a,o,n,z,a,o,z,a,z]groups[A:a,o,n,z;B:a,o,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>2:v[a,o,n,z,a,o,z,a,z]groups[A:a,o,n,z;B:a,o,z;C:a,z]source[a,x,z,n]c[o@1]/gB:Add:-1>2:v[a,o,n,z,a,o,n,z,a,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>6:v[a,o,n,z,a,o,n,z,a,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,z]source[a,x,z,n]c[o@1]/gC:Add:-1>1:v[a,o,n,z,a,o,n,z,a,n,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>9:v[a,o,n,z,a,o,n,z,a,n,z]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>11:v[a,o,n,z,a,o,n,z,a,n,z,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n]source[a,x,z,n]c[o@1]/v:Add:-1>12:v[a,o,n,z,a,o,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/add:v[a,o,n,z,a,o,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/changing:v[a,o,n,z,a,o,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gA:Reset:-1>-1:v[a,o,n,z,a,n,z,n,n]groups[A:;B:a,o,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gB:Reset:-1>-1:v[a,n,z,n,n]groups[A:;B:;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gC:Reset:-1>-1:v[n,n]groups[A:;B:;C:;D:n;E:n]source[a,x,z,n]c[o@-1]/v:Reset:-1>-1:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/changed:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/refresh:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]")]
[Arguments("view", 2, "before:v[a,o,z,a,o,z,a,o,z]groups[A:a,o,z;B:a,o,z;C:a,o,z]source[a,o,z]c[o@1]/gC:Remove:1>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:7>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/gB:Remove:1>-1:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:4>-1:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/caught:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/replace:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/gA:Add:-1>2:v[a,o,n,z,a,z,a,z]groups[A:a,o,n,z;B:a,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>2:v[a,o,n,z,a,z,a,z]groups[A:a,o,n,z;B:a,z;C:a,z]source[a,x,z,n]c[o@1]/gB:Add:-1>1:v[a,o,n,z,a,n,z,a,z]groups[A:a,o,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>5:v[a,o,n,z,a,n,z,a,z]groups[A:a,o,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[o@1]/gC:Add:-1>1:v[a,o,n,z,a,n,z,a,n,z]groups[A:a,o,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>8:v[a,o,n,z,a,n,z,a,n,z]groups[A:a,o,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[o@1]/v:Add:-1>10:v[a,o,n,z,a,n,z,a,n,z,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n]source[a,x,z,n]c[o@1]/v:Add:-1>11:v[a,o,n,z,a,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/add:v[a,o,n,z,a,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@1]/changing:v[a,o,n,z,a,n,z,a,n,z,n,n]groups[A:a,o,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gA:Reset:-1>-1:v[a,n,z,a,n,z,n,n]groups[A:;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gB:Reset:-1>-1:v[a,n,z,n,n]groups[A:;B:;C:a,n,z;D:n;E:n]source[a,x,z,n]c[o@-1]/gC:Reset:-1>-1:v[n,n]groups[A:;B:;C:;D:n;E:n]source[a,x,z,n]c[o@-1]/v:Reset:-1>-1:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/changed:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]/refresh:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[a@0]")]
[Arguments("view", 3, "before:v[a,o,z,a,o,z,a,o,z]groups[A:a,o,z;B:a,o,z;C:a,o,z]source[a,o,z]c[o@1]/gC:Remove:1>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:7>-1:v[a,o,z,a,o,z,a,z]groups[A:a,o,z;B:a,o,z;C:a,z]source[a,x,z]c[o@1]/gB:Remove:1>-1:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:4>-1:v[a,o,z,a,z,a,z]groups[A:a,o,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/gA:Remove:1>-1:v[a,z,a,z,a,z]groups[A:a,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/v:Remove:1>-1:v[a,z,a,z,a,z]groups[A:a,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/caught:v[a,z,a,z,a,z]groups[A:a,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/replace:v[a,z,a,z,a,z]groups[A:a,z;B:a,z;C:a,z]source[a,x,z]c[o@1]/gA:Add:-1>1:v[a,n,z,a,z,a,z]groups[A:a,n,z;B:a,z;C:a,z]source[a,x,z,n]c[o@1]/v:Add:-1>1:v[a,n,z,a,z,a,z]groups[A:a,n,z;B:a,z;C:a,z]source[a,x,z,n]c[z@2]/gB:Add:-1>1:v[a,n,z,a,n,z,a,z]groups[A:a,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[z@2]/v:Add:-1>4:v[a,n,z,a,n,z,a,z]groups[A:a,n,z;B:a,n,z;C:a,z]source[a,x,z,n]c[z@2]/gC:Add:-1>1:v[a,n,z,a,n,z,a,n,z]groups[A:a,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[z@2]/v:Add:-1>7:v[a,n,z,a,n,z,a,n,z]groups[A:a,n,z;B:a,n,z;C:a,n,z]source[a,x,z,n]c[z@2]/v:Add:-1>9:v[a,n,z,a,n,z,a,n,z,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n]source[a,x,z,n]c[z@2]/v:Add:-1>10:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[z@2]/changing:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[z@-1]/changed:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[n@1]/add:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[n@1]/changing:v[a,n,z,a,n,z,a,n,z,n,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[n@-1]/gA:Reset:-1>-1:v[a,n,z,a,n,z,n,n]groups[A:;B:a,n,z;C:a,n,z;D:n;E:n]source[a,x,z,n]c[n@-1]/gB:Reset:-1>-1:v[a,n,z,n,n]groups[A:;B:;C:a,n,z;D:n;E:n]source[a,x,z,n]c[n@-1]/gC:Reset:-1>-1:v[n,n]groups[A:;B:;C:;D:n;E:n]source[a,x,z,n]c[n@-1]/v:Reset:-1>-1:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[n@1]/changed:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[n@1]/refresh:v[a,n,z,a,n,z,a,n,z,x,n,x,n]groups[A:a,n,z;B:a,n,z;C:a,n,z;D:x,n;E:x,n]source[a,x,z,n]c[n@1]")]
    public async Task InterruptedRemovalMatchesNative(string target, int occurrence, string expected)
    {
        await Assert.That(Capture(target, occurrence)).IsEqualTo(expected);
    }

    /// <summary>Formats the item identifiers.</summary>
    /// <param name="items">The items to format.</param>
    /// <returns>The identifiers.</returns>
    private static string Items(IEnumerable items)
    {
        var names = new List<string>();
        foreach (var item in items)
        {
            names.Add(item.ToString()!);
        }

        return string.Join(",", names);
    }

    /// <summary>Captures interrupted replacement and recovery.</summary>
    /// <param name="target">The notification target.</param>
    /// <param name="occurrence">The throwing removal number.</param>
    /// <returns>The notification trace.</returns>
    private static string Capture(string target, int occurrence)
    {
        const int LastKey = 9;
        const int ReplacementKey = 2;
        const int AddedKey = 3;
        var old = new Item("o", 1, ["A", "B", "C"]);
        var first = new Item("a", 0, ["A", "B", "C"]);
        var last = new Item("z", LastKey, ["A", "B", "C"]);
        var replacement = new Item("x", ReplacementKey, ["D", "E"]);
        var source = new ObservableCollection<Item> { first, old, last };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Item.Key), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Groups)));
        _ = view.MoveCurrentTo(old);
        var trace = new List<string>();
        var calls = 0;
        var armed = true;
        void Record(string prefix) => trace.Add(prefix + State(view, source));
        void Changed(string name, NotifyCollectionChangedEventArgs change)
        {
            Record($"{name}:{change.Action}:{change.OldStartingIndex}>{change.NewStartingIndex}:");
            if (!armed || !name.StartsWith(target == "group" ? "g" : "v", StringComparison.Ordinal) || change.Action != NotifyCollectionChangedAction.Remove)
            {
                return;
            }

            calls++;
            if (calls != occurrence)
            {
                return;
            }

            armed = false;
            throw new InvalidOperationException("callback");
        }

        foreach (var entry in view.Groups!)
        {
            var group = (CollectionViewGroup)entry;
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, change) => Changed($"g{group.Name}", change);
        }

        ((INotifyCollectionChanged)view).CollectionChanged += (_, change) => Changed("v", change);
        view.CurrentChanging += (_, _) => Record("changing:");
        view.CurrentChanged += (_, _) => Record("changed:");
        Record("before:");
        try
        {
            source[1] = replacement;
        }
        catch (InvalidOperationException exception) when (exception.Message == "callback")
        {
            Record("caught:");
        }

        armed = false;
        Record("replace:");
        source.Add(new("n", AddedKey, ["A", "B", "C", "D", "E"]));
        Record("add:");
        view.Refresh();
        Record("refresh:");
        return string.Join("/", trace);
    }

    /// <summary>Formats the observable state.</summary>
    /// <param name="view">The grouped view.</param>
    /// <param name="source">The source collection.</param>
    /// <returns>The state snapshot.</returns>
    private static string State(ListCollectionView view, ObservableCollection<Item> source)
    {
        var groups = new List<string>();
        foreach (var entry in view.Groups!)
        {
            var group = (CollectionViewGroup)entry;
            groups.Add($"{group.Name}:{Items(group.Items)}");
        }

        return $"v[{Items(view)}]groups[{string.Join(";", groups)}]source[{Items(source)}]c[{view.CurrentItem}@{view.CurrentPosition}]";
    }

    /// <summary>A sorted item with several group memberships.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="key">The sort key.</param>
    /// <param name="groups">The group names.</param>
    private sealed class Item(string id, int key, string[] groups)
    {
        /// <summary>Gets the sort key.</summary>
        public int Key { get; } = key;

        /// <summary>Gets the group names.</summary>
        public string[] Groups { get; } = groups;

        public override string ToString() => id;
    }
}
