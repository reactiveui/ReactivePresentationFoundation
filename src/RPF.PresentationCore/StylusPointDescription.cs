// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 StylusPointDescription.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input;

#nullable disable

/// <summary>Describes the properties that a <see cref="StylusPoint"/> supports.</summary>
public class StylusPointDescription
{
    /// <summary>The required property count.</summary>
    internal const int RequiredCountOfProperties = 3;

    /// <summary>The required X index.</summary>
    internal const int RequiredXIndex = 0;

    /// <summary>The required Y index.</summary>
    internal const int RequiredYIndex = 1;

    /// <summary>The required pressure index.</summary>
    internal const int RequiredPressureIndex = 2;

    /// <summary>The maximum supported button count.</summary>
    internal const int MaximumButtonCount = 31;

    /// <summary>The number of button properties.</summary>
    [SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve canonical mutable storage metadata.")]
    [SuppressMessage("Style", "SST1424", Justification = "Preserve canonical mutable storage metadata.")]
    private int _buttonCount;

    /// <summary>The original pressure index, or -1 when pressure is synthesized.</summary>
    [SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve canonical mutable storage metadata.")]
    [SuppressMessage("Style", "SST1424", Justification = "Preserve canonical mutable storage metadata.")]
    private int _originalPressureIndex = RequiredPressureIndex;

    /// <summary>The ordered property metadata.</summary>
    [SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve canonical mutable storage metadata.")]
    [SuppressMessage("Style", "SST1424", Justification = "Preserve canonical mutable storage metadata.")]
    private StylusPointPropertyInfo[] _stylusPointPropertyInfos;

    /// <summary>Initializes a new instance of the <see cref="StylusPointDescription"/> class with X, Y, and normal pressure.</summary>
    public StylusPointDescription()
    {
        _stylusPointPropertyInfos =
        [
            StylusPointPropertyInfoDefaults.X,
            StylusPointPropertyInfoDefaults.Y,
            StylusPointPropertyInfoDefaults.NormalPressure,
        ];
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointDescription"/> class from ordered property metadata.</summary>
    /// <param name="stylusPointPropertyInfos">The ordered property metadata.</param>
    public StylusPointDescription(IEnumerable<StylusPointPropertyInfo> stylusPointPropertyInfos)
    {
        ArgumentNullException.ThrowIfNull(stylusPointPropertyInfos);
        var infos = new List<StylusPointPropertyInfo>(stylusPointPropertyInfos);
        if (infos.Count < RequiredCountOfProperties ||
            infos[RequiredXIndex].Id != StylusPointPropertyIds.X ||
            infos[RequiredYIndex].Id != StylusPointPropertyIds.Y ||
            infos[RequiredPressureIndex].Id != StylusPointPropertyIds.NormalPressure)
        {
            throw new ArgumentException(
                "StylusPointDescription must contain at least X, Y and NormalPressure in that order.",
                nameof(stylusPointPropertyInfos));
        }

        var seenIds = new List<Guid>
        {
            StylusPointPropertyIds.X,
            StylusPointPropertyIds.Y,
            StylusPointPropertyIds.NormalPressure,
        };
        var buttonCount = 0;
        for (var index = RequiredCountOfProperties; index < infos.Count; index++)
        {
            if (seenIds.Contains(infos[index].Id))
            {
                throw new ArgumentException(
                    "StylusPointDescription cannot contain duplicate StylusPointPropertyInfos.",
                    nameof(stylusPointPropertyInfos));
            }

            if (infos[index].IsButton)
            {
                buttonCount++;
            }
            else if (buttonCount > 0)
            {
                throw new ArgumentException(
                    "When constructing a StylusPointDescription, any StylusPointPropertyInfos that represent buttons must be placed at the end of the collection.",
                    nameof(stylusPointPropertyInfos));
            }

            seenIds.Add(infos[index].Id);
        }

        if (buttonCount > MaximumButtonCount)
        {
            throw new ArgumentException(
                "StylusPointDescription supports no more than 31 buttons.",
                nameof(stylusPointPropertyInfos));
        }

        _buttonCount = buttonCount;
        _stylusPointPropertyInfos = infos.ToArray();
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointDescription"/> class and records the source pressure index.</summary>
    /// <param name="stylusPointPropertyInfos">The ordered property metadata.</param>
    /// <param name="originalPressureIndex">The source pressure index, or -1 for synthesized pressure.</param>
    internal StylusPointDescription(IEnumerable<StylusPointPropertyInfo> stylusPointPropertyInfos, int originalPressureIndex)
        : this(stylusPointPropertyInfos)
    {
        _originalPressureIndex = originalPressureIndex;
    }

    /// <summary>Gets the number of described properties.</summary>
    public int PropertyCount => _stylusPointPropertyInfos.Length;

    /// <summary>Gets the number of described button properties.</summary>
    internal int ButtonCount => _buttonCount;

    /// <summary>Gets a value indicating whether pressure came from the input data.</summary>
    internal bool ContainsTruePressure => _originalPressureIndex != -1;

    /// <summary>Gets the original pressure index.</summary>
    internal int OriginalPressureIndex => _originalPressureIndex;

    /// <summary>Determines whether the description contains a property.</summary>
    /// <param name="stylusPointProperty">The property to locate.</param>
    /// <returns>Whether the property is present.</returns>
    public bool HasProperty(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        return IndexOf(stylusPointProperty.Id) != -1;
    }

    /// <summary>Gets the metadata for a property.</summary>
    /// <param name="stylusPointProperty">The property to locate.</param>
    /// <returns>The matching property metadata.</returns>
    public StylusPointPropertyInfo GetPropertyInfo(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        return GetPropertyInfo(stylusPointProperty.Id);
    }

    /// <summary>Gets the metadata for a property identifier.</summary>
    /// <param name="guid">The property identifier.</param>
    /// <returns>The matching property metadata.</returns>
    internal StylusPointPropertyInfo GetPropertyInfo(Guid guid)
    {
        var index = IndexOf(guid);
        if (index == -1)
        {
            throw new ArgumentException("stylusPointProperty");
        }

        return _stylusPointPropertyInfos[index];
    }

    /// <summary>Gets the index of a property identifier.</summary>
    /// <param name="guid">The property identifier.</param>
    /// <returns>The property index, or -1.</returns>
    internal int GetPropertyIndex(Guid guid) => IndexOf(guid);

    /// <summary>Gets a read-only view of the ordered property metadata.</summary>
    /// <returns>The ordered property metadata.</returns>
    [SuppressMessage("Design", "CA1024", Justification = "The canonical WPF public contract exposes a method.")]
    [SuppressMessage("Style", "SST1202", Justification = "Preserve canonical source and metadata order.")]
    public ReadOnlyCollection<StylusPointPropertyInfo> GetStylusPointProperties() =>
        new(_stylusPointPropertyInfos);

    /// <summary>Gets the ordered property identifiers.</summary>
    /// <returns>The property identifiers.</returns>
    internal Guid[] GetStylusPointPropertyIds()
    {
        var result = new Guid[_stylusPointPropertyInfos.Length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = _stylusPointPropertyInfos[index].Id;
        }

        return result;
    }

    /// <summary>Gets the number of raw input integers per point.</summary>
    /// <returns>The raw input length.</returns>
    internal int GetInputArrayLengthPerPoint()
    {
        var buttonLength = _buttonCount > 0 ? 1 : 0;
        var propertyLength = _stylusPointPropertyInfos.Length - _buttonCount + buttonLength;
        if (!ContainsTruePressure)
        {
            propertyLength--;
        }

        return propertyLength;
    }

    /// <summary>Gets the required additional-data array length.</summary>
    /// <returns>The additional-data length.</returns>
    internal int GetExpectedAdditionalDataCount()
    {
        var buttonLength = _buttonCount > 0 ? 1 : 0;
        return _stylusPointPropertyInfos.Length - _buttonCount + buttonLength - RequiredCountOfProperties;
    }

    /// <summary>Gets the number of output integers per point.</summary>
    /// <returns>The output length.</returns>
    internal int GetOutputArrayLengthPerPoint()
    {
        var length = GetInputArrayLengthPerPoint();
        if (!ContainsTruePressure)
        {
            length++;
        }

        return length;
    }

    /// <summary>Gets a button's packed bit position.</summary>
    /// <param name="buttonProperty">The button property.</param>
    /// <returns>The bit position, or -1.</returns>
    internal int GetButtonBitPosition(StylusPointProperty buttonProperty)
    {
        if (!buttonProperty.IsButton)
        {
            throw new InvalidOperationException();
        }

        var buttonIndex = 0;
        for (var index = _stylusPointPropertyInfos.Length - _buttonCount; index < _stylusPointPropertyInfos.Length; index++)
        {
            if (_stylusPointPropertyInfos[index].Id == buttonProperty.Id)
            {
                return buttonIndex;
            }

            if (_stylusPointPropertyInfos[index].IsButton)
            {
                buttonIndex++;
            }
        }

        return -1;
    }

    /// <summary>Determines whether two descriptions contain compatible ordered properties.</summary>
    /// <param name="stylusPointDescription1">The first description.</param>
    /// <param name="stylusPointDescription2">The second description.</param>
    /// <returns>Whether the descriptions are compatible.</returns>
    [SuppressMessage("Style", "SST1202", Justification = "Preserve canonical source and metadata order.")]
    public static bool AreCompatible(
        StylusPointDescription stylusPointDescription1,
        StylusPointDescription stylusPointDescription2)
    {
        if (stylusPointDescription1 is null || stylusPointDescription2 is null)
        {
            throw new ArgumentNullException("stylusPointDescription");
        }

        Debug.Assert(stylusPointDescription1._stylusPointPropertyInfos.Length >= RequiredCountOfProperties, "Missing required properties");
        Debug.Assert(stylusPointDescription2._stylusPointPropertyInfos.Length >= RequiredCountOfProperties, "Missing required properties");
        if (stylusPointDescription1._stylusPointPropertyInfos.Length != stylusPointDescription2._stylusPointPropertyInfos.Length)
        {
            return false;
        }

        for (var index = RequiredCountOfProperties; index < stylusPointDescription1._stylusPointPropertyInfos.Length; index++)
        {
            if (!StylusPointPropertyInfo.AreCompatible(
                stylusPointDescription1._stylusPointPropertyInfos[index],
                stylusPointDescription2._stylusPointPropertyInfos[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates a description containing the properties shared by two descriptions.</summary>
    /// <param name="stylusPointDescription">The description used to select shared properties.</param>
    /// <param name="stylusPointDescriptionPreserveInfo">The description whose metadata is retained.</param>
    /// <returns>The common description.</returns>
    public static StylusPointDescription GetCommonDescription(
        StylusPointDescription stylusPointDescription,
        StylusPointDescription stylusPointDescriptionPreserveInfo)
    {
        ArgumentNullException.ThrowIfNull(stylusPointDescription);
        ArgumentNullException.ThrowIfNull(stylusPointDescriptionPreserveInfo);
        var commonProperties = new List<StylusPointPropertyInfo>
        {
            stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[RequiredXIndex],
            stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[RequiredYIndex],
            stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[RequiredPressureIndex],
        };

        for (var left = RequiredCountOfProperties; left < stylusPointDescription._stylusPointPropertyInfos.Length; left++)
        {
            for (var right = RequiredCountOfProperties; right < stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos.Length; right++)
            {
                if (StylusPointPropertyInfo.AreCompatible(
                    stylusPointDescription._stylusPointPropertyInfos[left],
                    stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[right]))
                {
                    commonProperties.Add(stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[right]);
                }
            }
        }

        return new(commonProperties);
    }

    /// <summary>Determines whether every property is present in another description.</summary>
    /// <param name="stylusPointDescriptionSuperset">The prospective superset.</param>
    /// <returns>Whether this description is a subset.</returns>
    public bool IsSubsetOf(StylusPointDescription stylusPointDescriptionSuperset)
    {
        ArgumentNullException.ThrowIfNull(stylusPointDescriptionSuperset);
        if (stylusPointDescriptionSuperset._stylusPointPropertyInfos.Length < _stylusPointPropertyInfos.Length)
        {
            return false;
        }

        for (var index = 0; index < _stylusPointPropertyInfos.Length; index++)
        {
            if (stylusPointDescriptionSuperset.IndexOf(_stylusPointPropertyInfos[index].Id) == -1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds a property identifier.</summary>
    /// <param name="propertyId">The property identifier.</param>
    /// <returns>The property index, or -1.</returns>
    private int IndexOf(Guid propertyId)
    {
        for (var index = 0; index < _stylusPointPropertyInfos.Length; index++)
        {
            if (_stylusPointPropertyInfos[index].Id == propertyId)
            {
                return index;
            }
        }

        return -1;
    }
}
