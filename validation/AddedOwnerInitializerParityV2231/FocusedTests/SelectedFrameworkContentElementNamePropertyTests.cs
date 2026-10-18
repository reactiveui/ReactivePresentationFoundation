using System.Windows.Documents;

namespace RPF.Presentation.Tests;

public sealed class SelectedFrameworkContentElementNamePropertyTests
{
    private const string LocalName = "LocalName";
    private const string StyledName = "StyledName";
    private const string NextName = "NextName";

    /// <summary>The canonical identity and inherited name metadata apply to actual document elements.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task SharedIdentityAndMetadataApplyToDocumentContent()
    {
        var property = FrameworkContentElement.NameProperty;
        var run = new Run();
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Run));
        var descriptor = typeof(FrameworkContentElement).GetProperty(nameof(FrameworkContentElement.Name))!;
        var merge = descriptor.GetCustomAttribute<MergablePropertyAttribute>();
        var localization = descriptor.GetCustomAttribute<LocalizabilityAttribute>();
        var name = run.Name;
        var local = run.ReadLocalValue(property);
        await Assert.That(property).IsSameReferenceAs(FrameworkElement.NameProperty);
        await Assert.That(property.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(property.Name).IsEqualTo(nameof(FrameworkContentElement.Name));
        await Assert.That(metadata.DefaultValue).IsEqualTo(string.Empty);
        await Assert.That(metadata.IsAnimationProhibited).IsFalse();
        await Assert.That(metadata.Inherits || metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsRender).IsFalse();
        await Assert.That(name).IsEqualTo(string.Empty);
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(merge?.AllowMerge).IsFalse();
        await Assert.That(localization?.Category).IsEqualTo(LocalizationCategory.NeverLocalize);
    }

    /// <summary>The wrapper, raw DP setter, and style precedence share one effective value.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task LocalClearRestoresStyledNameWithoutVisualOwnerCallbacks()
    {
        var run = new Run();
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(FrameworkContentElement.NameProperty, StyledName));
        run.Style = style;
        var styled = run.Name;
        run.Name = LocalName;
        var local = run.GetValue(FrameworkContentElement.NameProperty);
        run.SetValue(FrameworkContentElement.NameProperty, NextName);
        var next = run.Name;
        run.ClearValue(FrameworkContentElement.NameProperty);
        var restored = run.Name;
        run.Style = null;
        var cleared = run.Name;
        await Assert.That(styled).IsEqualTo(StyledName);
        await Assert.That(local).IsEqualTo(LocalName);
        await Assert.That(next).IsEqualTo(NextName);
        await Assert.That(restored).IsEqualTo(StyledName);
        await Assert.That(cleared).IsEqualTo(string.Empty);
    }

}
