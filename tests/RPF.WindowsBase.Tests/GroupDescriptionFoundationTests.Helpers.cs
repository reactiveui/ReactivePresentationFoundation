// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides derived public/protected clients and original-error controls.</summary>
public sealed partial class GroupDescriptionFoundationTests
{
    /// <summary>The property name shared by explicit names mutation notifications.</summary>
    private const string NamesProperty = nameof(GroupDescription.GroupNames);

    /// <summary>The property name shared by sort association and mutation notifications.</summary>
    private const string SortsProperty = nameof(GroupDescription.SortDescriptions);

    /// <summary>The property name shared by comparer notifications.</summary>
    private const string ComparerProperty = nameof(GroupDescription.CustomSort);

    /// <summary>The explicit requested grouping level.</summary>
    private const int GroupLevel = 3;

    /// <summary>The finite deadline for physical worker synchronization.</summary>
    private const int WorkerSeconds = 10;

    /// <summary>Preserves a concrete assertion about the actual public/protected client behavior.</summary>
    /// <param name="condition">The observed invariant.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Retains the exact subscriber or equality error.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The actual public operation.</param>
    /// <returns>The actual exception instance.</returns>
    private static T Expect<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T error)
        {
            return error;
        }

        throw new InvalidOperationException("The expected exception was not thrown.");
    }

    /// <summary>Exercises the canonical overridable methods and event routes.</summary>
    private sealed class Probe : GroupDescription
    {
        /// <inheritdoc/>
#nullable disable annotations
        protected override event PropertyChangedEventHandler PropertyChanged
#nullable restore annotations
        {
            add
            {
                AddCalls++;
                base.PropertyChanged += value;
            }

            remove
            {
                RemoveCalls++;
                base.PropertyChanged -= value;
                AfterRemove?.Invoke();
            }
        }

        /// <summary>Gets the names published through the actual virtual notification hook.</summary>
        public List<string?> Published { get; } = [];

        /// <summary>Gets or sets an intentional removal-accessor callback.</summary>
        public Action? AfterRemove { get; set; }

        /// <summary>Gets the exact last dispatched item.</summary>
        public object? Item { get; private set; }

        /// <summary>Gets the requested grouping level.</summary>
        public int Level { get; private set; }

        /// <summary>Gets the exact supplied culture.</summary>
        public CultureInfo? Culture { get; private set; }

        /// <summary>Gets the actual protected virtual add count.</summary>
        public int AddCalls { get; private set; }

        /// <summary>Gets the actual protected virtual remove count.</summary>
        public int RemoveCalls { get; private set; }

        /// <inheritdoc/>
#nullable disable annotations
        public override object GroupNameFromItem(object item, int level, CultureInfo culture)
#nullable restore annotations
        {
            Item = item;
            Level = level;
            Culture = culture;
            return item;
        }

        /// <summary>Calls the canonical virtual notification route with the original argument, including null.</summary>
        /// <param name="e">The actual caller argument.</param>
        public void Raise(PropertyChangedEventArgs? e) => OnPropertyChanged(e);

        /// <summary>Subscribes directly through the protected event.</summary>
        /// <param name="handler">The actual subscriber.</param>
        public void Subscribe(PropertyChangedEventHandler handler) => PropertyChanged += handler;

        /// <summary>Removes a protected-event subscriber.</summary>
        /// <param name="handler">The same subscriber.</param>
        public void Unsubscribe(PropertyChangedEventHandler handler) => PropertyChanged -= handler;

        /// <inheritdoc/>
#nullable disable annotations
        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
#nullable restore annotations
        {
            Published.Add(e?.PropertyName);
            base.OnPropertyChanged(e);
        }
    }

    /// <summary>Proves virtual matching without replacing the base policy tests.</summary>
    private sealed class MatchProbe : GroupDescription
    {
        /// <summary>Gets the number of actual overridden matches.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
#nullable disable annotations
        public override object GroupNameFromItem(object item, int level, CultureInfo culture)
#nullable restore annotations
            => item;

        /// <inheritdoc/>
#nullable disable annotations
        public override bool NamesMatch(object groupName, object itemName)
#nullable restore annotations
        {
            Calls++;
            return true;
        }
    }

    /// <summary>Records which side of public name matching actually runs user equality.</summary>
    /// <param name="answer">The deliberately asymmetric result.</param>
    /// <param name="failure">The original error, if requested.</param>
    /// <param name="callback">An optional accepted-state reentry.</param>
    private sealed class EqualityName(bool answer, Exception? failure, Action? callback)
    {
        /// <summary>Gets the actual user equality invocation count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        [SuppressMessage("Design", "SST1485", Justification = "The asymmetric user equality deliberately throws its held error to verify original exception identity.")]
        public override bool Equals(object? obj)
        {
            Calls++;
            callback?.Invoke();
            if (failure is not null)
            {
                throw failure;
            }

            return answer;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>A comparer whose invocation would expose an unauthorized callback from base storage logic.</summary>
    private sealed class ForbiddenComparer : IComparer
    {
        /// <summary>Gets the exact failure used by all forbidden user callbacks.</summary>
        public InvalidOperationException Failure { get; } = new("The base must not compare accepted comparer objects.");

        /// <summary>Gets the actual attempted user callback count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public int Compare(object? x, object? y)
        {
            Calls++;
            throw Failure;
        }

        /// <inheritdoc/>
        [SuppressMessage("Design", "SST1485", Justification = "The adversarial comparer throws if base storage unexpectedly invokes user equality.")]
        public override bool Equals(object? obj)
        {
            Calls++;
            throw Failure;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);
    }
}
