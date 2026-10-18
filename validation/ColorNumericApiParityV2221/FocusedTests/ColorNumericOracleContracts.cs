using System.Globalization;
using System.Security.Cryptography;
using System.Windows.Media;

public sealed class ColorNumericOracleContracts
{
    const string Header = "id,operation,left_label,left_kind,left_a,left_r,left_g,left_b,right_label,right_kind,right_a,right_r,right_g,right_b,coefficient,expected_close,a,r,g,b,sc_a,sc_r,sc_g,sc_b,origin,clamp_a,clamp_r,clamp_g,clamp_b,clamp_sc_a,clamp_sc_r,clamp_sc_g,clamp_sc_b";
    static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    static uint Hex(string s)
    {
        Check(s.Length == 8 && s.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F'), "Noncanonical hex: " + s);
        return uint.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }
    static float Float(string s) => BitConverter.Int32BitsToSingle(unchecked((int)Hex(s)));
    static Color Input(string[] f, int index)
    {
        string kind = f[index];
        uint[] bits = f.Skip(index + 1).Take(4).Select(Hex).ToArray();
        if (kind is "ARGB" or "SCSETARGB") Check(bits.All(x => x <= 255), "Invalid byte input");
        if (kind == "D") { Check(bits.All(x => x == 0), "Invalid default input"); return default; }
        if (kind == "ARGB") return Color.FromArgb((byte)bits[0], (byte)bits[1], (byte)bits[2], (byte)bits[3]);
        if (kind == "SC") return Color.FromScRgb(Float(f[index+1]), Float(f[index+2]), Float(f[index+3]), Float(f[index+4]));
        Color value = kind == "SCSETARGB" ? Color.FromScRgb(0, 0, 0, 0) : default;
        if (kind == "SCSETARGB") { value.A=(byte)bits[0]; value.R=(byte)bits[1]; value.G=(byte)bits[2]; value.B=(byte)bits[3]; return value; }
        Check(kind == "SETSC", "Unknown input kind");
        value.ScA=Float(f[index+1]); value.ScR=Float(f[index+2]); value.ScG=Float(f[index+3]); value.ScB=Float(f[index+4]);
        return value;
    }
    static void State(Color value, string[] f, int bytes, int floats, string id)
    {
        byte[] actualBytes = [value.A, value.R, value.G, value.B];
        float[] actualFloats = [value.ScA, value.ScR, value.ScG, value.ScB];
        for (int i=0;i<4;i++)
        {
            Check(f[bytes+i] == actualBytes[i].ToString(CultureInfo.InvariantCulture), id + " byte " + i);
            Check(f[floats+i] == "nan" ? float.IsNaN(actualFloats[i]) : unchecked((uint)BitConverter.SingleToInt32Bits(actualFloats[i])) == Hex(f[floats+i]), id + " float " + i);
        }
    }
    static HashSet<string> RequiredIds()
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for(int i=0;i<32;i++) {
            for(int j=0;j<4;j++) {
                foreach(string op in new[]{"Add","Subtract","Plus","Minus"}) ids.Add($"B-{i:D2}-{j:D2}-{op}");
                ids.Add($"C-P-{i:D2}-{j:D2}");
            }
            for(int j=0;j<16;j++) foreach(string op in new[]{"Multiply","Times"}) ids.Add($"M-{i:D2}-{j:D2}-{op}");
        }
        foreach(string channel in new[]{"R","G","B","A"}) for(int k=0;k<24;k++) ids.Add($"C-T-{channel}-{k:D2}");
        return ids;
    }
    [Test]
    public void All_frozen_numeric_vectors_match_actual_product()
    {
        string path = Environment.GetEnvironmentVariable("COLOR_NUMERIC_ORACLE_CSV") ?? throw new InvalidOperationException("COLOR_NUMERIC_ORACLE_CSV required");
        string hash = Environment.GetEnvironmentVariable("COLOR_NUMERIC_ORACLE_SHA256") ?? throw new InvalidOperationException("COLOR_NUMERIC_ORACLE_SHA256 required");
        Check(hash.Length == 64 && hash.All(Uri.IsHexDigit), "Invalid pinned SHA256");
        Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).Equals(hash, StringComparison.OrdinalIgnoreCase), "Numeric oracle SHA256 mismatch");
        string[] lines=File.ReadAllLines(path);
        Check(lines.Length == 1761 && lines[0] == Header, "Numeric oracle header/count");
        var required=RequiredIds(); var seen=new HashSet<string>(StringComparer.Ordinal);
        Check(FrozenNumericVectors.VectorSpec.ExpectedCount==1760 && FrozenNumericVectors.VectorSpec.Header==Header, "Input specification schema");
        var inputKeys=FrozenNumericVectors.VectorSpec.Rows().ToDictionary(f=>f[0], f=>string.Join(",", f), StringComparer.Ordinal);
        Check(inputKeys.Count==1760 && inputKeys.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(required), "Input specification ID set");
        foreach(string line in lines.Skip(1))
        {
            string[] f=line.Split(',');
            Check(f.Length==33 && required.Contains(f[0]) && seen.Add(f[0]), "Numeric row shape/ID/duplicate");
            string id=f[0], op=f[1];
            Check(string.Join(",",f.Take(15))==inputKeys[id],id+" input key mismatch");
            Check(id.StartsWith("C-",StringComparison.Ordinal) ? op=="AreClose" : id.EndsWith("-"+op,StringComparison.Ordinal), id+" operation");
            Color left=Input(f,3);
            if(op=="AreClose")
            {
                Check(f[14]=="-" && (f[15] is "true" or "false") && f.Skip(16).All(x=>x=="-"), id+" close fields");
                Check(Color.AreClose(left,Input(f,9))==(f[15]=="true"),id+" close");
                continue;
            }
            Check(f[15]=="-" && f[24]=="sc",id+" output fields");
            Color result;
            if(op is "Multiply" or "Times") {
                Check(f.Skip(8).Take(6).All(x=>x=="-"),id+" unary fields");
                result=op=="Multiply" ? Color.Multiply(left,Float(f[14])) : left*Float(f[14]);
            } else {
                Check(f[14]=="-",id+" binary coefficient");
                Color right=Input(f,9);
                result=op switch { "Add"=>Color.Add(left,right), "Plus"=>left+right, "Subtract"=>Color.Subtract(left,right), "Minus"=>left-right, _=>throw new InvalidOperationException(id+" unknown operation") };
            }
            State(result,f,16,20,id);
            Check(result.ToString(CultureInfo.InvariantCulture).StartsWith("sc#",StringComparison.Ordinal),id+" origin");
            result.Clamp(); State(result,f,25,29,id+" clamp");
        }
        Check(seen.SetEquals(required), "Numeric oracle missing IDs");
        Console.WriteLine($"NUMERIC_ORACLE rows={seen.Count} SHA256={hash}");
    }
}
