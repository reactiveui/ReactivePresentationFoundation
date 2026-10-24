using System.Reflection;
using System.Windows.Documents;
foreach(var t in new[]{typeof(Span),typeof(Inline),typeof(TextElement),typeof(PublicSpan),typeof(PrivateSpan)})Console.WriteLine("attributes/"+t.Name+":"+string.Join(",",t.GetCustomAttributesData().Select(x=>x.AttributeType.Name))+":ctors="+string.Join(",",t.GetConstructors(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Select(x=>x.Attributes+"/"+x.GetParameters().Length)));
foreach(var kind in new[]{"public","private","missing","throws"}){
 Run r=new("abcd");Span span=kind switch{"private"=>PrivateSpan.Create(),"missing"=>new MissingSpan(1),"throws"=>new ThrowSpan(),_=>new PublicSpan()};span.Inlines.Add(r);Paragraph p=new(new Run("before"));p.Inlines.Add(span);p.Inlines.Add(new Run("tail"));_=new FlowDocument(p);ThrowSpan.Throw=true;
 try{_=new Bold(r.ContentStart,r.ContentStart.GetPositionAtOffset(2));Console.WriteLine(kind+":OK:"+string.Join(",",p.Inlines.Select(x=>x.GetType().Name)));}catch(Exception e){Console.WriteLine(kind+":"+e.GetType().Name+":"+e.Message+":inner="+e.InnerException?.GetType().Name+":"+e.InnerException?.Message+":children="+string.Join(",",span.Inlines.Select(x=>x is Run run?run.Text:x.GetType().Name)));}ThrowSpan.Throw=false;
}
class PublicSpan:Span {public PublicSpan(){Console.WriteLine("public-ctor");}}
class PrivateSpan:Span {private PrivateSpan(){Console.WriteLine("private-ctor");}public static PrivateSpan Create()=>new();}
class MissingSpan(int value):Span {public int Value{get;}=value;}
class ThrowSpan:Span{public static bool Throw;public ThrowSpan(){Console.WriteLine("throws-ctor");if(Throw)throw new InvalidOperationException("clone-failure");}}
