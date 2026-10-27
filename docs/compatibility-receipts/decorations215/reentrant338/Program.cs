using System;using System.Collections.Specialized;using System.Windows.Controls;
static class Program
{
 [STAThread]static void Main(){foreach(var view in new[]{false,true})foreach(var operation in new[]{"add","insert","clear","replace","remove"})Run(operation,view);}
 static void Run(string operation,bool view)
 {
  var owner=new ItemsControl();if(operation is "clear" or "replace" or "remove")owner.Items.Add("initial");if(view)owner.Items.Filter=_=>true;var active=false;var name=operation+"-"+view;
  ((INotifyCollectionChanged)owner.Items).CollectionChanged+=(_,e)=>{Console.WriteLine($"{name};first={e.Action};has={owner.HasItems};count={owner.Items.Count}");if(active)return;active=true;if(operation is "clear" or "remove")owner.Items.Add("nested");else owner.Items.Clear();};
  ((INotifyCollectionChanged)owner.Items).CollectionChanged+=(_,e)=>Console.WriteLine($"{name};second={e.Action};has={owner.HasItems};count={owner.Items.Count}");
  try{switch(operation){case "clear":owner.Items.Clear();break;case "replace":owner.Items[0]="replacement";break;case "remove":owner.Items.RemoveAt(0);break;case "insert":owner.Items.Insert(0,"item");break;default:owner.Items.Add("item");break;}Console.WriteLine($"{name};final;has={owner.HasItems};count={owner.Items.Count}");}catch(Exception e){Console.WriteLine($"{name};error={e.GetType().Name};has={owner.HasItems};count={owner.Items.Count}");}
 }
}
