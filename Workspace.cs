using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;
[assembly:System.Reflection.AssemblyVersion("3.3.7.0")]
[assembly:System.Reflection.AssemblyTitle("vmrun Manager 3.0")]
partial class Manager {
 readonly Dictionary<string,string[]> catalog=Kit.Commands.Select(x=>x.Split('|')).ToDictionary(a=>a[1]);
 readonly List<Action> clearForms=new List<Action>();
 readonly Dictionary<string,Action> buttons=new Dictionary<string,Action>();
 readonly List<string> log=new List<string>();
 readonly Dictionary<string,PanelView> pages=new Dictionary<string,PanelView>();
 Dictionary<string,string> config=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 string account="";
 class PanelView{
  public DockPanel root=new DockPanel();
  public WrapPanel bar=new WrapPanel{Margin=new Thickness(0,0,0,7)};
  public TextBlock note=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(2,6,0,0),Foreground=Tone("#465D75","#BBCBE3"),MaxHeight=48};
  public Grid body=new Grid();
  public ListView list;
  public TreeView tree;
  public string result="";
  public PanelView(Grid host){
   host.Children.Add(root);Top(bar);DockPanel.SetDock(note,Dock.Bottom);root.Children.Add(note);root.Children.Add(body);
  }
  public void Top(UIElement e){DockPanel.SetDock(e,Dock.Top);root.Children.Insert(root.Children.Count==0?0:root.Children.Count-1,e);}
  public void Table(string labels,IEnumerable<string[]> rows){
   body.Children.Clear();list=TableView(labels,rows);body.Children.Add(list);
  }
  public string Pick(int i){
   var a=list==null?null:list.SelectedItem as string[];
   return a!=null&&a.Length>i?a[i]:"";
  }
  public void Report(string s){
   result=s;note.Text=s.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??Lang.T("已完成");
   note.ToolTip=Lang.T("按兩下查看完整輸出");
  }
 }
 static ListView TableView(string labels,IEnumerable<string[]> data){
  var grid=new GridView{AllowsColumnReorder=true};
  int i=0;
  foreach(var header in labels.Split('|')){
   var pair=header.Split(':');
   grid.Columns.Add(new GridViewColumn{Header=pair[0],Width=pair.Length>1?Int32.Parse(pair[1]):140,DisplayMemberBinding=new Binding("["+(i++)+"]")});
  }
  var list=new ListView{View=grid,ItemsSource=data.ToArray(),BorderBrush=Brushes.LightGray,SelectionMode=SelectionMode.Single,FontSize=14};
  var style=new Style(typeof(ListViewItem));style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(4,6,4,6)));list.ItemContainerStyle=style;
  return list;
 }
 static Button ActionButton(Panel panel,string text,Action perform,bool primary=false){
  var b=new Button{Content=text,ToolTip=text,Padding=new Thickness(10,7,10,7),FontSize=14};
  if(primary){b.Background=new SolidColorBrush(Color.FromRgb(32,86,181));b.Foreground=Brushes.White;}
  b.Click+=delegate{perform();};panel.Children.Add(b);return b;
 }
 void Detail(string title,string text){
  var box=new TextBox{IsReadOnly=true,Text=text,FontFamily=new FontFamily("Consolas,Microsoft JhengHei UI"),TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(14)};
  new Window{Background=window.Background,Foreground=window.Foreground,Owner=window,Title=title,Width=Math.Min(760,window.ActualWidth),Height=420,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=box}.ShowDialog();
 }
 void ShowRaw(string file,string args,bool ran){
  string line=Path.GetFileName(file)+" "+args;
  if(Regex.IsMatch(line,@"\b(runScriptInGuest|typeKeystrokesInGuest|writeVariable|runProgramInGuest)\b",RegexOptions.IgnoreCase)){
   line=Regex.Match(line,@"^.*?\b(runScriptInGuest|typeKeystrokesInGuest|writeVariable|runProgramInGuest)\b",RegexOptions.IgnoreCase).Value.TrimEnd('"')+Lang.T(" …（內容已隱藏）");
  }
  Box("Raw").Text=line;Box("Raw").ToolTip=line;
  if(ran){log.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"  "+line);if(log.Count>100)log.RemoveAt(log.Count-1);}
 }
 void Commands(string host,bool snapshots){
  if(snapshots)return;
  var slider=Find<Slider>("RamScale");
  bool syncing=false;
  Box("Ram").TextChanged+=delegate{int mb;if(!syncing&&int.TryParse(Box("Ram").Text,out mb)){syncing=true;slider.Value=mb;syncing=false;}};
  slider.ValueChanged+=delegate{if(!syncing&&slider.IsEnabled){syncing=true;Box("Ram").Text=((int)slider.Value).ToString();syncing=false;}};
  var context=new ContextMenu();
  foreach(var name in new[]{"Start","Pause","Suspend","Stop","Restart","Vnc","Refresh"}){
   var target=Btn(name);
   var menu=new MenuItem();
   menu.SetBinding(MenuItem.HeaderProperty,new Binding("Content"){Source=target});
   menu.SetBinding(MenuItem.IsEnabledProperty,new Binding("IsEnabled"){Source=target});
   menu.Click+=delegate{if(target.IsEnabled)target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
   context.Items.Add(menu);
  }
  list.PreviewMouseRightButtonDown+=(s,e)=>{
   var row=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;
   if(row!=null)row.IsSelected=true;else e.Handled=true;
  };
  list.ContextMenu=context;
  foreach(string id in new[]{"Snapshots","Networks","Files","Processes","Shared","Devices","Tools"}){
   var p=new PanelView(Find<Grid>(id));pages[id]=p;
   p.note.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)Detail(Lang.T("執行結果"),p.result);};
  }
  Btn("History").Click+=delegate{
   var area=new DockPanel{Margin=new Thickness(14)};
   var history=new Window{Background=window.Background,Foreground=window.Foreground,Owner=window,Title=Lang.T("原始指令紀錄  ·  本次工作階段"),Content=area,Width=Math.Min(860,window.ActualWidth),Height=395,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   var items=new ListBox{ItemsSource=log,SelectedIndex=0,FontFamily=new FontFamily("Consolas,Microsoft JhengHei UI"),FontSize=15};
   var bar=new WrapPanel();DockPanel.SetDock(bar,Dock.Bottom);area.Children.Add(bar);area.Children.Add(items);
   ActionButton(bar,Lang.T("複製選取的指令"),()=>{if(items.SelectedItem!=null)try{Clipboard.SetText(items.SelectedItem.ToString().Substring(10));Status(Lang.T("已複製指令。"));history.Close();}catch(Exception ex){Status(ex.Message);}},true);
   ActionButton(bar,Lang.T("清除本次紀錄"),()=>{log.Clear();Box("Raw").Clear();Box("Raw").ToolTip=null;history.Close();});
   history.ShowDialog();
  };
  Btn("CopyRaw").Click+=delegate{try{Clipboard.SetText(Box("Raw").Text);Status(Lang.T("已複製指令。"));}catch(Exception ex){Status(ex.Message);}};
  Btn("Suspend").Click+=delegate{StartCommand("suspend");};
  var more=new ContextMenu();
  foreach(var item in catalog.Values){
   string verb=item[1],group=item[0];
   var p=pages[PageId(group)];
   Action start=()=>StartCommand(verb);
   buttons.Add(verb,start);
   if(PageId(group)=="Tools")continue;
   string label=Lang.T(item[2]);
   if(verb=="CopyFileFromHostToGuest")label=Lang.T("上傳 →");
   if(verb=="CopyFileFromGuestToHost")label=Lang.T("← 下載");
   if(verb=="listDirectoryInGuest")label=Lang.T("讀取客體目錄");
   if(verb=="listPortForwardings")label=Lang.T("轉送規則");
   if(verb=="setPortForwarding")label=Lang.T("新增或修改規則");
   if(verb=="listSnapshots")label=Lang.T("重新整理");
   if(verb=="listHostNetworks")label=Lang.T("重新整理網路");
   if(group=="客體檔案"&&!new[]{"listDirectoryInGuest","CopyFileFromHostToGuest","CopyFileFromGuestToHost","createDirectoryInGuest","renameFileInGuest"}.Contains(verb)){
    var menu=new MenuItem{Header=label,ToolTip=verb};menu.Click+=delegate{start();};more.Items.Add(menu);continue;
   }
   var b=ActionButton(p.bar,label,start,verb.StartsWith("list"));b.ToolTip=verb=="snapshot"?label+"   Ctrl+Shift+S":verb;
   if(verb.StartsWith("delete")||verb.StartsWith("kill"))b.Foreground=Tone("#A82A36","#FFACAF");
  }
  var moreButton=ActionButton(pages["Files"].bar,Lang.T("更多 ▾"),()=>more.IsOpen=true);more.PlacementTarget=moreButton;
  more.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
  BuildTransfer();BuildFiles();BuildNetwork();BuildAdmin();BuildExtra();
  clearForms.Add(ResetPages);ResetPages();
 }
 string PageId(string group){
  switch(group){case "客體檔案":return "Files";case "客體程序":return "Processes";case "快照":return "Snapshots";case "主機網路":return "Networks";case "共用資料夾":return "Shared";case "裝置與畫面":return "Devices";default:return "Tools";}
 }
 void ResetPages(){ResetNetwork();
  account="";config.Clear();
  foreach(var p in pages.Values){p.Report(Lang.T("請選擇操作。"));p.tree=null;p.list=null;if(p!=pages["Files"]&&p!=pages["Tools"])p.body.Children.Clear();}
  pages["Snapshots"].Report(Lang.T("重新整理後可選取快照進行還原或刪除。"));
  pages["Processes"].Table(Lang.T("程序 ID:100|帳戶:180|執行命令:460"),new string[0][]);
  pages["Processes"].Report(Lang.T("列出程序後選取一列，即可帶入程序 ID。需 VMware Tools 與客體登入。"));
  pages["Networks"].Report(Lang.T("主機網路為 Host 共用設定。只有 NAT 網路支援連接埠轉送。"));
  pages["Networks"].Table(Lang.T("名稱:115|類型:110|DHCP:85|子網路:160|遮罩:165"),new string[0][]);
  remotePath.Text=@"C:\";remoteList.ItemsSource=null;net.Text="vmnet8";net.ItemsSource=null;
  snapNames.Clear();netRows.Clear();remoteFolder="";RefreshLocal();
  pages["Tools"].Report(Lang.T("選取功能後填寫參數。可在視窗底部複製最近的指令。"));
 }
 void BuildAdmin(){
  var p=pages["Tools"];
  var stack=new StackPanel();p.body.Children.Add(new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var filter=commandSearch=new TextBox{Margin=new Thickness(0,0,0,5),ToolTip=Lang.T("搜尋功能或指令")};var top=new DockPanel();
  top.Children.Add(new TextBlock{Text=Lang.T("搜尋指令  "),VerticalAlignment=VerticalAlignment.Center});top.Children.Add(filter);p.Top(top);
  Action draw=()=>{
   stack.Children.Clear();
   foreach(var group in catalog.Values.Where(x=>filter.Text.Length==0?PageId(x[0])=="Tools":String.Join(" ",x.Take(3).Select(Lang.T)).IndexOf(filter.Text,StringComparison.OrdinalIgnoreCase)>=0).GroupBy(x=>x[0])){
    stack.Children.Add(new TextBlock{Text=Lang.T(group.Key),Margin=new Thickness(0,8,0,4),FontWeight=FontWeights.Bold});
    var bar=new WrapPanel();stack.Children.Add(bar);
    foreach(var item in group){
     var v=item[1];
     var b=ActionButton(bar,Lang.T(item[2]),()=>{
      var id=PageId(item[0]);
      if(id!="Tools")((TabItem)Find<Grid>(id).Parent).IsSelected=true;
      if(id=="Networks")networkTabs.SelectedIndex=1;buttons[v]();
     });b.ToolTip=v=="snapshot"?Lang.T(item[2])+"   Ctrl+Shift+S":v;
     if(v=="deleteVM")b.Foreground=Tone("#A82A36","#FFACAF");
    }
   }
   if(stack.Children.Count==0)stack.Children.Add(new TextBlock{Text=Lang.T("沒有符合的功能。")});
  };filter.TextChanged+=delegate{draw();};draw();
  ActionButton(p.bar,Lang.T("全部 47 項"),()=>filter.Text=" ");
  ActionButton(p.bar,Lang.T("常用管理"),()=>filter.Clear());
  ActionButton(p.bar,Lang.T("查看完整輸出"),()=>Detail(Lang.T("執行結果"),p.result));
 }
 string Cfg(string k,string fallback=""){string value;return config.TryGetValue(k,out value)?value:fallback;}
 string[] Keys(string pattern){return config.Keys.Select(k=>k.Split('.')[0]).Distinct(StringComparer.OrdinalIgnoreCase).Where(k=>Regex.IsMatch(k,pattern,RegexOptions.IgnoreCase)).OrderBy(k=>k).ToArray();}
 void LoadConfig(){
  if(current==null)return;
  config=Data.Config(current.FilePath);
  pages["Shared"].Table(Lang.T("共用名稱:170|主機資料夾:320|寫入:90|啟用:90")+PortText("|路徑:120","|Path:120","|路径:120"),Keys(@"^sharedFolder\d+$").Select(k=>new[]{Cfg(k+".guestName"),Cfg(k+".hostPath"),Cfg(k+".writeAccess","—"),Cfg(k+".enabled","—"),ShareStatus(Cfg(k+".hostPath"))}));
  pages["Shared"].Report(Lang.T("顯示 VMX 設定。選取共用後可修改名稱對應的路徑和權限。"));
  pages["Devices"].Table(Lang.T("裝置:130|類型:165|開機連線:100|檔案或網路:325"),Keys(@"^(ethernet|nvme|ide|sata|scsi|sound|usb|floppy|serial)").Where(k=>Cfg(k+".present").Equals("true",StringComparison.OrdinalIgnoreCase)).Select(k=>new[]{k,Cfg(k+".deviceType",Cfg(k+".virtualDev","—")),Cfg(k+".startConnected",Lang.T("預設")),Cfg(k+".fileName",Cfg(k+".connectionType","—"))}));
  pages["Devices"].Report(Lang.T("選取裝置可帶入名稱。儲存控制器與磁碟設定請至「硬體」。"));
 }
 int checkForms(){
  foreach(var spec in catalog.Values){
   var dialog=Form(spec,new Dictionary<string,string>(),true);
   if(dialog==null||!buttons.ContainsKey(spec[1]))throw new Exception(spec[1]);
   dialog.Close();
  }
  return buttons.Count;
 }
}



