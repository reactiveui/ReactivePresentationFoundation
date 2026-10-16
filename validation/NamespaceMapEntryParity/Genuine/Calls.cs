#nullable disable
using System.Text.Json;
using System.Windows.Markup;
public static class Calls
{
    public static string Run()
    {
        var rows = new List<object>();
        void Record(string id, Func<NamespaceMapEntry> action)
        {
            try { var value = action(); rows.Add(new { id, value = State(value), error = (string)null, param = (string)null }); }
            catch (Exception ex) { rows.Add(new { id, value = (string[])null, error = ex.GetType().FullName, param = (ex as ArgumentException)?.ParamName }); }
        }
        Record("default", () => new NamespaceMapEntry());
        Record("subclass-default", () => new Derived());
        string[] inputs = [null, "", " ", "xml", "urn:héllo", "A, Version=1.0.0.0"];
        foreach (var a in inputs)
        foreach (var b in inputs)
        foreach (var c in inputs) Record($"ctor:{Array.IndexOf(inputs,a)}:{Array.IndexOf(inputs,b)}:{Array.IndexOf(inputs,c)}", () => new NamespaceMapEntry(a,b,c));
        foreach (var property in new[] { "XmlNamespace", "AssemblyName", "ClrNamespace" })
        foreach (var input in inputs)
        {
            var value = new NamespaceMapEntry("xml", "asm", "clr");
            string error = null, param = null;
            try { Set(value,property,input); }
            catch (Exception ex) { error=ex.GetType().FullName; param=(ex as ArgumentException)?.ParamName; }
            rows.Add(new { id=$"set:{property}:{Array.IndexOf(inputs,input)}", value=State(value), error, param });
        }
        Record("subclass-values", () => new Derived("xml", "asm", "clr"));
        var repeated = new NamespaceMapEntry();
        repeated.XmlNamespace="x"; repeated.AssemblyName="a"; repeated.ClrNamespace="c";
        repeated.XmlNamespace=""; repeated.AssemblyName=" "; repeated.ClrNamespace="  ";
        Record("consumer-roundtrip", () => repeated);
        foreach (var property in new[] { "XmlNamespace", "AssemblyName", "ClrNamespace" })
        foreach (var first in inputs.Skip(1))
        {
            var item = new NamespaceMapEntry();
            Set(item,property,first);
            Set(item,property,"second");
            Record($"first-wins:{property}:{Array.IndexOf(inputs,first)}", () => item);
        }
        return JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented=true });
    }
    public static string[] State(NamespaceMapEntry value) => [value.XmlNamespace,value.AssemblyName,value.ClrNamespace];
    private static void Set(NamespaceMapEntry value,string name,string input)
    {
        switch(name) { case "XmlNamespace": value.XmlNamespace=input; break; case "AssemblyName": value.AssemblyName=input; break; default: value.ClrNamespace=input; break; }
    }
    private class Derived : NamespaceMapEntry
    {
        public Derived() { }
        public Derived(string xmlNamespace,string assemblyName,string clrNamespace) : base(xmlNamespace,assemblyName,clrNamespace) { }
    }
}
