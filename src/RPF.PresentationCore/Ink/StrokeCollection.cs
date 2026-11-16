// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Ink.Serialization;
using System.Windows.Media;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Holds a collection of strokes, and edits, tests, and draws them together.</summary>
public class StrokeCollection : Collection<Stroke>, INotifyCollectionChanged, INotifyPropertyChanged
{
    /// <summary>The name of the Ink Serialized Format, which is the name of the clipboard format that holds saved strokes.</summary>
    public static readonly string InkSerializedFormat = "Ink Serialized Format";

    /// <summary>The percentage that covers the whole of a stroke.</summary>
    private const int FullPercentage = 100;

    /// <summary>The number of bytes that are read from a stream that cannot seek, at a time.</summary>
    private const int ReadBufferSize = 4096;

    /// <summary>Stores the custom property data of the collection.</summary>
    private ExtendedPropertyCollection _properties = new();

    /// <summary>Stores the subscribers to the collection changed event.</summary>
    private NotifyCollectionChangedEventHandler _collectionChanged;

    /// <summary>Stores the subscribers to the property data changed event.</summary>
    private PropertyDataChangedEventHandler _propertyDataChanged;

    /// <summary>Stores the subscribers to the strokes changed event.</summary>
    private StrokeCollectionChangedEventHandler _strokesChanged;

    /// <summary>Stores the subscribers to the property changed event.</summary>
    private PropertyChangedEventHandler _propertyChanged;

    /// <summary>Initializes a new instance of the <see cref="StrokeCollection"/> class with no strokes.</summary>
    public StrokeCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StrokeCollection"/> class that holds the strokes provided.</summary>
    /// <param name="strokes">The strokes to hold, which must not be null.</param>
    public StrokeCollection(IEnumerable<Stroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        foreach (var stroke in strokes)
        {
            Add(stroke);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="StrokeCollection"/> class from a stream in the Ink Serialized Format.</summary>
    /// <param name="stream">The stream to read, which must be readable and hold data from its position on.</param>
    public StrokeCollection(Stream stream)
        : this(Read(stream))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StrokeCollection"/> class that takes over the strokes and property data that were read from a stream.</summary>
    /// <param name="decoded">The collection that the strokes and property data were read into.</param>
    private StrokeCollection(DecodedStrokes decoded)
    {
        foreach (var stroke in decoded.Collection)
        {
            Items.Add(stroke);
        }

        _properties = decoded.Collection._properties;
    }

    /// <summary>Occurs when the collection's custom property data changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    public event PropertyDataChangedEventHandler PropertyDataChanged
    {
        add => _propertyDataChanged += value;
        remove => _propertyDataChanged -= value;
    }

    /// <summary>Occurs when strokes are added to, removed from, or replaced in the collection.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the StrokeCollectionChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the StrokeCollectionChangedEventHandler delegate identity.")]
    public event StrokeCollectionChangedEventHandler StrokesChanged
    {
        add => _strokesChanged += value;
        remove => _strokesChanged -= value;
    }

    /// <summary>Occurs when the collection changes, in the way that <see cref="INotifyCollectionChanged"/> reports.</summary>
    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => _collectionChanged += value;
        remove => _collectionChanged -= value;
    }

    /// <summary>Occurs when a property of the collection changes.</summary>
    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets the custom property data of the collection, which the Ink Serialized Format code reads and writes.</summary>
    internal ExtendedPropertyCollection ExtendedProperties => _properties;

    /// <summary>Adds the strokes of another collection to this one.</summary>
    /// <param name="strokes">The strokes to add, which must not be null.</param>
    public void Add(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        var added = new List<Stroke>(strokes.Count);
        foreach (var stroke in strokes)
        {
            ArgumentNullException.ThrowIfNull(stroke);
            Items.Add(stroke);
            added.Add(stroke);
        }

        Notify(added, [], NotifyCollectionChangedAction.Add);
    }

    /// <summary>Adds custom property data to the collection.</summary>
    /// <param name="propertyDataId">The identifier of the property data, which must not be empty.</param>
    /// <param name="propertyData">The property data, which must not be null.</param>
    public void AddPropertyData(Guid propertyDataId, object propertyData)
    {
        var previous = _properties.Set(propertyDataId, propertyData);
        OnPropertyDataChanged(new(propertyDataId, propertyData, previous));
    }

    /// <summary>Clips the strokes to a lasso, keeping only the parts inside it.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    public void Clip(IEnumerable<Point> lassoPoints) => Replace(stroke => stroke.GetClipResult(lassoPoints));

    /// <summary>Clips the strokes to bounds, keeping only the parts inside them.</summary>
    /// <param name="bounds">The bounds to clip to.</param>
    public void Clip(Rect bounds) => Replace(stroke => stroke.GetClipResult(bounds));

    /// <summary>Creates a copy of the collection with copies of its strokes.</summary>
    /// <returns>The copy.</returns>
    public virtual StrokeCollection Clone()
    {
        var clone = new StrokeCollection();
        foreach (var stroke in this)
        {
            clone.Items.Add(stroke.Clone());
        }

        clone._properties = _properties.Clone();
        return clone;
    }

    /// <summary>Reports whether the collection has custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier to find.</param>
    /// <returns>Whether the property data exists.</returns>
    public bool ContainsPropertyData(Guid propertyDataId) => _properties.Contains(propertyDataId);

    /// <summary>Draws every stroke into a drawing context.</summary>
    /// <param name="context">The drawing context to draw into.</param>
    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        foreach (var stroke in this)
        {
            stroke.Draw(context);
        }
    }

    /// <summary>Erases the parts of the strokes inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    public void Erase(IEnumerable<Point> lassoPoints) => Replace(stroke => stroke.GetEraseResult(lassoPoints));

    /// <summary>Erases the parts of the strokes that an eraser passes over along a path.</summary>
    /// <param name="eraserPath">The path the eraser follows.</param>
    /// <param name="eraserShape">The shape of the eraser.</param>
    public void Erase(IEnumerable<Point> eraserPath, StylusShape eraserShape) =>
        Replace(stroke => stroke.GetEraseResult(eraserPath, eraserShape));

    /// <summary>Erases the parts of the strokes inside bounds.</summary>
    /// <param name="bounds">The bounds to erase.</param>
    public void Erase(Rect bounds) => Replace(stroke => stroke.GetEraseResult(bounds));

    /// <summary>Gets the bounds of all the strokes.</summary>
    /// <returns>The bounds, or <see cref="Rect.Empty"/> when there are no strokes.</returns>
    public Rect GetBounds()
    {
        var bounds = Rect.Empty;
        foreach (var stroke in this)
        {
            var strokeBounds = stroke.GetBounds();
            bounds = bounds.IsEmpty ? strokeBounds : Rect.Union(bounds, strokeBounds);
        }

        return bounds;
    }

    /// <summary>Gets an incremental hit tester that selects the strokes a lasso covers.</summary>
    /// <param name="percentageWithinLasso">The percentage of a stroke that must be inside the lasso, from zero to 100.</param>
    /// <returns>The hit tester.</returns>
    public IncrementalLassoHitTester GetIncrementalLassoHitTester(int percentageWithinLasso)
    {
        StrokeAlgorithms.RequirePercentage(percentageWithinLasso);
        return new(this, percentageWithinLasso);
    }

    /// <summary>Gets an incremental hit tester that reports the strokes an eraser passes over.</summary>
    /// <param name="eraserShape">The shape of the eraser.</param>
    /// <returns>The hit tester.</returns>
    public IncrementalStrokeHitTester GetIncrementalStrokeHitTester(StylusShape eraserShape)
    {
        ArgumentNullException.ThrowIfNull(eraserShape);
        return new(this, eraserShape);
    }

    /// <summary>Gets the custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier of the property data.</param>
    /// <returns>The property data.</returns>
    public object GetPropertyData(Guid propertyDataId) => _properties.Get(propertyDataId);

    /// <summary>Gets the identifiers of the custom property data, in the order they were added.</summary>
    /// <returns>The identifiers.</returns>
    public Guid[] GetPropertyDataIds() => _properties.Ids();

    /// <summary>Gets the strokes that a lasso covers by at least a percentage of their points.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <param name="percentageWithinLasso">The percentage of a stroke that must be inside the lasso, from zero to 100.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)
    {
        StrokeAlgorithms.RequirePercentage(percentageWithinLasso);
        var polygon = StrokeAlgorithms.ToPolygon(lassoPoints);
        return Filter(stroke => stroke.HitTest(polygon, percentageWithinLasso));
    }

    /// <summary>Gets the strokes that an eraser passes over along a path.</summary>
    /// <param name="path">The path of the eraser.</param>
    /// <param name="stylusShape">The shape of the eraser.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(IEnumerable<Point> path, StylusShape stylusShape)
    {
        var points = StrokeAlgorithms.ToPositions(path);
        return Filter(stroke => stroke.HitTest(points, stylusShape));
    }

    /// <summary>Gets the strokes that a point lies within.</summary>
    /// <param name="point">The point to test.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(Point point) => Filter(stroke => stroke.HitTest(point));

    /// <summary>Gets the strokes that a circle of a diameter around a point lies within.</summary>
    /// <param name="point">The centre of the circle.</param>
    /// <param name="diameter">The diameter of the circle.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(Point point, double diameter) => Filter(stroke => stroke.HitTest(point, diameter));

    /// <summary>Gets the strokes that have at least a percentage of their points within bounds.</summary>
    /// <param name="bounds">The bounds to test.</param>
    /// <param name="percentageWithinBounds">The percentage of a stroke that must be within the bounds, from zero to 100.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(Rect bounds, int percentageWithinBounds)
    {
        StrokeAlgorithms.RequirePercentage(percentageWithinBounds);
        return Filter(stroke => stroke.HitTest(bounds, percentageWithinBounds));
    }

    /// <summary>Finds the position of a stroke in the collection.</summary>
    /// <param name="stroke">The stroke to find.</param>
    /// <returns>The zero-based position, or minus one when the stroke is not in the collection.</returns>
    public new int IndexOf(Stroke stroke) => base.IndexOf(stroke);

    /// <summary>Removes the strokes of another collection from this one.</summary>
    /// <param name="strokes">The strokes to remove, which must not be null.</param>
    public void Remove(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        var removed = new List<Stroke>();
        foreach (var stroke in strokes)
        {
            if (Items.Remove(stroke))
            {
                removed.Add(stroke);
            }
        }

        Notify([], removed, NotifyCollectionChangedAction.Remove);
    }

    /// <summary>Removes custom property data from the collection.</summary>
    /// <param name="propertyDataId">The identifier of the property data to remove.</param>
    public void RemovePropertyData(Guid propertyDataId)
    {
        var previous = _properties.Remove(propertyDataId);
        OnPropertyDataChanged(new(propertyDataId, null, previous));
    }

    /// <summary>Replaces a stroke with the strokes provided, in the stroke's position.</summary>
    /// <param name="strokeToReplace">The stroke to replace, which must be in the collection.</param>
    /// <param name="strokesToReplaceWith">The strokes to put in its place, which must not be null.</param>
    public void Replace(Stroke strokeToReplace, StrokeCollection strokesToReplaceWith)
    {
        ArgumentNullException.ThrowIfNull(strokesToReplaceWith);
        var index = IndexOf(strokeToReplace);
        if (index < 0)
        {
            throw new ArgumentException("The stroke to replace is not in the collection.", nameof(strokeToReplace));
        }

        Items.RemoveAt(index);
        var added = new List<Stroke>(strokesToReplaceWith.Count);
        foreach (var stroke in strokesToReplaceWith)
        {
            ArgumentNullException.ThrowIfNull(stroke);
            Items.Insert(index, stroke);
            index++;
            added.Add(stroke);
        }

        Notify(added, [strokeToReplace], NotifyCollectionChangedAction.Replace);
    }

    /// <summary>Replaces the strokes of one collection with the strokes of another.</summary>
    /// <param name="strokesToReplace">The strokes to replace, which must all be in the collection.</param>
    /// <param name="strokesToReplaceWith">The strokes to put in their place, which must not be null.</param>
    public void Replace(StrokeCollection strokesToReplace, StrokeCollection strokesToReplaceWith)
    {
        ArgumentNullException.ThrowIfNull(strokesToReplace);
        ArgumentNullException.ThrowIfNull(strokesToReplaceWith);
        var removed = new List<Stroke>();
        foreach (var stroke in strokesToReplace)
        {
            var index = IndexOf(stroke);
            if (index < 0)
            {
                throw new ArgumentException("A stroke to replace is not in the collection.", nameof(strokesToReplace));
            }

            Items.RemoveAt(index);
            removed.Add(stroke);
        }

        var added = new List<Stroke>(strokesToReplaceWith.Count);
        foreach (var stroke in strokesToReplaceWith)
        {
            ArgumentNullException.ThrowIfNull(stroke);
            Items.Add(stroke);
            added.Add(stroke);
        }

        Notify(added, removed, NotifyCollectionChangedAction.Reset);
    }

    /// <summary>Saves the strokes and their custom property data in the Ink Serialized Format, compressed.</summary>
    /// <param name="stream">The stream to write to, which must be writable.</param>
    public void Save(Stream stream) => Save(stream, true);

    /// <summary>Saves the strokes and their custom property data in the Ink Serialized Format.</summary>
    /// <param name="stream">The stream to write to, which must be writable.</param>
    /// <param name="compress">Whether to compress the data, which makes the output smaller and the save slower.</param>
    public virtual void Save(Stream stream, bool compress)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanWrite)
        {
            throw new ArgumentException(IsfMessages.StreamWrite, nameof(stream));
        }

        SaveIsf(stream, compress);
    }

    /// <summary>Transforms every stroke, and optionally its stylus tip.</summary>
    /// <param name="transformMatrix">The transform to apply.</param>
    /// <param name="applyToStylusTip">Whether the transform also applies to the stylus tips.</param>
    public void Transform(Matrix transformMatrix, bool applyToStylusTip)
    {
        foreach (var stroke in this)
        {
            stroke.Transform(transformMatrix, applyToStylusTip);
        }

        Notify([], [], NotifyCollectionChangedAction.Reset);
    }

    /// <summary>Adds a stroke without raising any change notification, which the Ink Serialized Format reader uses while it fills the collection.</summary>
    /// <param name="stroke">The stroke to add.</param>
    internal void AddWithoutEvent(Stroke stroke) => Items.Add(stroke);

    /// <summary>Writes the strokes in the Ink Serialized Format.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="compress">Whether to compress the data.</param>
    internal void SaveIsf(Stream stream, bool compress)
    {
        var serializer = new StrokeCollectionSerializer(this)
        {
            CurrentCompressionMode = compress ? CompressionMode.Compressed : CompressionMode.NoCompression,
        };
        serializer.EncodeISF(stream);
    }

    /// <summary>Clears the collection, notifying listeners of the removed strokes.</summary>
    protected override void ClearItems()
    {
        var removed = new List<Stroke>(this);
        base.ClearItems();
        Notify([], removed, NotifyCollectionChangedAction.Reset);
    }

    /// <summary>Inserts a stroke, notifying listeners of the added stroke.</summary>
    /// <param name="index">The position to insert at.</param>
    /// <param name="item">The stroke to insert, which must not be null.</param>
    protected override void InsertItem(int index, Stroke item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
        Notify([item], [], NotifyCollectionChangedAction.Add);
    }

    /// <summary>Raises the property changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, e);

    /// <summary>Raises the property data changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e) => _propertyDataChanged?.Invoke(this, e);

    /// <summary>Raises the strokes changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStrokesChanged(StrokeCollectionChangedEventArgs e) => _strokesChanged?.Invoke(this, e);

    /// <summary>Removes the stroke at a position, notifying listeners of the removed stroke.</summary>
    /// <param name="index">The position of the stroke to remove.</param>
    protected override void RemoveItem(int index)
    {
        var removed = this[index];
        base.RemoveItem(index);
        Notify([], [removed], NotifyCollectionChangedAction.Remove);
    }

    /// <summary>Replaces the stroke at a position, notifying listeners of the change.</summary>
    /// <param name="index">The position of the stroke to replace.</param>
    /// <param name="item">The stroke to put in its place, which must not be null.</param>
    protected override void SetItem(int index, Stroke item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var removed = this[index];
        base.SetItem(index, item);
        Notify([item], [removed], NotifyCollectionChangedAction.Replace);
    }

    /// <summary>Reads the strokes of a stream in the Ink Serialized Format.</summary>
    /// <param name="stream">The stream to read, which must be readable and hold data from its position on.</param>
    /// <returns>The strokes and property data that were read.</returns>
    private static DecodedStrokes Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
        {
            throw new ArgumentException(IsfMessages.StreamRead, nameof(stream));
        }

        var seekableStream = GetSeekableStream(stream) ?? throw new ArgumentException(IsfMessages.DataLength, nameof(stream));
        var collection = new StrokeCollection();
        new StrokeCollectionSerializer(collection).DecodeISF(seekableStream);
        return new(collection);
    }

    /// <summary>Gets a stream that holds the data of a stream that may not seek, so that the reader can look at it more than once.</summary>
    /// <param name="stream">The stream to read, which must be readable.</param>
    /// <returns>The stream itself when it can seek, or a copy of its data when it cannot, or null when there is nothing to read.</returns>
    private static Stream GetSeekableStream(Stream stream)
    {
        if (stream.CanSeek)
        {
            return stream.Length - stream.Position < 1 ? null : stream;
        }

        var copy = new MemoryStream();
        var buffer = new byte[ReadBufferSize];
        var count = ReadBufferSize;
        while (count == ReadBufferSize)
        {
            count = stream.Read(buffer, 0, ReadBufferSize);
            copy.Write(buffer, 0, count);
        }

        copy.Position = 0;
        return copy;
    }

    /// <summary>Replaces every item with the items that a function returns for it.</summary>
    /// <param name="change">The function that returns the new strokes for a stroke.</param>
    private void Replace(Func<Stroke, StrokeCollection> change)
    {
        var removed = new List<Stroke>(this);
        var added = new List<Stroke>();
        foreach (var stroke in removed)
        {
            added.AddRange(change(stroke));
        }

        Items.Clear();
        foreach (var stroke in added)
        {
            Items.Add(stroke);
        }

        Notify(added, removed, NotifyCollectionChangedAction.Reset);
    }

    /// <summary>Gets the strokes that a predicate keeps.</summary>
    /// <param name="predicate">The predicate to test each stroke with.</param>
    /// <returns>The strokes that the predicate keeps.</returns>
    private StrokeCollection Filter(Func<Stroke, bool> predicate)
    {
        var result = new StrokeCollection();
        foreach (var stroke in this)
        {
            if (predicate(stroke))
            {
                result.Items.Add(stroke);
            }
        }

        return result;
    }

    /// <summary>Raises the change notifications for a change to the collection.</summary>
    /// <param name="added">The strokes that were added.</param>
    /// <param name="removed">The strokes that were removed.</param>
    /// <param name="action">The kind of change, which the collection notification reports.</param>
    private void Notify(IList<Stroke> added, IList<Stroke> removed, NotifyCollectionChangedAction action)
    {
        var addedCollection = new StrokeCollection();
        foreach (var stroke in added)
        {
            addedCollection.Items.Add(stroke);
        }

        var removedCollection = new StrokeCollection();
        foreach (var stroke in removed)
        {
            removedCollection.Items.Add(stroke);
        }

        OnStrokesChanged(new(addedCollection, removedCollection));
        _collectionChanged?.Invoke(this, action == NotifyCollectionChangedAction.Reset
            ? new(NotifyCollectionChangedAction.Reset)
            : new(action, (System.Collections.IList)added, (System.Collections.IList)removed));
        OnPropertyChanged(new(nameof(Count)));
    }

    /// <summary>Holds a collection that was filled from a stream, so that another collection can take it over.</summary>
    /// <param name="Collection">The collection that was filled.</param>
    private sealed record DecodedStrokes(StrokeCollection Collection);
}

#nullable restore annotations
