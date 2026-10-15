// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;

namespace TextCasingResourceCard;

/// <summary>Executes compiler-generated enum resources, bindings, setters and template values.</summary>
public partial class ResourceCasingView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="ResourceCasingView"/> class.</summary>
    public ResourceCasingView()
    {
        Resources["InputCasing"] = CharacterCasing.Upper;
        InitializeComponent();
    }

    /// <summary>Checks a typed mode changes the actual committed text.</summary>
    /// <param name="editor">The generated editor.</param>
    /// <param name="expected">The independently expected mode.</param>
    internal static void Check(TextBox editor, CharacterCasing expected)
    {
        if (editor.CharacterCasing != expected)
        {
            throw new InvalidOperationException("The compiled enum property did not match its resource, binding, style or template source.");
        }

        editor.SelectAll();
        editor.RaiseEvent(new TextCompositionEventArgs("Abg") { RoutedEvent = System.Windows.UIElement.TextInputEvent });
        var expectedText = expected == CharacterCasing.Upper ? "ABG" : "abg";
        if (editor.Text == expectedText)
        {
            return;
        }

        throw new InvalidOperationException("The compiled enum source did not affect committed input.");
    }

    /// <summary>Checks live property changes and committed input in real generated controls.</summary>
    internal void Verify()
    {
        DataContext = new TextBox { CharacterCasing = CharacterCasing.Lower };
        Check(StaticEditor, CharacterCasing.Upper);
        Check(DynamicEditor, CharacterCasing.Upper);
        Check(BoundEditor, CharacterCasing.Lower);
        Check(StyledEditor, CharacterCasing.Upper);
        Resources["InputCasing"] = CharacterCasing.Lower;
        DataContext = new TextBox { CharacterCasing = CharacterCasing.Upper };
        Check(StaticEditor, CharacterCasing.Upper);
        Check(DynamicEditor, CharacterCasing.Lower);
        Check(BoundEditor, CharacterCasing.Upper);
        CheckTemplate();
        File.WriteAllText(
            "/tmp/rpf-character-casing-evidence/resource-result.txt",
            "Compiled StaticResource, DynamicResource replacement, Binding DataContext replacement, Style setter, template literal "
            + "and TemplateBinding owner change all passed actual typed-property and committed-input checks.");
    }

    /// <summary>Checks template factories retain template values and observe the owner.</summary>
    private void CheckTemplate()
    {
        if (!TemplatedEditor.ApplyTemplate() || TemplatedEditor.Template is not { } template)
        {
            throw new InvalidOperationException("The generated TextBox template was not applied.");
        }

        var literal = (TextBox)template.FindName("Literal", TemplatedEditor)!;
        var bound = (TextBox)template.FindName("Bound", TemplatedEditor)!;
        Check(literal, CharacterCasing.Lower);
        Check(bound, CharacterCasing.Upper);
        TemplatedEditor.CharacterCasing = CharacterCasing.Lower;
        Check(bound, CharacterCasing.Lower);
    }
}
