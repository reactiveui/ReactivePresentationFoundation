using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public class P : Panel {
 public static string Mode=""; public static P? Last; public UIElementCollection? Cached; public Border? Manual; public int Calls; public string Log=""; public bool ThrowNext;
 public P(){Last=this;if(Mode.StartsWith("cached")){Cached=Children;Manual=new Border();Cached.Add(Manual);}}
 public UIElementCollection Direct(FrameworkElement p)=>base.CreateUIElementCollection(p);
 protected override UIElementCollection CreateUIElementCollection(FrameworkElement p){Calls++;Log+=$"factory{Calls}:null={p is null}:host={IsItemsHost}|";if(ThrowNext){ThrowNext=false;throw new InvalidOperationException("factory");}if(Mode=="disable-factory" && p is null)IsItemsHost=false;return base.CreateUIElementCollection(p);}
}
public class I : ItemsControl {
 public int Prepares; protected override void PrepareContainerForItemOverride(DependencyObject e,object item){Prepares++;if(P.Mode=="disable-prepare")P.Last!.IsItemsHost=false;base.PrepareContainerForItemOverride(e,item);}
}
class Program {
 static string Owner(P p,I i)=>ReferenceEquals(ItemsControl.GetItemsOwner(p),i).ToString();
 static string Read(Func<object?> f){try{return f()?.ToString()??"null";}catch(Exception e){return e.GetType().Name+":"+e.Message.Split('\n')[0];}}
 static (I,P) Setup(string mode){P.Mode=mode;var i=new I();i.Items.Add("a");i.Items.Add("b");var f=new FrameworkElementFactory(typeof(P));f.SetValue(Panel.IsItemsHostProperty,true);i.Template=new ControlTemplate(typeof(I)){VisualTree=f};Console.WriteLine($"apply;{mode};{i.ApplyTemplate()}");return(i,P.Last!);}
 [STAThread]static void Main(){
 foreach(var mode in new[]{"cached","cached-throw","fresh","throw","disable-factory","disable-prepare"}){try{var(i,p)=Setup(mode);Console.WriteLine($"before;{mode};host={p.IsItemsHost};owner={Owner(p,i)};calls={p.Calls};visual={VisualTreeHelper.GetChildrenCount(p)};manualParent={ReferenceEquals(p.Manual?.Parent,p)};cachedCount={p.Cached?.Count}");if(mode.EndsWith("throw"))p.ThrowNext=true; UIElementCollection? c=null;Console.WriteLine($"read;{mode};{Read(()=>{c=p.Children;return c.Count;})};host={p.IsItemsHost};owner={Owner(p,i)};calls={p.Calls};prepares={i.Prepares};same={ReferenceEquals(c,p.Cached)};oldCount={p.Cached?.Count};manualNull={p.Manual?.Parent is null};log={p.Log}");if(mode.EndsWith("throw"))Console.WriteLine($"retry;null={Read(()=>p.Children is null)};{Read(()=>p.Children.Count)};calls={p.Calls};prepares={i.Prepares};log={p.Log}");p.IsItemsHost=false;Console.WriteLine($"off-before;{mode};owner={Owner(p,i)};calls={p.Calls};visual={VisualTreeHelper.GetChildrenCount(p)}");UIElementCollection? off=null;Console.WriteLine($"off-read;{mode};{Read(()=>{off=p.Children;return off.Count;})};same={ReferenceEquals(off,c)};calls={p.Calls};log={p.Log}");var child=new Border();Console.WriteLine($"off-add;{mode};{Read(()=>off!.Add(child))};logical={ReferenceEquals(child.Parent,p)};visual={ReferenceEquals(VisualTreeHelper.GetParent(child),p)}");p.IsItemsHost=true;Console.WriteLine($"on-before;{mode};owner={Owner(p,i)};calls={p.Calls};visual={VisualTreeHelper.GetChildrenCount(p)};childNull={child.Parent is null}");Console.WriteLine($"on-read;{mode};{Read(()=>p.Children.Count)};same={ReferenceEquals(p.Children,off)};calls={p.Calls};childNull={child.Parent is null};log={p.Log}");}catch(Exception e){Console.WriteLine($"fatal;{mode};{e}");}}
 }
}
