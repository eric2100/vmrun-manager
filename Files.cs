using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
partial class Manager{
 TextBox localPath=new TextBox(), remotePath=new TextBox();
 ListView localList,remoteList;
 string remoteFolder="";
 string ruleNetwork;
 int localGeneration;
 bool localLoaded;
 ComboBox net=new ComboBox{IsEditable=true,MinWidth=130,Padding=new Thickness(6)};
 List<string[]> netRows=new List<string[]>();
 List<string> snapNames=new List<string>();
 void BuildFiles(){
  var page=pages["Files"];
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  page.body.Children.Add(grid);
  foreach(bool local in new[]{true,false}){
   var side=new DockPanel{Margin=new Thickness(local?0:4,0,local?4:0,0)};
   grid.Children.Add(side);
   var strip=new DockPanel{Margin=new Thickness(0,0,0,4)};
   DockPanel.SetDock(strip,Dock.Top);side.Children.Add(strip);
   var path=local?localPath:remotePath;
   var back=new Button{Content=Lang.T("上層"),Padding=new Thickness(6)};
   var open=new Button{Content=Lang.T("前往"),Padding=back.Padding};
   DockPanel.SetDock(open,Dock.Right);strip.Children.Add(open);strip.Children.Add(back);strip.Children.Add(path);
   var list=TableView(local?Lang.T("主機:255|大小:100"):Lang.T("客體檔案與目錄:390"),new string[0][]);
   side.Children.Add(list);WireDrag(list,local);
   if(local)localList=list;else remoteList=list;
   Action visit=()=>{if(local)RefreshLocal();else StartCommand("listDirectoryInGuest");};
   open.Click+=delegate{visit();};
   path.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;visit();}};
   back.Click+=delegate{
    try{
     string val=path.Text;
     if(val.StartsWith("/")){string s=val.TrimEnd('/');path.Text=s.LastIndexOf('/')<=0?"/":s.Substring(0,s.LastIndexOf('/'));}
     else {var dir=Directory.GetParent(val);if(dir!=null)path.Text=dir.FullName;else if(local)path.Text="";}
     visit();
    }catch(Exception ex){page.Report(ex.Message);}
   };
   list.MouseDoubleClick+=delegate{
    try{
     string selected=SelectedFile(local);
     if(selected.Length==0)return;
     if(local&&!Directory.Exists(selected))return;
     path.Text=selected;visit();
    }catch(Exception ex){page.Report(ex.Message);}
   };
  }
  localPath.Text=TestMode?Folder:Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
  remotePath.TextChanged+=delegate{
   if(remoteFolder!=remotePath.Text)remoteList.ItemsSource=null;
  };
  localPath.TextChanged+=delegate{localGeneration++;localLoaded=false;localList.ItemsSource=null;};
  localList.IsVisibleChanged+=delegate{
   if(localList.IsVisible&&!localLoaded&&window.Opacity>0)RefreshLocal();
  };
  window.Closed+=delegate{localGeneration++;};
 }
 string SelectedFile(bool local){
  var row=(local?localList:remoteList).SelectedItem as string[];
  if(row==null)return "";
  return local?row[2]:Data.Join(remoteFolder,row[0]);
 }
 async void RefreshLocal(){
  int generation=++localGeneration;
  string path=localPath.Text;
  localLoaded=true;
  localList.ItemsSource=null;
  try{
   var dir=String.IsNullOrWhiteSpace(path)?null:new DirectoryInfo(path);
   var items=await Task.Run(()=>{
    if(dir==null)return Directory.GetLogicalDrives().Select(d=>new[]{d,Lang.T("磁碟"),d}).ToArray();
    return dir.EnumerateFileSystemInfos().Take(3001).OrderBy(f=>f is FileInfo).ThenBy(f=>f.Name).Select(f=>new[]{f.Name,f is FileInfo?(((FileInfo)f).Length/1024d).ToString("N1")+" KB":Lang.T("資料夾"),f.FullName}).ToArray();
   });
   if(generation!=localGeneration)return;
   if(dir!=null)localPath.Text=dir.FullName;
   localLoaded=true;
   localList.ItemsSource=items.Take(3000).ToArray();
   if(dir!=null)pages["Files"].Report(items.Length>3000?Lang.T("只顯示前 3000 項。"):Lang.T("雙擊進入資料夾，選取檔案後可傳送。客體端需登入。"));
  }catch(Exception e){if(generation==localGeneration){localLoaded=false;pages["Files"].Report(e.Message);}}
 }
 void BuildNetwork(){
  var p=pages["Networks"];var row=new WrapPanel{Margin=new Thickness(0,0,0,6)};
  net.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((sender,e)=>{
   if(ruleNetwork==null||String.Equals(ruleNetwork,net.Text,StringComparison.OrdinalIgnoreCase))return;
   ruleNetwork=null;p.Table(Lang.T("協定|主機埠|客體 IP|客體埠|說明"),new string[0][]);
   p.Report(PortText("請讀取所選網路的轉送規則。","Load the selected network's rules.","请读取所选网络的转发规则。"));
  }),true);
  row.Children.Add(new TextBlock{Text=Lang.T("NAT 網路   "),VerticalAlignment=VerticalAlignment.Center});row.Children.Add(net);
  
  ActionButton(row,Lang.T("原始輸出"),()=>Detail(Lang.T("網路輸出"),p.result));
  ActionButton(row,PortText("如何開放連接埠？","Port setup","如何开放端口？"),PortHelp,true);
  p.Top(row);BuildNetworkTabs(p);
 }
 void Snapshots(PanelView p,List<string[]> rows){
  p.body.Children.Clear();p.tree=new TreeView();p.body.Children.Add(p.tree);snapNames.Clear();
  var parents=new Stack<Tuple<int,TreeViewItem,string>>();
  foreach(var a in rows){
   var name=a[0].Trim();int depth=a[0].Length-a[0].TrimStart().Length;
   while(parents.Count>0&&parents.Peek().Item1>=depth)parents.Pop();
   string full=parents.Count==0?name:parents.Peek().Item3+"/"+name;
   var node=new TreeViewItem{Header=name,Tag=full,ToolTip=full,IsExpanded=true,Padding=new Thickness(4,6,4,6)};
   if(parents.Count==0)p.tree.Items.Add(node);else parents.Peek().Item2.Items.Add(node);
   parents.Push(Tuple.Create(depth,node,full));snapNames.Add(full);
  }
  if(rows.Count==0)p.tree.Items.Add(new TextBlock{Text=Lang.T("沒有可顯示的快照。"),Margin=new Thickness(12)});
 }
 void Present(string v,List<string> args,string output,PanelView p,string password=null,string guest=null){
  if(v=="listDirectoryInGuest")remoteList.ItemsSource=null;
  var rows=Data.Parse(v,output);
  if(v=="listDirectoryInGuest")output=Redact(output,password,guest);
  p.Report(output.Length==0?Lang.T("操作完成。"):output);
  switch(v){
   case "listHostNetworks":
    ruleNetwork=null;
    netRows=rows.Where(r=>r[1].Equals("nat",StringComparison.OrdinalIgnoreCase)).ToList();
    net.ItemsSource=netRows.Select(r=>r[0]).ToArray();if(netRows.Count>0)net.SelectedIndex=0;
    p.Table(Lang.T("網路:120|類型:125|DHCP:85|子網路:165|遮罩:165"),rows.Select(r=>new[]{r[0],r[1]=="hostOnly"?Lang.T("僅主機"):r[1]=="bridged"?Lang.T("橋接"):r[1].ToUpperInvariant(),r[2]=="true"?Lang.T("啟用"):Lang.T("停用"),r[3]=="empty"?"—":r[3],r[4]}));
    p.note.Text=Lang.T("共 ")+rows.Count+Lang.T(" 個 VMware 網路。選取 NAT 網路後可查看轉送規則。");
    p.list.SelectionChanged+=delegate{if(p.Pick(1).Equals("nat",StringComparison.OrdinalIgnoreCase))net.Text=p.Pick(0);};
    break;
   case "listPortForwardings":
    net.Text=args[0];ruleNetwork=args[0];p.Table(Lang.T("協定:80|主機埠:90|客體 IP:160|客體埠:90|說明:260"),rows);
    p.note.Text=args[0]+Lang.T("  ·  已辨識 ")+rows.Count+Lang.T(" 條轉送規則，可查看原始輸出。");break;
   case "listSnapshots":Snapshots(p,rows);p.note.Text=Lang.T("已辨識 ")+rows.Count+Lang.T(" 個快照。");break;
   case "listProcessesInGuest":
    p.Table(Lang.T("程序 ID:100|帳戶:180|執行命令:460"),rows);break;
   case "listDirectoryInGuest":remoteFolder=remotePath.Text=args[0];remoteList.ItemsSource=rows;break;
   case "CopyFileFromGuestToHost":RefreshLocal();p.Report(Lang.T("下載完成。"));break;
   case "list":case "readVariable":case "checkToolsState":case "getGuestIPAddress":case "CreateTempfileInGuest":
    Detail(Lang.T(catalog[v][2]),output.Length==0?Lang.T("未傳回內容。"):output);break;
   default:
    if(v.Contains("SharedFolder"))LoadConfig();
    if(v.Contains("Snapshot")||v=="snapshot"){snapNames.Clear();p.body.Children.Clear();p.tree=null;p.Report(Lang.T("操作完成，請重新整理快照。"));}
    if(v.Contains("PortForwarding")){ruleNetwork=null;p.Table(Lang.T("協定|主機埠|客體 IP|客體埠|說明"),new string[0][]);p.Report(Lang.T("設定已送出，請重新讀取轉送規則。"));}
    if(v=="killProcessInGuest"){p.list.ItemsSource=null;p.Report(Lang.T("已送出終止要求，請重新列出程序。"));}
    break;
  }
 }
}

