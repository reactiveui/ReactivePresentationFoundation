using System.Globalization;
using System.Text.Json;
using System.Windows;
namespace GridDefinitionValidation.Genuine;
public static partial class Calls
{
    public static string Run()
    {
        var rows = new List<object>();
        void Add(string id, Func<object> action)
        {
            try { rows.Add(new { id, result = action(), error = (object?)null }); }
            catch (Exception e) { var chain = new List<object>(); for (var failure = e; failure is not null; failure = failure.InnerException) chain.Add(new {type=failure.GetType().FullName, failure.Message, parameter=(failure as ArgumentException)?.ParamName}); rows.Add(new {id,result=(object?)null,error=(object)chain}); }
        }
        foreach (var axis in new[]{"row","column"})
        {
            Add(axis+"/default", () => axis=="row" ? Height(Row()).ToString() : Width(Column()).ToString());
            foreach (var number in new[]{double.MinValue,-1d,-double.Epsilon,-0d,0d,double.Epsilon,1d,double.MaxValue})
            foreach (var mode in new[]{GridUnitType.Auto,GridUnitType.Pixel,GridUnitType.Star})
            {
                var length = new GridLength(number, mode);
                var id = $"{axis}/{number.ToString("R",CultureInfo.InvariantCulture)}/{mode}";
                Add(id+"/valid",()=>IsValid(axis=="row"?HeightProperty():WidthProperty(),length));
                foreach (var route in new[]{"clr","set","current"}) Add(id+"/"+route,()=>
                {
                    if(axis=="row") {var row=Row(); if(route=="clr")SetHeight(row,length);else if(route=="set")Set(row,HeightProperty(),length);else SetCurrent(row,HeightProperty(),length);return Height(row).ToString();}
                    var column=Column();if(route=="clr")SetWidth(column,length);else if(route=="set")Set(column,WidthProperty(),length);else SetCurrent(column,WidthProperty(),length);return Width(column).ToString();
                });
            }
        }
        return JsonSerializer.Serialize(rows);
    }
}
