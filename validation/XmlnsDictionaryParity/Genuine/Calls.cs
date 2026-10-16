using System.Collections;
using System.Windows.Markup;
using System.Xaml;
public static class Calls
{
 public static string[] Run()
 {
  var rows = new List<string>();
  string S(object? value) => value switch { null => "<null>", DictionaryEntry e => S(e.Key)+":"+S(e.Value), Array a => "["+string.Join(",",a.Cast<object?>().Select(S))+"]", _=>value.ToString()! };
  void O(string name,Func<object?> a) { try { rows.Add(name+"="+S(a())); } catch(Exception e){ rows.Add(name+"=!"+e.GetType().Name+":"+(e is ArgumentException ae?ae.ParamName:"")+":"+e.Message); } }
  string State(XmlnsDictionary d) => d.Count+"/"+S(d.Keys.Cast<object>().ToArray())+"/"+S(d.Values.Cast<object>().OrderBy(S,StringComparer.Ordinal).ToArray())+"/"+S(d.Cast<object>().ToArray());
  var x=new XmlnsDictionary();
  O("empty",()=>State(x)); O("sync",()=>ReferenceEquals(x,x.SyncRoot)+"/"+x.IsSynchronized+"/"+x.IsReadOnly+"/"+x.IsFixedSize+"/"+x.Sealed);
  foreach(string? p in new string?[]{null,"","a","xml","xmlns","a:b","a b"}) foreach(string? u in new string?[]{null,"","urn:a"}) {var d=new XmlnsDictionary(); O("add:"+S(p)+":"+S(u),()=>{ d.Add(p!,u!); return State(d);});}
  O("copyNull",()=>new XmlnsDictionary(null!));
  x.Add("a","u1");x.Add("b","u2");x.Add("","def");x.Add("c","u1");
  O("initial",()=>State(x)); O("replace",()=>{x.Add("a","u3");return State(x);});
  var keys=x.Keys;var values=x.Values;var en=((IEnumerable)x).GetEnumerator();var de=((IDictionary)x).GetEnumerator();
  O("enumeratorBefore",()=>en.Current);O("dictBefore",()=>de.Entry);O("dictKeyBefore",()=>de.Key);O("dictValueBefore",()=>de.Value);
  O("push",()=>{x.PushScope();x.Add("a","inner");x.Add("z","uz");return State(x);});
  O("views",()=>S(keys.Cast<object>().ToArray())+"/"+S(values.Cast<object>().OrderBy(S,StringComparer.Ordinal).ToArray()));
  O("enumAfterMutate",()=>{en.MoveNext();return en.Current;});O("dictAfterMutate",()=>{de.MoveNext();return de.Entry;});
  foreach(string? p in new string?[]{null,"","a","b","z","missing","xml","xmlns"}){O("get:"+S(p),()=>x[p!]);O("lookup:"+S(p),()=>x.LookupNamespace(p!));O("namespace:"+S(p),()=>x.GetNamespace(p!));}
  foreach(string? u in new string?[]{null,"","inner","u2","u1","missing","http://www.w3.org/XML/1998/namespace"}) O("prefix:"+S(u),()=>x.LookupPrefix(u!));
  O("namespacePrefixes",()=>string.Join(",",x.GetNamespacePrefixes().Select(n=>n.Prefix+":"+n.Namespace)));O("default",()=>x.DefaultNamespace());
  O("removeOuter",()=>{x.Remove("b");return State(x);});O("removeInner",()=>{x.Remove("a");return State(x);});
  O("pop",()=>{x.PopScope();return State(x);});O("popRoot",()=>{x.PopScope();return State(x);});O("popPast",()=>{x.PopScope();return State(x);});
  foreach(object? key in new object?[]{null,42,"","a"}){ var d=new XmlnsDictionary();d.Add("a","u");O("contains:"+S(key),()=>d.Contains(key!));O("objGet:"+S(key),()=>d[key!]);O("objRemove:"+S(key),()=>{d.Remove(key!);return State(d);});foreach(object? value in new object?[]{null,42,"u"})O("objAdd:"+S(key)+":"+S(value),()=>{d.Add(key!,value!);return State(d);});}
  foreach(bool seal in new[]{false,true}){var d=new XmlnsDictionary();d.Add("a","u");d.PushScope();d.Add("b","v");if(seal)d.Seal();var copy=new XmlnsDictionary(d);O("copy:"+seal,()=>State(copy)+"/"+copy.Sealed);O("copyPop:"+seal,()=>{copy.PopScope();return State(copy);});
   O("clear:"+seal,()=>{d.Clear();return State(d);});O("clearPop:"+seal,()=>{d.PopScope();return State(d);});O("seal:"+seal,()=>{d.Seal();d.Seal();return d.IsReadOnly+"/"+d.IsFixedSize;});
   O("sealedPush:"+seal,()=>{d.PushScope();return "ok";});O("sealedPop:"+seal,()=>{d.PopScope();return "ok";});O("sealedAddNull:"+seal,()=>{d.Add((string)null!,null!);return "ok";});O("sealedAddObj:"+seal,()=>{d.Add(1,2);return "ok";});O("sealedRemoveObj:"+seal,()=>{d.Remove(1);return "ok";});O("sealedRemoveNull:"+seal,()=>{d.Remove((string)null!);return "ok";});O("sealedSet:"+seal,()=>{d["a"]="x";return "ok";});}
  foreach(int length in new[]{0,1,2,3})foreach(int index in new[]{-1,0,1,2}){var d=new XmlnsDictionary();d.Add("a","u");d.Add("b","v");O($"copyEntries:{length}:{index}",()=>{var a=new DictionaryEntry[length];d.CopyTo(a,index);return a;});O($"copyArray:{length}:{index}",()=>{var a=new object[length];d.CopyTo((Array)a,index);return a;});}
  foreach(Array? a in new Array?[]{null,new string[4],new int[4],new object[2,2],Array.CreateInstance(typeof(object),new[]{4},new[]{1})}){var d=new XmlnsDictionary();d.Add("a","u");O("copySpecial:"+(a?.GetType().ToString()??"null"),()=>{d.CopyTo(a!,0);return a;});}
  var e0=new XmlnsDictionary();e0.Add("a","u");var e=((IDictionary)e0).GetEnumerator();O("eFirst",()=>e.MoveNext()+"/"+S(e.Entry));O("eEnd",()=>e.MoveNext());O("eCurrentEnd",()=>e.Current);O("eAgain",()=>e.MoveNext());O("eReset",()=>{e.Reset();return e.MoveNext()+"/"+S(e.Entry);});
  var derived = new Exposed();
  derived.Add("outer", "urn:outer");
  derived.PushScope();
  derived.Add("outer", "urn:inner");
  derived.Add("second", "urn:second");
  O("protected:keys", () => Drain(derived.Prefixes()));
  O("protected:entries", () => Drain(derived.Entries()));
  IXamlNamespaceResolver resolver = derived;
  O("consumer:resolver", () => resolver.GetNamespace("outer") + "/" + string.Join(",", resolver.GetNamespacePrefixes().Select(n => n.Prefix + ":" + n.Namespace)));
  O("consumer:dictionary", () => { IDictionary dictionary = derived; dictionary["third"] = "urn:third"; return dictionary["third"]; });
  O("consumer:invalidSet", () => { ((IDictionary)derived)[42] = "urn:third"; return "ok"; });
  O("consumer:invalidValue", () => { ((IDictionary)derived)["third"] = 42; return "ok"; });
  O("consumer:nullValue", () => { ((IDictionary)derived)["third"] = null; return "ok"; });
  O("consumer:validSet", () => { ((IDictionary)derived)["third"] = "urn:changed"; return State(derived); });
  var lazy = derived.GetNamespacePrefixes();
  derived.Add("later", "urn:later");
  O("consumer:deferredDeclarations", () => string.Join(",", lazy.Select(n => n.Prefix + ":" + n.Namespace)));
  O("consumer:clearedDeclarations", () => { derived.Clear(); return State(derived); });
  O("consumer:clearThenAdd", () => { derived.Add("new", "urn:new"); return State(derived); });
  var noDefault = new XmlnsDictionary();
  O("defaultEmpty", () => noDefault.DefaultNamespace());
  O("emptyRemove", () => { noDefault.Remove("missing"); return State(noDefault); });
  O("emptyCopy", () => State(new XmlnsDictionary(noDefault)));
  var emptyDefault = new XmlnsDictionary();
  emptyDefault.Add("", "");
  O("emptyDefault:contains", () => emptyDefault.Contains(""));
  O("emptyDefault:lookup", () => emptyDefault.LookupNamespace(""));
  O("emptyDefault:copy", () => { var output = new object[3]; emptyDefault.CopyTo(output, 0); return output; });
  O("emptyDefault:prefix", () => emptyDefault.LookupPrefix(""));
  var tombstones = new XmlnsDictionary();
  tombstones.Add("a", "urn:a");
  tombstones.Add("b", "urn:b");
  tombstones.Remove("a");
  O("tombstone:state", () => State(tombstones));
  O("tombstone:copyCtor", () => State(new XmlnsDictionary(tombstones)));
  O("tombstone:entries", () => Drain(((IDictionary)tombstones).GetEnumerator()));
  O("tombstone:copyArray", () => { tombstones.CopyTo(new object[4], 0); return "ok"; });
  O("tombstone:declarations", () => string.Join(",", tombstones.GetNamespacePrefixes().Select(n => n.Prefix + ":" + n.Namespace)));
  O("tombstone:readd", () => { tombstones.Add("a", "urn:new"); return State(tombstones); });
  var growing = new XmlnsDictionary();
  object originalRoot = growing.SyncRoot;
  for (int i = 0; i < 40; i++) growing.Add("p" + i, "urn:" + i);
  O("growth:state", () => State(growing));
  O("growth:syncRoot", () => ReferenceEquals(originalRoot, growing.SyncRoot) + "/" + ReferenceEquals(growing.SyncRoot, growing.SyncRoot));
  O("growth:entries", () => Drain(((IDictionary)growing).GetEnumerator()));
  O("growth:copyEntries", () => { var output = new DictionaryEntry[40]; growing.CopyTo(output, 0); return string.Join(",", output.Select(item => S(item)).Order(StringComparer.Ordinal)); });
  O("growth:copyCtor", () => { var copy = new XmlnsDictionary(growing); copy.Add("extra", "urn:extra"); return State(copy); });
  foreach (string sequence in new[] { "PPOO", "APPOBOO", "APBPOO", "APBOAO", "ACAPBO", "APBPCA", "ARB", "ARAB", "APBRC", "APABRO", "APBOS", "APBOPAO" })
  {
   var d = new XmlnsDictionary();
   int step = 0;
   foreach (char operation in sequence)
   {
    O("sequence:" + sequence + ":" + step++ + operation, () => { switch (operation) { case 'A': d.Add("a", "urn:a"); break; case 'B': d.Add("b", "urn:b"); break; case 'P': d.PushScope(); break; case 'O': d.PopScope(); break; case 'C': d.Clear(); break; case 'R': d.Remove("a"); break; case 'S': d.Seal(); break; } return State(d); });
    O("sequence:" + sequence + ":snapshot" + step, () => State(d));
   }
  }
  return rows.ToArray();

  string Drain(IEnumerator enumerator)
  {
   var items = new List<string>();
   while (enumerator.MoveNext()) items.Add(S(enumerator.Current));
   return string.Join(",", items.Order(StringComparer.Ordinal));
  }
 }
 private sealed class Exposed : XmlnsDictionary
 {
  public IEnumerator Prefixes() => GetEnumerator();
  public IDictionaryEnumerator Entries() => GetDictionaryEnumerator();
 }
}
