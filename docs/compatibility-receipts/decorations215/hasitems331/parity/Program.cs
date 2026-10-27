using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
class C:ItemsControl{public string Log="";protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e){Log+=$"{e.Action}:{HasItems}:{Items.Count}|";base.OnItemsChanged(e);}}
static class Program{
static string E(Action a){try{a();return "none";}catch(Exception e){return e.GetType().Name;}}
[STAThread]static void Main(){
var p=typeof(ItemsControl).GetProperty("HasItems")!;Console.WriteLine($"property;{p.PropertyType.FullName};get={p.GetMethod!.IsPublic};set={p.SetMethod is not null};bind={p.GetCustomAttribute<BindableAttribute>()!.Bindable};browse={p.GetCustomAttribute<BrowsableAttribute>()!.Browsable}");var d=ItemsControl.HasItemsProperty;var m=(FrameworkPropertyMetadata)d.GetMetadata(typeof(ItemsControl));Console.WriteLine($"dp;{d.Name};{d.OwnerType.FullName};{d.PropertyType.FullName};readonly={d.ReadOnly};default={m.DefaultValue};flags={m.AffectsMeasure}/{m.AffectsArrange}/{m.AffectsRender}/{m.Inherits}/{m.IsNotDataBindable}/{m.BindsTwoWayByDefault}/{m.Journal};trigger={m.DefaultUpdateSourceTrigger}");
var c=new C();Console.WriteLine($"empty;{c.HasItems}");c.Items.Add("a");Console.WriteLine($"add;{c.HasItems};{c.Items.Count}");c.Items.Add("b");c.Items.RemoveAt(0);Console.WriteLine($"remove-one;{c.HasItems};{c.Items.Count}");c.Items.Clear();Console.WriteLine($"clear;{c.HasItems};{c.Items.Count};{c.Log}");Console.WriteLine($"write;{E(()=>c.SetValue(d,true))};bind={E(()=>c.SetBinding(d,new Binding()))}");
var child=new Border();var before="";child.Initialized+=(_,_)=>before=$"{c.HasItems}:{c.Items.Count}:{ReferenceEquals(child.Parent,c)}";c.Items.Add(child);Console.WriteLine($"init;{before};after={c.HasItems}");
var source=new ObservableCollection<string>{"a"};var v=new ListCollectionView(source){Filter=_=>false};var o=new C{ItemsSource=v};Console.WriteLine($"source-hidden;{o.HasItems};{o.Items.Count}");v.Filter=null!;Console.WriteLine($"source-visible;{o.HasItems};{o.Items.Count}");source.Clear();Console.WriteLine($"source-clear;{o.HasItems};{o.Items.Count}");source.Add("b");Console.WriteLine($"source-add;{o.HasItems};{o.Items.Count}");o.ItemsSource=null;Console.WriteLine($"source-null;{o.HasItems};{o.Items.Count}");
var local=new C();local.Items.Add("a");local.Items.Filter=_=>false;local.Items.Refresh();Console.WriteLine($"local-refresh;{local.HasItems};{local.Items.Count}");local.Items.Filter=null!;Console.WriteLine($"local-unfilter;{local.HasItems};{local.Items.Count}");
}}
