// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks representative property registrations for the grid.</summary>
public sealed class DataGridPropertyRegistrationTests
{
    /// <summary>Registration retains the property types and defaults for reference and value types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationRetainsTypesAndDefaults()
    {
        await Assert.That(DataGrid.AutoGenerateColumnsProperty.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(DataGrid.AutoGenerateColumnsProperty.DefaultMetadata.DefaultValue is true).IsTrue();
        await Assert.That(DataGrid.AlternatingRowBackgroundProperty.PropertyType).IsEqualTo(typeof(Brush));
        await Assert.That(DataGrid.AlternatingRowBackgroundProperty.DefaultMetadata.DefaultValue).IsNull();
        await Assert.That(DataGrid.SelectionModeProperty.PropertyType).IsEqualTo(typeof(DataGridSelectionMode));
        await Assert.That(DataGrid.SelectionModeProperty.DefaultMetadata.DefaultValue).IsEqualTo(DataGridSelectionMode.Extended);
        await Assert.That(DataGrid.CurrentCellProperty.PropertyType).IsEqualTo(typeof(DataGridCellInfo));
        await Assert.That(DataGrid.CurrentItemProperty.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(DataGrid.CurrentItemProperty.DefaultMetadata.DefaultValue).IsNull();
        await Assert.That(DataGrid.NewItemMarginProperty.PropertyType).IsEqualTo(typeof(Thickness));
        await Assert.That(DataGrid.NewItemMarginProperty.DefaultMetadata.DefaultValue).IsEqualTo(default(Thickness));
        await Assert.That(DataGrid.NewItemMarginProperty.ReadOnly).IsTrue();
    }
}
