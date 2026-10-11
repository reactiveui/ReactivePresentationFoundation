// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Presentation.Tests;

/// <summary>Verifies inherited language notifications without priming the child's property cache.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class FrameworkLanguageInheritanceTests
{
    /// <summary>The language inherited through newly attached logical parents.</summary>
    private const string FrenchLanguage = "fr-FR";

    /// <summary>The attachment and removal each publish a distinct language change.</summary>
    private const int AttachmentAndRemovalChanges = 2;

    /// <summary>The custom value supplied by the parent.</summary>
    private const int ParentValue = 42;

    /// <summary>The custom local value that must mask inheritance.</summary>
    private const int LocalValue = 7;

    /// <summary>Framework elements publish the inherited language before it is read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachingUnobservedElementPublishesLanguageChange()
    {
        var parent = new StackPanel { Language = XmlLanguage.GetLanguage(FrenchLanguage) };
        var child = new LanguageElement();
        _ = parent.Children.Add(child);
        await Assert.That(child.LanguageChanges).IsEqualTo(1);
        await Assert.That(child.LastLanguage).IsEqualTo(XmlLanguage.GetLanguage(FrenchLanguage));
        parent.Children.Remove(child);
        await Assert.That(child.LanguageChanges).IsEqualTo(AttachmentAndRemovalChanges);
        await Assert.That(child.LastLanguage).IsEqualTo(XmlLanguage.GetLanguage("en-US"));
    }

    /// <summary>Framework content elements publish inherited language on logical attachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachingUnobservedContentPublishesLanguageChange()
    {
        var child = new LanguageContent();
        var parent = new ContentControl { Language = XmlLanguage.GetLanguage(FrenchLanguage), Content = child };
        await Assert.That(child.LanguageChanges).IsEqualTo(1);
        await Assert.That(child.LastLanguage).IsEqualTo(XmlLanguage.GetLanguage(FrenchLanguage));
        parent.Content = null;
        await Assert.That(child.LanguageChanges).IsEqualTo(AttachmentAndRemovalChanges);
        await Assert.That(child.LastLanguage).IsEqualTo(XmlLanguage.GetLanguage("en-US"));
    }

    /// <summary>Previously unobserved custom inherited slots retain their original default on a self-inheritance owner.</summary>
    /// <param name="preinitialized">Whether the child's custom property has already been read.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AttachingSelfInheritanceOwnerPublishesCustomPropertyChange(bool preinitialized)
    {
        var parent = new InheritedElement { Value = ParentValue };
        await Assert.That(parent.Value).IsEqualTo(ParentValue);
        var child = new InheritedElement { DataContext = new() };
        if (preinitialized)
        {
            await Assert.That(child.Value).IsEqualTo(0);
        }

        parent.Content = child;
        await Assert.That(child.ValueChanges).IsEqualTo(1);
        await Assert.That(child.PreviousValue).IsEqualTo(0);
        await Assert.That(child.PublishedValue).IsEqualTo(ParentValue);
        await Assert.That(child.Value).IsEqualTo(ParentValue);
        parent.Content = null;
        await Assert.That(child.ValueChanges).IsEqualTo(AttachmentAndRemovalChanges);
        await Assert.That(child.PreviousValue).IsEqualTo(ParentValue);
        await Assert.That(child.PublishedValue).IsEqualTo(0);
    }

    /// <summary>Local custom values mask inherited updates without producing attachment notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalCustomPropertyMasksInheritedAttachmentValue()
    {
        var parent = new InheritedElement { Value = ParentValue };
        await Assert.That(parent.Value).IsEqualTo(ParentValue);
        var child = new InheritedElement { DataContext = new(), Value = LocalValue };
        var initialChanges = child.ValueChanges;
        parent.Content = child;
        await Assert.That(child.ValueChanges).IsEqualTo(initialChanges);
        await Assert.That(child.Value).IsEqualTo(LocalValue);
    }

    /// <summary>Promotion during an earlier inherited callback preserves the later property's original value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PromotionDuringAttachmentPreservesCustomPropertyNotification()
    {
        var parent = new InheritedElement { Value = ParentValue, DataContext = new() };
        await Assert.That(parent.Value).IsEqualTo(ParentValue);
        var child = new InheritedElement { PromoteOnDataContextChange = true };
        parent.Content = child;
        await Assert.That(child.ValueChanges).IsEqualTo(1);
        await Assert.That(child.PreviousValue).IsEqualTo(0);
        await Assert.That(child.PublishedValue).IsEqualTo(ParentValue);
        await Assert.That(child.Value).IsEqualTo(ParentValue);
    }

    /// <summary>Provides a custom inheritable property on an ordinary content control.</summary>
    private sealed class InheritedElement : ContentControl
    {
        /// <summary>Identifies a custom inherited value independent of built-in language handling.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(InheritedElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Gets or sets the custom inherited value.</summary>
        internal int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets or sets whether an inherited DataContext callback promotes this owner.</summary>
        internal bool PromoteOnDataContextChange { get; set; }

        /// <summary>Gets the number of custom property notifications.</summary>
        internal int ValueChanges { get; private set; }

        /// <summary>Gets the original value in the latest notification.</summary>
        internal int PreviousValue { get; private set; }

        /// <summary>Gets the new value in the latest notification.</summary>
        internal int PublishedValue { get; private set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == DataContextProperty && PromoteOnDataContextChange)
            {
                SetCurrentValue(LanguageProperty, XmlLanguage.GetLanguage(FrenchLanguage));
            }

            if (e.Property != ValueProperty)
            {
                return;
            }

            ValueChanges++;
            PreviousValue = (int)e.OldValue;
            PublishedValue = (int)e.NewValue;
        }
    }

    /// <summary>Observes notifications without reading the inherited language dependency property.</summary>
    private sealed class LanguageElement : FrameworkElement
    {
        /// <summary>Gets the number of committed language changes.</summary>
        internal int LanguageChanges { get; private set; }

        /// <summary>Gets the language published by the latest notification.</summary>
        internal XmlLanguage? LastLanguage { get; private set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != LanguageProperty)
            {
                return;
            }

            LanguageChanges++;
            LastLanguage = (XmlLanguage)e.NewValue;
        }
    }

    /// <summary>Observes language changes on ordinary framework content.</summary>
    private sealed class LanguageContent : FrameworkContentElement
    {
        /// <summary>Gets the number of committed language changes.</summary>
        internal int LanguageChanges { get; private set; }

        /// <summary>Gets the language published by the latest notification.</summary>
        internal XmlLanguage? LastLanguage { get; private set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != LanguageProperty)
            {
                return;
            }

            LanguageChanges++;
            LastLanguage = (XmlLanguage)e.NewValue;
        }
    }
}
