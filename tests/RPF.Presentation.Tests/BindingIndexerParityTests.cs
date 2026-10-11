// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF indexer paths through public binding operations.</summary>
public sealed class BindingIndexerParityTests
{
    /// <summary>The first source value.</summary>
    private const string FirstText = "first";

    /// <summary>The second source value.</summary>
    private const string SecondText = "second";

    /// <summary>The value returned by a keyed indexer.</summary>
    private const string IndexedText = "value";

    /// <summary>The path using one typed indexer argument.</summary>
    private const string ParameterizedPath = "[(0)]";

    /// <summary>The fallback when an indexed value is unavailable.</summary>
    private const string MissingText = "missing";

    /// <summary>The value transferred after a source change.</summary>
    private const string UpdatedText = "new value";

    /// <summary>The initial value of a collection-only indexer.</summary>
    private const string InitialText = "initial";

    /// <summary>The value returned for a mismatched key.</summary>
    private const string UnexpectedText = "unexpected";

    /// <summary>The integer key used by typed indexer fixtures.</summary>
    private const int NumericKey = 2;

    /// <summary>The literal key containing a comma.</summary>
    private const string CommaKey = "left,right";

    /// <summary>The dictionary key updated by the target.</summary>
    private const string DictionaryKey = "key";

    /// <summary>The indexer path to the dictionary key.</summary>
    private const string DictionaryKeyPath = "[key]";

    /// <summary>The path to a property on the first indexed item.</summary>
    private const string IndexedTextPath = "[0].Text";

    /// <summary>Reads default indexers with the forms accepted by WPF.</summary>
    /// <param name="path">The indexer path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("[0]")]
    [Arguments("Item[0]")]
    [Arguments(".[0]")]
    public async Task ReadsListIndexers(string path)
    {
        var source = new List<string> { FirstText };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(path) { Source = source });

        await Assert.That(target.Text).IsEqualTo(FirstText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Reads indexed array elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsArrayIndexers()
    {
        string[] source = [FirstText, SecondText];
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[1]") { Source = source });

        await Assert.That(target.Text).IsEqualTo(SecondText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Reads a dictionary key containing an escaped separator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsEscapedDictionaryKey()
    {
        var source = new Dictionary<string, string> { [CommaKey] = IndexedText };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[left^,right]") { Source = source });

        await Assert.That(target.Text).IsEqualTo(IndexedText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Uses the actual parameter type to select an indexer overload.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsTypedPathParameters()
    {
        var source = new OverloadedIndexer();
        var numericTarget = new TextBlock();
        var textTarget = new TextBlock();
        using var numericExpression = BindingOperations.SetBinding(numericTarget, TextBlock.TextProperty, new Binding
        {
            Source = source,
            Path = new(ParameterizedPath, NumericKey),
        });
        using var textExpression = BindingOperations.SetBinding(textTarget, TextBlock.TextProperty, new Binding
        {
            Source = source,
            Path = new(ParameterizedPath, "2"),
        });

        await Assert.That(numericTarget.Text).IsEqualTo("number");
        await Assert.That(textTarget.Text).IsEqualTo("text");
    }

    /// <summary>Preserves current-item selection after converter normalization removes a leading dot.</summary>
    /// <param name="path">The explicit or implicit indexer path.</param>
    /// <param name="expected">The value transferred from the current item, or fallback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("[(Int32)0]", FirstText)]
    [Arguments(".[(Int32)0]", MissingText)]
    public async Task ConvertedIndexerRetainsCurrentItemPolicy(string path, string expected)
    {
        var converter = new PropertyPathConverter();
        var converted = (PropertyPath)converter.ConvertFrom(new IntegerTypeResolver(), CultureInfo.InvariantCulture, path);
        var view = new CollectionView(new List<List<string>> { new() { FirstText } });
        _ = view.MoveCurrentToFirst();
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
        {
            Source = view,
            Path = converted,
            FallbackValue = MissingText,
        });

        await Assert.That(converted.Path).IsEqualTo(ParameterizedPath);
        await Assert.That(target.Text).IsEqualTo(expected);
    }

    /// <summary>Explicit current-item selection follows currency even when the source is itself indexed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitCurrentItemIndexerFollowsCurrency()
    {
        var first = new ObservableCollection<string> { FirstText };
        var second = new ObservableCollection<string> { SecondText };
        var source = new ObservableCollection<ObservableCollection<string>> { first, second };
        var view = CollectionViewSource.GetDefaultView(source);
        _ = view.MoveCurrentToFirst();
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("/[0]") { Source = source });

        var initial = target.Text;
        _ = view.MoveCurrentToNext();
        first[0] = UnexpectedText;
        var moved = target.Text;
        second[0] = UpdatedText;

        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(moved).IsEqualTo(SecondText);
        await Assert.That(target.Text).IsEqualTo(UpdatedText);
    }

    /// <summary>Uses the default view of a non-enumerable list source to resolve the current dictionary indexer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListSourceIndexerUsesDefaultViewCurrency()
    {
        var source = new NonEnumerableListSource(new List<Dictionary<string, string>>
        {
            new() { [DictionaryKey] = FirstText },
            new() { [DictionaryKey] = SecondText },
        });
        var view = CollectionViewSource.GetDefaultView(source);
        _ = view.MoveCurrentToFirst();
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(DictionaryKeyPath) { Source = source });

        var initial = target.Text;
        _ = view.MoveCurrentToNext();

        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(target.Text).IsEqualTo(SecondText);
    }

    /// <summary>Preserves typed and escaped arguments when normalization makes their boundaries ambiguous.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConvertedIndexerRetainsEscapedArgumentBoundaries()
    {
        var converter = new PropertyPathConverter();
        var converted = (PropertyPath)converter.ConvertFrom(new IntegerTypeResolver(), CultureInfo.InvariantCulture, "[(Int32)2,left^,right]");
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
        {
            Source = new MultiArgumentIndexer(),
            Path = converted,
        });

        await Assert.That(converted.Path).IsEqualTo("[(0),left,right]");
        await Assert.That(target.Text).IsEqualTo(IndexedText);
    }

    /// <summary>Follows a property after an indexer and observes replacement of the indexed item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObservesPropertiesAfterIndexer()
    {
        var first = new TextBlock { Text = FirstText };
        var second = new TextBlock { Text = SecondText };
        var source = new ObservableCollection<TextBlock> { first };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(IndexedTextPath) { Source = source });

        var initial = target.Text;
        source[0] = second;
        first.Text = "old item";
        var replaced = target.Text;
        second.Text = UpdatedText;

        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(replaced).IsEqualTo(SecondText);
        await Assert.That(target.Text).IsEqualTo(UpdatedText);
    }

    /// <summary>Distinguishes a null intermediate result from a getter that fails before reading the next property.</summary>
    /// <param name="returnsNull">Whether the indexer returns null or has no element at that index.</param>
    /// <param name="expectedStatus">The status after using fallback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, BindingStatus.PathError)]
    [Arguments(false, BindingStatus.Active)]
    public async Task ChainedIndexerDistinguishesNullFromGetterFailure(bool returnsNull, BindingStatus expectedStatus)
    {
        List<TextBlock?> source = returnsNull ? [null] : [];
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(IndexedTextPath)
        {
            Source = source,
            FallbackValue = MissingText,
        });

        await Assert.That(target.Text).IsEqualTo(MissingText);
        await Assert.That(expression.Status).IsEqualTo(expectedStatus);
    }

    /// <summary>Uses fallback for a failing indexer getter and recovers through property notifications.</summary>
    /// <param name="propertyName">The property name notified after adding the item.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Item[]")]
    [Arguments("item[]")]
    [Arguments("")]
    public async Task RecoversFromOutOfRangeIndexerOnPropertyChanged(string propertyName)
    {
        var source = new NotifyingIndexer();
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[0]")
        {
            Source = source,
            FallbackValue = MissingText,
        });

        var initial = target.Text;
        var initialStatus = expression.Status;
        source.Append("available");
        source.Notify("Item");
        var afterUnrelatedNotification = target.Text;
        source.Notify(propertyName);

        await Assert.That(initial).IsEqualTo(MissingText);
        await Assert.That(initialStatus).IsEqualTo(BindingStatus.Active);
        await Assert.That(afterUnrelatedNotification).IsEqualTo(MissingText);
        await Assert.That(target.Text).IsEqualTo("available");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Reports a path error when the indexer argument cannot match the source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnmatchedIndexerReportsPathError()
    {
        var source = new List<string> { FirstText };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[invalid]")
        {
            Source = source,
            FallbackValue = MissingText,
        });

        await Assert.That(target.Text).IsEqualTo(MissingText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.PathError);
    }

    /// <summary>Ignores collection-only notifications until the target is refreshed explicitly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionChangedAloneDoesNotRefreshAnIndexer()
    {
        var source = new CollectionChangedIndexer();
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[0]") { Source = source });

        var initial = target.Text;
        source.Replace("changed");
        var afterCollectionChanged = target.Text;
        expression.UpdateTarget();

        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(afterCollectionChanged).IsEqualTo(InitialText);
        await Assert.That(target.Text).IsEqualTo("changed");
    }

    /// <summary>Uses the indexed element type when converting an explicit source update.</summary>
    /// <param name="isDictionary">Whether the indexed source is a dictionary.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TwoWayUpdateWritesTheResolvedIndexer(bool isDictionary)
    {
        const int initial = 1;
        const int edited = 2;
        var list = new List<int> { initial };
        var dictionary = new Dictionary<string, int> { [DictionaryKey] = initial };
        object source = isDictionary ? dictionary : list;
        var path = isDictionary ? DictionaryKeyPath : "[0]";
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(path)
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        var originalText = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, "2");
        var beforeUpdate = isDictionary ? dictionary[DictionaryKey] : list[0];
        expression.UpdateSource();
        var afterUpdate = isDictionary ? dictionary[DictionaryKey] : list[0];

        await Assert.That(originalText).IsEqualTo("1");
        await Assert.That(beforeUpdate).IsEqualTo(initial);
        await Assert.That(afterUpdate).IsEqualTo(edited);
        await Assert.That(expression.ResolvedSource).IsSameReferenceAs(source);
        await Assert.That(expression.ResolvedSourcePropertyName).IsEqualTo(path);
    }

    /// <summary>A failed dictionary getter still leaves its setter available for an explicit source update.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoWayUpdateAddsMissingDictionaryKey()
    {
        var source = new Dictionary<string, string>();
        var target = new TextBox();
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(DictionaryKeyPath)
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = MissingText,
        });

        var initial = target.Text;
        var initialStatus = expression.Status;
        target.SetCurrentValue(TextBox.TextProperty, UpdatedText);
        var existedBeforeUpdate = source.ContainsKey(DictionaryKey);
        expression.UpdateSource();

        await Assert.That(initial).IsEqualTo(MissingText);
        await Assert.That(initialStatus).IsEqualTo(BindingStatus.Active);
        await Assert.That(existedBeforeUpdate).IsFalse();
        await Assert.That(source[DictionaryKey]).IsEqualTo(UpdatedText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Reports the original setter exception through validation and recovers after a successful edit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoWayIndexerSetterFailureReportsValidationError()
    {
        var source = new RejectingIndexer();
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[0]")
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
        });

        target.SetCurrentValue(TextBox.TextProperty, UnexpectedText);
        expression.UpdateSource();
        var error = expression.ValidationError;
        var failedStatus = expression.Status;
        var failedValue = source[0];
        target.SetCurrentValue(TextBox.TextProperty, UpdatedText);
        expression.UpdateSource();

        await Assert.That(failedStatus).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(failedValue).IsEqualTo(InitialText);
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.RuleInError).IsTypeOf<ExceptionValidationRule>();
        await Assert.That(error.Exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(expression.HasValidationError).IsFalse();
        await Assert.That(source[0]).IsEqualTo(UpdatedText);
    }

    /// <summary>Permits reading a getter-only indexer and rejects a TwoWay binding to it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadOnlyIndexerRejectsTwoWayAttach()
    {
        var source = new CollectionChangedIndexer();
        var target = new TextBox();
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[0]")
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });

        await Assert.That(target.Text).IsEqualTo(InitialText);
        var editTarget = new TextBox();
        await Assert.That(() => BindingOperations.SetBinding(editTarget, TextBox.TextProperty, new Binding("[0]")
        {
            Source = source,
            Mode = BindingMode.TwoWay,
        })).Throws<InvalidOperationException>();
    }

    /// <summary>Refreshes from the new data context and detaches from the previous indexer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndexerFollowsDataContextReplacement()
    {
        var first = new ObservableCollection<string> { FirstText };
        var second = new ObservableCollection<string> { SecondText };
        var target = new TextBlock { DataContext = first };
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[0]"));

        var initial = target.Text;
        target.DataContext = second;
        first[0] = "old context";
        var replaced = target.Text;
        second[0] = UpdatedText;

        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(replaced).IsEqualTo(SecondText);
        await Assert.That(target.Text).IsEqualTo(UpdatedText);
    }

    /// <summary>Provides distinguishable indexer overloads.</summary>
    public sealed class OverloadedIndexer
    {
        /// <summary>Gets the numeric indexer value.</summary>
        /// <param name="key">The numeric key.</param>
        /// <returns>The value for the key.</returns>
        public string this[int key] => key == NumericKey ? "number" : UnexpectedText;

        /// <summary>Gets the text indexer value.</summary>
        /// <param name="key">The text key.</param>
        /// <returns>The value for the key.</returns>
        public string this[string key] => key == "2" ? "text" : UnexpectedText;
    }

    /// <summary>Provides an indexer that can throw until its underlying list grows.</summary>
    public sealed class NotifyingIndexer : INotifyPropertyChanged
    {
        /// <summary>The values accessible through the indexer.</summary>
        private readonly List<string> _values = [];

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the value at the index.</summary>
        /// <param name="index">The zero-based index.</param>
        /// <returns>The indexed value.</returns>
        public string this[int index] => _values[index];

        /// <summary>Adds a value without raising an event.</summary>
        /// <param name="value">The value to add.</param>
        internal void Append(string value) => _values.Add(value);

        /// <summary>Raises a property change.</summary>
        /// <param name="propertyName">The notified property name.</param>
        internal void Notify(string propertyName) => PropertyChanged?.Invoke(this, new(propertyName));
    }

    /// <summary>Provides a read-only indexer that only raises collection notifications.</summary>
    public sealed class CollectionChangedIndexer : INotifyCollectionChanged
    {
        /// <summary>The values accessible through the indexer.</summary>
        private readonly string[] _values = [InitialText];

        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler? CollectionChanged;

        /// <summary>Gets the value at the index.</summary>
        /// <param name="index">The zero-based index.</param>
        /// <returns>The indexed value.</returns>
        public string this[int index] => _values[index];

        /// <summary>Replaces the first value and raises a collection notification.</summary>
        /// <param name="value">The replacement value.</param>
        internal void Replace(string value)
        {
            var previous = _values[0];
            _values[0] = value;
            CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Replace, value, previous, 0));
        }
    }

    /// <summary>Provides an indexer with two separately observable arguments.</summary>
    public sealed class MultiArgumentIndexer
    {
        /// <summary>Gets the value at the given coordinates.</summary>
        /// <param name="row">The numeric coordinate.</param>
        /// <param name="column">The text coordinate.</param>
        /// <returns>The indexed value.</returns>
        public string this[int row, string column] => row == NumericKey && column == CommaKey ? IndexedText : UnexpectedText;
    }

    /// <summary>Provides an indexer setter that rejects a particular edit.</summary>
    public sealed class RejectingIndexer
    {
        /// <summary>The indexed values.</summary>
        private readonly string[] _values = [InitialText];

        /// <summary>Gets or sets an indexed value.</summary>
        /// <param name="index">The zero-based index.</param>
        /// <returns>The indexed value.</returns>
        public string this[int index]
        {
            get => _values[index];
            set => _values[index] = value == UnexpectedText ? throw new InvalidOperationException("Rejected indexer edit.") : value;
        }
    }

    /// <summary>Exposes a list through <see cref="IListSource"/> without implementing enumeration directly.</summary>
    /// <param name="items">The items used by the default view.</param>
    public sealed class NonEnumerableListSource(IList items) : IListSource
    {
        /// <inheritdoc/>
        public bool ContainsListCollection => false;

        /// <inheritdoc/>
        public IList GetList() => items;
    }

    /// <summary>Resolves the integer type for converter inputs.</summary>
    private sealed class IntegerTypeResolver : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName == nameof(Int32) ? typeof(int) : null!;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
