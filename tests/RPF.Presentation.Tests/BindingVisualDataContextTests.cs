// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the containing source context of a binding on DataContext itself.</summary>
[NotInParallel]
public sealed class BindingVisualDataContextTests
{
    /// <summary>The inherited context test value.</summary>
    private const string Inherited = "inherited";

    /// <summary>The maximum wait for the dispatcher owner.</summary>
    private static readonly TimeSpan OwnerTimeout = TimeSpan.FromSeconds(15);

    /// <summary>A nested XPath binding sees the XML selected from the containing context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataContextPathSuppliesNestedXPathBinding()
    {
        var result = await OnOwner(static () =>
        {
            var document = new XmlDocument();
            document.LoadXml("<root><message>nested XML</message></root>");
            var parent = new StackPanel { DataContext = new Context { Document = document } };
            var target = new StackPanel();
            var text = new TextBlock();
            _ = target.Children.Add(text);
            _ = parent.Children.Add(target);
            var expression = (BindingExpression)BindingOperations.SetBinding(target, FrameworkElement.DataContextProperty, new Binding(nameof(Context.Document)));
            _ = BindingOperations.SetBinding(text, TextBlock.TextProperty, new Binding("InnerText") { XPath = "/root/message" });
            Pump();
            return (SameDocument: ReferenceEquals(document, target.DataContext), SameSource: ReferenceEquals(parent.DataContext, expression.DataItem), text.Text);
        });
        await Assert.That(result.SameDocument).IsTrue();
        await Assert.That(result.SameSource).IsTrue();
        await Assert.That(result.Text).IsEqualTo("nested XML");
    }

    /// <summary>A binding attaches after parenting and keeps its captured parent through reparenting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelayedParentAndReplacementContextsAreObserved()
    {
        var result = await OnOwner(static () =>
        {
            var target = new StackPanel();
            _ = BindingOperations.SetBinding(target, FrameworkElement.DataContextProperty, new Binding(nameof(Context.Document)));
            var first = new StackPanel { DataContext = new Context { Document = "first" } };
            _ = first.Children.Add(target);
            Pump();
            var attached = target.DataContext;
            first.DataContext = new Context { Document = "replacement" };
            Pump();
            var replacement = target.DataContext;
            first.Children.Remove(target);
            var second = new StackPanel { DataContext = new Context { Document = "second" } };
            _ = second.Children.Add(target);
            Pump();
            first.DataContext = new Context { Document = "stale" };
            Pump();
            var reparented = target.DataContext;
            BindingOperations.ClearBinding(target, FrameworkElement.DataContextProperty);
            second.DataContext = new Context { Document = Inherited };
            Pump();
            return (attached, replacement, reparented, Inherits: ReferenceEquals(second.DataContext, target.DataContext));
        });
        await Assert.That(result.attached).IsEqualTo("first");
        await Assert.That(result.replacement).IsEqualTo("replacement");
        await Assert.That(result.reparented).IsEqualTo("stale");
        await Assert.That(result.Inherits).IsTrue();
    }

    /// <summary>Parent contexts retain inherited updates and explicit null values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContainingContextCanBeInheritedAndExplicitlyCleared()
    {
        var result = await OnOwner(static () =>
        {
            var grandparent = new StackPanel { DataContext = new Context { Document = Inherited } };
            var parent = new StackPanel();
            var target = new StackPanel();
            _ = grandparent.Children.Add(parent);
            _ = parent.Children.Add(target);
            _ = BindingOperations.SetBinding(target, FrameworkElement.DataContextProperty, new Binding(nameof(Context.Document)));
            Pump();
            var initial = target.DataContext;
            grandparent.DataContext = new Context { Document = "updated" };
            Pump();
            var updated = target.DataContext;
            parent.DataContext = null;
            Pump();
            return (initial, updated, Cleared: target.DataContext);
        });
        await Assert.That(result.initial).IsEqualTo(Inherited);
        await Assert.That(result.updated).IsEqualTo("updated");
        await Assert.That(result.Cleared).IsNull();
    }

    /// <summary>Explicit source routes retain their normal meanings when the target is DataContext.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitSourcesOverrideContainingContext()
    {
        var result = await OnOwner(static () =>
        {
            var parent = new StackPanel { DataContext = new Context { Document = "parent" } };
            var explicitTarget = new StackPanel();
            var selfTarget = new StackPanel { Tag = "self" };
            _ = parent.Children.Add(explicitTarget);
            _ = parent.Children.Add(selfTarget);
            _ = BindingOperations.SetBinding(explicitTarget, FrameworkElement.DataContextProperty, new Binding(nameof(Context.Document)) { Source = new Context { Document = "explicit" } });
            _ = BindingOperations.SetBinding(selfTarget, FrameworkElement.DataContextProperty, new Binding(nameof(FrameworkElement.Tag)) { RelativeSource = RelativeSource.Self });
            Pump();
            return (Explicit: explicitTarget.DataContext, Self: selfTarget.DataContext);
        });
        await Assert.That(result.Explicit).IsEqualTo("explicit");
        await Assert.That(result.Self).IsEqualTo("self");
    }

    /// <summary>Processes pending binding transfers on the owner dispatcher.</summary>
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>Runs a scenario on a dedicated physical dispatcher owner.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The observations.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            owner.SetApartmentState(ApartmentState.STA);
        }

        owner.Start();
        var result = await completion.Task.WaitAsync(OwnerTimeout);
        if (!owner.Join(OwnerTimeout))
        {
            throw new TimeoutException("The context binding owner did not finish.");
        }

        return result;
    }

    /// <summary>Supplies a value selected by the nested context binding.</summary>
    private sealed class Context
    {
        /// <summary>Gets or sets the selected document or test value.</summary>
        public object? Document { get; set; }
    }
}
