// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RoutedCommandParitySample;

/// <summary>Displays an ordered, bounded receipt from one workspace.</summary>
public partial class CommandHistoryView : System.Windows.Controls.UserControl
{
    /// <summary>Limits the visible receipt.</summary>
    private const int MaximumEntries = 8;

    /// <summary>Stores recent route observations.</summary>
    private readonly List<string> _entries = [];

    /// <summary>Initializes a new instance of the <see cref="CommandHistoryView"/> class.</summary>
    public CommandHistoryView() => InitializeComponent();

    /// <summary>Gets the stable joined receipt.</summary>
    public string Receipt => string.Join(" -> ", _entries);

    /// <summary>Adds one route observation.</summary>
    /// <param name="value">The observation.</param>
    public void Record(string value)
    {
        _entries.Add(value);
        if (_entries.Count > MaximumEntries)
        {
            _entries.RemoveAt(0);
        }

        ReceiptText.Text = Receipt;
    }

    /// <summary>Clears the receipt.</summary>
    public void Reset()
    {
        _entries.Clear();
        ReceiptText.Text = "No command routed yet.";
    }
}
