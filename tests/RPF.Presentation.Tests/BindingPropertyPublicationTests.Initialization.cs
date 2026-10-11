// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises fresh target initialization and declined effective coercion.</summary>
public sealed partial class BindingPropertyPublicationTests
{
    /// <summary>Does not acquire or duplicate target resources after coercion reenters initial attachment.</summary>
    /// <param name="action">The actual application operation during initialization.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ReplaceAction)]
    [Arguments(LiteralAction)]
    [Arguments("dispose")]
    [Arguments("refresh")]
    public async Task FreshTwoWayInitializationRetainsExactlyOwnedResources(string action)
    {
        object initial = new PayloadValue(new("default"));
        object sourceValue = new PayloadValue(new("source"));
        object literal = new PayloadValue(new(LiteralAction));
        object winner = new PayloadValue(new("winner"));
        var target = new PublicationTarget(CoercePhase);
        var property = target.CreateProperty(initial);
        var source = new Source(sourceValue);
        var replacementSource = new Source(winner);
        var definition = Define(source, false);
        var replacement = Define(replacementSource, false);
        target.Reenter = () =>
        {
            var pending = target.GetBindingExpression(property)!;
            if (action == "refresh")
            {
                pending.Refresh();
            }
            else
            {
                ApplyWinner(target, property, replacement, false, action, pending, literal);
            }
        };
        target.Armed = true;
        var expression = target.SetBinding(property, definition);
        var disposed = action == "dispose";
        var expected = action switch { ReplaceAction => winner, LiteralAction => literal, "dispose" => initial, _ => sourceValue };
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(expected);
        await Assert.That(CountPropertyObservers(target)).IsEqualTo(disposed ? 0 : 1);
        await Assert.That(CountFocusHandlers(target)).IsEqualTo(disposed ? 0 : 1);
        await Assert.That(source.Subscribers).IsEqualTo(disposed || action == ReplaceAction ? 0 : 1);
        if (action == LiteralAction)
        {
            object later = new PayloadValue(new("later literal"));
            target.SetValue(property, later);
            await Assert.That(source.Value).IsSameReferenceAs(later);
        }

        target.ClearBinding(property);
        expression.Dispose();
        await Assert.That(source.Subscribers + replacementSource.Subscribers).IsEqualTo(0);
        await Assert.That(CountPropertyObservers(target)).IsEqualTo(0);
        await Assert.That(CountFocusHandlers(target)).IsEqualTo(0);
    }

    /// <summary>Retains a valid new raw source base when coercion declines its effective publication.</summary>
    /// <param name="template">Whether the binding occupies the template layer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeclinedCoercionRetainsLatestExpressionBase(bool template)
    {
        object initial = new PayloadValue(new(InitialLabel));
        object incoming = new PayloadValue(new(IncomingLabel));
        var target = new PublicationTarget(CoercePhase);
        var property = target.CreateProperty(initial);
        var source = new Source(initial);
        _ = Attach(target, property, Define(source, template), template);
        target.Coercion = value => ReferenceEquals(value, incoming) ? DependencyProperty.UnsetValue : value;
        source.Value = incoming;
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(initial);
        await Assert.That(target.ReadBase()).IsSameReferenceAs(incoming);
        target.Coercion = null;
        target.CoerceValue(property);
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(incoming);
        target.ClearBinding(property);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Preserves a committed callback's first exception through mandatory canceled-scope cleanup.</summary>
    /// <param name="template">Whether the old expression occupies the template layer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacedPublicationStillBalancesScopeAndPreservesFirstError(bool template)
    {
        object initial = new PayloadValue(new(InitialLabel));
        object winner = new PayloadValue(new("winner"));
        var target = new PublicationTarget("metadata");
        var property = target.CreateProperty(initial);
        var source = new Source(initial);
        var replacementSource = new Source(winner);
        var replacement = Define(replacementSource, template);
        _ = Attach(target, property, Define(source, template), template);
        var primary = new InvalidOperationException("primary publication");
        var secondary = new InvalidOperationException("secondary scope cleanup");
        target.Reenter = () =>
        {
            _ = Attach(target, property, replacement, template);
            target.EndFailure = secondary;
            throw primary;
        };
        target.Armed = true;
        object incoming = new PayloadValue(new(IncomingLabel));
        var observed = Capture(() => source.Value = incoming);
        await Assert.That(observed).IsSameReferenceAs(primary);
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(winner);
        await Assert.That(target.Begins).IsEqualTo(target.Ends);
        target.ClearBinding(property);
        await Assert.That(source.Subscribers + replacementSource.Subscribers).IsEqualTo(0);
        await Assert.That(CountPropertyObservers(target)).IsEqualTo(0);
        await Assert.That(CountFocusHandlers(target)).IsEqualTo(0);
    }
}
