using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;
using System.Xaml.Schema;
public static class ContextArrayCases
{
 public static Dictionary<string,object> Run()
 {
  var rows=new Dictionary<string,object>();var c=new XamlSchemaContext();
  foreach(string ns in new[]{XamlLanguage.Xaml2006Namespace,"clr-namespace:System;assembly=System.Private.CoreLib","clr-namespace:System.Collections.Generic;assembly=System.Private.CoreLib"})
  foreach(string name in new[]{"String[]","String[,][]","List[]","List[,][]","Dictionary[][,]","List[ ]","List[abc]","List[,,]","List[","List[,,][","List[ \t,\n ][]","List[]x","List`1[]","Missing[]"})
  foreach(int arity in new[]{0,1,2})
  {
   try { var args=Enumerable.Repeat(new XamlTypeName(XamlLanguage.Xaml2006Namespace,"String"),arity).ToArray();var result=c.GetXamlType(new XamlTypeName(ns,name,args));rows[ns+"|"+name+"|"+arity]=result?.UnderlyingType?.ToString(); }
   catch(Exception e){rows[ns+"|"+name+"|"+arity]=new{error=e.GetType().FullName,param=(e as ArgumentException)?.ParamName};}
  }
  return rows;
 }
}
