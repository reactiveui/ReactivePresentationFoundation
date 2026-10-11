// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsFixedPageReaderWriter.cs.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Reads and writes a fixed page part of an XPS package and the resources the page uses.</summary>
internal sealed class XpsFixedPageReaderWriter : XpsPartBase, IXpsFixedPageReader, IXpsFixedPageWriter, INode, IDisposable
{
    /// <summary>The name used when a disposed page is reported.</summary>
    private const string DisposedName = "FixedPageReader";

    /// <summary>The fonts of the page, by part name.</summary>
    private readonly Dictionary<Uri, XpsFont> _fonts = [];

    /// <summary>The color profiles of the page, by part name.</summary>
    private readonly Dictionary<Uri, XpsColorContext> _colorContexts = [];

    /// <summary>The resource dictionaries of the page, by part name.</summary>
    private readonly Dictionary<Uri, XpsResourceDictionary> _resourceDictionaries = [];

    /// <summary>The images of the page, by part name.</summary>
    private readonly Dictionary<Uri, XpsImage> _images = [];

    /// <summary>The resources of no specific kind, by part name.</summary>
    private readonly Dictionary<Uri, XpsResource> _resources = [];

    /// <summary>Stores the package part of the page; null once the page is committed.</summary>
    private PackagePart _part;

    /// <summary>Stores the editor of the part data; null once the page is committed.</summary>
    private XpsPartEditor _editor;

    /// <summary>Stores the print ticket of the page.</summary>
    private PrintTicket _printTicket;

    /// <summary>Stores whether the print ticket has been written.</summary>
    private bool _isPrintTicketCommitted;

    /// <summary>Stores whether the resources of the page have been read.</summary>
    private bool _hasParsedResources;

    /// <summary>Stores the thumbnail of the page.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the part and commits it; as in WPF it stays open when its parent is committed.")]
    private XpsThumbnail _thumbnail;

    /// <summary>Stores the story fragments of the page.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the part and commits it; as in WPF it stays open when its parent is committed.")]
    private XpsStructure _storyFragment;

    /// <summary>Stores the markup of the page content a serializer writes before the page is put together.</summary>
    private XpsMarkupBuffer _pageBuffer;

    /// <summary>Stores the markup of the page resources a serializer writes before the page is put together.</summary>
    private XpsMarkupBuffer _resourceBuffer;

    /// <summary>Initializes a new instance of the <see cref="XpsFixedPageReaderWriter"/> class.</summary>
    /// <param name="xpsManager">The manager of the package.</param>
    /// <param name="parent">The document the page belongs to.</param>
    /// <param name="part">The package part of the page.</param>
    /// <param name="linkTargetStream">The list that collects the names of the link targets on the page; null for a page that is read.</param>
    /// <param name="pageNumber">The one-based position of the page in its document.</param>
    internal XpsFixedPageReaderWriter(XpsManager xpsManager, XpsFixedDocumentReaderWriter parent, PackagePart part, IList<string> linkTargetStream, int pageNumber)
        : base(xpsManager)
    {
        ArgumentNullException.ThrowIfNull(part);
        Uri = part.Uri;
        _part = part;
        _editor = new(part);
        Parent = parent;
        LinkTargetStream = linkTargetStream;
        PageNumber = pageNumber;
    }

    /// <inheritdoc cref="IXpsFixedPageReader.PrintTicket"/>
    public PrintTicket PrintTicket
    {
        get => _printTicket ??= CurrentXpsManager.EnsurePrintTicket(Uri);
        set
        {
            if (value is not null && _isPrintTicketCommitted)
            {
                throw new XpsPackagingException(XpsMessages.PrintTicketAlreadyCommitted);
            }

            _printTicket = value?.Clone();
        }
    }

    /// <inheritdoc/>
    public XmlWriter XmlWriter
    {
        get
        {
            // The caller writes the whole page markup, including its root element.
            _editor.WritesRootElement = false;
            return _editor.XmlWriter;
        }
    }

    /// <inheritdoc/>
    public XmlReader XmlReader => _editor.XmlReader;

    /// <inheritdoc/>
    public IList<string> LinkTargetStream { get; }

    /// <inheritdoc cref="IXpsFixedPageReader.PageNumber"/>
    public int PageNumber { get; }

    /// <inheritdoc/>
    public ICollection<XpsFont> Fonts
    {
        get
        {
            UpdateResourceCache();
            return _fonts.Values;
        }
    }

    /// <inheritdoc/>
    public ICollection<XpsColorContext> ColorContexts
    {
        get
        {
            UpdateResourceCache();
            return _colorContexts.Values;
        }
    }

    /// <inheritdoc/>
    public ICollection<XpsResourceDictionary> ResourceDictionaries
    {
        get
        {
            UpdateResourceCache();
            return _resourceDictionaries.Values;
        }
    }

    /// <inheritdoc/>
    public ICollection<XpsImage> Images
    {
        get
        {
            UpdateResourceCache();
            return _images.Values;
        }
    }

    /// <inheritdoc/>
    public XpsThumbnail Thumbnail => _thumbnail ??= CurrentXpsManager.EnsureThumbnail(this, _part);

    /// <inheritdoc/>
    public XpsStructure StoryFragment
    {
        get
        {
            UpdateResourceCache();
            return _storyFragment;
        }
    }

    /// <summary>Gets the document the page belongs to.</summary>
    internal XpsFixedDocumentReaderWriter Parent { get; private set; }

    /// <summary>Gets the writer of the page content, which <see cref="PrepareCommit"/> places after the page resources.</summary>
    internal XmlWriter PageXmlWriter => (_pageBuffer ??= new()).Writer;

    /// <summary>Gets the writer of the entries of the page resource dictionary.</summary>
    internal XmlWriter ResourceDictionaryXmlWriter => (_resourceBuffer ??= new()).Writer;

    /// <inheritdoc/>
    public XpsResource AddResource(Type resourceType, Uri resourceUri)
    {
        ThrowIfCommitted();
        var part = resourceUri is null ? null : CurrentXpsManager.GetPart(resourceUri) ?? GeneratePartForResourceType(resourceType, resourceUri);
        if (resourceType == typeof(XpsImage))
        {
            return AddImage(part);
        }

        if (resourceType == typeof(XpsFont))
        {
            return AddFont(part);
        }

        if (resourceType == typeof(XpsColorContext))
        {
            return AddColorContext(part);
        }

        if (resourceType == typeof(XpsResourceDictionary))
        {
            return AddResourceDictionary(part);
        }

        part ??= CurrentXpsManager.GenerateUniquePart(XpsNames.ResourceContentType);
        var resource = new XpsResource(CurrentXpsManager, this, part);
        _resources[resource.Uri] = resource;
        RelateResource(part);
        return resource;
    }

    /// <inheritdoc/>
    public XpsStructure AddStoryFragment()
    {
        if (StoryFragment is not null)
        {
            throw new XpsPackagingException(XpsMessages.MoreThanOneStoryFragment);
        }

        var part = CurrentXpsManager.GeneratePart(XpsNames.StoryFragmentsContentType, CurrentXpsManager.CreateFragmentUri(PageNumber));
        _storyFragment = new(CurrentXpsManager, this, part);
        _ = _part.CreateRelationship(new(XpsManager.MakeRelativePath(Uri, part.Uri), UriKind.Relative), TargetMode.Internal, XpsNames.StoryFragmentsRelationship);
        return _storyFragment;
    }

    /// <inheritdoc/>
    public XpsResource GetResource(Uri resourceUri)
    {
        UpdateResourceCache();
        if (_images.TryGetValue(resourceUri, out var image))
        {
            return image;
        }

        if (_fonts.TryGetValue(resourceUri, out var font))
        {
            return font;
        }

        if (_colorContexts.TryGetValue(resourceUri, out var colorContext))
        {
            return colorContext;
        }

        return _resourceDictionaries.TryGetValue(resourceUri, out var dictionary) ? dictionary : _resources.GetValueOrDefault(resourceUri);
    }

    /// <inheritdoc/>
    public XpsFont AddFont() => AddFont(true);

    /// <inheritdoc/>
    public XpsFont AddFont(bool obfuscate)
    {
        ThrowIfCommitted();
        return AddFont(obfuscate ? CurrentXpsManager.GenerateObfuscatedFontPart() : CurrentXpsManager.GenerateUniquePart(XpsNames.FontContentType));
    }

    /// <inheritdoc/>
    public XpsFont AddFont(bool obfuscate, bool addRestrictedRelationship)
    {
        var font = AddFont(obfuscate);
        if (!addRestrictedRelationship)
        {
            return font;
        }

        Parent.AddRelationship(font.Uri, XpsNames.RestrictedFontRelationship);
        font.IsRestricted = true;
        return font;
    }

    /// <inheritdoc/>
    public XpsColorContext AddColorContext()
    {
        ThrowIfCommitted();
        return AddColorContext(null);
    }

    /// <inheritdoc/>
    public XpsResourceDictionary AddResourceDictionary()
    {
        ThrowIfCommitted();
        return AddResourceDictionary(null);
    }

    /// <inheritdoc/>
    public XpsThumbnail AddThumbnail(XpsImageType imageType)
    {
        ThrowIfCommitted();
        _thumbnail = CurrentXpsManager.AddThumbnail(imageType, this, Thumbnail);
        _ = _part.CreateRelationship(_thumbnail.Uri, TargetMode.Internal, XpsNames.ThumbnailRelationship);
        return _thumbnail;
    }

    /// <inheritdoc/>
    public XpsFont GetFont(Uri uri)
    {
        UpdateResourceCache();
        return _fonts.GetValueOrDefault(uri);
    }

    /// <inheritdoc/>
    public XpsColorContext GetColorContext(Uri uri)
    {
        UpdateResourceCache();
        return _colorContexts.GetValueOrDefault(uri);
    }

    /// <inheritdoc/>
    public XpsResourceDictionary GetResourceDictionary(Uri uri)
    {
        UpdateResourceCache();
        return _resourceDictionaries.GetValueOrDefault(uri);
    }

    /// <inheritdoc/>
    public XpsImage AddImage(XpsImageType imageType) => AddImageOfType(XpsNames.ImageContentType(imageType));

    /// <inheritdoc/>
    public XpsImage AddImage(string mimeType)
    {
        ThrowIfCommitted();
        ArgumentNullException.ThrowIfNull(mimeType);
        if (mimeType.Length == 0)
        {
            throw new ArgumentException(XpsMessages.InvalidType, nameof(mimeType));
        }

        return AddImageOfType(mimeType);
    }

    /// <inheritdoc/>
    public XpsImage GetImage(Uri uri)
    {
        UpdateResourceCache();
        return _images.GetValueOrDefault(uri);
    }

    /// <inheritdoc/>
    public void Commit() => Dispose();

    /// <inheritdoc/>
    public void Dispose()
    {
        CommitPrintTicket();
        if (_editor is not null)
        {
            Parent.CurrentPageCommitted();
        }

        _editor?.Dispose();
        _editor = null;
        _part = null;
        Parent = null;
        _pageBuffer?.Dispose();
        _pageBuffer = null;
        _resourceBuffer?.Dispose();
        _resourceBuffer = null;
    }

    /// <inheritdoc/>
    void INode.Flush() => CommitPrintTicket();

    /// <inheritdoc/>
    void INode.CommitInternal() => CommitInternal();

    /// <inheritdoc/>
    PackagePart INode.GetPart() => _part;

    /// <inheritdoc/>
    internal override void CommitInternal() => Commit();

    /// <summary>Relates the page to another part, unless the page is already related to it.</summary>
    /// <param name="targetUri">The name of the other part.</param>
    /// <param name="relationshipName">The relationship type.</param>
    internal void AddRelationship(Uri targetUri, string relationshipName)
    {
        // A package that is streamed out cannot be read back to look for the relationship.
        if (!CurrentXpsManager.Streaming)
        {
            foreach (var relationship in _part.GetRelationships())
            {
                if (PackUriHelper.ResolvePartUri(Uri, relationship.TargetUri) == targetUri)
                {
                    return;
                }
            }
        }

        _ = _part.CreateRelationship(new(XpsManager.MakeRelativePath(Uri, targetUri), UriKind.Relative), TargetMode.Internal, relationshipName);
    }

    /// <summary>Writes the buffered resources and content into the page markup, inside the root element the caller has started.</summary>
    internal void PrepareCommit()
    {
        var writer = XmlWriter;
        if (_resourceBuffer?.GetMarkup() is { Length: > 0 } resources)
        {
            writer.WriteRaw($"<{XpsNames.PageResources}><{XpsNames.ResourceDictionary}>{resources}</{XpsNames.ResourceDictionary}></{XpsNames.PageResources}>");
        }

        if (_pageBuffer?.GetMarkup() is not { Length: > 0 } content)
        {
            return;
        }

        writer.WriteRaw(content);
    }

    /// <summary>Adds the page and everything it depends on to the parts and relationships of a signature.</summary>
    /// <param name="dependents">The parts to sign.</param>
    /// <param name="selectors">The relationships to sign.</param>
    internal void CollectSelfAndDependents(Dictionary<Uri, Uri> dependents, List<PackageRelationshipSelector> selectors)
    {
        dependents[Uri] = Uri;
        selectors.Add(new(Uri, PackageRelationshipSelectorType.Type, XpsNames.ResourceRelationship));
        selectors.Add(new(Uri, PackageRelationshipSelectorType.Type, XpsNames.StoryFragmentsRelationship));
        selectors.Add(new(Uri, PackageRelationshipSelectorType.Type, XpsNames.ThumbnailRelationship));
        UpdateResourceCache();
        AddKeys(dependents, _images.Keys);
        AddKeys(dependents, _fonts.Keys);
        AddKeys(dependents, _colorContexts.Keys);
        AddKeys(dependents, _resourceDictionaries.Keys);
        AddKeys(dependents, _resources.Keys);
        if (_storyFragment is not null)
        {
            dependents[_storyFragment.Uri] = _storyFragment.Uri;
        }

        if (Thumbnail is not { } thumbnail)
        {
            return;
        }

        dependents[thumbnail.Uri] = thumbnail.Uri;
    }

    /// <summary>Adds the XML parts of the page to a list.</summary>
    /// <param name="xmlParts">The list of XML parts.</param>
    internal void CollectXmlPartsAndDependents(List<PackagePart> xmlParts)
    {
        xmlParts.Add(_part);
        UpdateResourceCache();
        foreach (var dictionary in _resourceDictionaries.Values)
        {
            xmlParts.Add(((INode)dictionary).GetPart());
        }

        if (_storyFragment is null)
        {
            return;
        }

        xmlParts.Add(((INode)_storyFragment).GetPart());
    }

    /// <summary>Adds a set of part names to the parts of a signature.</summary>
    /// <param name="dependents">The parts to sign.</param>
    /// <param name="names">The part names to add.</param>
    private static void AddKeys(Dictionary<Uri, Uri> dependents, IEnumerable<Uri> names)
    {
        foreach (var name in names)
        {
            dependents[name] = name;
        }
    }

    /// <summary>Chooses the content type of an image part from the extension of its name.</summary>
    /// <param name="imageUri">The name of the image part.</param>
    /// <returns>The content type; PNG for an unknown extension.</returns>
    private static string ImageContentTypeOf(Uri imageUri)
    {
        var extension = Path.GetExtension(imageUri.OriginalString.AsSpan()).TrimStart('.');
        if (extension.Equals(XpsNames.JpgExtension, StringComparison.OrdinalIgnoreCase))
        {
            return XpsNames.JpgContentType;
        }

        if (extension.Equals(XpsNames.TifExtension, StringComparison.OrdinalIgnoreCase))
        {
            return XpsNames.TifContentType;
        }

        return extension.Equals(XpsNames.WdpExtension, StringComparison.OrdinalIgnoreCase) ? XpsNames.WdpContentType : XpsNames.PngContentType;
    }

    /// <summary>Chooses the content type of a font part from its name. An obfuscated font must be named by a GUID.</summary>
    /// <param name="fontUri">The name of the font part.</param>
    /// <returns>The content type.</returns>
    private static string FontContentTypeOf(Uri fontUri)
    {
        var path = fontUri.OriginalString;
        if (!string.Equals(Path.GetExtension(path), XpsNames.ObfuscatedFontExtension, StringComparison.OrdinalIgnoreCase))
        {
            return XpsNames.FontContentType;
        }

        return Guid.TryParse(Path.GetFileNameWithoutExtension(path), out _)
            ? XpsNames.ObfuscatedFontContentType
            : throw new XpsPackagingException(XpsMessages.ObfuscatedFontNeedGuid);
    }

    /// <summary>Chooses the content type of a new resource part from the resource class and the part name.</summary>
    /// <param name="resourceType">The resource class.</param>
    /// <param name="resourceUri">The name of the part.</param>
    /// <returns>The content type.</returns>
    private static string ContentTypeOf(Type resourceType, Uri resourceUri)
    {
        if (resourceType == typeof(XpsImage))
        {
            return ImageContentTypeOf(resourceUri);
        }

        if (resourceType == typeof(XpsFont))
        {
            return FontContentTypeOf(resourceUri);
        }

        if (resourceType == typeof(XpsColorContext))
        {
            return XpsNames.ColorContextContentType;
        }

        return resourceType == typeof(XpsResourceDictionary) ? XpsNames.ResourceDictionaryContentType : XpsNames.ResourceContentType;
    }

    /// <summary>Fails when the page has been committed.</summary>
    private void ThrowIfCommitted()
    {
        if (_part is not null)
        {
            return;
        }

        throw new ObjectDisposedException(DisposedName);
    }

    /// <summary>Creates a part with a given name for a kind of resource.</summary>
    /// <param name="resourceType">The resource class.</param>
    /// <param name="resourceUri">The name of the part.</param>
    /// <returns>The new part.</returns>
    private PackagePart GeneratePartForResourceType(Type resourceType, Uri resourceUri) =>
        CurrentXpsManager.GeneratePart(ContentTypeOf(resourceType, resourceUri), resourceUri);

    /// <summary>Relates the page to a resource part it needs.</summary>
    /// <param name="resourcePart">The resource part.</param>
    private void RelateResource(PackagePart resourcePart) =>
        _ = _part.CreateRelationship(new(XpsManager.MakeRelativePath(Uri, resourcePart.Uri), UriKind.Relative), TargetMode.Internal, XpsNames.ResourceRelationship);

    /// <summary>Adds an image of a content type.</summary>
    /// <param name="contentType">The content type of the image.</param>
    /// <returns>The image.</returns>
    private XpsImage AddImageOfType(string contentType)
    {
        ThrowIfCommitted();
        if (contentType.Length == 0)
        {
            throw new ArgumentException(XpsMessages.InvalidContentType(contentType), nameof(contentType));
        }

        if (!XpsNames.IsSupportedImage(contentType))
        {
            throw new XpsPackagingException(XpsMessages.UnsupportedImageType);
        }

        return AddImage(CurrentXpsManager.GenerateUniquePart(contentType));
    }

    /// <summary>Wraps an image part and relates the page to it.</summary>
    /// <param name="part">The image part, or null to create a PNG part.</param>
    /// <returns>The image.</returns>
    private XpsImage AddImage(PackagePart part)
    {
        part ??= CurrentXpsManager.GenerateUniquePart(XpsNames.PngContentType);
        var image = new XpsImage(CurrentXpsManager, this, part);
        RelateResource(part);
        _images[image.Uri] = image;
        return image;
    }

    /// <summary>Wraps a font part and relates the page to it.</summary>
    /// <param name="part">The font part, or null to create an obfuscated font part.</param>
    /// <returns>The font.</returns>
    private XpsFont AddFont(PackagePart part)
    {
        part ??= CurrentXpsManager.GenerateObfuscatedFontPart();
        var font = new XpsFont(CurrentXpsManager, this, part);
        RelateResource(part);
        _fonts[font.Uri] = font;
        return font;
    }

    /// <summary>Wraps a color profile part and relates the page to it.</summary>
    /// <param name="part">The color profile part, or null to create one.</param>
    /// <returns>The color profile.</returns>
    private XpsColorContext AddColorContext(PackagePart part)
    {
        part ??= CurrentXpsManager.GenerateUniquePart(XpsNames.ColorContextContentType);
        var colorContext = new XpsColorContext(CurrentXpsManager, this, part);
        RelateResource(part);
        _colorContexts[colorContext.Uri] = colorContext;
        return colorContext;
    }

    /// <summary>Wraps a resource dictionary part and relates the page to it.</summary>
    /// <param name="part">The resource dictionary part, or null to create one.</param>
    /// <returns>The resource dictionary.</returns>
    private XpsResourceDictionary AddResourceDictionary(PackagePart part)
    {
        part ??= CurrentXpsManager.GenerateUniquePart(XpsNames.ResourceDictionaryContentType);
        var dictionary = new XpsResourceDictionary(CurrentXpsManager, this, part);
        RelateResource(part);
        _resourceDictionaries[dictionary.Uri] = dictionary;
        return dictionary;
    }

    /// <summary>Writes the print ticket of the page once.</summary>
    private void CommitPrintTicket()
    {
        if (_isPrintTicketCommitted)
        {
            return;
        }

        if (_printTicket is not null)
        {
            CurrentXpsManager.WritePrintTicket(this, _part, _printTicket);
        }
        else
        {
            CurrentXpsManager.WriteEmptyPrintTicket(this, _part);
        }

        _isPrintTicketCommitted = true;
    }

    /// <summary>Reads the resources the page is related to once.</summary>
    private void UpdateResourceCache()
    {
        if (_hasParsedResources)
        {
            return;
        }

        var restrictedFonts = new HashSet<Uri>();
        if (((INode)Parent).GetPart() is { } documentPart)
        {
            foreach (var relationship in documentPart.GetRelationshipsByType(XpsNames.RestrictedFontRelationship))
            {
                _ = restrictedFonts.Add(PackUriHelper.ResolvePartUri(documentPart.Uri, relationship.TargetUri));
            }
        }

        foreach (var relationship in _part.GetRelationships())
        {
            var target = PackUriHelper.ResolvePartUri(Uri, relationship.TargetUri);
            if (CurrentXpsManager.GetPart(target) is { } part)
            {
                AddRelatedPart(target, part, relationship.RelationshipType, restrictedFonts.Contains(target));
            }
        }

        _hasParsedResources = true;
    }

    /// <summary>Wraps a part the page is related to according to its content type and relationship.</summary>
    /// <param name="name">The name of the part.</param>
    /// <param name="part">The part.</param>
    /// <param name="relationshipType">The type of the relationship from the page.</param>
    /// <param name="isRestrictedFont">Whether the document marks the part as a font with restricted embedding rights.</param>
    private void AddRelatedPart(Uri name, PackagePart part, string relationshipType, bool isRestrictedFont)
    {
        var contentType = part.ContentType;
        if (relationshipType != XpsNames.ResourceRelationship)
        {
            AddStoryFragment(part, relationshipType);
            return;
        }

        if (XpsNames.IsSupportedImage(contentType))
        {
            _images[name] = new(CurrentXpsManager, this, part);
        }
        else if (XpsNames.SameContentType(contentType, XpsNames.FontContentType) || XpsNames.SameContentType(contentType, XpsNames.ObfuscatedFontContentType))
        {
            _fonts[name] = new(CurrentXpsManager, this, part) { IsRestricted = isRestrictedFont };
        }
        else if (XpsNames.SameContentType(contentType, XpsNames.ColorContextContentType))
        {
            _colorContexts[name] = new(CurrentXpsManager, this, part);
        }
        else if (XpsNames.SameContentType(contentType, XpsNames.ResourceDictionaryContentType))
        {
            _resourceDictionaries[name] = new(CurrentXpsManager, this, part);
        }
        else
        {
            _resources[name] = new(CurrentXpsManager, this, part);
        }
    }

    /// <summary>Takes a part as the story fragments of the page when its content type and relationship say so.</summary>
    /// <param name="part">The part.</param>
    /// <param name="relationshipType">The type of the relationship from the page.</param>
    private void AddStoryFragment(PackagePart part, string relationshipType)
    {
        if (relationshipType != XpsNames.StoryFragmentsRelationship || !XpsNames.SameContentType(part.ContentType, XpsNames.StoryFragmentsContentType))
        {
            return;
        }

        if (_storyFragment is not null)
        {
            throw new InvalidDataException(XpsMessages.MoreThanOneStoryFragment);
        }

        _storyFragment = new(CurrentXpsManager, this, part);
    }
}
