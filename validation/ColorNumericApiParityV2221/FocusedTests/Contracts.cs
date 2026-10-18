using System.Globalization;
using System.Windows.Media;
public class ColorValueContracts
{
    // Changes its NumberFormatInfo after the first request. ICustomFormatter supplies
    // the channel literals independently so only separator selection is observed.
    sealed class ChangingProvider : IFormatProvider, ICustomFormatter
    {
        public int NumberRequests { get; private set; }
        public object? GetFormat(Type? type)
        {
            if (type == typeof(ICustomFormatter)) return this;
            if (type != typeof(NumberFormatInfo)) return null;
            NumberRequests++;
            return CultureInfo.GetCultureInfo(NumberRequests == 1 ? "fr-FR" : "en-US").NumberFormat;
        }
        public string Format(string? format, object? arg, IFormatProvider? provider) =>
            arg is char separator ? separator.ToString() : "0.5";
    }
    static HashSet<int> RequiredFloatInputs()
    {
        // Independent specification of the finite input matrix, never conversions.
        var keys = new HashSet<int>();
        void Add(float f) => keys.Add(Bits(f));
        foreach (float f in new[] { float.NegativeInfinity, -float.MaxValue, -2f, -1f, -float.Epsilon, -0f, 0f, float.Epsilon, .0031308f, .25f, .5f, .75f, 1f, 2f, float.MaxValue, float.PositiveInfinity, float.NaN, BitConverter.Int32BitsToSingle(0x7fc00001) })
        {
            Add(f);
            if (float.IsFinite(f)) { Add(float.BitDecrement(f)); Add(float.BitIncrement(f)); }
        }
        for (int k = 0; k < 255; k++)
        {
            float f = (float)((k + .5) / 255.0);
            Add(f); Add(float.BitDecrement(f)); Add(float.BitIncrement(f));
        }
        return keys;
    }
    static string[] ReadFrozenRows()
    {
        string path = Environment.GetEnvironmentVariable("COLOR_VALUE_ORACLE_CSV") ?? throw new Exception("COLOR_VALUE_ORACLE_CSV is required");
        string hash = Environment.GetEnvironmentVariable("COLOR_VALUE_ORACLE_SHA256") ?? throw new Exception("COLOR_VALUE_ORACLE_SHA256 must pin the already frozen CSV");
        Check(hash.Length == 64 && string.Equals(hash, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))), StringComparison.OrdinalIgnoreCase));
        string[] lines = File.ReadAllLines(path);
        Check(lines.Length > 0 && lines[0] == "# byte rows: D,input,decodedBits,alphaBits,encodedByte; float rows: F,inputBits,encodedByte,factoryAlpha,setterAlpha,clampedBits,clampedRgb,clampedAlpha");
        string[] rows = lines.Skip(1).ToArray();
        var requiredFloats = RequiredFloatInputs();
        Check(rows.Length == 256 + requiredFloats.Count);
        var byteKeys = new HashSet<int>();
        var floatKeys = new HashSet<int>();
        foreach (string row in rows)
        {
            string[] fields = row.Split(',');
            Check(fields[0] is "D" or "F");
            Check(fields.Length == (fields[0] == "D" ? 5 : 8));
            int key = int.Parse(fields[1], CultureInfo.InvariantCulture);
            Check(fields[0] == "D" ? key >= 0 && key <= 255 && byteKeys.Add(key) : floatKeys.Add(key));
            foreach (string field in fields.Skip(1)) _ = int.Parse(field, CultureInfo.InvariantCulture);
        }
        Check(byteKeys.SetEquals(Enumerable.Range(0, 256)));
        Check(floatKeys.SetEquals(requiredFloats));
        return rows;
    }
    static void Check(bool ok) { if (!ok) throw new Exception("Color assertion failed"); }
    static int Bits(float f) => BitConverter.SingleToInt32Bits(f);
    static byte[] Bytes(Color c) => [c.A,c.R,c.G,c.B];
    static float[] Floats(Color c) => [c.ScA,c.ScR,c.ScG,c.ScB];
    static Color SetByte(Color c,int channel,byte v) { switch(channel) { case 0:c.A=v;break;case 1:c.R=v;break;case 2:c.G=v;break;default:c.B=v;break;} return c; }
    static Color SetFloat(Color c,int channel,float v) { switch(channel) { case 0:c.ScA=v;break;case 1:c.ScR=v;break;case 2:c.ScG=v;break;default:c.ScB=v;break;} return c; }
    static void Throws<T>(string? value) where T:Exception
    { try { Color.Parse(value!); } catch(T) { return; } throw new Exception("Expected "+typeof(T)); }
    [Test]
    public void Actual_product_color_value_contracts()
    {
        foreach (string name in new[]{"RPF.Core","System.Xaml","RPF.WindowsBase","WindowsBase","PresentationCore","PresentationFramework","ReactiveUI.Primitives","AngleSharp"})
        { var assembly=System.Reflection.Assembly.Load(name);Check(!string.IsNullOrWhiteSpace(assembly.Location));Console.WriteLine($"ACTUAL {name} {assembly.Location} {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(assembly.Location)))}"); }
        Check(typeof(Color).Assembly.GetName().Name=="PresentationCore");
        // Frozen oracle output is generated independently before this fixture starts.
        foreach (string line in ReadFrozenRows())
        {
            int[] v=line.Split(',').Skip(1).Select(int.Parse).ToArray();
            if(line[0]=='D')
            {
                byte x=(byte)v[0];
                for(int channel=0;channel<4;channel++)
                {
                    Color start=Color.FromArgb(73,17,91,203), c=SetByte(start,channel,x);
                    var expected=Bytes(start);expected[channel]=x;
                    Check(Bytes(c).SequenceEqual(expected));
                    var bits=Floats(start).Select(Bits).ToArray();bits[channel]=channel==0?v[2]:v[1];
                    Check(Floats(c).Select(Bits).SequenceEqual(bits));
                    Color factory=Color.FromArgb(expected[0],expected[1],expected[2],expected[3]);
                    Check(c==factory);Check(c.ToString()==factory.ToString());
                }
                Color rgb=Color.FromRgb(x,x,x);Check(rgb.A==255&&Bits(rgb.ScR)==v[1]&&rgb.ScA==1);
                Color ctor=new(A:x,R:x,G:x,B:x);ctor.Deconstruct(out var a,out var r,out var g,out var b);
                Check(a==x&&r==x&&g==x&&b==x);Check(Color.Parse(ctor.ToString())==ctor);
            }
            else
            {
                float f=BitConverter.Int32BitsToSingle(v[0]);
                Color factory=Color.FromScRgb(f,f,f,f);
                Check(Bytes(factory).SequenceEqual(new byte[]{(byte)v[2],(byte)v[1],(byte)v[1],(byte)v[1]}));
                Check(Floats(factory).All(x=>Bits(x)==v[0]));
                for(int channel=0;channel<4;channel++)
                {
                    Color start=Color.FromArgb(73,17,91,203), c=SetFloat(start,channel,f);
                    var expected=Bytes(start);expected[channel]=(byte)(channel==0?v[3]:v[1]);
                    Check(Bytes(c).SequenceEqual(expected));
                    var bits=Floats(start).Select(Bits).ToArray();bits[channel]=v[0];Check(Floats(c).Select(Bits).SequenceEqual(bits));
                    Color other=SetFloat(start,channel,.123f);Check(c!=other);Check(!c.Equals(other));
                    if(float.IsNaN(f)) { Check(!c.Equals(c));Check(!c.Equals((object)c));Check(!Color.Equals(c,c)); }
                    c.Clamp();Check(Bits(Floats(c)[channel])==v[4]);Check(Bytes(c)[channel]==(byte)(channel==0?v[6]:v[5]));
                }
                factory.Clamp();Check(Floats(factory).All(x=>Bits(x)==v[4]));
                Check(Bytes(factory).SequenceEqual(new byte[]{(byte)v[6],(byte)v[5],(byte)v[5],(byte)v[5]}));
                var saved=Bytes(factory);factory.Clamp();Check(saved.SequenceEqual(Bytes(factory)));
            }
        }
        Color zero=default;Check(zero==new Color()&&zero==(new Color[1])[0]);Check(zero.ToString()=="#00000000");
        Color half=Color.FromScRgb(.5f,.5f,.5f,.5f), copy=half;copy.ScA=.5f;
        Check(half.A==128&&copy.A==127&&copy==half&&copy.GetHashCode()==half.GetHashCode());
        Check(half.GetHashCode()==(half.ScA.GetHashCode()^half.ScR.GetHashCode()^half.ScG.GetHashCode()^half.ScB.GetHashCode()));
        // Expected hashes use literal inputs, not values read back from the product.
        int distinctExpected = 0f.GetHashCode() ^ 1f.GetHashCode() ^ 2f.GetHashCode() ^ 4f.GetHashCode();
        Check(distinctExpected != 0);
        Check(Color.FromScRgb(0f, 1f, 2f, 4f).GetHashCode() == distinctExpected);
        Check(Color.FromScRgb(.25f, -.5f, .75f, 2f).GetHashCode() == (.25f.GetHashCode() ^ (-.5f).GetHashCode() ^ .75f.GetHashCode() ^ 2f.GetHashCode()));
        Check(default(Color).GetHashCode() == 0);
        Check(Color.FromScRgb(-0f, -0f, -0f, -0f).GetHashCode() == default(Color).GetHashCode());
        Check(Color.FromArgb(255, 255, 0, 0).GetHashCode() == Color.FromScRgb(1f, 1f, 0f, 0f).GetHashCode());
        Check(half.Equals((object)copy)&&((IEquatable<Color>)half).Equals(copy)&&Color.Equals(half,copy));
        Check(!half.Equals(null)&&!half.Equals("color"));
        Check(Color.FromScRgb(0,0,0,0)==Color.FromScRgb(-0f,-0f,-0f,-0f));
        Check(Color.FromScRgb(float.PositiveInfinity,0,0,0)==Color.FromScRgb(float.PositiveInfinity,0,0,0));
        Check(Color.FromScRgb(float.PositiveInfinity,0,0,0)!=Color.FromScRgb(float.NegativeInfinity,0,0,0));
        Check(half.ToString(CultureInfo.InvariantCulture)=="sc#0.5, 0.5, 0.5, 0.5");
        Check(half.ToString(CultureInfo.GetCultureInfo("fr-FR"))=="sc#0,5; 0,5; 0,5; 0,5");
        var changingProvider = new ChangingProvider();
        Check(half.ToString(changingProvider) == "sc#0.5; 0.5; 0.5; 0.5");
        Check(changingProvider.NumberRequests == 1);
        Check(((IFormattable)half).ToString(null,CultureInfo.InvariantCulture)=="#80BCBCBC");
        Check(((IFormattable)half).ToString("F1",CultureInfo.InvariantCulture)=="sc#0.5, 0.5, 0.5, 0.5");
        copy.A=0;copy.R=0;copy.G=0;copy.B=0;copy.Clamp();Check(copy.ToString().StartsWith("sc#"));
        Color byteOrigin=new(){ScA=.5f,ScR=.5f,ScG=.5f,ScB=.5f};Check(byteOrigin.ToString()=="#7FBCBCBC");
        Check(byteOrigin.ToString(CultureInfo.GetCultureInfo("fr-FR")) == "#7FBCBCBC");
        var byteProvider = new ChangingProvider();
        Check(byteOrigin.ToString(byteProvider) == "#0.50.50.50.5");
        Check(byteProvider.NumberRequests == 0);
        Color withCopy=half with { ScR=.25f };Check(withCopy.ScR==.25f&&half.ScR==.5f);
        var oldCulture=CultureInfo.CurrentCulture;try { CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");Check(half.ToString()=="sc#0,5; 0,5; 0,5; 0,5"); } finally { CultureInfo.CurrentCulture=oldCulture; }
        foreach(float f in new[]{-2f,2f}) { var all=Color.FromScRgb(f,f,f,f);all.Clamp();Check(Floats(all).All(x=>x==(f<0?0f:1f))); }
        var mixed=Color.FromScRgb(-2f,2f,.5f,-2f);mixed.Clamp();Check(mixed.ScA==0&&mixed.ScR==1&&mixed.ScG==.5f&&mixed.ScB==0);
        Check(Color.Parse("red")==Color.FromRgb(255,0,0));Check(Color.Parse("#010203")==Color.FromRgb(1,2,3));
        Throws<ArgumentNullException>(null);Throws<ArgumentException>("");Throws<ArgumentException>(" ");
        Throws<NotSupportedException>("unknown");Throws<FormatException>("#123");Throws<FormatException>("#GGGGGG");Throws<OverflowException>("#100000000");
        Console.WriteLine("Actual product Color fixture passed; numeric expectations are pinned-source vectors, not Windows WPF runtime evidence.");
    }
}
