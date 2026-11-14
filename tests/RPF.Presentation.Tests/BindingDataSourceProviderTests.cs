// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks provider normalization with the same scenarios on native WPF and RPF.</summary>
[NotInParallel]
public sealed class BindingDataSourceProviderTests
{
    /// <summary>The first provider result.</summary>
    private const string First = "first";

    /// <summary>The second provider result.</summary>
    private const string Second = "second";

    /// <summary>The latest provider result.</summary>
    private const string Latest = "latest";

    /// <summary>The simple XML document used by provider refresh cases.</summary>
    private const string FirstXml = "<root><item>first</item></root>";

    /// <summary>The query selecting the example's items.</summary>
    private const string ItemXPath = "/root/item";

    /// <summary>The maximum wait for the owner thread.</summary>
    private static readonly TimeSpan OwnerTimeout = TimeSpan.FromSeconds(15);

    /// <summary>An XML provider exposes the current selected node to a CLR property path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlProviderExposesSelectedNode()
    {
        var result = await OnOwner(static () =>
        {
            var document = new XmlDocument { XmlResolver = null };
            document.LoadXml("<root><item>first</item><item>second</item></root>");
            var provider = new XmlDataProvider { IsAsynchronous = false, Document = document, XPath = ItemXPath };
            var target = new TextBlock();
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(XmlNode.InnerText)) { Source = provider });
            Pump();
            return target.Text;
        });
        await Assert.That(result).IsEqualTo(First);
    }

    /// <summary>Changing a provider's XPath republishes the newly selected node.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlProviderRefreshesAfterXPathChanges()
    {
        var result = await OnOwner(static () =>
        {
            var document = new XmlDocument { XmlResolver = null };
            document.LoadXml("<root><item>first</item><item>second</item></root>");
            var provider = new XmlDataProvider { IsAsynchronous = false, Document = document, XPath = "/root/item[1]" };
            var target = new TextBlock();
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(XmlNode.InnerText)) { Source = provider });
            Pump();
            var initial = target.Text;
            provider.XPath = "/root/item[2]";
            Pump();
            return (initial, target.Text);
        });
        await Assert.That(result.initial).IsEqualTo(First);
        await Assert.That(result.Text).IsEqualTo(Second);
    }

    /// <summary>Replacing the XML document republishes the selected data.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlProviderRefreshesAfterDocumentChanges()
    {
        var result = await OnOwner(static () =>
        {
            var first = new XmlDocument { XmlResolver = null };
            first.LoadXml(FirstXml);
            var second = new XmlDocument { XmlResolver = null };
            second.LoadXml("<root><item>second</item></root>");
            var provider = new XmlDataProvider { IsAsynchronous = false, Document = first, XPath = ItemXPath };
            var target = new TextBlock();
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(XmlNode.InnerText)) { Source = provider });
            Pump();
            var initial = target.Text;
            provider.Document = second;
            Pump();
            return (initial, target.Text);
        });
        await Assert.That(result.initial).IsEqualTo(First);
        await Assert.That(result.Text).IsEqualTo(Second);
    }

    /// <summary>Setting a document initiates a query when automatic refresh is enabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlProviderLoadsDocumentWhenSet()
    {
        var loaded = await OnOwner(static () =>
        {
            var document = new XmlDocument { XmlResolver = null };
            document.LoadXml(FirstXml);
            var provider = new XmlDataProvider { IsAsynchronous = false };
            provider.Document = document;
            Pump();
            return provider.Data is not null;
        });
        await Assert.That(loaded).IsTrue();
    }

    /// <summary>Disabled initial loading defers automatic queries until an explicit refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlProviderDefersChangesWhenInitialLoadDisabled()
    {
        var result = await OnOwner(static () =>
        {
            var document = new XmlDocument { XmlResolver = null };
            document.LoadXml(FirstXml);
            var provider = new XmlDataProvider { IsInitialLoadEnabled = false, IsAsynchronous = false, Document = document, XPath = ItemXPath };
            var before = provider.Data;
            provider.Refresh();
            Pump();
            return (Before: before, After: provider.Data);
        });
        await Assert.That(result.Before).IsNull();
        await Assert.That(result.After).IsNotNull();
    }

    /// <summary>Switching between a URI and an explicit document refreshes the provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlProviderSwitchesBetweenSourceAndDocument()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-provider-{Guid.NewGuid():N}.xml");
        await File.WriteAllTextAsync(path, "<root><item>second</item></root>");
        try
        {
            var result = await OnOwner(() =>
            {
                var document = new XmlDocument { XmlResolver = null };
                document.LoadXml(FirstXml);
                var provider = new XmlDataProvider { IsAsynchronous = false, Document = document, XPath = ItemXPath };
                var target = new TextBlock();
                _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(XmlNode.InnerText)) { Source = provider });
                provider.Source = new(path);
                Pump();
                var fromSource = target.Text;
                provider.Document = document;
                Pump();
                return (fromSource, fromDocument: target.Text, sourceCleared: provider.Source is null);
            });
            await Assert.That(result.fromSource).IsEqualTo(Second);
            await Assert.That(result.fromDocument).IsEqualTo(First);
            await Assert.That(result.sourceCleared).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Reassigning the current document clears a deferred source change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlProviderReassignsDocumentDuringDeferral()
    {
        var result = await OnOwner(static () =>
        {
            var document = new XmlDocument { XmlResolver = null };
            document.LoadXml(FirstXml);
            var provider = new XmlDataProvider { IsAsynchronous = false, Document = document, XPath = ItemXPath };
            using (provider.DeferRefresh())
            {
                provider.Source = new("file:///not-loaded.xml");
                provider.Document = document;
            }

            Pump();
            return (SourceCleared: provider.Source is null, provider.Error);
        });
        await Assert.That(result.SourceCleared).IsTrue();
        await Assert.That(result.Error).IsNull();
    }

    /// <summary>Initial attachment loads once and exposes the result as the binding root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialLoadExposesDataAndRefreshReplacesIt()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { NextData = First };
            var target = new ContentControl();
            var expression = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = provider });
            var first = target.Content;
            provider.Publish(Second);
            Pump();
            var second = target.Content;
            expression.UpdateTarget();
            BindingOperations.ClearBinding(target, ContentControl.ContentProperty);
            provider.Publish("retired");
            return (first, second, provider.Queries, Retired: target.Content);
        });
        await Assert.That(result.first).IsEqualTo(First);
        await Assert.That(result.second).IsEqualTo(Second);
        await Assert.That(result.Queries).IsEqualTo(1);
        await Assert.That(result.Retired).IsNull();
    }

    /// <summary>Disabled automatic loading still observes later publications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledInitialLoadObservesLaterData()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { IsInitialLoadEnabled = false };
            var target = new ContentControl();
            _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = provider });
            var initial = target.Content;
            provider.Publish("published");
            Pump();
            return (initial, provider.Queries, target.Content);
        });
        await Assert.That(result.initial).IsNull();
        await Assert.That(result.Queries).IsEqualTo(0);
        await Assert.That(result.Content).IsEqualTo("published");
    }

    /// <summary>Direct bindings expose the provider and never initiate a query.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindsDirectlyToSourcePreservesTheProvider()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { NextData = "result" };
            var target = new ContentControl();
            _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = provider, BindsDirectlyToSource = true });
            return (Same: ReferenceEquals(target.Content, provider), provider.Queries);
        });
        await Assert.That(result.Same).IsTrue();
        await Assert.That(result.Queries).IsEqualTo(0);
    }

    /// <summary>One-time bindings observe later provider publications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneTimeBindingFollowsProviderUpdates()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { NextData = First };
            var target = new ContentControl();
            _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = provider, Mode = BindingMode.OneTime });
            var initial = target.Content;
            provider.Publish(Second);
            Pump();
            return (initial, target.Content, provider.Queries);
        });
        await Assert.That(result.initial).IsEqualTo(First);
        await Assert.That(result.Content).IsEqualTo(Second);
        await Assert.That(result.Queries).IsEqualTo(1);
    }

    /// <summary>Replacing an inherited source retires the old provider registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingDataContextRetiresTheOldProvider()
    {
        var result = await OnOwner(static () =>
        {
            var first = new Provider { NextData = First };
            var second = new Provider { NextData = Second };
            var target = new ContentControl { DataContext = first };
            _ = BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding());
            target.DataContext = second;
            Pump();
            first.Publish("stale");
            Pump();
            var current = target.Content;
            second.Publish(Latest);
            Pump();
            return (current, target.Content, FirstQueries: first.Queries, SecondQueries: second.Queries);
        });
        await Assert.That(result.current).IsEqualTo(Second);
        await Assert.That(result.Content).IsEqualTo(Latest);
        await Assert.That(result.FirstQueries).IsEqualTo(1);
        await Assert.That(result.SecondQueries).IsEqualTo(1);
    }

    /// <summary>A shared provider loads only once across multiple binding targets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedProviderLoadsOnlyOnce()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { NextData = "shared" };
            var first = new ContentControl();
            var second = new ContentControl();
            _ = BindingOperations.SetBinding(first, ContentControl.ContentProperty, new Binding { Source = provider });
            _ = BindingOperations.SetBinding(second, ContentControl.ContentProperty, new Binding { Source = provider });
            provider.Publish(Latest);
            Pump();
            return (first.Content, Second: second.Content, provider.Queries);
        });
        await Assert.That(result.Content).IsEqualTo(Latest);
        await Assert.That(result.Second).IsEqualTo(Latest);
        await Assert.That(result.Queries).IsEqualTo(1);
    }

    /// <summary>Processes pending native binding transfers on the owner dispatcher.</summary>
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>Runs each scenario on its own physical dispatcher owner.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The scenario's observations.</returns>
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
            throw new TimeoutException("The provider binding owner did not finish.");
        }

        return result;
    }

    /// <summary>Publishes controllable provider query results.</summary>
    private sealed class Provider : DataSourceProvider
    {
        /// <summary>Gets or sets the synchronous query result.</summary>
        internal object? NextData { get; set; }

        /// <summary>Gets the query count.</summary>
        internal int Queries { get; private set; }

        /// <summary>Publishes a replacement result.</summary>
        /// <param name="data">The result data.</param>
        internal void Publish(object? data) => OnQueryFinished(data!, null!, null!, null!);

        /// <inheritdoc/>
        protected override void BeginQuery()
        {
            Queries++;
            Publish(NextData);
        }
    }
}
