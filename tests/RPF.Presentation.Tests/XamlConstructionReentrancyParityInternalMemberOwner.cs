// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides ordinary setters declared on an internal root type.</summary>
internal sealed class XamlConstructionReentrancyParityInternalMemberOwner : XamlConstructionReentrancyParityTests.HiddenMemberSeedBase
{
    /// <summary>Initializes a new instance of the <see cref="XamlConstructionReentrancyParityInternalMemberOwner"/> class.</summary>
    /// <param name="state">The per-test observations.</param>
    internal XamlConstructionReentrancyParityInternalMemberOwner(XamlConstructionReentrancyParityTests.HiddenMemberState state)
        : base(state)
    {
    }

    /// <summary>Gets or sets the value through a public setter.</summary>
    public object? PublicValue
    {
        get => State.Value;
        set
        {
            State.Entries++;
            if (State.FailFirst && State.Entries == 1)
            {
                throw State.Failure;
            }

            State.Successes++;
            State.Target = this;
            State.Value = value;
        }
    }

    /// <summary>Gets the value through an internal setter.</summary>
    public object? InternalValue
    {
        get => PublicValue;
        internal set => PublicValue = value;
    }

    /// <summary>Gets the value through a private setter.</summary>
    public object? PrivateValue
    {
        get => InternalValue;
        private set => InternalValue = value;
    }

    /// <summary>Gets the collection through a public getter.</summary>
    public List<object> Items
    {
        get
        {
            State.GetterCalls++;
            State.GetterResult = State.Items;
            return State.Items;
        }
    }

    /// <summary>Gets or sets the collection through a private getter.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public setter and private getter provide the exact reflected accessor visibility tested by the writer.")]
    public List<object> PrivateItems
    {
        private get => Items;
        set
        {
            State.Items.Clear();
            State.Items.AddRange(value);
        }
    }

    /// <summary>Preserves the nonpublic setters for reflection.</summary>
    /// <param name="value">The value to assign.</param>
    internal void Preserve(object value)
    {
        PrivateValue = value;
        _ = PrivateItems;
    }
}
