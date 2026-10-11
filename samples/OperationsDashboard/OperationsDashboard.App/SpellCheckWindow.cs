// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace OperationsDashboard.App;

/// <summary>Demonstrates spelling checks in plain and rich text editors.</summary>
public sealed class SpellCheckWindow : Window
{
    /// <summary>The editable example sentence.</summary>
    private const string ExampleText = "the dgo cat";

    private readonly TextBox _plain = new() { Name = "SpellingPlain", Text = ExampleText, FontSize = 18, Background = Brushes.White, Foreground = Brushes.Black, Margin = new Thickness(0, 4, 0, 12) };
    private readonly RichTextBox _rich = new() { Name = "SpellingRich", FontSize = 18, Background = Brushes.White, Foreground = Brushes.Black, Height = 100, Margin = new Thickness(0, 4, 0, 12) };
    private readonly TextBlock _status = new() { Name = "SpellingStatus", Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };

    /// <summary>Initializes the spelling example.</summary>
    public SpellCheckWindow()
    {
        Title = "Nexus Operations · spelling example";
        Width = 760;
        Height = 500;
        Background = Brushes.WhiteSmoke;
        var language = XmlLanguage.GetLanguage("en-US");
        _plain.Language = language;
        _rich.Language = language;
        SpellCheck.SetIsEnabled(_plain, true);
        SpellCheck.SetIsEnabled(_rich, true);
        _rich.Document = CreateDocument();

        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = "Spelling in plain and rich text", FontSize = 22, Foreground = Brushes.Black });
        panel.Children.Add(new TextBlock { Text = "Edit either sentence or use the context menu. Suggestions depend on the installed dictionary.", Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) });
        panel.Children.Add(new TextBlock { Text = "Plain text", Foreground = Brushes.Black });
        panel.Children.Add(_plain);
        panel.Children.Add(new TextBlock { Text = "Rich text", Foreground = Brushes.Black });
        panel.Children.Add(_rich);
        var actions = new WrapPanel();
        AddAction(actions, "Check spelling", CheckSpelling);
        AddAction(actions, "Correct first", CorrectFirst);
        AddAction(actions, "Ignore first", IgnoreFirst);
        AddAction(actions, "Reset spelling", ResetSpelling);
        AddAction(actions, "Switch plain direction", SwitchPlainDirection);
        AddAction(actions, "Try photo", TryPhoto);
        AddAction(actions, "Try similar letters", TrySimilarLetters);
        panel.Children.Add(actions);
        panel.Children.Add(_status);
        Content = panel;
        _status.Text = "Choose Check spelling to inspect the first error in each editor.";
    }

    internal TextBox PlainEditor => _plain;

    internal RichTextBox RichEditor => _rich;

    internal string Status => _status.Text;

    private static FlowDocument CreateDocument() => new(new Paragraph(new Run(ExampleText)));

    private static void AddAction(Panel panel, string text, RoutedEventHandler handler)
    {
        var button = new Button { Content = text, Foreground = Brushes.Black, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(8, 4, 8, 4) };
        button.Click += handler;
        panel.Children.Add(button);
    }

    private SpellingError? FirstPlainError()
    {
        int index = _plain.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward);
        return index < 0 ? null : _plain.GetSpellingError(index);
    }

    private SpellingError? FirstRichError()
    {
        var position = _rich.GetNextSpellingErrorPosition(_rich.Document.ContentStart, LogicalDirection.Forward);
        return position is null ? null : _rich.GetSpellingError(position);
    }

    private static string Describe(SpellingError? error)
    {
        if (error is null)
        {
            return "No error found (a dictionary may be unavailable)";
        }

        string suggestion = error.Suggestions.FirstOrDefault() ?? "no suggestion";
        return $"First suggestion: {suggestion}";
    }

    private void CheckSpelling(object? sender, RoutedEventArgs e) => _status.Text = $"Plain: {Describe(FirstPlainError())} · Rich: {Describe(FirstRichError())}";

    private void SwitchPlainDirection(object? sender, RoutedEventArgs e) => _plain.FlowDirection =
        _plain.FlowDirection == FlowDirection.LeftToRight ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private void TryPhoto(object? sender, RoutedEventArgs e)
    {
        _plain.Text = "photo";
        _rich.Document = new FlowDocument(new Paragraph(new Run("photo")));
        CheckSpelling(sender, e);
    }

    private void TrySimilarLetters(object? sender, RoutedEventArgs e)
    {
        _plain.Text = "ooo";
        _rich.Document = new FlowDocument(new Paragraph(new Run("ooo")));
        CheckSpelling(sender, e);
    }

    private void CorrectFirst(object? sender, RoutedEventArgs e)
    {
        Correct(FirstPlainError());
        Correct(FirstRichError());
        CheckSpelling(sender, e);
    }

    private static void Correct(SpellingError? error)
    {
        if (error?.Suggestions.FirstOrDefault() is { } suggestion)
        {
            error.Correct(suggestion);
        }
    }

    private void IgnoreFirst(object? sender, RoutedEventArgs e)
    {
        FirstPlainError()?.IgnoreAll();
        FirstRichError()?.IgnoreAll();
        CheckSpelling(sender, e);
    }

    private void ResetSpelling(object? sender, RoutedEventArgs e)
    {
        SpellCheck.SetIsEnabled(_plain, false);
        SpellCheck.SetIsEnabled(_rich, false);
        _plain.Text = ExampleText;
        _rich.Document = CreateDocument();
        SpellCheck.SetIsEnabled(_plain, true);
        SpellCheck.SetIsEnabled(_rich, true);
        CheckSpelling(sender, e);
    }
}
