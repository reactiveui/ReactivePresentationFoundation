// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Stores a run of text sharing formatting.</summary>
[Markup.ContentProperty(nameof(Text))]
[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
public partial class Run : Inline
{
    /// <summary>Identifies the text.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(Run),
        new(string.Empty, null, static (_, value) => value ?? string.Empty));

    /// <summary>Identifies an exact text edit made through a pointer.</summary>
    private TextEdit? _textEdit;

    /// <summary>Initializes a new instance of the <see cref = "Run"/> class.</summary>
    public Run()
    {
    }

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
    /// <param name="text">The text value, or null for an empty run.</param>
    public Run(string text)
        : this(text, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Run"/> class at a document position.</summary>
    /// <param name="text">The text value, or null for an empty run.</param>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2403", Justification = "The WPF constructor inserts at the requested document position before assigning text content.")]
    public Run(string text, TextPointer insertionPosition)
#nullable restore annotations
    {
        var document = insertionPosition?.Document;
        document?.BeginChange();
        try
        {
            if (insertionPosition is not null)
            {
                insertionPosition.Document.InsertInline(insertionPosition, this);
            }

            if (text is not null)
            {
                Text = text;
            }
        }
        finally
        {
            document?.EndChange();
        }
    }

    /// <summary>Gets or sets the run text.</summary>
#nullable disable annotations
    public string Text
#nullable restore annotations
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => EditingSplitChild is { } child ? [child] : [];

    /// <summary>Records the actual text interval before property publication.</summary>
    /// <param name="args">The pending property change.</param>
    internal override void PrepareContentChange(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property != TextProperty)
        {
            return;
        }

        if (_initializingEditingText)
        {
            _initializingEditingText = false;
            return;
        }

        if (_initialEditingPhysicalText is { } physicalText)
        {
            PrepareInitialPhysicalContentChange(args, physicalText);
            return;
        }

        var before = args.OldValue as string ?? string.Empty;
        var after = args.NewValue as string ?? string.Empty;
        var edit = _textEdit ?? new TextEdit(0, before.Length, after.Length);
        RootDocument?.PrepareRunEdit(this, before, edit.Offset, edit.Removed, edit.Inserted);
    }

    /// <summary>Changes an exact text interval while retaining live pointer gravity.</summary>
    /// <param name="offset">The first changed character.</param>
    /// <param name="removed">The removed count.</param>
    /// <param name="inserted">The inserted text.</param>
    internal void ReplaceTextRange(int offset, int removed, string inserted)
    {
        var physicalText = _initialEditingPhysicalText ?? Text;
        var replacement = physicalText.Remove(offset, removed).Insert(offset, inserted);
        _textEdit = new(offset, removed, inserted.Length);
        try
        {
            SetValue(TextProperty, replacement);
        }
        finally
        {
            _textEdit = null;
        }
    }

    /// <summary>Describes an exact character interval change.</summary>
    /// <param name="Offset">The start.</param>
    /// <param name="Removed">The removed count.</param>
    /// <param name="Inserted">The inserted count.</param>
    private readonly record struct TextEdit(int Offset, int Removed, int Inserted);
}
