using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class Manager{
 static void PrepareTestData(){
  var root=Path.Combine(Path.GetTempPath(),"vmrun-ui-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(root);Folder=root;TestMode=true;
  Pref=Path.Combine(root,"appearance-v3.txt");Kit.LocalRoot=root;
  string[] paths=new[]{"Lab1","Lab2"}.Select(name=>Path.Combine(root,name+".vmx")).ToArray();
  foreach(string p in paths)File.WriteAllLines(p,new[]{"displayName = \""+Path.GetFileNameWithoutExtension(p)+"\"","numvcpus = \"2\"","memsize = \"4096\""});
  File.WriteAllLines(Path.Combine(root,"machines.txt"),paths);
 }
 void Audit(){
  string root=Path.Combine(Folder,"render");
  Directory.CreateDirectory(root);DirectViewer(true,root);
  var pages=Find<TabControl>("Pages");
  if(paths.Count>0)list.SelectedIndex=0;else SelectVm();
  if(TestMode){
   var found=Inventory();
   if(current!=null){
    bool active=Machine.Running(current.FilePath,found);
    Text("State").Text=active?Lang.T("執行中"):Lang.T("未執行");
    ((TextBlock)((StackPanel)list.Items[list.SelectedIndex]).Children[1]).Text=Text("State").Text;
    Find<DockPanel>("Actions").IsEnabled=true;
    Btn("Start").IsEnabled=!active;
    foreach(string id in new[]{"Stop","Pause","Refresh","Vnc","Restart","Suspend"})Btn(id).IsEnabled=active;
    Btn("Settings").IsEnabled=true;
    Status("Demo  ·  "+Lang.T("已完成"));Text("Location").Text=@"D:\Demo\Lab1.vmx";
    HardwareState(Kit.Offline(current.FilePath,found,false));
   }
   string output="0 vmnet8 nat true 192.0.2.0 255.255.255.0";
   ShowRaw(Run,"-T ws listHostNetworks",true);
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

