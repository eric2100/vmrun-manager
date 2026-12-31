using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class Manager{
 void Audit(){
  string root=Path.Combine(Path.GetTempPath(),"Vmrun-Audit"+ReleaseInfo.Current.ToString(3).Replace(".","")+"-"+Lang.Index+"-"+(Lang.Dark?1:0));
  Directory.CreateDirectory(root);DirectViewer(true,root);
  var pages=Find<TabControl>("Pages");
  if(paths.Count>0)list.SelectedIndex=0;else SelectVm();
  if(File.Exists(Run)){
   var found=Inventory();
   if(current!=null){
    bool active=Machine.Running(current.FilePath,found);
    Text("State").Text=active?Lang.T("執行中"):Lang.T("未執行");
    ((TextBlock)((StackPanel)list.Items[list.SelectedIndex]).Children[1]).Text=Text("State").Text;
    Find<DockPanel>("Actions").IsEnabled=true;
    Btn("Start").IsEnabled=!active;
    foreach(string id in new[]{"Stop","Pause","Refresh","Vnc","Restart","Suspend"})Btn(id).IsEnabled=active;
    Btn("Settings").IsEnabled=true;
    Status(Environment.MachineName+"  ·  "+Lang.T("已完成"));
    HardwareState(Kit.Offline(current.FilePath,found,false));
   }
   string output;
   ShowRaw(Run,"-T ws listHostNetworks",true);
   using(var proc=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Run,"-T ws listHostNetworks"){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true})){
    output=proc.StandardOutput.ReadToEnd();proc.WaitForExit();
   }
   Present("listHostNetworks",new System.Collections.Generic.List<string>(),output,this.pages["Networks"]);
  }
  networkTabs.SelectedIndex=1;var visual=(FrameworkElement)window.Content;
  foreach(int w in new[]{800,1100}){
   int h=w==800?510:680;
   for(int i=0;i<pages.Items.Count;i++){
    pages.SelectedIndex=i;
    visual.Measure(new Size(w,h));visual.Arrange(new Rect(0,0,w,h));visual.UpdateLayout();
    var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
    using(var file=File.Create(Path.Combine(root,w+"-"+i+".png")))png.Save(file);
   }
  }
 }
}

