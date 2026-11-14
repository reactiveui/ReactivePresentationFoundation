// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace CollectionViewWorkspaceSample;

/// <summary>Shows fixed items and a replaceable live source in one collection view.</summary>
public partial class CompositeCollectionWorkspace : UserControl
{
    /// <summary>The fixed leading item.</summary>
    private const string Header = "Header";

    /// <summary>The fixed trailing item.</summary>
    private const string Footer = "Footer";

    /// <summary>The first initial item.</summary>
    private const string Alpha = "Alpha";

    /// <summary>The replacement item.</summary>
    private const string Delta = "Delta";

    /// <summary>The nested collection exposed by the composite.</summary>
    private readonly CollectionContainer _container = new();

    /// <summary>The current nested collection.</summary>
    private ObservableCollection<string> _source = [];

    /// <summary>Initializes a new instance of the <see cref="CompositeCollectionWorkspace"/> class.</summary>
    public CompositeCollectionWorkspace()
    {
        InitializeComponent();
        ResetSource();
        CompositeItems.ItemsSource = new CompositeCollection { Header, _container, Footer };
    }

    /// <summary>Gets the most recent deterministic scenario receipt.</summary>
    public string LastReceipt { get; private set; } = "composite-not-run";

    /// <summary>Checks flattening, insertion, source replacement and old-source isolation.</summary>
    /// <returns>Whether all collection checks passed.</returns>
    public async Task<bool> RunScenarioAsync()
    {
        ResetSource();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var initial = HasItems(Header, Alpha, "Beta", Footer);
        _source.Insert(1, "Gamma");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var inserted = HasItems(Header, Alpha, "Gamma", "Beta", Footer);
        var oldSource = _source;
        ReplaceSource();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var replaced = HasItems(Header, Delta, Footer);
        oldSource.Add("Detached");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var isolated = HasItems(Header, Delta, Footer);
        var passed = initial && inserted && replaced && isolated;
        LastReceipt = $"composite[{passed}] initial={initial},inserted={inserted},replaced={replaced},isolated={isolated}";
        CompositeStatus.Text = LastReceipt;
        return passed;
    }

    /// <summary>Checks the flattened item identities in display order.</summary>
    /// <param name="expected">The expected items.</param>
    /// <returns>Whether the list contains exactly the expected values.</returns>
    private bool HasItems(params string[] expected)
    {
        if (CompositeItems.Items.Count != expected.Length)
        {
            return false;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            if (!Equals(CompositeItems.Items[index], expected[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Restores the initial live source.</summary>
    private void ResetSource()
    {
        _source = [Alpha, "Beta"];
        _container.Collection = _source;
    }

    /// <summary>Replaces the nested live source.</summary>
    private void ReplaceSource()
    {
        _source = [Delta];
        _container.Collection = _source;
    }

    /// <summary>Adds an item using the visible command.</summary>
    /// <param name="sender">The command source.</param>
    /// <param name="args">The routed event.</param>
    private void OnAdd(object sender, RoutedEventArgs args) => _source.Add("New item");

    /// <summary>Replaces the source using the visible command.</summary>
    /// <param name="sender">The command source.</param>
    /// <param name="args">The routed event.</param>
    private void OnReplace(object sender, RoutedEventArgs args) => ReplaceSource();
}
