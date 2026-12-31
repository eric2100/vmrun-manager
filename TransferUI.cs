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