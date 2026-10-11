// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks real property callback reentry against expression base and effective ownership.</summary>
public sealed partial class BindingPropertyPublicationTests
{
    /// <summary>Retains the latest owner or target assignment after application precommit callbacks.</summary>
    /// <param name="template">Whether the binding occupies the template layer.</param>
    /// <param name="phase">The actual callback boundary.</param>
    /// <param name="action">The newer owner operation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "validate", ReplaceAction)]
    [Arguments(false, "validate", LiteralAction)]
    [Arguments(false, "validate", "dispose")]
    [Arguments(false, CoercePhase, ReplaceAction)]
    [Arguments(false, CoercePhase, LiteralAction)]
    [Arguments(false, CoercePhase, "dispose")]
    [Arguments(false, "equals", ReplaceAction)]
    [Arguments(false, "equals", LiteralAction)]
    [Arguments(false, "equals", "dispose")]
    [Arguments(false, "begin", ReplaceAction)]
    [Arguments(false, "begin", LiteralAction)]
    [Arguments(false, "begin", "dispose")]
    [Arguments(false, "evaluate", ReplaceAction)]
    [Arguments(false, "evaluate", LiteralAction)]
    [Arguments(false, "evaluate", "dispose")]
    [Arguments(true, "validate", ReplaceAction)]
    [Arguments(true, "validate", LiteralAction)]
    [Arguments(true, "validate", "dispose")]
    [Arguments(true, CoercePhase, ReplaceAction)]
    [Arguments(true, CoercePhase, LiteralAction)]
    [Arguments(true, CoercePhase, "dispose")]
    [Arguments(true, "equals", ReplaceAction)]
    [Arguments(true, "equals", LiteralAction)]
    [Arguments(true, "equals", "dispose")]
    [Arguments(true, "begin", ReplaceAction)]
    [Arguments(true, "begin", LiteralAction)]
    [Arguments(true, "begin", "dispose")]
    [Arguments(true, "evaluate", ReplaceAction)]
    [Arguments(true, "evaluate", LiteralAction)]
    [Arguments(true, "evaluate", "dispose")]
    public Task CallbackRetainsLatestOwnerAndWholeValue(bool template, string phase, string action) => RunCallbackContract(template, phase, action);

    /// <summary>Does not cancel a valid local transfer when another property or a lower layer changes.</summary>
    /// <param name="unrelated">Whether the callback changes another property instead of a lower layer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LowerOrUnrelatedWriteDoesNotCancelLocalTransfer(bool unrelated)
    {
        object initial = new PayloadValue(new(InitialLabel));
        object incoming = new PayloadValue(new(IncomingLabel));
        object lower = new PayloadValue(new("lower"));
        var target = new PublicationTarget(CoercePhase);
        var property = target.CreateProperty(initial);
        var source = new Source(initial);
        _ = Attach(target, property, Define(source, false), false);
        target.Reenter = () =>
        {
            if (unrelated)
            {
                target.Width = OtherWidth;
            }
            else
            {
                target.SetStyle(lower);
            }
        };
        target.Armed = true;
        source.Value = incoming;
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(incoming);
        target.ClearBinding(property);
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(unrelated ? initial : lower);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Keeps the newest hidden expression value through higher parent-trigger writes and clears.</summary>
    /// <param name="clearDuringCallback">Whether a higher layer is cleared instead of installed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TemplateHigherLayerPreservesNewestHiddenBase(bool clearDuringCallback)
    {
        object initial = new PayloadValue(new(InitialLabel));
        object incoming = new PayloadValue(new(IncomingLabel));
        object higher = new PayloadValue(new("higher"));
        var target = new PublicationTarget(CoercePhase);
        var property = target.CreateProperty(initial);
        var source = new Source(initial);
        _ = Attach(target, property, Define(source, true), true);
        if (clearDuringCallback)
        {
            target.SetParentTrigger(higher);
        }

        target.Reenter = () =>
        {
            if (clearDuringCallback)
            {
                target.ClearParentTrigger();
            }
            else
            {
                target.SetParentTrigger(higher);
            }
        };
        target.Armed = true;
        source.Value = incoming;
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(clearDuringCallback ? incoming : higher);
        target.ClearParentTrigger();
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(incoming);
        target.ClearBinding(property);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Preserves the original callback exception and the replacement it already installed.</summary>
    /// <param name="template">Whether the old expression occupies the template layer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacingCoercerFailureKeepsOriginalExceptionAndWinner(bool template)
    {
        object initial = new PayloadValue(new(InitialLabel));
        object winner = new PayloadValue(new("winner"));
        var target = new PublicationTarget(CoercePhase);
        var property = target.CreateProperty(initial);
        var source = new Source(initial);
        var replacementSource = new Source(winner);
        var replacement = Define(replacementSource, template);
        _ = Attach(target, property, Define(source, template), template);
        var expected = new InvalidOperationException("original coercer failure");
        target.Reenter = () =>
        {
            _ = Attach(target, property, replacement, template);
            throw expected;
        };
        target.Armed = true;
        object incoming = new PayloadValue(new(IncomingLabel));
        var actual = Capture(() => source.Value = incoming);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(winner);
        await Assert.That(target.GetBindingExpression(property)?.ParentBinding).IsSameReferenceAs(replacement);
        target.ClearBinding(property);
        await Assert.That(source.Subscribers + replacementSource.Subscribers).IsEqualTo(0);
        await Assert.That(target.Begins).IsEqualTo(target.Ends);
    }

    /// <summary>Identifies disposal after custom value equality has accepted storage.</summary>
    /// <param name="phase">The application callback boundary.</param>
    /// <param name="action">The newer owner operation.</param>
    /// <returns>Whether disposal leaves an already accepted value in place.</returns>
    private static bool DisposesAfterAcceptance(string phase, string action) => phase is "equals" or "begin" && action == "dispose";

    /// <summary>Executes the actual callback ownership contract.</summary>
    /// <param name="template">Whether the expression occupies the template layer.</param>
    /// <param name="phase">The application callback boundary.</param>
    /// <param name="action">The newer owner operation.</param>
    /// <returns>The assertion task.</returns>
    private static async Task RunCallbackContract(bool template, string phase, string action)
    {
        object initial = new PayloadValue(new(InitialLabel));
        object incoming = new PayloadValue(new(IncomingLabel));
        object literal = new PayloadValue(new(LiteralAction));
        object winner = new PayloadValue(new("winner"));
        var target = new PublicationTarget(phase);
        var property = target.CreateProperty(initial);
        var source = new Source(initial);
        var replacementSource = new Source(winner);
        var definition = Define(source, template);
        var replacement = Define(replacementSource, template);
        var expression = Attach(target, property, definition, template);
        target.Reenter = () => ApplyWinner(target, property, replacement, template, action, expression, literal);
        target.Armed = true;
        var failure = Capture(() => source.Value = incoming);
        var disposedAfterStorage = DisposesAfterAcceptance(phase, action);
        var retained = disposedAfterStorage ? incoming : initial;
        var expected = action switch { ReplaceAction => winner, LiteralAction => literal, _ => retained };
        await Assert.That(failure).IsNull();
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(expected);
        await Assert.That(target.ReadBase()).IsSameReferenceAs(expected);
        await Assert.That(target.Committed.Contains(incoming)).IsFalse();
        await Assert.That(target.Begins).IsEqualTo(target.Ends);
        await Assert.That(target.Invocations).IsEqualTo(1);
        var current = target.GetBindingExpression(property);
        await Assert.That(current?.ParentBinding).IsSameReferenceAs(action == ReplaceAction ? replacement : definition);
        if (action == LiteralAction && template)
        {
            target.ClearValue(property);
            await Assert.That(target.GetValue(property)).IsSameReferenceAs(incoming);
        }

        object later = new PayloadValue(new("later"));
        if (action == ReplaceAction)
        {
            replacementSource.Value = later;
        }
        else
        {
            source.Value = later;
        }

        await Assert.That(target.GetValue(property)).IsSameReferenceAs(action == "dispose" ? retained : later);
        target.ClearBinding(property);
        await Assert.That(source.Subscribers + replacementSource.Subscribers).IsEqualTo(0);
        await Assert.That(CountPropertyObservers(target)).IsEqualTo(0);
        await Assert.That(CountFocusHandlers(target)).IsEqualTo(0);
    }
}
