using System;
using System.Reflection;
using System.Windows.Forms;
using CampusNet;
class MonitorUiTests {
 static object Field(MainForm f,string n){return typeof(MainForm).GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);}
 static object Call(MainForm f,string n,params object[] a){return typeof(MainForm).GetMethod(n,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,a);}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 [STAThread]static int Main(){try{
  Application.EnableVisualStyles();
  using(var form=new MainForm(false)){
   var enabled=(CheckBox)Field(form,"monitorEnabled");var interval=(NumericUpDown)Field(form,"monitorMinutes");var timer=(System.Windows.Forms.Timer)Field(form,"monitorTimer");
   enabled.Checked=false;Check(!interval.Enabled,"interval disabled when monitor off");enabled.Checked=true;Check(interval.Enabled,"interval enabled with monitor");
   Check(enabled.Left==365 && enabled.Top==84 && interval.Top==119 && interval.Bottom<154,"monitor aligned with diagnostics heading");
   interval.Value=12;((TextBox)Field(form,"username")).Text="fixture-user";((TextBox)Field(form,"password")).Text="fixture-secret";
   var settings=(Settings)Call(form,"CaptureSettings");Check(settings.NetworkMonitorEnabled && settings.NetworkMonitorMinutes==12,"UI captures monitor configuration");
   var values=(string[])Call(form,"EditValues");Check(values.Length==10 && values[8]=="True" && values[9]=="12","save prompt includes monitor changes");
   Call(form,"ConfigureMonitor",settings);Check(timer.Enabled && timer.Interval==720000,"saved monitor starts configured schedule");
   Call(form,"ConfigureMonitor",new Settings());Check(!timer.Enabled,"disabling stops schedule");
   foreach(Control c in form.Controls) if(c is TabControl) ((TabControl)c).SelectedIndex=1;
   form.Show(); Application.DoEvents();
   using(var bitmap=new System.Drawing.Bitmap(form.Width,form.Height)) {form.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,form.Width,form.Height));bitmap.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"monitor-layout.png"));}
  }
  Console.WriteLine("ALL 7 MONITOR UI CHECKS PASSED");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}