using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Text.RegularExpressions;

partial class Manager {
 static string Pref=Path.Combine(Folder,"appearance-v3.txt");
 string initialPath;
 bool switching;
 static Brush Tone(string light,string dark){return (Brush)new BrushConverter().ConvertFromString(Lang.Dark?dark:light);}
 static Window ReadWindow(Stream stream){
  var app=Application.Current;app.Resources["Icons"]=new IconConverter();
  var bg=Tone("#FEFEFF","#131E30");
  var fg=Tone("#18333B","#E7EFFB");
  var field=Tone("#FAFDFF","#1B2B41");
  var edge=Tone("#D6E0EF","#405878");
  foreach(var key in new[]{SystemColors.WindowBrushKey,SystemColors.ControlBrushKey,SystemColors.MenuBrushKey,SystemColors.ControlLightBrushKey})app.Resources[key]=field;
  foreach(var key in new[]{SystemColors.WindowTextBrushKey,SystemColors.ControlTextBrushKey,SystemColors.MenuTextBrushKey})app.Resources[key]=fg;
  app.Resources[SystemColors.GrayTextBrushKey]=Tone("#66768A","#9AB0CB");
  app.Resources[SystemColors.HighlightBrushKey]=Tone("#225ECC","#265BA6");
  app.Resources[SystemColors.HighlightTextBrushKey]=Brushes.White;
  foreach(var t in new[]{typeof(ListView),typeof(TreeView),typeof(TextBox),typeof(PasswordBox),typeof(GridViewColumnHeader),typeof(ListBox),typeof(ComboBox),typeof(ContextMenu),typeof(MenuItem),typeof(CheckBox),typeof(TreeViewItem),typeof(ListViewItem),typeof(ComboBoxItem),typeof(TabItem),typeof(TabControl),typeof(Button)}){
   Style style=new Style(t);
   style.Setters.Add(new Setter(Control.ForegroundProperty,fg));
   if(t!=typeof(CheckBox)&&t!=typeof(TabItem)&&t!=typeof(MenuItem)&&t!=typeof(ListViewItem)&&t!=typeof(TreeViewItem)&&t!=typeof(ComboBoxItem)){
    style.Setters.Add(new Setter(Control.BackgroundProperty,field));
    style.Setters.Add(new Setter(Control.BorderBrushProperty,edge));
   }
   if(t==typeof(Button)||t==typeof(GridViewColumnHeader)||t==typeof(ComboBox)){
    style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(7,5,7,5)));
   }
   app.Resources[t]=style;
  }
  string x=new StreamReader(stream).ReadToEnd();
  string controls;
  using(var r=new StreamReader(typeof(Manager).Assembly.GetManifestResourceStream("Controls.xaml")))controls=r.ReadToEnd();
  if(Lang.Index==1)x=x.Replace("Padding=\"7,9\"","Padding=\"4,9\"").Replace("Name=\"Pages\"","Name=\"Pages\" FontSize=\"13\"");
  x=Regex.Replace(x,"(Text|Header|Content|ToolTip|Title)=\"([^\"]*)\"",m=>m.Groups[1].Value+"=\""+System.Security.SecurityElement.Escape(Lang.T(m.Groups[2].Value))+"\"");
  x=x.Replace("@VERSION@",ReleaseInfo.Display).Replace("@BASE@",ReleaseInfo.Current.ToString(3));
  if(Lang.Dark){
   string[] swaps={"FEFEFF 131E30","FAFDFF 213450","18333B E7EFFB","E9F0FC 253B59","163861 E4EEFF","ECF3FF 1C3452","154EA6 9CC8FF","50666C ADC4DF","EDF3FC 19283F","F0F5FC 0E1829","375760 B6CBE7","9FB4B7 426084","DCE8FA 182A46","101F38 0C1524","417BC4 87B6FF","266ADB 79AFFF","405D7C B4C9E7"};
   foreach(var pair in swaps){
    x=x.Replace("#"+pair.Substring(0,6),"#"+pair.Substring(7));
    controls=controls.Replace("#"+pair.Substring(0,6),"#"+pair.Substring(7));
   }
  }
  var styles=(ResourceDictionary)XamlReader.Parse(controls);
  foreach(object key in styles.Keys)app.Resources[key]=styles[key];
  var w=(Window)XamlReader.Parse(x);
  w.Background=bg;
  return w;
 }
 void InitAppearance(){
  var choose=Find<ComboBox>("Language");
  choose.ItemsSource=new[]{"繁體中文","English","简体中文"};
  choose.SelectedIndex=Lang.Index;
  choose.SelectionChanged+=delegate{if(!switching&&choose.SelectedIndex>=0)ChangeProfile(choose.SelectedIndex,Lang.Dark);};
  Btn("Mode").Content=Lang.Dark?"☀  "+Lang.T("淺色"):"☾  "+Lang.T("深色");
  Btn("Mode").Click+=delegate{ChangeProfile(Lang.Index,!Lang.Dark);};
  window.Closed+=delegate{timer.Stop();};
 }
 static void CheckSwitch(Application app){
  Pref=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".prefs");
  Lang.Load(Pref);
  var manager=new Manager();
  manager.window.ShowInTaskbar=false;manager.window.ShowActivated=false;manager.window.Opacity=0;
  manager.window.ContentRendered+=async delegate{
   int result=1;
   try{
    var screen=manager.window;
    while(manager.polling)await System.Threading.Tasks.Task.Delay(10);
    await manager.ReadInventory(()=>"Total running VMs: 1\n"+manager.paths[0]);
    if(!manager.Btn("Stop").IsEnabled)throw new Exception("Running VM state unavailable");
    await manager.ReadInventory(()=>"Total running VMs: 1");
    foreach(StackPanel row in manager.list.Items)
     if(((TextBlock)row.Children[1]).Text!=Lang.T("狀態未知"))throw new Exception("Stale VM state after an incomplete inventory");
    if(manager.Btn("BootVnc").IsEnabled||manager.Btn("Start").IsEnabled||manager.Btn("Stop").IsEnabled)
     throw new Exception("Unsafe actions after an incomplete inventory");
    await manager.ReadInventory(()=>"Total running VMs: 0");
    if(!manager.Btn("Start").IsEnabled||manager.Btn("Stop").IsEnabled)throw new Exception("VM state did not recover");
    foreach(var code in new[]{1,2,0}){
     ((ComboBox)screen.FindName("Language")).SelectedIndex=code;
     await System.Threading.Tasks.Task.Delay(150);
     screen=app.MainWindow;
     if((string)((Button)screen.FindName("Suspend")).Content!=Lang.T("掛起")||Lang.Index!=code)throw new Exception("Switch failed");
     var before=Lang.Dark;
     ((Button)screen.FindName("Mode")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     await System.Threading.Tasks.Task.Delay(150);
     screen=app.MainWindow;Lang.Load(Pref);
     if(Lang.Dark==before||Lang.Index!=code)throw new Exception("Theme failed");
    }
    result=0;
   }catch(Exception ex){Console.Error.WriteLine(ex.Message);}
   finally{if(File.Exists(Pref))File.Delete(Pref);app.Shutdown(result);}
  };
  Environment.ExitCode=app.Run(manager.window);
 }
 void ChangeProfile(int index,bool dark){
  if(busy||switching)return;
  switching=true;
  bool before=Lang.Dark;int old=Lang.Index;
  try{
   Lang.Dark=dark;Lang.Index=index;
   var next=new Manager();
   next.window.WindowStartupLocation=WindowStartupLocation.Manual;
   var r=window.RestoreBounds;
   if(!r.IsEmpty){next.window.Top=r.Top;next.window.Left=r.Left;next.window.Width=r.Width;next.window.Height=r.Height;}
   next.window.WindowState=window.WindowState;
   next.initialPath=current==null?null:current.FilePath;
   next.paused.UnionWith(paused);next.log.AddRange(log);
   next.Box("Raw").Text=Box("Raw").Text;
   next.Find<TabControl>("Pages").SelectedIndex=Find<TabControl>("Pages").SelectedIndex;
   Lang.Save(Pref);
   if(window.Opacity==0){next.window.Opacity=0;next.window.ShowActivated=false;next.window.ShowInTaskbar=false;}
   next.window.Show();
   Application.Current.MainWindow=next.window;
   if(current!=null&&next.current!=null&&next.current.FilePath==current.FilePath){
    var pic=Find<Image>("Screen").Source;
    if(pic!=null){next.Find<Image>("Screen").Source=pic;next.Find<StackPanel>("Empty").Visibility=Visibility.Collapsed;}
    if(Btn("Apply").IsEnabled)foreach(var key in new[]{"Cpu","Ram","Cores"})next.Box(key).Text=Box(key).Text;
   }
   window.Close();
  }catch(Exception e){
   Lang.Index=old;Lang.Dark=before;Find<ComboBox>("Language").SelectedIndex=old;
   Status(Lang.T("切換失敗")+"  "+e.Message);
  }finally{switching=false;}
 }
 bool Prompt(string msg,bool confirm){
  var panel=new DockPanel{Margin=new Thickness(20)};
  var d=new Window{Content=panel,Owner=window,Title=Lang.T("vmrun 管理工具(流浪翰加強版)"),Width=490,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=window.FontFamily,FontSize=15,Foreground=window.Foreground,Background=window.Background,ShowInTaskbar=false};
  var bar=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};
  DockPanel.SetDock(bar,Dock.Bottom);panel.Children.Add(bar);
  panel.Children.Add(new ScrollViewer{Content=new TextBlock{Text=msg,TextWrapping=TextWrapping.Wrap,LineHeight=24},MaxHeight=350,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  if(confirm)bar.Children.Add(new Button{Content=Lang.T("取消"),IsCancel=true,IsDefault=true,Margin=new Thickness(0,2,8,2),MinWidth=85});
  ActionButton(bar,Lang.T("確認"),()=>d.DialogResult=true,true).MinWidth=85;
  return d.ShowDialog()==true;
 }
 void CheckSelections(){
  if(localLoaded)throw new Exception("Local directory was scanned before the Files page opened");
  var network=pages["Networks"];
  Present("listPortForwardings",new System.Collections.Generic.List<string>{"vmnet8"},"UDP 18080 192.0.2.11 8080 99",network);
  network.list.SelectedIndex=0;
  if(Suggested("deletePortForwarding","主機埠",network)!="18080"||
     Suggested("setPortForwarding","協定",network)!="udp"||
     Suggested("setPortForwarding","客體 IP",network)!="192.0.2.11"||
     Suggested("setPortForwarding","客體埠",network)!="8080"||
     Suggested("setPortForwarding","說明",network)!="99")throw new Exception("Forwarding rule prefill");
  net.Text="vmnet2";
  if(Suggested("deletePortForwarding","主機埠",network)!="")throw new Exception("Stale forwarding rule");
  var files=pages["Files"];
  Present("listDirectoryInGuest",new System.Collections.Generic.List<string>{"/tmp"},"Total files: 1\n  sample-name.txt \r\n",files,null,"sample");
  remoteList.SelectedIndex=0;
  if(SelectedFile(false)!="/tmp/  sample-name.txt "||files.result.Contains("sample"))throw new Exception("Guest file identity or report redaction");
  ResetPages();
 }
 static void CheckProfiles(){
  if(!OnSubnet("192.168.56.50","192.168.56.0","255.255.255.0")||
   OnSubnet("198.51.100.42","192.168.56.0","255.255.255.0")||
   OnSubnet("192.168.56.255","192.168.56.0","255.255.255.0")||
   OnSubnet("192.168.56.0","192.168.56.0","255.255.255.0"))throw new Exception("network check");
  for(int i=0;i<3;i++)foreach(bool dark in new[]{false,true}){
   Lang.Index=i;Lang.Dark=dark;
   var manager=new Manager();manager.SelectVm();
   var search=manager.window.FindName("MachineFilter") as TextBox;
   var jump=manager.window.FindName("FindNext") as Button;
   if(search==null||jump==null)throw new Exception("Machine quick search is unavailable");
   manager.list.SelectedIndex=0;
   search.Text="  lAb2  ";
   if(!jump.IsEnabled||manager.list.SelectedIndex!=0)throw new Exception("Typing must not switch the active machine");
   jump.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(manager.list.SelectedIndex!=1)throw new Exception("Find must select the matching machine");
   search.Text="missing";
   if(jump.IsEnabled||manager.list.SelectedIndex!=1)throw new Exception("Unavailable VM must not change selection");
   search.Text="lab";
   jump.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(manager.list.SelectedIndex!=0||manager.list.Items.Count!=2)throw new Exception("VM search must wrap and preserve the full library");
   search.Clear();
   foreach(var job in new[]{manager.quick,manager.disks}){
    var parent=(DockPanel)((ScrollViewer)((TabItem)manager.Find<TabControl>("Pages").Items[job==manager.quick?11:10]).Content).Content;
    var buttons=parent.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToArray();
    if(buttons.Any(b=>b.IsEnabled))throw new Exception("Empty output actions must be disabled");
    job.Write("test");
    if(!buttons[1].IsEnabled||buttons[0].IsEnabled)throw new Exception("Report availability");
    job.Reset();
    if(buttons.Any(b=>b.IsEnabled))throw new Exception("Stale report after reset");
   }
   if(!manager.localList.AllowDrop||!manager.remoteList.AllowDrop||manager.Btn("DirectVnc").Content==null)throw new Exception("transfer controls");
   manager.DirectViewer(true);
   if(manager.checkForms()!=47||manager.Find<TabControl>("Pages").Items.Count!=12)throw new Exception("forms");
   if(manager.Btn("Suspend").Content.ToString()!=Lang.T("掛起"))throw new Exception("locale");
   manager.CheckSelections();
   foreach(int width in new[]{784,800,1120}){
    int height=width==784?500:600;
    var v=(FrameworkElement)manager.window.Content;
    manager.TestKeys();
    manager.InvokeKey("page10");if(manager.Find<TabControl>("Pages").SelectedIndex!=10)throw new Exception("disk navigation");
    manager.InvokeKey("page11");if(manager.Find<TabControl>("Pages").SelectedIndex!=11)throw new Exception("quick navigation");
    foreach(TabItem tab in manager.Find<TabControl>("Pages").Items){
     tab.IsSelected=true;
     if(tab.Content==manager.Find<Grid>("Networks"))manager.networkTabs.SelectedIndex=1;
     v.Measure(new Size(width,height));v.Arrange(new Rect(0,0,width,height));v.UpdateLayout();
     if(tab==manager.Find<TabControl>("Pages").Items[0]){
      var frame=manager.Find<CheckBox>("AutoFrame");
      if(frame.ActualHeight<12||frame.TranslatePoint(new Point(0,frame.ActualHeight),v).Y>height-55)
       throw new Exception("Console controls require scrolling at "+width+"x"+height);
      if(manager.Find<Grid>("PreviewArea").ActualHeight<74)throw new Exception("Preview too short at "+width);
     }
     foreach(string id in new[]{"Networks","Files","Shared","Processes","Snapshots","Devices","Tools"}){
      if(tab.Content!=manager.Find<Grid>(id))continue;
      var area=manager.pages[id].body;
      if(area.ActualHeight<95||area.ActualWidth<350)throw new Exception("Workspace too small: "+id);
     }
     if(tab.Content==manager.Find<Grid>("Files")&&(manager.localList.ActualHeight<95||manager.remoteList.ActualHeight<95))throw new Exception("File panes too small");
    }
   }
   manager.window.Close();
  }
 }
}

