// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Guards the allocation of the transfer of a multi-binding whose sources report no errors.</summary>
[NotInParallel]
public sealed class MultiBindingTransferAllocationTests
{
    /// <summary>The text of the sources.</summary>
    private const string FirstText = "first";

    /// <summary>The number of child bindings.</summary>
    private const int Children = 8;

    /// <summary>The transfers that warm the path up before measuring.</summary>
    private const int WarmUp = 200;

    /// <summary>The transfers that are measured.</summary>
    private const int Transfers = 2_000;

    /// <summary>
    /// The largest allocation per transfer, in bytes. A transfer of eight children allocated more than 850 bytes while each child created a list
    /// for the errors that its source did not report.
    /// </summary>
    private const double TransferBound = 400;

    /// <summary>
    /// The largest allocation of one attach and one clear of eight children without a path, in bytes. The children allocated 15,200 bytes while each
    /// observer held seven arrays and a dictionary for its path segments, and 13,050 bytes with one array of slots and no dictionary.
    /// </summary>
    private const double AttachBound = 14_000;

    /// <summary>A transfer of a multi-binding does not create an error list for a child whose source reports no errors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransferWithoutErrorSourcesStaysBelowTheBound()
    {
        var target = new TextBlock();
        var sources = new Source[Children];
        var definition = new MultiBinding { Converter = new FirstValueConverter() };
        for (var index = 0; index < Children; index++)
        {
            sources[index] = new() { Text = FirstText };
            definition.Bindings.Add(new Binding(nameof(Source.Text)) { Source = sources[index] });
        }

        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);
        for (var index = 0; index < WarmUp; index++)
        {
            expression.UpdateTarget();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Transfers; index++)
        {
            expression.UpdateTarget();
        }

        var perTransfer = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Transfers;
        await Assert.That(target.Text).IsEqualTo(FirstText);
        await Assert.That(perTransfer).IsLessThan(TransferBound);
        GC.KeepAlive(sources);
    }

    /// <summary>Attaching a multi-binding and clearing it again does not allocate the arrays and the dictionary that a child without a path never uses.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachAndClearStaysBelowTheBound()
    {
        var target = new TextBlock();
        var definition = new MultiBinding { Converter = new FirstValueConverter() };
        for (var index = 0; index < Children; index++)
        {
            definition.Bindings.Add(new Binding { Source = FirstText });
        }

        for (var index = 0; index < WarmUp; index++)
        {
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);
            BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Transfers; index++)
        {
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);
            BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        }

        var perAttach = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Transfers;
        await Assert.That(perAttach).IsLessThan(AttachBound);
    }

    /// <summary>A child whose source reports errors still publishes them on the target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorsOfAChildSourceStillReachTheTarget()
    {
        var target = new TextBlock();
        var source = new ErrorSource { Text = FirstText };
        var definition = new MultiBinding { Converter = new FirstValueConverter() };
        definition.Bindings.Add(new Binding(nameof(ErrorSource.Text)) { Source = source });
        definition.Bindings.Add(new Binding(nameof(ErrorSource.Text)) { Source = new Source { Text = "second" } });
        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        source.Report("broken");
        expression.UpdateTarget();
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        source.Report(null);
        expression.UpdateTarget();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
    }

    /// <summary>Supplies one notifying text member.</summary>
    private class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the text.</summary>
        public string? Text
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Text)));
            }
        }
    }

    /// <summary>Supplies a text member with an error that the test sets.</summary>
    private sealed class ErrorSource : Source, INotifyDataErrorInfo
    {
        /// <summary>The current error, or null.</summary>
        private string? _error;

        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        /// <inheritdoc/>
        public bool HasErrors => _error is not null;

        /// <inheritdoc/>
        public System.Collections.IEnumerable GetErrors(string? propertyName) => _error is null ? Array.Empty<string>() : new[] { _error };

        /// <summary>Sets the error of the text member and announces it.</summary>
        /// <param name="error">The error, or null for none.</param>
        public void Report(string? error)
        {
            _error = error;
            ErrorsChanged?.Invoke(this, new(nameof(Text)));
        }
    }

    /// <summary>Returns the first child value.</summary>
    private sealed class FirstValueConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
