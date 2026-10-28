// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks document block collection views against native WPF.</summary>
public sealed class DocumentFreshBlockViewTests
{
    /// <summary>Checks fresh views share storage, mutations, ownership and enumeration.</summary>
    /// <param name="sectionOwner">Whether the owner is a section rather than a document.</param>
    /// <param name="attached">Whether the section belongs to a document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ViewsShareLiveContentAndOwnership(bool sectionOwner, bool attached)
    {
        var result = await OnSta(() =>
        {
            var section = new Section();
            var document = sectionOwner && attached ? new FlowDocument(section) : new FlowDocument();
            BlockCollection first = sectionOwner ? section.Blocks : document.Blocks;
            BlockCollection second = sectionOwner ? section.Blocks : document.Blocks;
            object owner = sectionOwner ? section : document;
            bool fresh = !ReferenceEquals(first, second) && !first.Equals(second);
            bool sync = ReferenceEquals(((ICollection)first).SyncRoot, ((ICollection)second).SyncRoot)
                && ((ICollection)first).IsSynchronized && ((ICollection)second).IsSynchronized;
            var a = new Paragraph(new Run("A"));
            var b = new Paragraph(new Run("B"));
            first.Add(a);
            bool firstVisible = second.Count == 1 && ReferenceEquals(second.FirstBlock, a) && ReferenceEquals(a.Parent, owner);
            second.InsertAfter(a, b);
            bool secondVisible = first.Count == 2 && ReferenceEquals(first.LastBlock, b) && ReferenceEquals(b.Parent, owner);
            var enumerator = first.GetEnumerator();
            bool started = enumerator.MoveNext();
            bool removed = second.Remove(a);
            bool invalidated = false;
            try
            {
                _ = enumerator.MoveNext();
            }
            catch (InvalidOperationException)
            {
                invalidated = true;
            }

            bool removalVisible = first.Count == 1 && ReferenceEquals(first.FirstBlock, b) && a.Parent is null;
            first.Clear();
            bool clearVisible = second.Count == 0 && second.FirstBlock is null && b.Parent is null;
            GC.KeepAlive(document);
            return (fresh, sync, firstVisible, secondVisible, started, removed, invalidated, removalVisible, clearVisible);
        });
        await Assert.That(result.fresh).IsTrue();
        await Assert.That(result.sync).IsTrue();
        await Assert.That(result.firstVisible).IsTrue();
        await Assert.That(result.secondVisible).IsTrue();
        await Assert.That(result.started).IsTrue();
        await Assert.That(result.removed).IsTrue();
        await Assert.That(result.invalidated).IsTrue();
        await Assert.That(result.removalVisible).IsTrue();
        await Assert.That(result.clearVisible).IsTrue();
    }

    /// <summary>Checks existing views follow nested section changes and reparented blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedViewsFollowRemovalAndReparenting()
    {
        var result = await OnSta(static () =>
        {
            var inner = new Section();
            var outer = new Section(inner);
            var document = new FlowDocument(outer);
            var documentView = document.Blocks;
            var outerView = outer.Blocks;
            var innerView = inner.Blocks;
            var destination = new Section();
            var destinationView = destination.Blocks;
            var paragraph = new Paragraph(new Run("nested"));
            inner.Blocks.Add(paragraph);
            bool nested = ReferenceEquals(documentView.FirstBlock, outer)
                && ReferenceEquals(outerView.FirstBlock, inner)
                && ReferenceEquals(innerView.FirstBlock, paragraph)
                && ReferenceEquals(paragraph.Parent, inner);
            bool removed = inner.Blocks.Remove(paragraph);
            destination.Blocks.Add(paragraph);
            bool reparented = innerView.Count == 0 && ReferenceEquals(destinationView.FirstBlock, paragraph)
                && ReferenceEquals(paragraph.Parent, destination);
            outer.Blocks.Add(destination);
            bool connected = ReferenceEquals(outerView.LastBlock, destination)
                && ReferenceEquals(destination.Parent, outer)
                && ReferenceEquals(destinationView.FirstBlock, paragraph);
            GC.KeepAlive(document);
            return (nested, removed, reparented, connected);
        });
        await Assert.That(result.nested).IsTrue();
        await Assert.That(result.removed).IsTrue();
        await Assert.That(result.reparented).IsTrue();
        await Assert.That(result.connected).IsTrue();
    }

    /// <summary>Checks views acquired before a paragraph split still expose the resulting blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingViewsFollowParagraphSplit()
    {
        const int ExpectedBlockCount = 2;
        var result = await OnSta(static () =>
        {
            var run = new Run("before");
            var paragraph = new Paragraph(run);
            var section = new Section(paragraph);
            var document = new FlowDocument(section);
            var documentView = document.Blocks;
            var sectionView = section.Blocks;
            _ = run.ContentStart.GetPositionAtOffset(1)!.InsertParagraphBreak();
            bool documentIdentity = ReferenceEquals(documentView.FirstBlock, section);
            bool paragraphIdentity = ReferenceEquals(sectionView.FirstBlock, paragraph);
            int count = sectionView.Count;
            bool secondParent = ReferenceEquals(sectionView.LastBlock?.Parent, section);
            GC.KeepAlive(document);
            return (documentIdentity, paragraphIdentity, count, secondParent);
        });
        await Assert.That(result.documentIdentity).IsTrue();
        await Assert.That(result.paragraphIdentity).IsTrue();
        await Assert.That(result.count).IsEqualTo(ExpectedBlockCount);
        await Assert.That(result.secondParent).IsTrue();
    }

    /// <summary>Executes the scenario on an STA thread when available.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The scenario to execute.</param>
    /// <returns>A task representing the scenario.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
