using System.Windows;
using System.Windows.Controls;

namespace CompatibilityControls;

public partial class EditorCard : UserControl
{
    public static readonly DependencyProperty CaptionProperty = DependencyProperty.Register(
        nameof(Caption), typeof(string), typeof(EditorCard), new FrameworkPropertyMetadata("Editor", OnPublicPropertyChanged));

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(EditorCard),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPublicPropertyChanged));

    public EditorCard() => InitializeComponent();

    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public int PublicPropertyChanges { get; private set; }

    public void ReplaceEditorText(string value) => EditorBox.Text = value;

    public bool VerifyContract(string caption, string text) =>
        EditorCaption.Text == caption && EditorBox.Text == text && Text == text &&
        ReferenceEquals(FindName(nameof(EditorBox)), EditorBox) &&
        ReferenceEquals(EditorCaption.Foreground, Resources["CardForeground"]) && PublicPropertyChanges > 0;

    private static void OnPublicPropertyChanged(DependencyObject target, DependencyPropertyChangedEventArgs e) =>
        ((EditorCard)target).PublicPropertyChanges++;
}
