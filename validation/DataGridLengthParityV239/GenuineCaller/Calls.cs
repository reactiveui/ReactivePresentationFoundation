using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Controls;
using System.Text.Json;

public static class DataGridLengthReferenceCalls
{
    public static string Availability()
    {
        var rows = new List<object>();
        Add(rows,"default", () => default(DataGridLength));
        Add(rows,"pixel", () => new DataGridLength(2.5));
        Add(rows,"auto", () => DataGridLength.Auto);
        Add(rows,"converter-construction", () => new DataGridLengthConverter().GetType().FullName);
        Add(rows,"converter-string", () => new DataGridLengthConverter().ConvertFrom(null,CultureInfo.InvariantCulture,"2*"));
        return JsonSerializer.Serialize(rows);
    }
    public static string Run()
    {
        var rows = new List<object>();
        double[] numbers = [0d, -0d, 1d, 1.5d, -1d, double.Epsilon, double.MaxValue, double.NaN, double.PositiveInfinity, double.NegativeInfinity];
        foreach(var n in numbers) Add(rows,"ctor/pixels/"+N(n),()=>new DataGridLength(n));
        foreach(var unit in new[]{-1,0,1,2,3,4,5,int.MinValue,int.MaxValue})
        foreach(var n in numbers)
        {
            Add(rows,$"ctor/two/{unit}/{N(n)}",()=>new DataGridLength(n,(DataGridLengthUnitType)unit));
            foreach(var desired in numbers)
            foreach(var display in numbers)
                Add(rows,$"ctor/four/{unit}/{N(n)}/{N(desired)}/{N(display)}",()=>new DataGridLength(n,(DataGridLengthUnitType)unit,desired,display));
        }
        Add(rows,"default",()=>default(DataGridLength));
        Add(rows,"Auto",()=>DataGridLength.Auto);
        Add(rows,"SizeToCells",()=>DataGridLength.SizeToCells);
        Add(rows,"SizeToHeader",()=>DataGridLength.SizeToHeader);
        foreach(var n in numbers) Add(rows,"implicit/"+N(n),()=> { DataGridLength x=n; return x; });
        var lengths = new[]{default(DataGridLength),new DataGridLength(0),new DataGridLength(-0d),new DataGridLength(1),DataGridLength.Auto,DataGridLength.SizeToCells,DataGridLength.SizeToHeader,new DataGridLength(1,DataGridLengthUnitType.Star),new DataGridLength(2,DataGridLengthUnitType.Auto),new DataGridLength(1,DataGridLengthUnitType.Pixel,2,3),new DataGridLength(1,DataGridLengthUnitType.Pixel,double.NaN,3)};
        for(int i=0;i<lengths.Length;i++)
        {
            var a=lengths[i];
            Add(rows,$"equals-null/{i}",()=>a.Equals(null));
            Add(rows,$"equals-other/{i}",()=>a.Equals((object)1d));
            Add(rows,$"hash/{i}",()=>a.GetHashCode());
            for(int j=0;j<lengths.Length;j++) { var b=lengths[j]; Add(rows,$"equality/{i}/{j}",()=>new { typed=a.Equals(b), boxed=a.Equals((object)b), eq=a==b, ne=a!=b, hashEqual=a.GetHashCode()==b.GetHashCode() }); }
        }
        TypeConverter c=new DataGridLengthConverter();
        Type?[] types=[null,typeof(string),typeof(byte),typeof(sbyte),typeof(short),typeof(ushort),typeof(int),typeof(uint),typeof(long),typeof(ulong),typeof(float),typeof(double),typeof(decimal),typeof(bool),typeof(object),typeof(InstanceDescriptor),typeof(DataGridLength),typeof(DataGridLengthUnitType)];
        foreach(var type in types) { Add(rows,"can-from/"+type?.FullName,()=>c.CanConvertFrom(null,type!)); Add(rows,"can-to/"+type?.FullName,()=>c.CanConvertTo(null,type)); }
        Add(rows,"type-descriptor",()=>TypeDescriptor.GetConverter(typeof(DataGridLength)).GetType().FullName);
        object?[] values=[null,new object(),true,'3',DBNull.Value,(byte)3,(sbyte)3,(short)3,(ushort)3,3,3u,3L,3UL,3.5f,3.5d,3.5m,-1d,-0d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,decimal.MaxValue,ulong.MaxValue,DayOfWeek.Wednesday];
        for(int i=0;i<values.Length;i++) { var v=values[i]; Add(rows,"from/value/"+i,()=>c.ConvertFrom(null,CultureInfo.InvariantCulture,v!)); foreach(var t in types) Add(rows,$"invalid-to/{i}/{t?.FullName}",()=>c.ConvertTo(null,CultureInfo.InvariantCulture,v,t!)); }
        string[] strings=[""," ","Auto","auto","AUTO"," Auto ","SizeToCells","sizetocells","SizeToHeader","sizetoheader","*"," * ","1*","0*","2.5*","2 *","**","1**","1","+1","-1","-0","NaN","NaN*","Infinity","Infinity*","-Infinity","1e309","1e2","1px","1PX","1 px","1in","1cm","1mm","1pt","1pc","1em","2,5","1,234.5","1.234,5","2\u00a0*","1e-400","Auto*","SizeToCells*","SizeToHeader*"];
        foreach(var culture in new CultureInfo?[]{CultureInfo.InvariantCulture,CultureInfo.GetCultureInfo("fr-FR"),CultureInfo.GetCultureInfo("de-DE"),null})
        {
            foreach(var s in strings) Add(rows,$"from/string/{culture?.Name ?? "null"}/{s}",()=>c.ConvertFrom(null,culture,s));
            for(int i=0;i<lengths.Length;i++) { var v=lengths[i]; foreach(var t in types) Add(rows,$"to/{culture?.Name ?? "null"}/{i}/{t?.FullName}",()=>c.ConvertTo(null,culture,v,t!)); Add(rows,$"tostring/{culture?.Name ?? "null"}/{i}",()=>v.ToString()); }
        }
        var previous=CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR"); Add(rows,"current-culture/from",()=>c.ConvertFrom(null,null,"1,5*")); Add(rows,"current-culture/to",()=>c.ConvertTo(null,null,new DataGridLength(1.5),typeof(string))); Add(rows,"current-culture/tostring",()=>new DataGridLength(1.5).ToString()); }
        finally { CultureInfo.CurrentCulture=previous; }
        return JsonSerializer.Serialize(rows);
    }
    static string N(double n)=>n.ToString("R",CultureInfo.InvariantCulture);
    static object? Normalize(object? value)
    {
        if(value is DataGridLength d) return new { type=typeof(DataGridLength).FullName,value=N(d.Value),unit=(int)d.UnitType,desired=N(d.DesiredValue),display=N(d.DisplayValue),d.IsAbsolute,d.IsAuto,d.IsStar,d.IsSizeToCells,d.IsSizeToHeader };
        if(value is InstanceDescriptor dsc) return new { type=typeof(InstanceDescriptor).FullName,member=dsc.MemberInfo?.ToString(),declaringType=dsc.MemberInfo?.DeclaringType?.FullName,complete=dsc.IsComplete,arguments=dsc.Arguments.Cast<object?>().Select(x=>new {type=x?.GetType().FullName,value=x is double n ? N(n) : Convert.ToString(x,CultureInfo.InvariantCulture)}).ToArray(),invoked=Normalize(dsc.Invoke()) };
        return value;
    }
    static object Error(Exception e)=>new {type=e.GetType().AssemblyQualifiedName,message=e.Message,parameter=(e as ArgumentException)?.ParamName,stack=e.StackTrace,inner=e.InnerException is null ? null : Error(e.InnerException)};
    static void Add(List<object> rows,string id,Func<object?> action) { try { rows.Add(new{id,result=Normalize(action()),error=(object?)null}); } catch(Exception e) { rows.Add(new{id,result=(object?)null,error=Error(e)}); } }
}
