// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

public static class BindingTransferCaller
{
    public static int LatestSource()
    {
        var source = new Source { Number = 17 };
        var converter = new Converter();
        var target = new Border();
        BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, new Binding(nameof(Source.Number)) { Source = source, Converter = converter });
        converter.Callback = () => { converter.Callback = null; source.Number = 41; };
        source.Number = 23;
        return target.Height == 41 ? 31 : (int)target.Height;
    }

    private sealed class Source : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public double Number
        {
            get;
            set { field = value; PropertyChanged?.Invoke(this, new(nameof(Number))); }
        }
    }

    private sealed class Converter : IValueConverter
    {
        public Action? Callback { get; set; }
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) { Callback?.Invoke(); return value; }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value;
    }
}
