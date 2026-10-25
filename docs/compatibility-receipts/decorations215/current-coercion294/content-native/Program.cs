using System.Windows;
using System.Windows.Controls;
class Program {
 [STAThread] static void Main(){
  var c=new Probe();var a=new FrameworkElement();var b=new FrameworkElement();var n=new FrameworkElement();c.Content=a;c.Before=()=>c.Content=n;c.Content=b;Print("before",c,a,b,n);
  c=new Probe();a=new FrameworkElement();b=new FrameworkElement();c.Content=a;c.Before=()=>{c.Content=a;c.Content=b;};c.Content=b;Print("aba",c,a,b);
  c=new Probe();a=new FrameworkElement();b=new FrameworkElement();c.Delay=true;c.Content=a;var saved=c.Saved;Print("delay-initial",c,a);c.Delay=false;c.Content=b;saved!();Print("delay-final",c,a,b);
  c=new Probe();a=new FrameworkElement();b=new FrameworkElement();c.Content=a;c.Content=b;c.Call(null,a);Print("manual",c,a,b);c.Call(b,null);Print("manual-remove",c,a,b);
  c=new Probe();a=new FrameworkElement();c.Content=a;Exception? error=null;try{c.Content=c;}catch(Exception e){error=e;}Print("self-"+(error?.GetType().Name??"none"),c,a,c);try{c.Content=null;}catch(Exception e){Console.WriteLine("selfclear-error="+e.GetType().Name);}Print("selfclear",c,a,c);
  c=new Probe{DataContext=new object(),ContentTemplate=new DataTemplate()};a=new FrameworkElement();b=new FrameworkElement();c.Content=a;var sentinel=new InvalidOperationException("detach-context");a.DataContextChanged+=(_,_)=>throw sentinel;Exception? detachedError=null;try{c.Content=b;}catch(Exception e){detachedError=e;}Print("detach-context",c,a,b);Console.WriteLine($"detach-context/sameError={ReferenceEquals(detachedError,sentinel)}/rawNew={ReferenceEquals(c.ReadLocalValue(ContentControl.ContentProperty),b)}");
  c=new Probe{DataContext=new object(),ContentTemplate=new DataTemplate()};a=new FrameworkElement();b=new FrameworkElement();n=new FrameworkElement();c.Content=a;var once=false;var capturedOwner=c;a.DataContextChanged+=(_,_)=>{if(!once){once=true;capturedOwner.Content=n;}};c.Content=b;Print("detach-reentry",c,a,b,n);
  var visualChild=new FrameworkElement();var visualHost=new Border{Child=visualChild};var visualOwner=new Probe();Exception? visualSetError=null;try{visualOwner.Content=visualChild;}catch(Exception e){visualSetError=e;}Console.WriteLine($"foreign-visual/setError={visualSetError?.GetType().Name??"none"}/logicalNew={ReferenceEquals(visualChild.Parent,visualOwner)}/visualOld={ReferenceEquals(System.Windows.Media.VisualTreeHelper.GetParent(visualChild),visualHost)}");visualOwner.Template=new ControlTemplate(typeof(ContentControl)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))};Exception? measureError=null;try{visualOwner.Measure(new Size(100,100));}catch(Exception e){measureError=e;}Console.WriteLine($"foreign-visual/measureError={measureError?.GetType().Name??"none"}");
  foreach(var kind in new[]{"FE","FCE"}){c=new Probe();var f=new ContentControl();object child=kind=="FE"?new FrameworkElement():new FrameworkContentElement();f.Content=child;c.Content=child;Console.WriteLine($"foreign-{kind}/parentNew={ReferenceEquals(Parent(child),c)}/foreignContent={ReferenceEquals(f.Content,child)}/foreignEnum={System.Windows.LogicalTreeHelper.GetChildren(f).Cast<object>().Count()}");}
 }
 static DependencyObject? Parent(object a)=>a is FrameworkElement e?e.Parent:a is FrameworkContentElement ce?ce.Parent:null;
 static void Print(string tag,Probe c,params object[] children){Console.WriteLine(tag+"/contentIndex="+Array.FindIndex(children,x=>ReferenceEquals(c.Content,x))+"/parents="+string.Join(',',children.Select(x=>ReferenceEquals(Parent(x),c)?"owner":Parent(x) is null?"null":"other"))+"/enumIndex="+string.Join(',',c.Read().Select(x=>Array.FindIndex(children,y=>ReferenceEquals(x,y))))+"/changes="+c.Changes);}
}
class Probe:ContentControl {
 public Action? Before,Saved; public bool Delay;public int Changes;
 protected override void OnContentChanged(object oldContent,object newContent){Changes++;var action=Before;Before=null;action?.Invoke();if(Delay){Saved=()=>base.OnContentChanged(oldContent,newContent);return;}base.OnContentChanged(oldContent,newContent);}
 public void Call(object? a,object? b)=>base.OnContentChanged(a!,b!);
 public object[] Read(){var l=new List<object>();var e=LogicalChildren;while(e.MoveNext())l.Add(e.Current);return l.ToArray();}
}
