// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Native-backed framework content logical ownership contracts.</summary>
public sealed class FrameworkContentElementLogicalChildParityTests
{
    /// <summary>Logical mutation methods retain native visibility and raw nullable metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MutationSignaturesMatchNative()
    {
        foreach (var name in new[] { "AddLogicalChild", "RemoveLogicalChild" })
        {
            var method = typeof(FrameworkContentElement).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
            await Assert.That(method.DeclaringType).IsEqualTo(typeof(FrameworkContentElement));
            await Assert.That(method.IsFamilyOrAssembly && !method.IsStatic && !method.IsVirtual).IsTrue();
            await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
            var parameters = method.GetParameters();
            await Assert.That(parameters.Length).IsEqualTo(1);
            var parameter = parameters[0];
            await Assert.That(parameter.ParameterType).IsEqualTo(typeof(object));
            await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(new NullabilityInfoContext().Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>The owner initializes before attachment and the child initializes after attachment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttachmentAndDetachmentMatchNative()
    {
        var actual = Observe(static () =>
        {
            var rows = new List<string>();
            var parent = new Probe();
            var child = new Probe();
            parent.Initialized += (_, _) => rows.Add($"parent:{child.Parent is null}:{child.IsInitialized}");
            child.Initialized += (_, _) => rows.Add($"child:{ReferenceEquals(child.Parent, parent)}:{parent.IsInitialized}");
            parent.Add(child);
            rows.Add($"attached:{ReferenceEquals(child.Parent, parent)}");
            parent.Remove(child);
            rows.Add($"detached:{child.Parent is null}:{child.IsInitialized}");
            parent.Add(child);
            return string.Join("|", rows);
        });
        await Assert.That(actual).IsEqualTo("parent:True:False|child:True:True|attached:True|detached:True:True");
    }

    /// <summary>Removal consults the derived iterator even for unrelated content and preserves committed detachment on failure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RemovalEnumeratorEffectsMatchNative()
    {
        var actual = Observe(static () =>
        {
            var parent = new Probe();
            parent.Remove(new());
            var empty = parent.Trace;
            parent.Trace = string.Empty;
            parent.Nonempty = true;
            parent.Remove(new());
            var nonempty = parent.Trace;
            var child = new Probe();
            parent.Add(child);
            parent.Trace = string.Empty;
            parent.ThrowOnMove = true;
            var failure = "none";
            try
            {
                parent.Remove(child);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            return $"{empty}|{nonempty}|{parent.Trace}:{failure}:{child.Parent is null}";
        });
        await Assert.That(actual).IsEqualTo("get;move;|get;move;|get;move;:iterator:True");
    }

    /// <summary>Retrying committed attachment initializes a child after an inherited callback failed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SameParentRetryCompletesInitialization()
    {
        var actual = Observe(static () =>
        {
            var parent = new Probe { DataContext = "inherited" };
            var child = new Probe();
            var fail = true;
            var initialized = 0;
            child.Initialized += (_, _) => initialized++;
            child.DataContextChanged += (_, _) =>
            {
                if (!fail)
                {
                    return;
                }

                throw new InvalidOperationException("context");
            };
            var failure = "none";
            try
            {
                parent.Add(child);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            var first = $"{failure}:{ReferenceEquals(child.Parent, parent)}:{child.IsInitialized}:{initialized}";
            fail = false;
            parent.Add(child);
            parent.Add(child);
            return $"{first}|{child.IsInitialized}:{initialized}";
        });
        await Assert.That(actual).IsEqualTo("context:True:False:0|True:1");
    }

    /// <summary>Runs one native-compatible observation on its own dispatcher thread.</summary>
    /// <param name="action">The observation to execute.</param>
    /// <returns>The completed observation.</returns>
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

    /// <summary>Exposes protected mutations and records derived enumeration calls.</summary>
    private sealed class Probe : FrameworkContentElement
    {
        /// <summary>Gets or sets the observed enumeration call sequence.</summary>
        internal string Trace { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the iterator reports a child.</summary>
        internal bool Nonempty { get; set; }

        /// <summary>Gets or sets whether advancing the iterator throws.</summary>
        internal bool ThrowOnMove { get; set; }

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren
        {
            get
            {
                Trace += "get;";
                return new ProbeEnumerator(this);
            }
        }

        /// <summary>Attaches one logical child through the native protected API.</summary>
        /// <param name="child">The proposed child.</param>
        internal void Add(object child) => AddLogicalChild(child);

        /// <summary>Detaches one logical child through the native protected API.</summary>
        /// <param name="child">The removed child.</param>
        internal void Remove(object child) => RemoveLogicalChild(child);

        /// <summary>Records advancement without permitting a current-item read.</summary>
        /// <param name="owner">The probe recording calls.</param>
        private sealed class ProbeEnumerator(Probe owner) : IEnumerator
        {
            /// <inheritdoc/>
            public object Current => throw new InvalidOperationException("current");

            /// <inheritdoc/>
            public bool MoveNext()
            {
                owner.Trace += "move;";
                return owner.ThrowOnMove ? throw new InvalidOperationException("iterator") : owner.Nonempty;
            }

            /// <inheritdoc/>
            public void Reset() => throw new NotSupportedException();
        }
    }
}
