// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup.Localizer;

namespace RPF.Baml.Tests;

/// <summary>Checks the extraction of the localizable resources of BAML and the BAML that the localizer writes for localized resources.</summary>
public sealed class BamlLocalizerUpdateTests
{
    /// <summary>The Uid of the button.</summary>
    private const string ButtonUid = "Button_1";

    /// <summary>The Uid of the text block.</summary>
    private const string TextUid = "T";

    /// <summary>The Uid of the bold element.</summary>
    private const string BoldUid = "B1";

    /// <summary>The Uid of the italic element.</summary>
    private const string ItalicUid = "I1";

    /// <summary>The full name of the class that declares the content of a button.</summary>
    private const string ContentOwner = "System.Windows.Controls.ContentControl";

    /// <summary>The full name of the class of a text block.</summary>
    private const string TextBlockClass = "System.Windows.Controls.TextBlock";

    /// <summary>The full name of the class of a bold element.</summary>
    private const string BoldClass = "System.Windows.Documents.Bold";

    /// <summary>The full name of the class of an italic element.</summary>
    private const string ItalicClass = "System.Windows.Documents.Italic";

    /// <summary>The full name of the class of a stack panel.</summary>
    private const string PanelClass = "System.Windows.Controls.StackPanel";

    /// <summary>The name of the content property.</summary>
    private const string ContentProperty = "Content";

    /// <summary>The name of the property that holds the content of an element.</summary>
    private const string ContentKey = "$Content";

    /// <summary>The name of the known property of the button content.</summary>
    private const string KnownContentProperty = "ContentControl_Content";

    /// <summary>The content of the text block.</summary>
    private const string RichContent = "Hello #B1; and #I1;";

    /// <summary>The number of resources of a button that has a Uid and a content.</summary>
    private const int ResourceCount = 2;

    /// <summary>The number of bytes of a stream that is too short to be BAML.</summary>
    private const int InvalidLength = 3;

    /// <summary>The content of the button.</summary>
    private const string GreetingText = "Hello";

    /// <summary>The translated content of the button.</summary>
    private const string Translated = "Bonjour";

    /// <summary>The width that a created property gives to the button.</summary>
    private const double CreatedWidth = 50D;

    /// <summary>Extraction yields the content of the properties and elements that have a Uid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExtractsPropertiesAndContentOfElementsWithUid()
    {
        await using var stream = Greeting().ToStream();

        var dictionary = new BamlLocalizer(stream).ExtractResources();

        await Assert.That(dictionary.Count).IsEqualTo(ResourceCount);
        var property = dictionary[new(ButtonUid, ContentOwner, ContentProperty)];
        await Assert.That(property.Content).IsEqualTo(GreetingText);
        await Assert.That(property.Modifiable).IsTrue();
        await Assert.That(property.Readable).IsTrue();
        await Assert.That(property.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(dictionary[new(ButtonUid, BamlTestDocuments.ButtonType, ContentKey)].Content).IsEqualTo(string.Empty);
        await Assert.That(dictionary.RootElementKey).IsNull();
    }

    /// <summary>The keys carry the assembly of their class, and the root element is the first element of the document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeysCarryTheAssemblyAndTheRootElementIsRemembered()
    {
        await using var stream = new BamlTestDocument().Start().Element(BamlTestDocuments.ButtonType, ButtonUid).Property(KnownContentProperty, GreetingText)
            .EndElement().End().ToStream();

        var dictionary = new BamlLocalizer(stream).ExtractResources();

        await Assert.That(dictionary.RootElementKey).IsNotNull();
        await Assert.That(dictionary.RootElementKey!.Uid).IsEqualTo(ButtonUid);
        await Assert.That(dictionary.RootElementKey.PropertyName).IsEqualTo(ContentKey);
        await Assert.That(dictionary.RootElementKey.AssemblyName).IsNotNull();
    }

    /// <summary>The resolver decides the category, the readability and the modifiability of a resource.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverDecidesLocalizability()
    {
        await using var stream = Greeting().ToStream();
        TestResolver resolver = new()
        {
            Property = new(LocalizationCategory.Button) { Modifiability = Modifiability.Unmodifiable, Readability = Readability.Readable },
        };

        var dictionary = new BamlLocalizer(stream, resolver).ExtractResources();

        var property = dictionary[new(ButtonUid, ContentOwner, ContentProperty)];
        await Assert.That(property.Category).IsEqualTo(LocalizationCategory.Button);
        await Assert.That(property.Modifiable).IsFalse();
        await Assert.That(property.Readable).IsTrue();
    }

    /// <summary>A property that the resolver never localizes is not extracted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NeverLocalizeLeavesTheResourceOut()
    {
        await using var stream = Greeting().ToStream();
        TestResolver resolver = new() { Property = new(LocalizationCategory.NeverLocalize) };

        var dictionary = new BamlLocalizer(stream, resolver).ExtractResources();

        await Assert.That(dictionary.Contains(new(ButtonUid, ContentOwner, ContentProperty))).IsFalse();
    }

    /// <summary>The localization comments of a comment document and of the Localization properties set the localizability and the comments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommentsSetLocalizabilityAndComments()
    {
        var document = new BamlTestDocument().Start();
        _ = document.Add(BamlRecordType.AssemblyInfo, [0], "PresentationFramework");
        _ = document.Add(BamlRecordType.TypeInfo, [0, 0], "System.Windows.Localization");
        _ = document.Add(BamlRecordType.AttributeInfo, [0, 0, 0], "Comments");
        _ = document.Add(BamlRecordType.AttributeInfo, [1, 0, 0], "Attributes");
        _ = document.Element(BamlTestDocuments.ButtonType, ButtonUid).Property(KnownContentProperty, GreetingText);
        _ = document.Add(BamlRecordType.Property, [0], $"{ContentProperty}(Greet the user)");
        _ = document.Add(BamlRecordType.Property, [1], $"{ContentProperty}(Unmodifiable Readability.Readable Label)");
        await using var stream = document.EndElement().End().ToStream();

        var dictionary = new BamlLocalizer(stream).ExtractResources();

        var property = dictionary[new(ButtonUid, ContentOwner, ContentProperty)];
        await Assert.That(property.Comments).IsEqualTo("Greet the user");
        await Assert.That(property.Modifiable).IsFalse();
        await Assert.That(property.Category).IsEqualTo(LocalizationCategory.Label);
        await Assert.That(dictionary.Count).IsEqualTo(ResourceCount);
    }

    /// <summary>A comment document sets localizability for the element with the Uid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommentDocumentSetsLocalizability()
    {
        await using var stream = Greeting().ToStream();
        using StringReader comments = new(
            $"<LocalizableAssembly><LocalizationDirectives Uid=\"{ButtonUid}\" Comments=\"{ContentProperty}(From the file)\" "
            + $"Attributes=\"{ContentProperty}(Unreadable)\"/></LocalizableAssembly>");

        var dictionary = new BamlLocalizer(stream, null, comments).ExtractResources();

        var property = dictionary[new(ButtonUid, ContentOwner, ContentProperty)];
        await Assert.That(property.Comments).IsEqualTo("From the file");
        await Assert.That(property.Readable).IsFalse();
    }

    /// <summary>A comment document that is not XML is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidCommentDocumentIsReported()
    {
        await using var stream = Greeting().ToStream();
        using StringReader comments = new("<<not xml");
        BamlLocalizer localizer = new(stream, null, comments);
        var errors = Collect(localizer);

        _ = localizer.ExtractResources();

        await Assert.That(errors).Contains(BamlLocalizerError.InvalidCommentingXml);
    }

    /// <summary>Localization attributes that cannot be parsed are reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidLocalizationAttributesAndCommentsAreReported()
    {
        await using var stream = Greeting().ToStream();
        using StringReader comments = new(
            $"<LocalizableAssembly><LocalizationDirectives Uid=\"{ButtonUid}\" Comments=\"Content(\" Attributes=\"Content(Nonsense)\"/></LocalizableAssembly>");
        BamlLocalizer localizer = new(stream, null, comments);
        var errors = Collect(localizer);

        _ = localizer.ExtractResources();

        await Assert.That(errors).Contains(BamlLocalizerError.InvalidLocalizationAttributes);
        await Assert.That(errors).Contains(BamlLocalizerError.InvalidLocalizationComments);
    }

    /// <summary>The content of an element lists its children as placeholders.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElementContentHasPlaceholdersForChildren()
    {
        await using var stream = Rich().ToStream();

        var dictionary = new BamlLocalizer(stream).ExtractResources();

        await Assert.That(dictionary[new(TextUid, TextBlockClass, ContentKey)].Content).IsEqualTo(RichContent);
        await Assert.That(dictionary[new(BoldUid, BoldClass, ContentKey)].Content).IsEqualTo("world");
        await Assert.That(dictionary[new(ItalicUid, ItalicClass, ContentKey)].Content).IsEqualTo("friends");
    }

    /// <summary>A child element that the resolver gives a formatting tag is part of the content of its parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FormattingTagsAreInlineInTheContent()
    {
        await using var stream = Rich().ToStream();
        TestResolver resolver = new() { FormattingTags = { [BoldClass] = "b" } };

        var dictionary = new BamlLocalizer(stream, resolver).ExtractResources();

        await Assert.That(dictionary[new(TextUid, TextBlockClass, ContentKey)].Content).IsEqualTo("Hello <b Uid=\"B1\">world</b> and #I1;");
        await Assert.That(dictionary.Contains(new(BoldUid, BoldClass, ContentKey))).IsFalse();
    }

    /// <summary>Characters that have a meaning in content are escaped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentIsEscaped()
    {
        await using var stream = new BamlTestDocument().Start().Element(BamlTestDocuments.ButtonType, ButtonUid)
            .Property(KnownContentProperty, "a < b & \"c\" #d; \\e").EndElement().End().ToStream();

        var dictionary = new BamlLocalizer(stream).ExtractResources();

        await Assert.That(dictionary[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo("a &lt; b &amp; &quot;c&quot; \\#d\\; \\\\e");
    }

    /// <summary>A property with a markup extension record is not localizable, but a literal that starts with braces is.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupExtensionsAreNotExtracted()
    {
        var document = new BamlTestDocument().Start().Element(BamlTestDocuments.ButtonType, ButtonUid);
        _ = document.Add(BamlRecordType.PropertyWithExtension, [BamlTestDocument.KnownProperty(KnownContentProperty), 0, 0]);
        await using var stream = document.EndElement().Element(BamlTestDocuments.ButtonType, "Button_2")
            .Property(KnownContentProperty, "{literal").EndElement().End().ToStream();

        var dictionary = new BamlLocalizer(stream).ExtractResources();

        await Assert.That(dictionary.Contains(new(ButtonUid, ContentOwner, ContentProperty))).IsFalse();
        await Assert.That(dictionary[new("Button_2", ContentOwner, ContentProperty)].Content).IsEqualTo("{}{literal");
    }

    /// <summary>The value of a property gets replaced, and the other records stay the same.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UpdatesTheValueOfAProperty()
    {
        await using var stream = Greeting().ToStream();
        BamlLocalizer localizer = new(stream);
        var resources = localizer.ExtractResources();
        resources[new(ButtonUid, ContentOwner, ContentProperty)].Content = Translated;

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).IsEqualTo("StackPanel Button Content='Bonjour' / /");
    }

    /// <summary>A value that starts with braces and a markup extension that follows the escape are written as a literal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UpdatedLiteralsThatStartWithBracesStayLiterals()
    {
        await using var stream = Greeting().ToStream();
        BamlLocalizer localizer = new(stream);
        var resources = localizer.ExtractResources();
        resources[new(ButtonUid, ContentOwner, ContentProperty)].Content = "{}{Hello}";

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).IsEqualTo("StackPanel Button Content='{Hello}' / /");
    }

    /// <summary>A resource that cannot be modified is not applied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnmodifiableResourcesAreNotApplied()
    {
        await using var stream = Greeting().ToStream();
        BamlLocalizer localizer = new(stream);
        var resources = localizer.ExtractResources();
        var property = resources[new(ButtonUid, ContentOwner, ContentProperty)];
        property.Content = Translated;
        property.Modifiable = false;

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).IsEqualTo("StackPanel Button Content='Hello' / /");
    }

    /// <summary>Writing without changes gives the bytes of a document that has no map table records.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnchangedResourcesWriteTheSameDocument()
    {
        var bytes = Greeting().ToBytes();
        await using MemoryStream stream = new(bytes);
        BamlLocalizer localizer = new(stream);

        var output = Update(localizer, localizer.ExtractResources());

        await Assert.That(output).IsEquivalentTo(bytes);
        await Assert.That(Update(localizer, new())).IsEquivalentTo(bytes);
        await Assert.That(Update(localizer, localizer.ExtractResources())).IsEquivalentTo(bytes);
    }

    /// <summary>The localization properties are not written, and the map table records stay in the document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalizationPropertiesAreDropped()
    {
        var document = new BamlTestDocument().Start();
        _ = document.Add(BamlRecordType.AssemblyInfo, [0], "PresentationFramework");
        _ = document.Add(BamlRecordType.TypeInfo, [0, 0], "System.Windows.Localization");
        _ = document.Add(BamlRecordType.AttributeInfo, [0, 0, 0], "Comments");
        _ = document.Element(BamlTestDocuments.ButtonType, ButtonUid).Property(KnownContentProperty, GreetingText);
        _ = document.Add(BamlRecordType.Property, [0], $"{ContentProperty}(Greet the user)");
        await using var stream = document.EndElement().End().ToStream();
        BamlLocalizer localizer = new(stream);

        var output = Update(localizer, localizer.ExtractResources());

        await Assert.That(Outline(output)).IsEqualTo("Button Content='Hello' /");
        await Assert.That(BamlRecordParser.Parse(output).Records[1].Type).IsEqualTo(BamlRecordType.AssemblyInfo);
    }

    /// <summary>The children are reordered as the translation orders their placeholders, and texts are replaced.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReordersChildrenAsThePlaceholdersOfTheTranslation()
    {
        await using var stream = Rich().ToStream();
        BamlLocalizer localizer = new(stream);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "#I1; et #B1; salut";

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).IsEqualTo("StackPanel TextBlock Italic 'friends' / ' et ' Bold 'world' / ' salut' / /");
    }

    /// <summary>The content of a child element is translated with its own resource.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TranslatesTheContentOfAChildElement()
    {
        await using var stream = Rich().ToStream();
        BamlLocalizer localizer = new(stream);
        var resources = localizer.ExtractResources();
        resources[new(BoldUid, BoldClass, ContentKey)].Content = "monde";
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "Bonjour #B1; et #I1;";

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).IsEqualTo("StackPanel TextBlock 'Bonjour ' Bold 'monde' / ' et ' Italic 'friends' / / /");
    }

    /// <summary>Formatting tags in the translation select elements, and an element that was not there is created.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FormattingTagsOfTheTranslationCreateAndFindElements()
    {
        await using var stream = Rich().ToStream();
        TestResolver resolver = new() { FormattingTags = { [BoldClass] = "b", [ItalicClass] = "i" } };
        BamlLocalizer localizer = new(stream, resolver);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "<i Uid=\"I1\">friends</i> and <b Uid=\"B1\">world</b> <b>new</b>";

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).IsEqualTo("StackPanel TextBlock Italic 'friends' / ' and ' Bold 'world' / Bold 'new' / / /");
    }

    /// <summary>A property that the document does not have is created.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreatesAMissingProperty()
    {
        await using var stream = Greeting().ToStream();
        BamlLocalizer localizer = new(stream);
        var resources = localizer.ExtractResources();
        resources.Add(new(ButtonUid, "System.Windows.FrameworkElement", "Width"), new("50", null, LocalizationCategory.None, true, true));

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).IsEqualTo("StackPanel Button Width='50' Content='Hello' / /");
    }

    /// <summary>An element that the document does not have is created with its Uid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreatesAMissingElementInTheContent()
    {
        await using var stream = Rich().ToStream();
        TestResolver resolver = new() { FormattingTags = { [BoldClass] = "b" } };
        BamlLocalizer localizer = new(stream, resolver);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "Hello #I1; #B1; <b Uid=\"B9\">more</b>";
        resources.Add(new("B9", BoldClass, ContentKey), new("fresh", null, LocalizationCategory.Text, true, true));

        var output = Update(localizer, resources);

        await Assert.That(Outline(output)).Contains("Bold 'fresh'");
    }

    /// <summary>Elements with the same Uid are reported, and neither of them is extracted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateUidIsReported()
    {
        await using var stream = new BamlTestDocument().Start().Element(BamlTestDocuments.ButtonType, ButtonUid).Property(KnownContentProperty, "A")
            .EndElement().Element(BamlTestDocuments.ButtonType, ButtonUid).Property(KnownContentProperty, "B").EndElement().End().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);

        var dictionary = localizer.ExtractResources();

        await Assert.That(errors).Contains(BamlLocalizerError.DuplicateUid);
        await Assert.That(dictionary[new(ButtonUid, ContentOwner, ContentProperty)].Content).IsEqualTo("A");
    }

    /// <summary>A child element without a Uid is reported when the content of its parent is built.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildWithoutUidIsReported()
    {
        await using var stream = new BamlTestDocument().Start().Element(TextBlockClass, TextUid).Text("a ").Element(BoldClass).Text("b").EndElement()
            .EndElement().End().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);

        var dictionary = localizer.ExtractResources();

        await Assert.That(errors).Contains(BamlLocalizerError.UidMissingOnChildElement);
        await Assert.That(dictionary.Contains(new(TextUid, TextBlockClass, ContentKey))).IsFalse();
    }

    /// <summary>A translation that leaves an element out is reported, and the children stay as they were.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MismatchedElementsAreReported()
    {
        await using var stream = Rich().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "Hello #B1;";

        var output = Update(localizer, resources);

        await Assert.That(errors).Contains(BamlLocalizerError.MismatchedElements);
        await Assert.That(Outline(output)).IsEqualTo("StackPanel TextBlock 'Hello ' Bold 'world' / ' and ' Italic 'friends' / / /");
    }

    /// <summary>A translation that repeats an element is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateElementsInATranslationAreReported()
    {
        await using var stream = Rich().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "#B1; #B1; #I1;";

        _ = Update(localizer, resources);

        await Assert.That(errors).Contains(BamlLocalizerError.DuplicateElement);
    }

    /// <summary>A placeholder of an element that does not exist is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownPlaceholderIsReported()
    {
        await using var stream = Rich().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "#nothing; #B1; #I1;";

        _ = Update(localizer, resources);

        await Assert.That(errors).Contains(BamlLocalizerError.InvalidUid);
    }

    /// <summary>A placeholder that is not closed is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IncompletePlaceholderIsReported()
    {
        await using var stream = Rich().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "Hello #B1 and #I1;";

        _ = Update(localizer, resources);

        await Assert.That(errors).Contains(BamlLocalizerError.IncompleteElementPlaceholder);
    }

    /// <summary>A formatting tag that nothing resolves is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownFormattingTagIsReported()
    {
        await using var stream = Rich().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "<u>x</u> #B1; #I1;";

        _ = Update(localizer, resources);

        await Assert.That(errors).Contains(BamlLocalizerError.UnknownFormattingTag);
    }

    /// <summary>A translation that is not XML is used as text, and reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TranslationThatIsNotXmlIsUsedAsText()
    {
        await using var stream = new BamlTestDocument().Start().Element(TextBlockClass, TextUid).Text("x").EndElement().End().ToStream();
        BamlLocalizer localizer = new(stream);
        var errors = Collect(localizer);
        var resources = localizer.ExtractResources();
        resources[new(TextUid, TextBlockClass, ContentKey)].Content = "a < b";

        var output = Update(localizer, resources);

        await Assert.That(errors).Contains(BamlLocalizerError.SubstitutionAsPlaintext);
        await Assert.That(Outline(output)).IsEqualTo("TextBlock 'a < b' /");
    }

    /// <summary>The arguments are checked, and BAML that is not valid is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChecksArguments()
    {
        await using var stream = Greeting().ToStream();
        BamlLocalizer localizer = new(stream);
        await using MemoryStream target = new();
        await using MemoryStream invalid = new(new byte[InvalidLength]);

        await Assert.That(static () => new BamlLocalizer(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => localizer.UpdateBaml(null!, new())).Throws<ArgumentNullException>();
        await Assert.That(() => localizer.UpdateBaml(target, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new BamlLocalizer(invalid)).Throws<XamlParseException>();
    }

    /// <summary>The BAML that the localizer writes is loaded by the loader and shows the translated string.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task LocalizedBamlShowsTheTranslatedStrings()
    {
        await using var stream = Greeting().ToStream();
        BamlLocalizer localizer = new(stream);
        var resources = localizer.ExtractResources();
        resources[new(ButtonUid, ContentOwner, ContentProperty)].Content = Translated;
        resources.Add(new(ButtonUid, "System.Windows.FrameworkElement", "Width"), new("50", null, LocalizationCategory.None, true, true));
        await using MemoryStream output = new(WithoutUids(Update(localizer, resources)));

        var root = new BamlComponentLoader().LoadRoot(output, new("file:///test/page.baml"), typeof(BamlLocalizerUpdateTests).Assembly);

        var panel = await Assert.That(root).IsTypeOf<StackPanel>();
        var button = (Button)panel!.Children[0];
        await Assert.That(button.Content).IsEqualTo(Translated);
        await Assert.That(button.Width).IsEqualTo(CreatedWidth);
    }

    /// <summary>Removes the x:Uid records, which the portable loader does not read outside deferred content.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>The BAML without x:Uid records.</returns>
    private static byte[] WithoutUids(byte[] bytes)
    {
        var document = BamlRecordParser.Parse(bytes);
        _ = document.Records.RemoveAll(static record => record.Type == BamlRecordType.DefAttribute && record.FirstId == BamlMapTable.UidStringId);
        using MemoryStream output = new();
        BamlRecordWriter.Write(document, output);
        return output.ToArray();
    }

    /// <summary>Creates a stack panel that has a button with a Uid and a string content.</summary>
    /// <returns>The document.</returns>
    private static BamlTestDocument Greeting() => new BamlTestDocument().Start().Element(PanelClass).Element(BamlTestDocuments.ButtonType, ButtonUid)
        .Property(KnownContentProperty, GreetingText).EndElement().EndElement().End();

    /// <summary>Creates a stack panel that has a text block, with a text, a bold element, a text and an italic element.</summary>
    /// <returns>The document.</returns>
    private static BamlTestDocument Rich() => new BamlTestDocument().Start().Element(PanelClass).Element(TextBlockClass, TextUid).Text("Hello ")
        .Element(BoldClass, BoldUid).Text("world").EndElement().Text(" and ").Element(ItalicClass, ItalicUid).Text("friends").EndElement()
        .EndElement().EndElement().End();

    /// <summary>Records the errors that a localizer reports.</summary>
    /// <param name="localizer">The localizer.</param>
    /// <returns>The list that receives the errors.</returns>
    private static List<BamlLocalizerError> Collect(BamlLocalizer localizer)
    {
        List<BamlLocalizerError> errors = [];
        localizer.ErrorNotify += (_, e) => errors.Add(e.Error);
        return errors;
    }

    /// <summary>Writes the localized BAML.</summary>
    /// <param name="localizer">The localizer.</param>
    /// <param name="resources">The localized resources.</param>
    /// <returns>The BAML.</returns>
    private static byte[] Update(BamlLocalizer localizer, BamlLocalizationDictionary resources)
    {
        using MemoryStream output = new();
        localizer.UpdateBaml(output, resources);
        return output.ToArray();
    }

    /// <summary>Describes the elements, string properties and texts of a document in order.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>The names of the types of the elements, "name='value'" for the properties, quoted texts and "/" for each end of an element.</returns>
    private static string Outline(byte[] bytes)
    {
        var document = BamlRecordParser.Parse(bytes);
        var map = new BamlMapTable();
        List<string> parts = [];
        foreach (var record in document.Records)
        {
            map.Load(record);
            var part = Describe(map, record);
            if (part.Length > 0)
            {
                parts.Add(part);
            }
        }

        return string.Join(' ', parts);
    }

    /// <summary>Describes a record for the outline.</summary>
    /// <param name="map">The map table.</param>
    /// <param name="record">The record.</param>
    /// <returns>The description, or an empty string for a record that the outline leaves out.</returns>
    private static string Describe(BamlMapTable map, BamlRecord record)
    {
        if (record.Type == BamlRecordType.ElementStart)
        {
            var name = map.GetTypeName(record.FirstId);
            return name[(name.LastIndexOf('.') + 1)..];
        }

        return record.Type switch
        {
            BamlRecordType.ElementEnd => "/",
            BamlRecordType.Property or BamlRecordType.PropertyWithConverter => $"{map.GetAttributeName(record.FirstId)}='{record.Value}'",
            BamlRecordType.Text => $"'{record.Value}'",
            _ => string.Empty,
        };
    }

    /// <summary>A resolver that gives the content property of a button localizability and gives classes formatting tags.</summary>
    private sealed class TestResolver : BamlLocalizabilityResolver
    {
        /// <summary>Gets the formatting tag of each class.</summary>
        internal Dictionary<string, string> FormattingTags { get; } = [];

        /// <summary>Gets or sets the localizability of the properties, or null for none.</summary>
        internal LocalizabilityAttribute? Property { get; set; }

        /// <inheritdoc/>
        public override ElementLocalizability GetElementLocalizability(string assembly, string className) =>
            new(FormattingTags.GetValueOrDefault(className), new(LocalizationCategory.Text));

        /// <inheritdoc/>
        public override LocalizabilityAttribute GetPropertyLocalizability(string assembly, string className, string property) =>
            Property ?? new(LocalizationCategory.Inherit);

        /// <inheritdoc/>
        public override string ResolveAssemblyFromClass(string className) => typeof(Button).Assembly.FullName!;

        /// <inheritdoc/>
        public override string ResolveFormattingTagToClass(string formattingTag)
        {
            foreach (var pair in FormattingTags)
            {
                if (SameText(pair.Value, formattingTag))
                {
                    return pair.Key;
                }
            }

            return string.Empty;
        }

        /// <summary>Determines whether two names are the same.</summary>
        /// <param name="left">The first name.</param>
        /// <param name="right">The second name.</param>
        /// <returns>Whether the names are equal.</returns>
        private static bool SameText(string left, string right) => left == right;
    }
}
