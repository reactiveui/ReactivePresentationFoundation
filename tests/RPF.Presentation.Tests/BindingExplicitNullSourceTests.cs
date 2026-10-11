// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an explicitly null source remains a source selector.</summary>
[NotInParallel]
public sealed class BindingExplicitNullSourceTests
{
    /// <summary>The inherited context value.</summary>
    private const string ContextValue = "context";

    /// <summary>The unavailable source replacement.</summary>
    private const string Fallback = "fallback";

    /// <summary>The named source selector.</summary>
    private const string SourceName = "source";

    /// <summary>The replacement for a successful null whole-source transfer.</summary>
    private const string NullReplacement = "target-null";

    /// <summary>The dispatcher owner timeout.</summary>
    private static readonly TimeSpan OwnerTimeout = TimeSpan.FromSeconds(15);

    /// <summary>Checks explicit null uses fallback while omission resolves the target context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullSourceDoesNotReadDataContext()
    {
        var result = await OnOwner(static () =>
        {
            var context = new TextBlock { Text = ContextValue };
            var omitted = new TextBlock { DataContext = context };
            var explicitNull = new TextBlock { DataContext = context };
            _ = BindingOperations.SetBinding(omitted, TextBlock.TextProperty, new Binding("Text") { FallbackValue = Fallback });
            var binding = new Binding("Text") { Source = null, FallbackValue = Fallback };
            var expression = (BindingExpression)BindingOperations.SetBinding(explicitNull, TextBlock.TextProperty, binding);
            Pump();
            var initial = explicitNull.Text;
            explicitNull.DataContext = new TextBlock { Text = "replacement" };
            Pump();
            return (omitted.Text, Initial: initial, Current: explicitNull.Text, expression.DataItem, Serializes: binding.ShouldSerializeSource());
        });
        await Assert.That(result.Text).IsEqualTo(ContextValue);
        await Assert.That(result.Initial).IsEqualTo(Fallback);
        await Assert.That(result.Current).IsEqualTo(Fallback);
        await Assert.That(result.DataItem).IsNull();
        await Assert.That(result.Serializes).IsFalse();
    }

    /// <summary>Checks conflicting selectors reject explicit null in either assignment order.</summary>
    /// <param name="relative">Whether the other selector is RelativeSource.</param>
    /// <param name="nullFirst">Whether Source is assigned first.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NullSourceConflictsWithOtherSelectors(bool relative, bool nullFirst)
    {
        var binding = new Binding();
        Action select = relative ? () => binding.RelativeSource = RelativeSource.Self : () => binding.ElementName = SourceName;
        if (nullFirst)
        {
            binding.Source = null;
            await Assert.That(select).Throws<InvalidOperationException>();
        }
        else
        {
            select();
            await Assert.That(() => binding.Source = null).Throws<InvalidOperationException>();
        }
    }

    /// <summary>Checks resetting Source to UnsetValue restores implicit context selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsetValueClearsExplicitSource()
    {
        var result = await OnOwner(static () =>
        {
            var binding = new Binding("Text") { Source = null };
            binding.Source = DependencyProperty.UnsetValue;
            var source = binding.Source;
            var serializes = binding.ShouldSerializeSource();
            var target = new TextBlock { DataContext = new TextBlock { Text = ContextValue } };
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            Pump();
            return (source, serializes, target.Text);
        });
        await Assert.That(result.source).IsNull();
        await Assert.That(result.serializes).IsFalse();
        await Assert.That(result.Text).IsEqualTo(ContextValue);
    }

    /// <summary>Checks a cleared selector retains WPF's internal-source conflict state.</summary>
    /// <param name="relative">Whether the cleared selector is RelativeSource.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearedSelectorRejectsNullSource(bool relative)
    {
        var binding = new Binding();
        if (relative)
        {
            binding.RelativeSource = RelativeSource.Self;
            binding.RelativeSource = null;
        }
        else
        {
            binding.ElementName = SourceName;
            binding.ElementName = null;
        }

        await Assert.That(() => binding.Source = null).Throws<InvalidOperationException>();
        await Assert.That(binding.Source).IsNull();
        await Assert.That(binding.ShouldSerializeSource()).IsFalse();
    }

    /// <summary>Checks assigning a null selector on a fresh definition still establishes internal-source state.</summary>
    /// <param name="selector">The selector cleared on a fresh binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("name")]
    [Arguments("relative")]
    [Arguments(SourceName)]
    public async Task ClearingFreshSelectorRejectsLaterSelectors(string selector)
    {
        var binding = new Binding();
        if (selector == "name")
        {
            binding.ElementName = null;
        }
        else if (selector == "relative")
        {
            binding.RelativeSource = null;
        }
        else
        {
            binding.Source = DependencyProperty.UnsetValue;
        }

        await Assert.That(() => binding.Source = null).Throws<InvalidOperationException>();
        await Assert.That(() => binding.ElementName = SourceName).Throws<InvalidOperationException>();
        await Assert.That(() => binding.RelativeSource = RelativeSource.Self).Throws<InvalidOperationException>();
    }

    /// <summary>Checks empty names remain explicit selectors and reject null Source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyElementNameConflictsWithNullSource()
    {
        var binding = new Binding { ElementName = string.Empty };
        await Assert.That(() => binding.Source = null).Throws<InvalidOperationException>();
    }

    /// <summary>Checks an explicit null whole-source binding transfers null and applies target-null substitution.</summary>
    /// <param name="path">The whole-source path syntax.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    public async Task WholeNullSourceUsesTargetNullValue(string path)
    {
        var value = await OnOwner(() =>
        {
            var target = new TextBlock { DataContext = ContextValue };
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(path) { Source = null, FallbackValue = Fallback, TargetNullValue = NullReplacement });
            Pump();
            return target.Text;
        });
        await Assert.That(value).IsEqualTo(NullReplacement);
    }

    /// <summary>Checks explicit null overrides the parent context when binding DataContext itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullSourceDoesNotReadParentDataContext()
    {
        var value = await OnOwner(static () =>
        {
            var parent = new StackPanel { DataContext = new TextBlock { Text = ContextValue } };
            var target = new StackPanel();
            _ = parent.Children.Add(target);
            _ = BindingOperations.SetBinding(target, FrameworkElement.DataContextProperty, new Binding("Text") { Source = null, FallbackValue = Fallback });
            Pump();
            return target.DataContext;
        });
        await Assert.That(value).IsEqualTo(Fallback);
    }

    /// <summary>Checks explicit null also overrides a framework content element's own context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentTargetDoesNotReadDataContext()
    {
        var value = await OnOwner(static () =>
        {
            var target = new System.Windows.Documents.Run { DataContext = new TextBlock { Text = ContextValue } };
            _ = BindingOperations.SetBinding(target, System.Windows.Documents.Run.TextProperty, new Binding("Text") { Source = null, FallbackValue = Fallback });
            Pump();
            return target.Text;
        });
        await Assert.That(value).IsEqualTo(Fallback);
    }

    /// <summary>Checks an ordinary nonvisual target accepts explicit null without requiring a mentor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualTargetAcceptsNullSource()
    {
        var value = await OnOwner(static () =>
        {
            var target = new DependencyObject();
            var property = DependencyProperty.RegisterAttached($"NullSource{Guid.NewGuid():N}", typeof(string), typeof(BindingExplicitNullSourceTests), new("default"));
            _ = BindingOperations.SetBinding(target, property, new Binding("Text") { Source = null, FallbackValue = Fallback });
            Pump();
            return target.GetValue(property);
        });
        await Assert.That(value).IsEqualTo(Fallback);
    }

    /// <summary>Processes queued binding work.</summary>
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>Runs a scenario on its own dispatcher thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The observations.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            owner.SetApartmentState(ApartmentState.STA);
        }

        owner.Start();
        var result = await completion.Task.WaitAsync(OwnerTimeout);
        if (!owner.Join(OwnerTimeout))
        {
            throw new TimeoutException("The binding dispatcher owner did not finish.");
        }

        return result;
    }
}
