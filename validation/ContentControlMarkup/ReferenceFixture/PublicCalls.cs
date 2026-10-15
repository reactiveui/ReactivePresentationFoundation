using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace ContentControlMarkupFixture;

/// <summary>Genuine-reference public callers; admission policies are bounded RPF expectations.</summary>
public static class Entry
{
    /// <summary>Controls for the existing object/text/null setter independently of new markup interfaces.</summary>
    public static int ProbeExistingContentSetter()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var marker = new object();
            owner.Content = marker;
            object actual = owner.Content;
            passed &= ReferenceEquals(actual, marker);
            owner.Content = "existing text";
            passed &= Equals(owner.Content, "existing text");
            owner.Content = null;
            passed &= owner.Content is null;
        }

        return passed ? 31 : 1;
    }

    /// <summary>Checks direct ContentControl and inherited UserControl contracts without loading override types.</summary>
    public static int ProbeInheritedMetadataAndInterface()
    {
        var observations = new[] { typeof(ContentControl), typeof(UserControl) }.Select(type => new
        {
            type = type.FullName,
            implementsIAddChild = typeof(IAddChild).IsAssignableFrom(type),
            contentProperty = type.GetCustomAttribute<ContentPropertyAttribute>(inherit: true)?.Name,
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(observations));
        return observations.All(item => item.implementsIAddChild && item.contentProperty == "Content") ? 31 : 1;
    }

    /// <summary>Exercises ordinary nonnullable protected overrides through actual interface dispatch.</summary>
    public static int ProbeContentControlOverrides()
    {
        var owner = new CustomContentControl();
        return ObserveDispatch(owner, () => (owner.ChildCalls, owner.TextCalls));
    }

    /// <summary>Exercises the same ordinary overrides inherited by an actual UserControl.</summary>
    public static int ProbeUserControlOverrides()
    {
        var owner = new CustomUserControl();
        return ObserveDispatch(owner, () => (owner.ChildCalls, owner.TextCalls));
    }

    /// <summary>Tests root-approved RPF null-clearing policy, not a native-WPF null-timing assertion.</summary>
    public static int ProbeOccupiedNullClearsContent()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var child = new Border { Width = 17, Height = 11 };
            var markup = (IAddChild)owner;
            markup.AddChild(child);
            passed &= ReferenceEquals(owner.Content, child) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
            markup.AddChild(null);
            passed &= owner.Content is null && VisualTreeHelper.GetParent(child) is null;
        }

        return passed ? 31 : 1;
    }

    /// <summary>Tests the supported RPF one-nonnull-content admission policy without pinning exception text.</summary>
    public static int ProbeSecondNonNullAdmission()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var marker = new object();
            var markup = (IAddChild)owner;
            markup.AddChild(marker);
            Exception? failure = null;
            try
            {
                markup.AddChild(new object());
            }
            catch (Exception error)
            {
                failure = error;
            }

            passed &= failure is InvalidOperationException && ReferenceEquals(owner.Content, marker);
            owner.Content = null;
            var replacement = new object();
            markup.AddChild(replacement);
            passed &= ReferenceEquals(owner.Content, replacement);
        }

        return passed ? 31 : 1;
    }

    /// <summary>Preserves exact empty/whitespace/text and null in the supported RPF text path.</summary>
    public static int ProbeExactTextAndNull()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var markup = (IAddChild)owner;
            foreach (var text in new[] { "", " \t\n", "ordinary text" })
            {
                owner.Content = null;
                markup.AddText(text);
                passed &= Equals(owner.Content, text);
            }

            markup.AddText(null);
            passed &= owner.Content is null;
        }

        return passed ? 31 : 1;
    }

    /// <summary>Materializes and arranges real content visuals using existing public APIs, without a pixel claim.</summary>
    public static int ProbeExistingMaterializedVisual()
    {
        var passed = true;
        foreach (var owner in Owners())
        {
            var child = new Border { Width = 17, Height = 11 };
            owner.Content = child;
            owner.Measure(new(80, 60));
            owner.Arrange(new(0, 0, 80, 60));
            passed &= VisualTreeHelper.GetChildrenCount(owner) != 0 && ReferenceEquals(VisualTreeHelper.GetParent(child), owner) &&
                child.RenderSize.Width > 0 && child.RenderSize.Height > 0;
            owner.Content = null;
            passed &= VisualTreeHelper.GetParent(child) is null;
        }

        return passed ? 31 : 1;
    }

    private static ContentControl[] Owners() => [new ContentControl(), new UserControl()];

    private static int ObserveDispatch(ContentControl owner, Func<(int Child, int Text)> counts)
    {
        var markup = (IAddChild)owner;
        var marker = new object();
        markup.AddChild(marker);
        var afterObject = counts();
        var objectExact = ReferenceEquals(owner.Content, marker);
        markup.AddChild(null);
        var afterClear = counts();
        var cleared = owner.Content is null;
        markup.AddText("override text");
        var afterText = counts();
        var textExact = Equals(owner.Content, "override text");
        markup.AddText(null);
        var final = counts();
        var finalClear = owner.Content is null;
        Console.WriteLine(JsonSerializer.Serialize(new { owner = owner.GetType().FullName, afterObject, afterClear, afterText, final, objectExact, cleared, textExact, finalClear }, new JsonSerializerOptions { IncludeFields = true }));
        return afterObject == (1, 0) && afterClear == (2, 0) && afterText == (3, 1) && final == (4, 2) &&
            objectExact && cleared && textExact && finalClear ? 31 : 1;
    }

    private sealed class CustomContentControl : ContentControl
    {
        internal int ChildCalls { get; private set; }
        internal int TextCalls { get; private set; }
        protected override void AddChild(object value) { ChildCalls++; base.AddChild(value); }
        protected override void AddText(string text) { TextCalls++; base.AddText(text); }
    }

    private sealed class CustomUserControl : UserControl
    {
        internal int ChildCalls { get; private set; }
        internal int TextCalls { get; private set; }
        protected override void AddChild(object value) { ChildCalls++; base.AddChild(value); }
        protected override void AddText(string text) { TextCalls++; base.AddText(text); }
    }
}
