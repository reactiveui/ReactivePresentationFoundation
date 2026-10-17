using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Text.Json;
using System.Windows.Controls;

public static class VirtualizationCacheLengthReferenceCalls
{
    public static string Availability()
    {
        var rows = new List<object>();
        Add(rows,"default",()=>default(VirtualizationCacheLength));
        Add(rows,"single",()=>new VirtualizationCacheLength(1.5));
        Add(rows,"pair",()=>new VirtualizationCacheLength(1.5,2.5));
        Add(rows,"converter",()=>new VirtualizationCacheLengthConverter().GetType().FullName);
        Add(rows,"parse",()=>new VirtualizationCacheLengthConverter().ConvertFrom(null,CultureInfo.InvariantCulture,"1.5,2.5"));
        return JsonSerializer.Serialize(rows);
    }
    public static string Run()
    {
        var rows = new List<object>();
        double[] numbers=[0d,-0d,1d,-1d,1.5d,-1.5d,double.Epsilon,-double.Epsilon,double.MaxValue,double.MinValue,double.NaN,double.PositiveInfinity,double.NegativeInfinity];
        foreach(var a in numbers) { Add(rows,"single/"+N(a),()=>new VirtualizationCacheLength(a)); foreach(var b in numbers) Add(rows,$"pair/{N(a)}/{N(b)}",()=>new VirtualizationCacheLength(a,b)); }
        VirtualizationCacheLength[] lengths=[default,new(0),new(-0d),new(1),new(1,2),new(2,1),new(-1,2),new(double.PositiveInfinity,double.NegativeInfinity),new(1.5,2.5),new(double.MaxValue,double.Epsilon)];
        for(int i=0;i<lengths.Length;i++)
        {
            var a=lengths[i];
            Add(rows,$"hash/{i}",()=>a.GetHashCode()); Add(rows,$"equals-null/{i}",()=>a.Equals(null)); Add(rows,$"equals-other/{i}",()=>a.Equals((object)1d));
            for(int j=0;j<lengths.Length;j++) { var b=lengths[j]; Add(rows,$"equals/{i}/{j}",()=>new {typed=a.Equals(b),boxed=a.Equals((object)b),eq=a==b,ne=a!=b,hashEqual=a.GetHashCode()==b.GetHashCode()}); }
        }
        TypeConverter c=new VirtualizationCacheLengthConverter();
        Type?[] types=[null,typeof(string),typeof(byte),typeof(sbyte),typeof(short),typeof(ushort),typeof(int),typeof(uint),typeof(long),typeof(ulong),typeof(float),typeof(double),typeof(decimal),typeof(bool),typeof(object),typeof(InstanceDescriptor),typeof(VirtualizationCacheLength),typeof(VirtualizationCacheLengthUnit)];
        foreach(var t in types) { Add(rows,"can-from/"+t?.FullName,()=>c.CanConvertFrom(null,t!)); Add(rows,"can-to/"+t?.FullName,()=>c.CanConvertTo(null,t)); }
        Add(rows,"type-descriptor",()=>TypeDescriptor.GetConverter(typeof(VirtualizationCacheLength)).GetType().FullName);
        object?[] values=[null,new object(),true,'3',DBNull.Value,(byte)3,(sbyte)3,(short)3,(ushort)3,3,3u,3L,3UL,3.5f,3.5d,3.5m,-1d,-0d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,decimal.MaxValue,ulong.MaxValue,DayOfWeek.Wednesday];
        for(int i=0;i<values.Length;i++) { var v=values[i]; Add(rows,"from-value/"+i,()=>c.ConvertFrom(null,CultureInfo.InvariantCulture,v!)); foreach(var t in types) Add(rows,$"invalid-to/{i}/{t?.FullName}",()=>c.ConvertTo(null,CultureInfo.InvariantCulture,v,t!)); }
        string[] strings=[""," ","1"," 1 ","-1","-0","1.5","1,2","1, 2","1 2","1;2","1; 2","1,2,3",",1","1,","1,,2","NaN","NaN,1","1,NaN","Infinity","Infinity,-Infinity","1e309","1e-400","1e2,2e2","1px","Auto","*","1.234,5;2.345,6","1,5;2,5","1.5,2.5","1\u00a02","1\t2"];
        foreach(var culture in new CultureInfo?[]{CultureInfo.InvariantCulture,CultureInfo.GetCultureInfo("fr-FR"),CultureInfo.GetCultureInfo("de-DE"),null})
        {
            foreach(var s in strings) Add(rows,$"from-string/{culture?.Name ?? "null"}/{s}",()=>c.ConvertFrom(null,culture,s));
            for(int i=0;i<lengths.Length;i++) { var v=lengths[i]; foreach(var t in types) Add(rows,$"to/{culture?.Name ?? "null"}/{i}/{t?.FullName}",()=>c.ConvertTo(null,culture,v,t!)); Add(rows,$"tostring/{culture?.Name ?? "null"}/{i}",()=>v.ToString()); }
        }
        var previous=CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR"); Add(rows,"current/from",()=>c.ConvertFrom(null,null,"1,5;2,5")); Add(rows,"current/to",()=>c.ConvertTo(null,null,new VirtualizationCacheLength(1.5,2.5),typeof(string))); Add(rows,"current/tostring",()=>new VirtualizationCacheLength(1.5,2.5).ToString()); }
        finally { CultureInfo.CurrentCulture=previous; }
        return JsonSerializer.Serialize(rows);
    }
    static string N(double n)=>n.ToString("R",CultureInfo.InvariantCulture);
    static object? Observe(object? value)
    {
        if(value is VirtualizationCacheLength d) return new {type=typeof(VirtualizationCacheLength).FullName,before=N(d.CacheBeforeViewport),after=N(d.CacheAfterViewport),beforeBits=BitConverter.DoubleToInt64Bits(d.CacheBeforeViewport),afterBits=BitConverter.DoubleToInt64Bits(d.CacheAfterViewport)};
        if(value is InstanceDescriptor dsc) return new {type=typeof(InstanceDescriptor).FullName,member=dsc.MemberInfo?.ToString(),declaringType=dsc.MemberInfo?.DeclaringType?.FullName,complete=dsc.IsComplete,arguments=dsc.Arguments.Cast<object?>().Select(x=>new {type=x?.GetType().FullName,value=x is double n ? N(n) : Convert.ToString(x,CultureInfo.InvariantCulture)}).ToArray(),invoked=Observe(dsc.Invoke())};
        return value;
    }
    static object Error(Exception e)=>new {type=e.GetType().AssemblyQualifiedName,message=e.Message,hresult=e.HResult,parameter=(e as ArgumentException)?.ParamName,stack=e.StackTrace,inner=e.InnerException is null ? null : Error(e.InnerException)};
    static void Add(List<object> rows,string id,Func<object?> action) { try { rows.Add(new {id,result=Observe(action()),error=(object?)null}); } catch(Exception e) { rows.Add(new {id,result=(object?)null,error=Error(e)}); } }
}
