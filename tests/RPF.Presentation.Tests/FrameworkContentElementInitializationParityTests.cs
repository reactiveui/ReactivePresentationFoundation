// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Native-backed nonvisual initialization lifecycle contracts.</summary>
public sealed class FrameworkContentElementInitializationParityTests
{
    /// <summary>The shared resource and inherited data value.</summary>
    private const string ResourceValue = "value";

    /// <summary>Initialization validates pairing and raises only once.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InitializationStateMachineMatchesNative()
    {
        var actual = Observe(static () =>
        {
            var element = new Probe();
            var events = 0;
            element.Initialized += (_, _) => events++;
            var before = Failure(element.EndInit);
            element.BeginInit();
            var nested = Failure(element.BeginInit);
            element.EndInit();
            var unmatched = Failure(element.EndInit);
            element.BeginInit();
            element.EndInit();
            return $"{before}|{nested}|{unmatched}|{element.IsInitialized}|{events}";
        });
        await Assert.That(actual).IsEqualTo("InvalidOperationException|InvalidOperationException|InvalidOperationException|True|1");
    }

    /// <summary>The protected hook forwards arbitrary arguments without setting initialization.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HookForwardsNullAndDoesNotInitialize()
    {
        var actual = Observe(static () =>
        {
            var element = new Probe();
            var rows = new List<string>();
            element.Initialized += (sender, args) => rows.Add($"{ReferenceEquals(sender, element)}:{args is null}:{element.IsInitialized}");
            element.Fire(null!);
            element.Fire(EventArgs.Empty);
            return string.Join("|", rows);
        });
        await Assert.That(actual).IsEqualTo("True:True:False|True:False:False");
    }

    /// <summary>Initialization commits before hooks and supports balanced reentrant initialization.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HooksObserveCommittedStateAndAllowReentrancy()
    {
        var actual = Observe(static () =>
        {
            var rows = new List<string>();
            var element = new Probe { Before = value => rows.Add($"before:{value.IsInitialized}") };
            element.Initialized += (_, args) =>
            {
                rows.Add($"event:{element.IsInitialized}:{ReferenceEquals(args, EventArgs.Empty)}");
                element.BeginInit();
                element.EndInit();
            };
            element.After = value => rows.Add($"after:{value.IsInitialized}");
            element.BeginInit();
            element.EndInit();
            return string.Join("|", rows);
        });
        await Assert.That(actual).IsEqualTo("before:True|event:True:True|after:True");
    }

    /// <summary>Event failures retain committed state and clear the pending BeginInit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EventFailureRetainsInitializedState()
    {
        var actual = Observe(static () =>
        {
            var element = new Probe();
            element.Initialized += static (_, _) => throw new InvalidOperationException("handler");
            element.BeginInit();
            var first = Failure(element.EndInit);
            return $"{first}|{element.IsInitialized}|{Failure(element.EndInit)}";
        });
        await Assert.That(actual).IsEqualTo("InvalidOperationException|True|InvalidOperationException");
    }

    /// <summary>Parent initialization precedes attachment and the child's hook.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LogicalAttachmentInitializesParentBeforeChild()
    {
        var actual = Observe(static () =>
        {
            var rows = new List<string>();
            var parent = new Probe();
            var child = new Probe();
            parent.Initialized += (_, _) => rows.Add($"parent:{child.IsInitialized}:{child.Parent is null}");
            child.Initialized += (_, _) => rows.Add($"child:{parent.IsInitialized}:{ReferenceEquals(child.Parent, parent)}");
            parent.Add(child);
            parent.Remove(child);
            parent.Add(child);
            return string.Join("|", rows);
        });
        await Assert.That(actual).IsEqualTo("parent:False:True|child:True:True");
    }

    /// <summary>Initialization deferral belongs to each element independently.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BeginInitDefersOnlyItsOwnElement()
    {
        var actual = Observe(static () =>
        {
            var parent = new Probe();
            var child = new Probe();
            parent.BeginInit();
            parent.Add(child);
            var first = $"{parent.IsInitialized}:{child.IsInitialized}";
            parent.EndInit();
            var delayed = new Probe();
            delayed.BeginInit();
            parent.Add(delayed);
            var second = delayed.IsInitialized;
            delayed.EndInit();
            return $"{first}|{second}:{delayed.IsInitialized}";
        });
        await Assert.That(actual).IsEqualTo("False:True|False:True");
    }

    /// <summary>Attachment preserves the native partial state when a hook throws.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttachmentFailuresPreserveNativePartialState()
    {
        var actual = Observe(static () =>
        {
            var parent = new Probe { Before = static _ => throw new InvalidOperationException("parent") };
            var child = new Probe();
            var first = Failure(() => parent.Add(child));
            var state = $"{parent.IsInitialized}:{child.IsInitialized}:{child.Parent is null}";
            parent.Before = null;
            parent.Add(child);
            var other = new Probe();
            var failing = new Probe { Before = static _ => throw new InvalidOperationException("child") };
            var second = Failure(() => other.Add(failing));
            return $"{first}:{state}|{child.IsInitialized}|{second}:{other.IsInitialized}:{failing.IsInitialized}:{ReferenceEquals(failing.Parent, other)}";
        });
        await Assert.That(actual).IsEqualTo("InvalidOperationException:True:False:True|True|InvalidOperationException:True:True:True");
    }

    /// <summary>Actual documents initialize through insertion and explicit bindings work before initialization.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentsAndBindingsUseTheLifecycle()
    {
        var actual = Observe(static () =>
        {
            var paragraph = new Paragraph();
            var run = new Run("text");
            var before = $"{paragraph.IsInitialized}:{run.IsInitialized}";
            paragraph.Inlines.Add(run);
            var document = new FlowDocument(paragraph);
            var bound = new Probe();
            _ = BindingOperations.SetBinding(bound, FrameworkContentElement.TagProperty, new Binding("Length") { Source = "abc" });
            var value = bound.Tag;
            bound.BeginInit();
            bound.EndInit();
            return $"{before}|{paragraph.IsInitialized}:{run.IsInitialized}:{document.IsInitialized}|{value}:{bound.Tag}";
        });
        await Assert.That(actual).IsEqualTo("False:False|True:True:True|3:3");
    }

    /// <summary>The public, protected and raw nullable contracts match native metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReflectionContractMatchesNative()
    {
        var type = typeof(FrameworkContentElement);
        await Assert.That(typeof(ISupportInitialize).IsAssignableFrom(type)).IsTrue();
        foreach (var name in new[] { "BeginInit", "EndInit" })
        {
            var method = type.GetMethod(name)!;
            await Assert.That(method.DeclaringType).IsEqualTo(type);
            await Assert.That(method.IsPublic && method.IsVirtual && !method.IsFinal).IsTrue();
            await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        }

        var hook = type.GetMethod("OnInitialized", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await Assert.That(hook.IsFamily && hook.IsVirtual && !hook.IsFinal).IsTrue();
        await Assert.That(hook.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(hook.GetParameters()[0].GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(new NullabilityInfoContext().Create(hook.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        var property = type.GetProperty("IsInitialized")!;
        var initialized = type.GetEvent("Initialized")!;
        await Assert.That(property.CanWrite).IsFalse();
        await Assert.That(property.GetCustomAttribute<EditorBrowsableAttribute>()?.State).IsEqualTo(EditorBrowsableState.Advanced);
        await Assert.That(initialized.GetCustomAttribute<EditorBrowsableAttribute>()?.State).IsEqualTo(EditorBrowsableState.Advanced);
        foreach (var accessor in new[] { initialized.AddMethod!, initialized.RemoveMethod! })
        {
            await Assert.That(accessor.IsPublic && !accessor.IsVirtual).IsTrue();
            await Assert.That(accessor.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(accessor.GetParameters()[0].GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(new NullabilityInfoContext().Create(accessor.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Ambient resources reflect dictionary presence, including empty merged dictionaries.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AmbientResourceAvailabilityMatchesNative()
    {
        var actual = Observe(static () =>
        {
            var element = new Probe();
            var query = (System.Windows.Markup.IQueryAmbient)element;
            var rows = new List<bool>
            {
                query.IsAmbientPropertyAvailable(null!),
                query.IsAmbientPropertyAvailable("Unknown"),
                query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources)),
            };
            _ = element.Resources;
            rows.Add(query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources)));
            element.Resources.MergedDictionaries.Add(new());
            rows.Add(query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources)));
            element.Resources.MergedDictionaries[0]["key"] = ResourceValue;
            rows.Add(query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources)));
            element.Resources.MergedDictionaries.Clear();
            rows.Add(query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources)));
            element.Resources["local"] = ResourceValue;
            rows.Add(query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources)));
            element.BeginInit();
            element.EndInit();
            rows.Add(query.IsAmbientPropertyAvailable(nameof(FrameworkContentElement.Resources)));
            return string.Join("|", rows);
        });
        await Assert.That(actual).IsEqualTo("True|True|False|False|True|True|False|True|True");
    }

    /// <summary>Inherited-property failures retain attachment but defer initialization until attachment retries.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InheritedPropertyFailureDefersChildInitialization()
    {
        var actual = Observe(static () =>
        {
            var parent = new Probe { DataContext = ResourceValue };
            var child = new Probe();
            var events = 0;
            child.Initialized += (_, _) => events++;
            DependencyPropertyChangedEventHandler handler = static (_, _) => throw new InvalidOperationException("inherited");
            child.DataContextChanged += handler;
            var failure = Failure(() => parent.Add(child));
            var first = $"{failure}:{ReferenceEquals(child.Parent, parent)}:{child.IsInitialized}:{events}:{child.DataContext}";
            child.DataContextChanged -= handler;
            parent.Add(child);
            return $"{first}|{child.IsInitialized}:{events}";
        });
        await Assert.That(actual).IsEqualTo("InvalidOperationException:True:False:0:value|True:1");
    }

    /// <summary>Successful detach initializes a child whose attachment failed during inheritance.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DetachInitializesChildAfterInheritedPropertyFailure()
    {
        var actual = Observe(static () =>
        {
            var parent = new Probe { DataContext = ResourceValue };
            var child = new Probe();
            var events = 0;
            var eventParentWasNull = false;
            child.Initialized += (_, _) =>
            {
                events++;
                eventParentWasNull = child.Parent is null;
            };
            DependencyPropertyChangedEventHandler handler = static (_, _) => throw new InvalidOperationException("inherited");
            child.DataContextChanged += handler;
            var failure = Failure(() => parent.Add(child));
            var before = child.IsInitialized;
            child.DataContextChanged -= handler;
            parent.Remove(child);
            return $"{failure}:{before}|{child.Parent is null}:{child.IsInitialized}:{events}:{eventParentWasNull}";
        });
        await Assert.That(actual).IsEqualTo("InvalidOperationException:False|True:True:1:True");
    }

    /// <summary>Removing handlers preserves multicast subscription order and removes the final duplicate.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EventUnsubscribePreservesMulticastOrder()
    {
        var actual = Observe(static () =>
        {
            var element = new Probe();
            var rows = new List<string>();
            EventHandler first = (_, _) => rows.Add("first");
            EventHandler second = (_, _) => rows.Add("second");
            element.Initialized += first;
            element.Initialized += second;
            element.Initialized += first;
            element.Initialized -= first;
            element.BeginInit();
            element.EndInit();
            element.Initialized -= second;
            element.Fire(EventArgs.Empty);
            element.Initialized -= first;
            element.Initialized -= first;
            var nullRemoval = Failure(() => element.Initialized -= null!);
            element.Fire(EventArgs.Empty);
            return $"{string.Join("|", rows)}:{nullRemoval}";
        });
        await Assert.That(actual).IsEqualTo("first|second|first:ArgumentNullException");
    }

    /// <summary>Both event accessors reject null delegates with the native parameter name.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EventAccessorsRejectNullHandlers()
    {
        var actual = Observe(static () =>
        {
            var element = new Probe();
            var rows = new List<string>();
            foreach (var add in new[] { true, false })
            {
                try
                {
                    if (add)
                    {
                        element.Initialized += null!;
                    }
                    else
                    {
                        element.Initialized -= null!;
                    }

                    rows.Add("accepted");
                }
                catch (ArgumentNullException exception)
                {
                    rows.Add(exception.ParamName!);
                }
            }

            return string.Join("|", rows);
        });
        await Assert.That(actual).IsEqualTo("handler|handler");
    }

    /// <summary>Captures the exception type without weakening state assertions.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception type or none.</returns>
    private static string Failure(Action action)
    {
        try
        {
            action();
            return "none";
        }
        catch (Exception exception)
        {
            return exception.GetType().Name;
        }
    }

    /// <summary>Observes native document behavior on an isolated STA thread.</summary>
    /// <param name="action">The observation.</param>
    /// <returns>The observation result.</returns>
    private static string Observe(Func<string> action)
    {
        string? result = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Exposes protected lifecycle and logical tree operations.</summary>
    private sealed class Probe : FrameworkContentElement
    {
        /// <summary>Gets or sets the observation before the base hook.</summary>
        internal Action<Probe>? Before { get; set; }

        /// <summary>Gets or sets the observation after the base hook.</summary>
        internal Action<Probe>? After { get; set; }

        /// <summary>Adds a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Add(DependencyObject child) => AddLogicalChild(child);

        /// <summary>Removes a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Remove(DependencyObject child) => RemoveLogicalChild(child);

        /// <summary>Invokes the protected initialization hook directly.</summary>
        /// <param name="args">The event arguments.</param>
        internal void Fire(EventArgs args) => OnInitialized(args);

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            Before?.Invoke(this);
            base.OnInitialized(e);
            After?.Invoke(this);
        }
    }
}
