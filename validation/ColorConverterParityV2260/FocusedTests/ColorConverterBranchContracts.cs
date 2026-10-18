using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

// Literal expectations describe the public contract. No parser or transfer formula oracle.
public sealed class ColorConverterBranchContracts
{
    static void Check(bool value, string label) { if (!value) throw new InvalidOperationException(label); }
    static Color Parse(string text, CultureInfo? culture = null) => (Color)new ColorConverter().ConvertFrom(null!, culture ?? CultureInfo.InvariantCulture, text);
    static Exception Error(Action action)
    {
        try { action(); } catch (Exception e) { return e; }
        throw new Exception("Expected conversion failure");
    }
    static void Failure<T>(string text, string? message = null) where T : Exception
    {
        var e = Error(() => Parse(text));
        Check(e.GetType() == typeof(T), text + ": " + e);
        if (message != null) Check(e.Message == message, text + ": diagnostic " + e.Message);
    }
    static void Bytes(Color c, byte a, byte r, byte g, byte b) => Check(c.A == a && c.R == r && c.G == g && c.B == b, "ARGB literal");

    [Test]
    public void EveryHexChannelPositionAndAsciiBoundary()
    {
        // Both cases and numeric endpoints appear in every physical digit position.
        foreach (var item in new (string Text, byte A, byte R, byte G, byte B)[] {
            ("#000",255,0,0,0), ("#999",255,153,153,153), ("#aaa",255,170,170,170),
            ("#fff",255,255,255,255), ("#AAA",255,170,170,170), ("#FFF",255,255,255,255),
            ("#0000",0,0,0,0), ("#9999",153,153,153,153), ("#aaaa",170,170,170,170),
            ("#ffff",255,255,255,255), ("#AAAA",170,170,170,170), ("#FFFF",255,255,255,255),
            ("#0099aa",255,0,153,170), ("#ffAAFF",255,255,170,255),
            ("#0099aaff",0,153,170,255), ("#FFAA9900",255,170,153,0),
            ("#01234567",1,35,69,103), ("#89abcdef",137,171,205,239),
            ("#89ABCDEF",137,171,205,239) }) Bytes(Parse(item.Text),item.A,item.R,item.G,item.B);
        foreach (var seed in new[]{"#000", "#0000", "#000000", "#00000000"})
        foreach (var invalid in new[]{'/', ':', '@', 'G', '`', 'g', '\u0660', '\uFF10', ' ', '\t', '#', '-'})
        for (int i=1;i<seed.Length;i++) {
            if (seed.Length==5 && i==4 && char.IsWhiteSpace(invalid)) continue; // Trims to valid #RGB.
            char[] chars=seed.ToCharArray(); chars[i]=invalid;
            // Trailing whitespace is trimmed before length validation and remains invalid here.
            Failure<FormatException>(new string(chars), "Token is not valid.");
        }
        foreach (var text in new[]{"#0", "#00", "#00000", "#0000000", "#000000000", "#0000000000"})
            Failure<FormatException>(text,"Token is not valid.");
    }

    [Test]
    public void TokenizerWhitespaceSeparatorsAndExactFailureOrder()
    {
        foreach(var text in new[]{"sc#0,0,1", "sc# 0 0 1", "sc#\u20030\t,\u20030\r\n,1", "sc#0 , 0 , 1", "sc#0\u20030\u20031"})
            Bytes(Parse(text),255,0,0,255);
        Bytes(Parse("sc#0,0,0,1"),0,0,0,255);
        foreach(var text in new[]{"sc#0,0,1,2,3", "sc#0 0 1 2 3", "sc#0,0,1,2,bad"})
            Failure<FormatException>(text,"Token is not valid.");
        Failure<InvalidOperationException>("sc#", "Premature string termination encountered while parsing ''.");
        Failure<InvalidOperationException>("sc#0", "Premature string termination encountered while parsing '0'.");
        Failure<InvalidOperationException>("sc#0 0", "Premature string termination encountered while parsing '0 0'.");
        Failure<InvalidOperationException>("sc#,0,1", "Empty token encountered at position 1 while parsing ',0,1'.");
        Failure<InvalidOperationException>("sc#0,,1", "Empty token encountered at position 3 while parsing '0,,1'.");
        Failure<InvalidOperationException>("sc#0, ,1", "Empty token encountered at position 4 while parsing '0, ,1'.");
        Failure<InvalidOperationException>("sc#0,0,1,", "Empty token encountered at position 6 while parsing '0,0,1,'.");
        Failure<InvalidOperationException>("sc#0,0,1,2,", "Empty token encountered at position 8 while parsing '0,0,1,2,'.");
        Failure<InvalidOperationException>("sc#bad,,0,1", "Empty token encountered at position 5 while parsing 'bad,,0,1'.");
        foreach(var text in new[]{"sc#bad,0,1", "sc#0,bad,1", "sc#0,0,bad", "sc#0,0,1,bad", "sc#\"0\",0,1", "sc#0;0;1"}) Failure<FormatException>(text);
        foreach(var text in new[]{"ContextColor profile 0", "cOnTeXtCoLoR malformed", " ContextColor  anything  "})
            Failure<NotSupportedException>(text,"ICC profile colors are not supported.");
        foreach(var text in new[]{"ContextColor", "ContextColor ", "ContextColor\tprofile", "Sc#0,0,1", "SC#0,0,1", "sc #0,0,1", "not-a-color"})
            Failure<FormatException>(text,"Token is not valid.");
    }

    [Test]
    public void CulturesFloatBitsAndLiteralOutput()
    {
        var custom=(CultureInfo)CultureInfo.InvariantCulture.Clone();
        custom.TextInfo.ListSeparator=";";
        Bytes(Parse("sc#0.5,0,1",custom),255,188,0,255);
        custom.NumberFormat.NumberDecimalSeparator=",";
        custom.TextInfo.ListSeparator="|";
        Bytes(Parse("sc#0,5;0;1",custom),255,188,0,255);
        var c=Parse("sc#-0,+0,1e0");
        Check(BitConverter.SingleToInt32Bits(c.ScR)==int.MinValue,"signed zero");
        Check(BitConverter.SingleToInt32Bits(c.ScG)==0 && c.ScB==1,"positive zero/exponent");
        c=Parse("sc#NaN,Infinity,-Infinity");
        Check(float.IsNaN(c.ScR) && float.IsPositiveInfinity(c.ScG) && float.IsNegativeInfinity(c.ScB),"special floats");
        Bytes(c,255,0,255,0);
        c=Parse("sc#1e1000,-1e1000,0");
        Check(float.IsPositiveInfinity(c.ScR) && float.IsNegativeInfinity(c.ScG),"overflow saturation");
        var converter=new ColorConverter();
        Check((string)converter.ConvertTo(null!,CultureInfo.InvariantCulture,Parse("#12345678"),typeof(string))=="#12345678","byte literal formatting");
        Check((string)converter.ConvertTo(null!,CultureInfo.InvariantCulture,Parse("sc#0.25,0.5,0.75,1"),typeof(string))=="sc#0.25, 0.5, 0.75, 1","linear literal formatting");
    }

    [Test]
    public void CultureOutputSerializerAndMutatedDescriptors()
    {
        var converter=new ColorConverter();
        var previous=CultureInfo.CurrentCulture;
        try {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");
            var linear=Parse("sc#0.25,0.5,0.75,1");
            Check((string)converter.ConvertTo(null!,CultureInfo.CurrentCulture,linear,typeof(string))=="sc#0,25; 0,5; 0,75; 1","French explicit output");
            Check((string)converter.ConvertTo(null!,null!,linear,typeof(string))=="sc#0,25; 0,5; 0,75; 1","French ambient output");
            var serializer=System.Windows.Markup.ValueSerializer.GetSerializerFor(typeof(Color))!;
            Check(serializer.ConvertToString(linear,null!)=="sc#0.25, 0.5, 0.75, 1","serializer invariant output");
            var descriptor=(InstanceDescriptor)converter.ConvertTo(null!,null!,linear,typeof(InstanceDescriptor));
            Check((string)converter.ConvertTo(null!,CultureInfo.InvariantCulture,descriptor.Invoke(),typeof(string))=="#40BCE1FF","byte reconstructed formatting");
            var changed=Color.FromScRgb(0,0,0,0);
            changed.ScA=0.5F; changed.ScR=float.NaN; changed.ScG=float.PositiveInfinity; changed.ScB=float.NegativeInfinity;
            descriptor=(InstanceDescriptor)converter.ConvertTo(null!,null!,changed,typeof(InstanceDescriptor));
            Check(descriptor.Arguments.Cast<object>().SequenceEqual(new object[]{(byte)127,(byte)0,(byte)255,(byte)0}),"setter special descriptor bytes");
            Bytes((Color)descriptor.Invoke()!,127,0,255,0);
            Check(descriptor.IsComplete,"descriptor complete");
        } finally { CultureInfo.CurrentCulture=previous; }
    }

    [Test]
    public void AllConversionFallbackCombinationsAndPublicMetadata()
    {
        var converter=new ColorConverter();
        foreach(object? value in new object?[]{null,123,new object(),"red"}) {
            Check(Error(()=>converter.ConvertTo(null!,null!,value!,typeof(InstanceDescriptor))).GetType()==typeof(NotSupportedException),"descriptor fallback");
            Check(Error(()=>converter.ConvertTo(null!,null!,value!,typeof(int))).GetType()==typeof(NotSupportedException),"other fallback");
            Check(Error(()=>converter.ConvertTo(null!,null!,value!,null!)).GetType()==typeof(ArgumentNullException),"null destination fallback");
        }
        Check(Error(()=>converter.ConvertFrom(null!,null!,null!)).GetType()==typeof(NotSupportedException),"instance null");
        foreach(object value in new object[]{1,new object(),new byte[]{1},Color.FromRgb(1,2,3)}) {
            var e=(ArgumentException)Error(()=>converter.ConvertFrom(null!,null!,value));
            Check(e.ParamName=="value" && e.Message.StartsWith("The object passed to 'ConvertFrom' is not a valid type.",StringComparison.Ordinal),"object rejection");
        }
        Check((string)converter.ConvertTo(null!,CultureInfo.InvariantCulture,"literal",typeof(string))=="literal","string base fallback");
        var type=typeof(ColorConverter);
        Check(type.BaseType==typeof(TypeConverter) && type.IsPublic && type.IsSealed,"type shape");
        Check(type.GetConstructors().Single().IsPublic,"public constructor");
        Check((type.Attributes & TypeAttributes.BeforeFieldInit)!=0,"BeforeFieldInit");
        var expected=new Dictionary<string,string> {
            ["CanConvertFrom"]="td,t",["CanConvertTo"]="context,destinationType",
            ["ConvertFrom"]="td,ci,value",["ConvertTo"]="context,culture,value,destinationType",
            ["ConvertFromString"]="value" };
        foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly)) {
            Check(expected.TryGetValue(method.Name,out var names) && string.Join(",",method.GetParameters().Select(p=>p.Name))==names,"method metadata "+method.Name);
            Check(method.GetCustomAttributesData().Count==0,"method attributes "+method.Name);
            Check(method.ReturnParameter.GetCustomAttributesData().Count==0,"return attributes");
            Check(method.GetParameters().All(p=>p.GetCustomAttributesData().Count==0),"parameter attributes");
            Check(method.IsStatic ? !method.IsVirtual : method.IsVirtual && method.GetBaseDefinition().DeclaringType==typeof(TypeConverter),"dispatch");
        }
        var attrs=typeof(Color).GetCustomAttributesData();
        Check(attrs.Count(a=>a.AttributeType==typeof(TypeConverterAttribute))==1,"single Color converter attribute");
        var attr=attrs.Single(a=>a.AttributeType==typeof(TypeConverterAttribute));
        Check((Type)attr.ConstructorArguments.Single().Value! == typeof(ColorConverter),"attribute payload");
        Check(TypeDescriptor.GetConverter(typeof(Color)) is ColorConverter,"TypeDescriptor discovery");
        Check(TypeDescriptor.GetConverter(Parse("Red")) is ColorConverter,"boxed Color discovery");
    }
}
