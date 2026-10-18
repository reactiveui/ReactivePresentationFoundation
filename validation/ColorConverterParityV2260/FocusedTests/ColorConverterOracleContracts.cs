using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using FrozenConverterInputs;

// External source-derived results only; no canonical implementation is linked here.
public sealed class ColorConverterOracleContracts
{
    const string Header = "id,entry,culture,currentCulture,inputJson,outcome,a,r,g,b,scABits,scRBits,scGBits,scBBits,origin,formattedJson,exceptionType,paramName";
    static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    // RFC4180 records, including quoted commas, quotes, and embedded CR/LF.
    static List<string[]> Csv(string text)
    {
        var rows = new List<string[]>(); var cells = new List<string>(); var cell = new StringBuilder();
        bool quoted=false, closed=false, started=false;
        for(int i=0;i<text.Length;i++) {
            char c=text[i];
            if(quoted) {
                if(c=='"') { if(i+1<text.Length && text[i+1]=='"') { cell.Append('"'); i++; } else { quoted=false; closed=true; } }
                else cell.Append(c);
                continue;
            }
            if(c==',' || c=='\r' || c=='\n') {
                cells.Add(cell.ToString()); cell.Clear(); closed=false; started=false;
                if(c!=',') {
                    if(c=='\r') { Check(i+1<text.Length && text[i+1]=='\n',"Bare CSV CR"); i++; }
                    rows.Add(cells.ToArray()); cells.Clear();
                }
                continue;
            }
            Check(!closed,"Characters after closing CSV quote");
            if(c=='"') { Check(!started && cell.Length==0,"Quote in unquoted CSV field"); quoted=true; started=true; }
            else { cell.Append(c); started=true; }
        }
        Check(!quoted,"Unterminated CSV quote");
        if(started || closed || cells.Count!=0) { cells.Add(cell.ToString()); rows.Add(cells.ToArray()); }
        return rows;
    }
    static uint Hex(string text) {
        Check(text.Length==8 && text.All(c=>c is >= '0' and <= '9' or >= 'A' and <= 'F'),"Noncanonical float bits");
        return uint.Parse(text,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
    }
    static void Empty(string[] row,int start,int count) => Check(row.Skip(start).Take(count).All(s=>s.Length==0),row[0]+" unexpected output fields");

    [Test, NotInParallel]
    public void Frozen_converter_matrix_matches_actual_product()
    {
        string path=Environment.GetEnvironmentVariable("COLOR_CONVERTER_ORACLE_CSV") ?? throw new InvalidOperationException("COLOR_CONVERTER_ORACLE_CSV required");
        string hash=Environment.GetEnvironmentVariable("COLOR_CONVERTER_ORACLE_SHA256") ?? throw new InvalidOperationException("COLOR_CONVERTER_ORACLE_SHA256 required");
        Check(hash.Length==64 && hash.All(Uri.IsHexDigit),"Invalid pinned converter SHA256");
        byte[] bytes=File.ReadAllBytes(path);
        Check(Convert.ToHexString(SHA256.HashData(bytes)).Equals(hash,StringComparison.OrdinalIgnoreCase),"Converter oracle SHA256 mismatch");
        var rows=Csv(new UTF8Encoding(false,true).GetString(bytes));
        Check(rows.Count>1 && rows[0].SequenceEqual(Header.Split(',')),"Converter oracle header/nonempty dimensions");
        var vectors=Vectors.All().ToArray();
        var inputs=vectors.ToDictionary(v=>v.Id,StringComparer.Ordinal);
        Check(vectors.Length==7207 && rows.Count==vectors.Length+1,"Converter full matrix count");
        var seen=new HashSet<string>(StringComparer.Ordinal);
        var converter=new ColorConverter(); var previous=CultureInfo.CurrentCulture;
        int excluded=0; int ordinal=0;
        try {
            foreach(var row in rows.Skip(1)) {
                Check(row.Length==18 && seen.Add(row[0]) && inputs.ContainsKey(row[0]),"Converter row shape/ID/duplicate");
                var v=inputs[row[0]];
                Check(row[0]==(++ordinal).ToString("D6",CultureInfo.InvariantCulture),"Non-increasing converter ID");
                Check(row.Take(5).SequenceEqual(new[]{v.Id,v.Entry,v.Culture,v.CurrentCulture,JsonSerializer.Serialize(v.Text)}),v.Id+" canonical input key mismatch");
                CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(v.CurrentCulture);
                CultureInfo? culture=Vectors.Culture(v.Culture);
                bool icc=v.Text?.Trim().StartsWith("ContextColor ",StringComparison.OrdinalIgnoreCase)==true;
                if(row[5]=="excluded-icc") { Check(icc,v.Id+" invalid ICC exclusion"); Empty(row,6,12); excluded++; continue; }
                Check(!icc,v.Id+" ICC must be explicitly excluded");
                Check(row[5] is "color" or "null" or "exception",v.Id+" unknown outcome");
                object? result=null; Exception? error=null;
                Check(v.Entry is "static" or "instance" or "inherited",v.Id+" canonical entry");
                // Only the actual conversion is caught. Validation failures never become candidate exceptions.
                try {
                    result=v.Entry switch {
                        "static"=>ColorConverter.ConvertFromString(v.Text),
                        "instance"=>converter.ConvertFrom(null!,culture,v.Text!),
                        "inherited"=>((TypeConverter)converter).ConvertFromString(null!,culture,v.Text!),
                        _=>throw new InvalidOperationException("Unknown canonical entry")
                    };
                } catch(Exception ex) { error=ex; }
                if(row[5]=="exception") {
                    Empty(row,6,10);
                    Check(error!=null && error.GetType().FullName==row[16],v.Id+" exception type");
                    Check((error is ArgumentException arg ? arg.ParamName ?? "" : "")==row[17],v.Id+" exception parameter");
                    continue;
                }
                Check(error==null,v.Id+" unexpected exception: "+error);
                Empty(row,16,2);
                if(row[5]=="null") { Check(result==null,v.Id+" expected null"); Empty(row,6,10); continue; }
                Check(result is Color,v.Id+" expected Color"); Color color=(Color)result!;
                byte[] channels={color.A,color.R,color.G,color.B}; float[] floats={color.ScA,color.ScR,color.ScG,color.ScB};
                for(int i=0;i<4;i++) {
                    Check(row[6+i]==channels[i].ToString(CultureInfo.InvariantCulture),v.Id+" byte "+i);
                    Check(row[10+i]=="NaN" ? float.IsNaN(floats[i]) : BitConverter.SingleToUInt32Bits(floats[i])==Hex(row[10+i]),v.Id+" float "+i);
                }
                Check(row[14] is "sc" or "byte",v.Id+" origin token");
                string formatted=color.ToString(culture);
                Check(formatted.StartsWith(row[14]=="sc" ? "sc#" : "#",StringComparison.Ordinal),v.Id+" public origin prefix");
                Check(JsonSerializer.Serialize(formatted)==row[15],v.Id+" formatted string");
            }
        } finally { CultureInfo.CurrentCulture=previous; }
        Check(seen.SetEquals(inputs.Keys),"Converter missing canonical inputs");
        Check(excluded==vectors.Count(v=>v.Text?.Trim().StartsWith("ContextColor ",StringComparison.OrdinalIgnoreCase)==true),"Converter ICC exclusion count");
        Console.WriteLine($"CONVERTER_ORACLE rows={seen.Count} excluded-icc={excluded} SHA256={hash}; source-derived; no Windows WPF parity claim");
    }
}
