using System;using System.Collections;using System.Windows.Controls;
class Program{[STAThread]static void Main(){IList c=new StackPanel().Children;foreach(object? value in new object?[]{null,new object(),"text"}){try{c.Add(value);}catch(Exception e){Console.WriteLine($"cast;{value?.GetType().Name??"null"};{e.GetType().Name};{e.Message}");}}}}
