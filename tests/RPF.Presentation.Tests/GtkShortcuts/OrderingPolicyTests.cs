// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace GtkSidebarOrdering;

/// <summary>Exercises the isolated ordering wrapper.</summary>
public sealed class OrderingPolicyTests
{
    /// <summary>Fixture ordinal two.</summary>
    private const int Second = 2;

    /// <summary>Fixture ordinal three.</summary>
    private const int Third = 3;

    /// <summary>Fixture ordinal four.</summary>
    private const int Fourth = 4;

    /// <summary>Fixture ordinal five.</summary>
    private const int Fifth = 5;

    /// <summary>Fixture ordinal six.</summary>
    private const int Sixth = 6;

    /// <summary>Fixture ordinal seven.</summary>
    private const int Seventh = 7;

    /// <summary>Checks ApplicationBlockFollowsComputerRowsAndKeepsInsertionOrder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ApplicationBlockFollowsComputerRowsAndKeepsInsertionOrder()
    {
        Row home = new("home", Section.Computer, false, 0);
        Row zulu = new("zulu", Section.Computer, true, 1);
        Row alpha = new("alpha", Section.Computer, true, Second);
        Row desktop = new("desktop", Section.Computer, false, Third);
        Row mount = new("mount", Section.Mounts, false, Fourth);
        Row[] rows = [alpha, mount, zulu, desktop, home];
        Array.Sort(rows, new OrderingPolicy(static (a, b) => a.InsertionIndex.CompareTo(b.InsertionIndex)).Compare);
        await Assert.That(string.Join(",", Array.ConvertAll(rows, static row => row.Id))).IsEqualTo("home,desktop,zulu,alpha,mount");
    }

    /// <summary>Checks BuiltinCollisionDoesNotReclassifyBuiltin.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BuiltinCollisionDoesNotReclassifyBuiltin()
    {
        Row builtin = new("file:///home/user", Section.Computer, false, Fifth);
        Row custom = new("file:///home/user", Section.Computer, true, 0);
        var policy = new OrderingPolicy(static (a, b) => string.CompareOrdinal(a.Id, b.Id));
        await Assert.That(policy.Compare(builtin, custom)).IsLessThan(0);
        await Assert.That(policy.Compare(custom, builtin)).IsGreaterThan(0);
    }

    /// <summary>Checks NativePairsDelegateUnchangedIncludingLocaleAndBookmarkPlaceholderRules.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativePairsDelegateUnchangedIncludingLocaleAndBookmarkPlaceholderRules()
    {
        Row[] rows =
        [
            new("xdg-z", Section.Computer, false, 0),
            new("xdg-a", Section.Computer, false, 1),
            new("mount-z", Section.Mounts, false, Second),
            new("mount-a", Section.Mounts, false, Third),
            new("bookmark-0", Section.Bookmarks, false, Fourth),
            new("placeholder-1", Section.Bookmarks, false, Fifth),
            new("bookmark-1", Section.Bookmarks, false, Sixth),
            new("feedback-2", Section.Bookmarks, false, Seventh),
        ];

        // The callback represents the host's existing native comparison. No
        // managed culture comparer is substituted for g_utf8_collate.
        int calls = 0;
        int Native(Row a, Row b)
        {
            calls++;
            return a.InsertionIndex.CompareTo(b.InsertionIndex);
        }

        var policy = new OrderingPolicy(Native);
        foreach (Row a in rows)
        {
            foreach (Row b in rows)
            {
                if (b.Section != a.Section || ReferenceEquals(a, b))
                {
                    continue;
                }

                await Assert.That(policy.Compare(a, b)).IsEqualTo(a.InsertionIndex.CompareTo(b.InsertionIndex));
            }
        }

        await Assert.That(calls).IsGreaterThan(0);
    }

    /// <summary>Checks SectionAndTerminalOrderDoNotCallNativeComparator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SectionAndTerminalOrderDoNotCallNativeComparator()
    {
        int calls = 0;
        var policy = new OrderingPolicy((_, _) =>
        {
            calls++;
            return 0;
        });
        Row computer = new("app", Section.Computer, true, 0);
        Row bookmark = new("bookmark", Section.Bookmarks, false, 0);
        Row terminal = new("server", Section.Computer, false, 0, true);
        await Assert.That(policy.Compare(computer, bookmark)).IsLessThan(0);
        await Assert.That(policy.Compare(terminal, bookmark)).IsGreaterThan(0);
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Checks LawfulNativeComparatorRemainsTransitiveAcrossApplicationBoundary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LawfulNativeComparatorRemainsTransitiveAcrossApplicationBoundary()
    {
        Row[] rows =
        [
            new("native-a", Section.Computer, false, long.MinValue),
            new("native-b", Section.Computer, false, long.MaxValue),
            new("app-z", Section.Computer, true, long.MinValue),
            new("app-a", Section.Computer, true, long.MaxValue),
            new("mount", Section.Mounts, false, 0),
            new("bookmark", Section.Bookmarks, false, 0),
            new("server", Section.Computer, false, 0, true),
        ];
        var policy = new OrderingPolicy(static (a, b) => a.InsertionIndex.CompareTo(b.InsertionIndex));
        foreach (Row a in rows)
        {
            foreach (Row b in rows)
            {
                await Assert.That(Math.Sign(policy.Compare(a, b))).IsEqualTo(-Math.Sign(policy.Compare(b, a)));
                foreach (Row c in rows)
                {
                    if (policy.Compare(a, b) <= 0 && policy.Compare(b, c) <= 0)
                    {
                        await Assert.That(policy.Compare(a, c)).IsLessThanOrEqualTo(0);
                    }
                }
            }
        }
    }
}
