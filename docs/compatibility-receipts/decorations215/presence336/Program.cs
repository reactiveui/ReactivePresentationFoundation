using System; using System.Collections.Specialized; using System.Windows.Controls;
static class Program
{
 [STAThread] static void Main(){foreach(var op in new[]{"add","insert","clear"}){var p=new Probe{Operation=op};if(op=="clear")p.Items.Add("initial");p.Armed=true;if(op=="clear")p.Items.Clear();else if(op=="insert")p.Items.Insert(0,"item");else p.Items.Add("item");Console.WriteLine($"{op};has={p.HasItems};count={p.Items.Count};unset={ReferenceEquals(p.ReadLocalValue(ItemsControl.HasItemsProperty),System.Windows.DependencyProperty.UnsetValue)};localTrue={Equals(p.ReadLocalValue(ItemsControl.HasItemsProperty),true)}");}
 foreach(var byIndex in new[]{false,true}){var c=new ItemsControl();c.Items.Add("a");c.Items.Add("b");if(byIndex)c.Items.RemoveAt(0);else c.Items.Remove("a");Console.WriteLine($"remove-{byIndex};remaining;has={c.HasItems};count={c.Items.Count};local={c.ReadLocalValue(ItemsControl.HasItemsProperty)}");if(byIndex)c.Items.RemoveAt(0);else c.Items.Remove("b");Console.WriteLine($"remove-{byIndex};empty;has={c.HasItems};count={c.Items.Count};unset={ReferenceEquals(c.ReadLocalValue(ItemsControl.HasItemsProperty),System.Windows.DependencyProperty.UnsetValue)}");}
 var absent=new ItemsControl();absent.Items.Remove("missing");Console.WriteLine($"absent;has={absent.HasItems};unset={ReferenceEquals(absent.ReadLocalValue(ItemsControl.HasItemsProperty),System.Windows.DependencyProperty.UnsetValue)}");
 var invalid=new ItemsControl();try{invalid.Items.Insert(-1,"bad");}catch(Exception e){Console.WriteLine($"invalid;error={e.GetType().Name};has={invalid.HasItems};unset={ReferenceEquals(invalid.ReadLocalValue(ItemsControl.HasItemsProperty),System.Windows.DependencyProperty.UnsetValue)}");}
 }
 sealed class Probe:ItemsControl {public string Operation="";public bool Armed;protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e){if(!Armed)return;Armed=false;if(Operation=="clear")Items.Add("nested");else Items.Clear();}}
}
