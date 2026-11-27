// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using RPF.Platform.MacOS;
using TUnit.Assertions.Enums;

namespace RPF.Platform.Tests;

/// <summary>Checks how a jump list becomes the rows of the dock menu and which items the dock refuses, which need no Cocoa APIs.</summary>
public sealed class MacDockMenuPlanTests
{
    /// <summary>The path of a file that the handler checks know.</summary>
    private const string KnownPath = "/Users/me/report.pdf";

    /// <summary>The path of a file that no application opens.</summary>
    private const string UnknownPath = "/Users/me/data.xyz";

    /// <summary>The name of the custom category that the checks use.</summary>
    private const string Category = "Recent";

    /// <summary>The names of the categories in the order they were declared, with the tasks last.</summary>
    private static readonly string?[] DeclaredOrder = ["First", "Second", null];

    /// <summary>The arguments that the opener of a path gets.</summary>
    private static readonly string[] OpenerArguments = [KnownPath];

    /// <summary>A task with a title is accepted in both kinds of category.</summary>
    /// <param name="isTasks">Whether the item is in the tasks category.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TaskWithTitleIsAccepted(bool isTasks)
    {
        var accepted = MacDockMenuPlan.Accepts(new JumpTask { Title = "New" }, isTasks, HasHandler, out var reason);

        await Assert.That(accepted).IsTrue();
        await Assert.That(reason).IsEqualTo(JumpItemRejectionReason.None);
    }

    /// <summary>A task without a title is a separator of the tasks category and invalid in a custom category.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TaskWithoutTitleIsOnlyASeparator()
    {
        var inTasks = MacDockMenuPlan.Accepts(new JumpTask(), true, HasHandler, out var tasksReason);
        var inCustom = MacDockMenuPlan.Accepts(new JumpTask { Title = "  " }, false, HasHandler, out var customReason);

        using (Assert.Multiple())
        {
            await Assert.That(inTasks).IsTrue();
            await Assert.That(tasksReason).IsEqualTo(JumpItemRejectionReason.None);
            await Assert.That(inCustom).IsFalse();
            await Assert.That(customReason).IsEqualTo(JumpItemRejectionReason.InvalidItem);
        }
    }

    /// <summary>A path is accepted when an application opens it and refused with the no handler reason when none does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathNeedsAnApplicationThatOpensIt()
    {
        var known = MacDockMenuPlan.Accepts(new JumpPath { Path = KnownPath }, false, HasHandler, out var knownReason);
        var unknown = MacDockMenuPlan.Accepts(new JumpPath { Path = UnknownPath }, false, HasHandler, out var unknownReason);

        using (Assert.Multiple())
        {
            await Assert.That(known).IsTrue();
            await Assert.That(knownReason).IsEqualTo(JumpItemRejectionReason.None);
            await Assert.That(unknown).IsFalse();
            await Assert.That(unknownReason).IsEqualTo(JumpItemRejectionReason.NoRegisteredHandler);
        }
    }

    /// <summary>The title of a row is the title of a task or the name of the file or folder of a path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TitleIsTheTaskTitleOrTheNameOfThePath()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacDockMenuPlan.TitleOf(new JumpTask { Title = "Open" })).IsEqualTo("Open");
            await Assert.That(MacDockMenuPlan.TitleOf(new JumpPath { Path = KnownPath })).IsEqualTo("report.pdf");
            await Assert.That(MacDockMenuPlan.TitleOf(new JumpPath { Path = "/Users/me/Projects/" })).IsEqualTo("Projects");
            await Assert.That(MacDockMenuPlan.TitleOf(new JumpPath { Path = "/" })).IsEqualTo("/");
        }
    }

    /// <summary>Categories become headings with their items, divided by separators, with the tasks last; empty categories add nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CategoriesBecomeHeadingsAndTasksComeLast()
    {
        JumpPath file = new() { Path = KnownPath };
        JumpTask first = new() { Title = "New" };
        JumpTask second = new() { Title = "Open" };
        List<(string? Name, IReadOnlyList<JumpItem> Items)> categories =
        [
            (Category, [file]),
            ("Empty", []),
            (null, [first, new JumpTask(), second]),
        ];

        var rows = MacDockMenuPlan.Build(categories);

        await Assert.That(rows).IsEquivalentTo(
            new MacDockMenuEntry[]
            {
                new(MacDockMenuKind.Heading, Category, null),
                new(MacDockMenuKind.Item, "report.pdf", file),
                new(MacDockMenuKind.Separator, string.Empty, null),
                new(MacDockMenuKind.Item, "New", first),
                new(MacDockMenuKind.Separator, string.Empty, null),
                new(MacDockMenuKind.Item, "Open", second),
            },
            CollectionOrdering.Matching);
    }

    /// <summary>A jump list with no items has no rows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoItemsGiveNoRows() =>
        await Assert.That(MacDockMenuPlan.Build([(null, [])])).IsEmpty();

    /// <summary>The categories that the jump list adds last first come out in the order they were declared, with the tasks at the end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CategoryOrderPutsTasksLastAndKeepsDeclarationOrder()
    {
        IReadOnlyList<JumpItem> none = [];
        var arranged = JumpCategoryOrder.Arrange([("Second", none), ("First", none), (null, none)]);

        await Assert.That(arranged.ConvertAll(static category => category.Name)).IsEquivalentTo(DeclaredOrder, CollectionOrdering.Matching);
    }

    /// <summary>A path is opened with the opener of the platform, and a task starts its program with its arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathsOpenWithTheOpenerOfThePlatform()
    {
        var mac = JumpItemLauncher.ForPath(new() { Path = KnownPath }, JumpItemLauncher.MacFileOpener);
        var linux = JumpItemLauncher.ForPath(new() { Path = KnownPath }, JumpItemLauncher.LinuxFileOpener);

        using (Assert.Multiple())
        {
            await Assert.That(mac.FileName).IsEqualTo("open");
            await Assert.That(mac.ArgumentList).IsEquivalentTo(OpenerArguments, CollectionOrdering.Matching);
            await Assert.That(linux.FileName).IsEqualTo("xdg-open");
            await Assert.That(mac.UseShellExecute).IsFalse();
            await Assert.That(JumpItemLauncher.FileOpener()).IsEqualTo(OperatingSystem.IsMacOS() ? "open" : "xdg-open");
        }
    }

    /// <summary>Tells whether the known path has an application.</summary>
    /// <param name="path">The path.</param>
    /// <returns>True for the known path.</returns>
    private static bool HasHandler(string path) => path == KnownPath;
}
