using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
partial class Manager {
 static string viewerFile {get{return Path.Combine(Folder,"viewer.txt");}}
 static string ViewerPath(){
  if(File.Exists(viewerFile)){
   string p=File.ReadAllText(viewerFile);
   if(Transfer.Local(p)&&p.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(p))return p;
  }
  if(File.Exists(Machine.Viewer))return Machine.Viewer;
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"uvnc\UltraVNC\vncviewer.exe");
 }
 void DirectViewer(bool test=false){
  try{
   string profile=Path.Combine(Folder,"direct-"+(current==null?"default":Path.GetFileNameWithoutExtension(Kit.Key(current.FilePath)))+".txt");
   var lines=File.Exists(profile)?File.ReadAllLines(profile):new string[0];
   var root=new StackPanel{Margin=new Thickness(20)};
   var dlg=new Window{Owner=test?null:window,Content=root,Title="UltraVNC",Width=480,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=window.Background,Foreground=window.Foreground,FontSize=15};
   string viewer=ViewerPath();
   var info=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};
   Action version=()=>info.Text=viewer+"\n"+(File.Exists(viewer)?FileVersionInfo.GetVersionInfo(viewer).ProductVersion:PortText("找不到 Viewer","Viewer not found","找不到 Viewer"));
   version();root.Children.Add(info);
   var controls=new WrapPanel();root.Children.Add(controls);
   ActionButton(controls,PortText("選擇 Viewer","Choose Viewer","选择 Viewer"),()=>{
    var pick=new OpenFileDialog{Filter="Viewer (*.exe)|*.exe"};
    if(pick.ShowDialog(dlg)==true){
     if(!Transfer.Local(pick.FileName)){MessageBox.Show(dlg,PortText("請選本機磁碟","Choose a local drive","请选择本地磁盘"));return;}
     viewer=pick.FileName;version();
    }
   });
   root.Children.Add(new TextBlock{Text=PortText("客體或 Tailscale IPv4 與連接埠","Guest or Tailscale IPv4 and port","客户机或 Tailscale IPv4 和端口"),Margin=new Thickness(0,16,0,6)});
   var row=new DockPanel();root.Children.Add(row);
   var host=new TextBox{Text=lines.Length==2?lines[0]:""};
   var port=new TextBox{Text=lines.Length==2?lines[1]:"5900",Width=95,Margin=new Thickness(8,0,0,0)};
   DockPanel.SetDock(port,Dock.Right);row.Children.Add(port);row.Children.Add(host);
   root.Children.Add(new TextBlock{Text=PortText("傳檔需客體執行 UltraVNC Server。按主畫面的「連線 VNC」可看開機畫面。","File transfer requires UltraVNC Server in the guest. Use the main VNC button for the boot console.","传文件需客户机运行 UltraVNC Server。主界面的 VNC 按钮可查看开机画面。"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,12)});
   var bar=new WrapPanel();root.Children.Add(bar);
   Action<bool> save=connect=>{
    try{
     string target=Transfer.Target(host.Text.Trim(),port.Text.Trim());
     if(!File.Exists(viewer)||((connect||host.Text.Trim()!="")&&target==null))throw new ArgumentException(PortText("請檢查 Viewer、IPv4 和連接埠","Check Viewer, IPv4 and port","请检查 Viewer、IPv4 和端口"));
     File.WriteAllText(viewerFile,viewer);
     File.WriteAllLines(profile,new[]{host.Text.Trim(),port.Text.Trim()});
     if(connect)Process.Start(new ProcessStartInfo(viewer,target){UseShellExecute=false});
     dlg.Close();
    }catch(Exception ex){MessageBox.Show(dlg,ex.Message);}
   };
   ActionButton(bar,PortText("儲存","Save","保存"),()=>save(false));
   ActionButton(bar,PortText("儲存並直連","Save and connect","保存并直连"),()=>save(true),true);
   if(test){
    root.Measure(new Size(460,600));root.Arrange(new Rect(0,0,460,600));
    if(root.DesiredSize.Height<=0||bar.Children.Count!=2)throw new Exception("viewer controls");
    dlg.Close();
   }else dlg.ShowDialog();
  }catch(Exception ex){if(test)throw;Status(ex.Message);}
 }
 static string ShareStatus(string path){
  if(!Transfer.Local(path))return PortText("未檢查","Unchecked","未检查");
  return Directory.Exists(path)?PortText("已存在","Exists","已存在"):PortText("找不到","Missing","找不到");
 }
 void BuildTransfer(){
  var p=pages["Shared"];
  ActionButton(p.bar,PortText("建立所選資料夾","Create selected folder","创建所选文件夹"),()=>{
   try{
    string path=p.Pick(1);
    if(!Transfer.Local(path)){p.Report(PortText("請選擇本機資料夾","Select a local folder","请选择本地文件夹"));return;}
    if(!Directory.Exists(path)&&Confirm(PortText("建立資料夾？","Create folder?","创建文件夹？")+"\n"+path))Transfer.Create(path);
    LoadConfig();
   }catch(Exception ex){p.Report(ex.Message);}
  });
 }
 ListView dragging;
 void WireDrag(ListView list,bool local){
  list.AllowDrop=true;
  list.ToolTip=PortText("拖曳單一檔案到另一側，確認後傳送","Drag one file across, then confirm","拖动单个文件到另一侧，确认后传送");
  Point? start=null;
  list.PreviewMouseLeftButtonDown+=(s,e)=>{
   var item=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListViewItem;
   start=item==null?(Point?)null:e.GetPosition(list);
  };
  list.PreviewMouseMove+=(s,e)=>{
   if(!start.HasValue||e.LeftButton!=MouseButtonState.Pressed||busy)return;
   var delta=e.GetPosition(list)-start.Value;
   if(Math.Abs(delta.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(delta.Y)<SystemParameters.MinimumVerticalDragDistance)return;
   start=null;
   if(list.SelectedItems.Count!=1)return;
   string selected=SelectedFile(local);
   if(selected==""||(local&&!File.Exists(selected)))return;
   try{dragging=list;DragDrop.DoDragDrop(list,new DataObject("vmrun333","copy"),DragDropEffects.Copy);}finally{dragging=null;}
  };
  Func<IDataObject,string> verb=data=>{
   var source=dragging;
   if(source==null||!data.GetDataPresent("vmrun333"))return null;
   return Transfer.Copy(source==localList,local);
  };
  list.DragOver+=(s,e)=>{e.Effects=verb(e.Data)==null?DragDropEffects.None:DragDropEffects.Copy;e.Handled=true;};
  list.Drop+=(s,e)=>{e.Handled=true;string v=verb(e.Data);if(v!=null)StartCommand(v);};
 }
}