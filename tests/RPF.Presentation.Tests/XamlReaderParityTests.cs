// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Text;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the restrictive and asynchronous XAML reader overloads.</summary>
[NotInParallel]
public sealed class XamlReaderParityTests
{
    /// <summary>Markup describing a single border.</summary>
    private const string BorderXaml = "<Border xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"/>";

    /// <summary>The number of buttons in the asynchronous panel.</summary>
    private const int ChildCount = 6;

    /// <summary>The attributes that ask for asynchronous loading, one node per work item.</summary>
    private const string AsyncAttributes = " x:SynchronousMode=\"Async\" x:AsyncRecords=\"1\"";

    /// <summary>A panel with six buttons, with the namespaces that the attributes of the directives need.</summary>
    private const string PanelXaml = "<StackPanel xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\""
        + "{0}><Button/><Button/><Button/><Button/><Button/><Button/></StackPanel>";

    /// <summary>Restrictive parsing still creates allow-listed WPF elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RestrictiveParseCreatesAllowedTypes()
    {
        var root = XamlReader.Parse(BorderXaml, true);
        await Assert.That(root is Border).IsTrue();
    }

    /// <summary>The asynchronous load returns the root and cancellation reports through LoadCompleted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadAsyncReturnsRootAndCancelRaisesCompleted()
    {
        var reader = new XamlReader();
        var canceled = false;
        reader.LoadCompleted += (_, args) => canceled = args.Cancelled;
        await using var stream = new MemoryStream("<Border xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"/>"u8.ToArray());
        var root = reader.LoadAsync(stream);
        reader.CancelAsync();
        Drain();
        await Assert.That(root is Border).IsTrue();
        await Assert.That(canceled).IsTrue();
    }

    /// <summary>A document that asks for asynchronous loading returns its root at once and loads the content in dispatcher work items, then raises the completion event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadAsyncLoadsTheContentInWorkItems()
    {
        var reader = new XamlReader();
        AsyncCompletedEventArgs? completed = null;
        reader.LoadCompleted += (_, args) => completed = args;
        await using var stream = OpenPanel(AsyncAttributes);
        var root = (StackPanel)reader.LoadAsync(stream);
        var immediate = root.Children.Count;
        var immediateCompletion = completed;
        Drain();

        await Assert.That(immediate).IsEqualTo(0);
        await Assert.That(immediateCompletion).IsNull();
        await Assert.That(root.Children.Count).IsEqualTo(ChildCount);
        await Assert.That(completed).IsNotNull();
        await Assert.That(completed!.Cancelled).IsFalse();
        await Assert.That(completed.Error).IsNull();
    }

    /// <summary>The records directive limits the nodes of one work item, so content arrives over several items, and the loaded tree equals a synchronous load.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadAsyncLoadsInSlicesAndMatchesTheSynchronousLoad()
    {
        var reader = new XamlReader();
        await using var stream = OpenPanel(AsyncAttributes);
        var root = (StackPanel)reader.LoadAsync(stream);
        var afterOneItem = -1;
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => afterOneItem = root.Children.Count, DispatcherPriority.Background);
        Drain();
        var synchronous = (StackPanel)XamlReader.Parse(PanelXaml.Replace("{0}", string.Empty, StringComparison.Ordinal));

        await Assert.That(afterOneItem).IsGreaterThanOrEqualTo(0);
        await Assert.That(afterOneItem).IsLessThan(ChildCount);
        await Assert.That(root.Children.Count).IsEqualTo(synchronous.Children.Count);
        await Assert.That(root.Children[ChildCount - 1] is Button).IsTrue();
    }

    /// <summary>Canceling stops the load at the next work item, and the completion event reports the cancellation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelAsyncStopsTheLoad()
    {
        var reader = new XamlReader();
        AsyncCompletedEventArgs? completed = null;
        reader.LoadCompleted += (_, args) => completed = args;
        await using var stream = OpenPanel(AsyncAttributes);
        var root = (StackPanel)reader.LoadAsync(stream);
        reader.CancelAsync();
        Drain();

        await Assert.That(root.Children.Count).IsLessThan(ChildCount);
        await Assert.That(completed).IsNotNull();
        await Assert.That(completed!.Cancelled).IsTrue();
    }

    /// <summary>A document without the asynchronous directive is loaded completely before the call returns, and the completion event follows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadAsyncWithoutTheDirectiveLoadsAtOnce()
    {
        var reader = new XamlReader();
        AsyncCompletedEventArgs? completed = null;
        reader.LoadCompleted += (_, args) => completed = args;
        await using var stream = OpenPanel(string.Empty);
        var root = (StackPanel)reader.LoadAsync(stream);
        var immediate = root.Children.Count;
        Drain();

        await Assert.That(immediate).IsEqualTo(ChildCount);
        await Assert.That(completed).IsNotNull();
    }

    /// <summary>Opens the panel markup with attributes on its root element.</summary>
    /// <param name="attributes">The attributes.</param>
    /// <returns>The stream.</returns>
    private static MemoryStream OpenPanel(string attributes) => new(Encoding.UTF8.GetBytes(PanelXaml.Replace("{0}", attributes, StringComparison.Ordinal)));

    /// <summary>Runs the queued dispatcher work, including background items.</summary>
    private static void Drain() => _ = Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
}
