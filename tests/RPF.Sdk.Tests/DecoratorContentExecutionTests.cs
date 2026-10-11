// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes generated custom content against real current portable ownership contracts.</summary>
[NotInParallel(GeneratedFixtureConcurrency.CompilerProcess)]
public sealed partial class DecoratorContentExecutionTests
{
    /// <summary>Checks implicit and explicitly qualified custom dispatch and actual detached ownership.</summary>
    /// <param name="propertyOwner">The optional explicit declaring QName.</param>
    /// <param name="type">The actual custom base selected by the source.</param>
    /// <returns>The actual generated consumer observation.</returns>
    [Test]
    [Arguments("", "VirtualCard")]
    [Arguments("local:VirtualCard", "VirtualCard")]
    [Arguments("Decorator", "VirtualCard")]
    [Arguments("Border", "VirtualBorder")]
    public async Task GeneratedChildUsesVirtualSetterAndRealOwnership(string propertyOwner, string type)
    {
        const string child = "<TextBlock x:Name=\"Leaf\" Text=\"actual child\"/>";
        var content = propertyOwner.Length == 0 ? child : $"<{propertyOwner}.Child>{child}</{propertyOwner}.Child>";
        var markup = $"<local:{type} x:Name=\"Host\">{content}</local:{type}>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (view.Host.Writes != 1 || !ReferenceEquals(view.Host.Child, view.Leaf)) return false;
            if (!ReferenceEquals(view.Leaf.Parent, view.Host) || !ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(view.Leaf), view.Host)) return false;
            var context = new object(); view.Host.DataContext = context;
            if (!ReferenceEquals(view.Leaf.DataContext, context)) return false;
            view.Host.Child = null;
            return view.Host.Writes == 2 && view.Leaf.Parent is null && global::System.Windows.Media.VisualTreeHelper.GetParent(view.Leaf) is null;
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Delegates significant strings, whitespace CDATA and actual objects in one observable sequence.</summary>
    /// <returns>The actual custom-interface observation.</returns>
    [Test]
    public async Task GeneratedMixedContentUsesRealInterfaceInSourceOrder()
    {
        const string markup = "<local:Grid x:Name=\"Capture\">before<TextBlock x:Name=\"First\"/>between<![CDATA[  ]]><TextBlock x:Name=\"Second\"/>after</local:Grid>";
        const string verify = """
            var view = new View(); view.InitializeComponent(); var items = view.Capture.Values;
            return items.Count == 6 && Equals(items[0], "before") && ReferenceEquals(items[1], view.First)
                && Equals(items[2], "between") && Equals(items[3], "  ") && ReferenceEquals(items[4], view.Second) && Equals(items[5], "after");
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Builds custom template content through the same static interface and actual template namescope.</summary>
    /// <returns>The generated template ownership observation.</returns>
    [Test]
    public async Task CustomContentInsideARealTemplateKeepsNamesAndOwnership()
    {
        const string markup = """
            <Button x:Name="Target"><Button.Template><ControlTemplate TargetType="Button">
              <local:VirtualCard x:Name="Card"><TextBlock x:Name="TemplateLeaf" Text="template child"/></local:VirtualCard>
            </ControlTemplate></Button.Template></Button>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var template = view.Target.Template;
            if (template is null || !view.Target.ApplyTemplate()) return false;
            var card = template.FindName("Card", view.Target) as VirtualCard;
            var leaf = template.FindName("TemplateLeaf", view.Target) as global::System.Windows.Controls.TextBlock;
            return card is not null && leaf is not null && card.Writes == 1 && ReferenceEquals(card.Child, leaf)
                && ReferenceEquals(leaf.Parent, card) && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(leaf), card);
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Rejects an unrelated CLR type with an impostor Child through ordinary static C# conversion rules.</summary>
    /// <returns>The real C# diagnostic observation.</returns>
    [Test]
    public async Task CanonicalOwnerCannotTargetAnUnrelatedCustomChildProperty()
    {
        const string markup = "<local:Impostor><Decorator.Child><TextBlock/></Decorator.Child></local:Impostor>";
        var result = await BuildAndRunAsync(markup, "return true;", execute: false, strict: false);
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Diagnostics).Contains("CS0030");
    }

    /// <summary>Compiles an ordinary strict override and exercises null removal through the real base contract.</summary>
    /// <returns>The strict source and ownership observations.</returns>
    [Test]
    public async Task OrdinaryNonnullableChildOverrideCompilesAndClearsActualParents()
    {
        const string verify = """
            var card = new StrictCard(); var child = new global::System.Windows.FrameworkElement();
            card.Child = child;
            if (!ReferenceEquals(card.Child, child) || !ReferenceEquals(child.Parent, card)) return false;
            if (!ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(child), card)) return false;
            ((global::System.Windows.Controls.Decorator)card).Child = null;
            return ((global::System.Windows.Controls.Decorator)card).Child is null && child.Parent is null
                && global::System.Windows.Media.VisualTreeHelper.GetParent(child) is null;
            """;
        var result = await BuildAndRunAsync("<Decorator/>", verify, execute: true, strict: true);
        await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Diagnostics);
    }

    /// <summary>Lets an actual custom decorator reject a second object without replacing its admitted first child.</summary>
    /// <returns>The runtime admission and coherent-prefix observation.</returns>
    [Test]
    public async Task CustomDecoratorRetainsItsOwnSingleChildAdmission()
    {
        const string markup = "<local:VirtualCard x:Name=\"Host\"><TextBlock x:Name=\"First\"/><TextBlock x:Name=\"Second\"/></local:VirtualCard>";
        const string verify = """
            var view = new View();
            try { view.InitializeComponent(); return false; }
            catch (global::System.InvalidOperationException)
            {
                return view.Host.Writes == 1 && ReferenceEquals(view.Host.Child, view.First)
                    && ReferenceEquals(view.First.Parent, view.Host) && view.Second.Parent is null;
            }
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Does not silently discard significant text before the actual custom decorator validates it.</summary>
    /// <returns>The runtime text-rejection observation.</returns>
    [Test]
    public async Task CustomDecoratorReceivesSignificantTextBeforeLaterObjects()
    {
        const string markup = "<local:VirtualCard x:Name=\"Host\">not visual<TextBlock/></local:VirtualCard>";
        const string verify = """
            var view = new View();
            try { view.InitializeComponent(); return false; }
            catch (global::System.ArgumentException) { return view.Host.Writes == 0 && view.Host.Child is null; }
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Asserts actual successful compilation followed by the generated consumer's observed exit.</summary>
    /// <param name="markup">The source content.</param>
    /// <param name="verify">The actual consumer checks.</param>
    /// <returns>The asynchronous executable assertion.</returns>
    private static async Task ExecuteAsync(string markup, string verify)
    {
        var result = await BuildAndRunAsync(markup, verify, execute: true, strict: false);
        await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Diagnostics);
    }
}
