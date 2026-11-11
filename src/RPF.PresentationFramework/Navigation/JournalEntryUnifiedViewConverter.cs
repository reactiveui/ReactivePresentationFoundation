// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Combines the back and forward stacks into one list with the current page between them.</summary>
[Localizability(LocalizationCategory.NeverLocalize)]
public sealed class JournalEntryUnifiedViewConverter : Data.IMultiValueConverter
{
    /// <summary>Identifies the <c>JournalEntryPosition</c> attached property.</summary>
    public static readonly DependencyProperty JournalEntryPositionProperty = DependencyProperty.RegisterAttached(
        nameof(JournalEntryPosition),
        typeof(JournalEntryPosition),
        typeof(JournalEntryUnifiedViewConverter),
        new(JournalEntryPosition.Current));

    /// <summary>The number of source stacks expected by <see cref="Convert"/>.</summary>
    private const int StackCount = 2;

    /// <summary>Gets the position of an entry relative to the current page.</summary>
    /// <param name="element">The entry.</param>
    /// <returns>The position.</returns>
    public static JournalEntryPosition GetJournalEntryPosition(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (JournalEntryPosition)element.GetValue(JournalEntryPositionProperty)!;
    }

    /// <summary>Sets the position of an entry relative to the current page.</summary>
    /// <param name="element">The entry.</param>
    /// <param name="position">The position.</param>
    public static void SetJournalEntryPosition(DependencyObject element, JournalEntryPosition position)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(JournalEntryPositionProperty, position);
    }

    /// <summary>Combines the back and forward stacks.</summary>
    /// <param name="values">The back and forward <see cref="JournalEntryStack"/> values.</param>
    /// <param name="targetType">The binding target type.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The unified view, or null when the sources are not journal stacks.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is { Length: StackCount } && values[0] is JournalEntryStack back && values[1] is JournalEntryStack forward
            ? new UnifiedView(back, forward)
            : null;

    /// <summary>Not supported; the conversion is one way.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetTypes">The source types.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>An array containing <see cref="Data.Binding.DoNothing"/>.</returns>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => [Data.Binding.DoNothing];

    /// <summary>Enumerates forward entries, the current page and back entries.</summary>
    /// <param name="back">The back stack.</param>
    /// <param name="forward">The forward stack.</param>
    private sealed class UnifiedView(JournalEntryStack back, JournalEntryStack forward) : IEnumerable, INotifyCollectionChanged
    {
        /// <summary>The name shown for the current page.</summary>
        private const string CurrentPageName = "Current page";

        /// <summary>Stores the placeholder for the current page.</summary>
        private readonly JournalEntry _current = CreateCurrent();

        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler CollectionChanged
        {
            add
            {
                back.CollectionChanged += value;
                forward.CollectionChanged += value;
            }

            remove
            {
                back.CollectionChanged -= value;
                forward.CollectionChanged -= value;
            }
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator()
        {
            var farthestFirst = new List<JournalEntry>();
            foreach (JournalEntry entry in forward)
            {
                farthestFirst.Insert(0, entry);
            }

            foreach (var entry in farthestFirst)
            {
                SetJournalEntryPosition(entry, JournalEntryPosition.Forward);
                yield return entry;
            }

            yield return _current;
            foreach (JournalEntry entry in back)
            {
                SetJournalEntryPosition(entry, JournalEntryPosition.Back);
                yield return entry;
            }
        }

        /// <summary>Creates the current page placeholder.</summary>
        /// <returns>The placeholder.</returns>
        private static JournalEntry CreateCurrent()
        {
            var current = new JournalEntry { Name = CurrentPageName };
            SetJournalEntryPosition(current, JournalEntryPosition.Current);
            return current;
        }
    }
}
