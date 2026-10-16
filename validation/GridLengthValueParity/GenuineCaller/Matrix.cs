using System.Globalization;
using System.Text.Json;
using System.Windows;
namespace GridLengthValueParity.Genuine;
public static partial class Calls
{
    public static string Run()
    {
        var rows = new List<object>();
        var finite = new[]{0d,-0d,1d,-1d,1.5d,-1.5d,double.Epsilon,-double.Epsilon,double.MaxValue,double.MinValue,(double)int.MaxValue,int.MinValue,(double)int.MaxValue+1,(double)int.MinValue-1,Math.BitIncrement(1d),Math.BitDecrement(1d)};
        void Add(string id, Func<object> action)
        {
            try { rows.Add(new {id,result=action(),error=(object?)null}); }
            catch (ArgumentException e) { rows.Add(new {id,result=(object?)null,error=(object)new{type=e.GetType().FullName,parameter=e.ParamName,message=e.Message}}); }
        }
        object DescribeRow(GridLength g) => new {value=g.Value.ToString("R",CultureInfo.InvariantCulture),bits=BitConverter.DoubleToInt64Bits(g.Value).ToString("X16"),mode=g.GridUnitType,absolute=g.IsAbsolute,auto=g.IsAuto,star=g.IsStar,hash=g.GetHashCode(),text=g.ToString()};
        foreach (var value in finite.Concat([double.NaN,double.PositiveInfinity,double.NegativeInfinity])) foreach (var mode in new[]{int.MinValue,-1,0,1,2,3,int.MaxValue}) Add($"ctor/{value.ToString("R",CultureInfo.InvariantCulture)}/{mode}",()=>DescribeRow(new GridLength(value,(GridUnitType)mode)));
        foreach (var value in finite.Concat([double.NaN,double.PositiveInfinity,double.NegativeInfinity])) Add("pixels/"+value.ToString("R",CultureInfo.InvariantCulture),()=>DescribeRow(new GridLength(value)));
        Add("default",()=>DescribeRow(default)); Add("auto",()=>DescribeRow(GridLength.Auto));
        foreach (var lv in finite) foreach (var rv in finite) foreach (var lm in new[]{0,1,2}) foreach (var rm in new[]{0,1,2})
        {
            var l = new GridLength(lv,(GridUnitType)lm); var r = new GridLength(rv,(GridUnitType)rm);
            Add($"equals/{lv:R}/{lm}/{rv:R}/{rm}",()=>new{obj=l.Equals((object)r),typed=l.Equals(r),equal=l==r,unequal=l!=r,equatable=((IEquatable<GridLength>)l).Equals(r)});
        }
        foreach (var other in new object?[]{null,new object(),1d,"Auto",DayOfWeek.Monday}) Add("object/"+other?.GetType().FullName,()=>default(GridLength).Equals(other));
        for (var step=-16;step<=16;step++) {var value=1D+step*2.2204460492503131e-16; Add("near-one/"+step,()=>DescribeRow(new GridLength(value,GridUnitType.Star)));}
        var prior=CultureInfo.CurrentCulture;
        try { foreach (var name in new[]{"","fr-FR","de-DE","ar-SA"}) { CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(name); foreach (var value in finite) foreach(var mode in new[]{0,1,2}) Add($"culture/{name}/{value:R}/{mode}",()=>new GridLength(value,(GridUnitType)mode).ToString()); } }
        finally {CultureInfo.CurrentCulture=prior;}
        return JsonSerializer.Serialize(rows);
    }
}
