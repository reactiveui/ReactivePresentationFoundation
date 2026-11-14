// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Xml;

namespace CompiledBindingsSample;

/// <summary>Supplies the typed DataContext for the example window.</summary>
public sealed class Workspace : INotifyPropertyChanged
{
    private const int BackgroundDelayMilliseconds = 350;
    private string _name = "Ada";
    private string _delayedNote = "Ready";
    private string _draftNote = "Original note";
    private Address? _address = new() { City = "London" };
    private Color _accent = Colors.PaleGoldenrod;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the editable name.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
            {
                return;
            }

            _name = value;
            Notify();
            Notify(nameof(DisplayName));
        }
    }

    /// <summary>Gets the read-only dependent display property.</summary>
    public string DisplayName => $"Hello, {Name}";

    /// <summary>Gets a deliberately slow value for the asynchronous binding demonstration.</summary>
    public string BackgroundStatus
    {
        get
        {
            Thread.Sleep(TimeSpan.FromMilliseconds(BackgroundDelayMilliseconds));
            return "Background result ready";
        }
    }

    /// <summary>Gets or sets the text updated by the delayed ordinary binding example.</summary>
    public string DelayedNote
    {
        get => _delayedNote;
        set
        {
            if (_delayedNote == value)
            {
                return;
            }

            _delayedNote = value;
            Notify();
        }
    }

    /// <summary>Gets or sets the note saved only when the explicit binding is committed.</summary>
    public string DraftNote
    {
        get => _draftNote;
        set
        {
            if (_draftNote == value)
            {
                return;
            }

            _draftNote = value;
            Notify();
        }
    }

    /// <summary>Gets a read-only value displayed with an explicit OneTime binding.</summary>
    public string SessionLabel { get; } = $"Workspace created at {DateTime.Now:T}";

    /// <summary>Gets or sets the color supplied to an inherited-context brush binding.</summary>
    public Color Accent
    {
        get => _accent;
        set
        {
            if (_accent == value)
            {
                return;
            }

            _accent = value;
            Notify();
        }
    }

    /// <summary>Gets or sets a replaceable nested source.</summary>
    public Address? Address
    {
        get => _address;
        set
        {
            if (ReferenceEquals(_address, value))
            {
                return;
            }

            _address = value;
            Notify();
        }
    }

    /// <summary>Gets the items whose template declares its own data type.</summary>
    public ObservableCollection<Person> People { get; } = [new() { Name = "First item" }, new() { Name = "Second item" }];

    /// <summary>Gets the XML document used by the ordinary XPath binding example.</summary>
    public XmlDocument Document { get; } = CreateDocument();

    private static XmlDocument CreateDocument()
    {
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml("<root><message>Original XML message</message></root>");
        return document;
    }

    private void Notify([CallerMemberName] string? property = null) =>
        PropertyChanged?.Invoke(this, new(property));
}

/// <summary>A replaceable nested source with change notifications.</summary>
public sealed class Address : INotifyPropertyChanged
{
    private string? _city;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the city.</summary>
    public string? City
    {
        get => _city;
        set
        {
            if (_city == value)
            {
                return;
            }

            _city = value;
            PropertyChanged?.Invoke(this, new(nameof(City)));
        }
    }
}

/// <summary>An item source with its own typed template scope.</summary>
public sealed class Person : INotifyPropertyChanged
{
    private string _name = string.Empty;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the displayed item name.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
            {
                return;
            }

            _name = value;
            PropertyChanged?.Invoke(this, new(nameof(Name)));
        }
    }
}
