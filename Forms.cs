using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Win32;
partial class Manager{
 string Suggested(string v,string field,PanelView p){
  string local=SelectedFile(true),remote=SelectedFile(false);
  switch(field){
   case "快照名稱":case "-snapshot":
    if(v=="snapshot")return "";
    var tree=pages["Snapshots"].tree;var node=tree==null?null:tree.SelectedItem as TreeViewItem;
    return node==null?"":(string)node.Tag;
   case "網路名稱":return net.Text;
   case "協定":return p.Pick(0).ToLowerInvariant();
   case "主機埠":case "客體 IP":case "客體埠":case "說明":
    return p.Pick(0).ToLowerInvariant()=="tcp"||p.Pick(0).ToLowerInvariant()=="udp"?p.Pick(field==Lang.T("主機埠")?1:field==Lang.T("客體 IP")?2:field==Lang.T("客體埠")?3:4):"";
   case "程序 ID":return p.Pick(0);
   case "裝置名稱":return p.Pick(0);
   case "共用名稱":return v=="addSharedFolder"?"":p.Pick(0);
   case "主機路徑":return v=="addSharedFolder"?"":p.Pick(1);
   case "權限":return p.Pick(2).ToLowerInvariant()=="true"?"writable":"readonly";
   case "主機檔案":
    if(v=="captureScreen")return "";
    if(v=="CopyFileFromGuestToHost")return remote==""?"":Path.Combine(localPath.Text,Path.GetFileName(remote));
    return local;
   case "客體檔案":if(v=="CopyFileFromHostToGuest")return local==""?"":Data.Join(remotePath.Text,Path.GetFileName(local));return remote;
   case "原路徑":case "客體資料夾":return remote;
   case "客體路徑":return v=="listDirectoryInGuest"?remotePath.Text:v=="createDirectoryInGuest"?"":remote;
   case "程式完整路徑":return remote;
  }
  return "";
 }
 string Label(string s){
  switch(s){
   case "andDeleteChildren":return Lang.T("同時刪除所有子快照");
   case "runtime":return Lang.T("只套用到本次執行");
   case "-noWait":return Lang.T("啟動後立即返回");
   case "-activeWindow":return Lang.T("在作用中視窗執行");
   case "-interactive":return Lang.T("互動模式");
   case "-wait":return Lang.T("等待取得 IP（可能需要較長時間）");
   case "-snapshot":return Lang.T("來源快照");
   case "-cloneName":return Lang.T("新虛擬機名稱");
   case "nogui":return Lang.T("背景啟動");case "gui":return Lang.T("原廠介面");
   case "soft":return Lang.T("正常操作");case "full":return Lang.T("完整複製");case "linked":return Lang.T("連結複製");
   case "readonly":return Lang.T("唯讀");case "writable":return Lang.T("允許寫入");
   case "guestEnv":return Lang.T("客體環境變數");case "guestVar":return Lang.T("客體變數");case "runtimeConfig":return Lang.T("執行期設定");
   default:return Lang.T(s);
  }
 }
 Window Form(string[] spec,Dictionary<string,string> values,bool test){
  string v=spec[1];var p=pages[PageId(spec[0])];
  var root=new DockPanel{Margin=new Thickness(20)};
  var d=new Window{Background=window.Background,Foreground=window.Foreground,Title=Lang.T(spec[2]),Content=root,Width=545,MaxHeight=Math.Min(650,SystemParameters.WorkArea.Height-30),SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontSize=15,FontFamily=window.FontFamily,ShowInTaskbar=false};
  if(!test)d.Owner=window;
  var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
  DockPanel.SetDock(row,Dock.Bottom);root.Children.Add(row);
  var error=new TextBlock{Foreground=Tone("#A82A36","#FFACAF"),TextWrapping=TextWrapping.Wrap};DockPanel.SetDock(error,Dock.Bottom);root.Children.Add(error);
  var panel=new StackPanel();root.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  string who=Data.Global(v)?Lang.T("主機  ")+Environment.MachineName:current==null?"":current.Name+"   ·   "+current.FilePath;
  panel.Children.Add(new TextBlock{Text=who,TextWrapping=TextWrapping.Wrap,FontWeight=FontWeights.Bold,Margin=new Thickness(0,0,0,10)});
  var fields=new List<Func<bool>>();
  var edits=new Dictionary<string,TextBox>();
  var options=spec.Skip(3).ToList();
  if(spec[0].StartsWith("客體"))options.Insert(0,"客體登入帳戶");
  foreach(string opt in options){
   string part=opt;
   string k=part.TrimStart('*','?').Split('=')[0];
   if(part=="?showTree"){values[part]="showTree";continue;}
   if(part.StartsWith("?")){
    var check=new CheckBox{Content=Label(k),Margin=new Thickness(0,5,0,5)};panel.Children.Add(check);
    fields.Add(()=>{values[part]=check.IsChecked==true?k:"";return true;});continue;
   }
   var title=PortLabel(v,k,Label(k))+(part.StartsWith("*")?Lang.T("（選填）"):"");
   if(part.StartsWith("模式=soft")){values[part]="soft";continue;}
   var seed=k=="客體登入帳戶"?account:Suggested(v,k,p);
   panel.Children.Add(new TextBlock{Text=title,Margin=new Thickness(0,7,0,3)});
   Func<string> read;
   if(part.Contains("=")&&!part.StartsWith("*")){
    var choices=part.Split('=')[1].Split(',');
    var pick=new ComboBox{ItemsSource=choices.Select(Label).ToArray(),SelectedIndex=Math.Max(0,Array.IndexOf(choices,seed)),Padding=new Thickness(6)};
    panel.Children.Add(pick);read=()=>choices[pick.SelectedIndex];
   }else if((k=="快照名稱"&&v!="snapshot")||k=="-snapshot"||k=="裝置名稱"||k=="網路名稱"){
    var pick=new ComboBox{IsEditable=true,ItemsSource=k=="網路名稱"?netRows.Select(r=>r[0]).ToArray():k=="裝置名稱"?Keys(@"^(ethernet|ide|sata|scsi|nvme|usb|sound|serial|floppy)"):snapNames.ToArray(),Text=seed,Padding=new Thickness(6)};
    panel.Children.Add(pick);read=()=>pick.Text;
   }else{
    bool multi=k.Contains("每行")||k=="腳本內容";
    var box=new TextBox{Text=seed,Padding=new Thickness(6),AcceptsReturn=multi,MinHeight=multi?92:30,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    var line=new DockPanel();panel.Children.Add(line);
    if(k=="主機檔案"||k=="新 VMX 路徑"||k=="主機路徑"||k=="新虛擬機路徑"){
     var browse=new Button{Content=Lang.T("瀏覽…"),Padding=new Thickness(9,5,9,5)};DockPanel.SetDock(browse,Dock.Right);line.Children.Add(browse);
     browse.Click+=delegate{
      if(k=="主機路徑"||k=="新虛擬機路徑"){
       using(var f=new System.Windows.Forms.FolderBrowserDialog()){if(f.ShowDialog()==System.Windows.Forms.DialogResult.OK)box.Text=f.SelectedPath;}
      }else{
       FileDialog f=v=="CopyFileFromHostToGuest"?(FileDialog)new OpenFileDialog():new SaveFileDialog();
       f.Filter=v=="captureScreen"?"PNG (*.png)|*.png":v=="clone"?"VMware (*.vmx)|*.vmx":Lang.T("所有檔案|*.*");if(f.ShowDialog(d)==true)box.Text=f.FileName;
      }
     };
    }
    line.Children.Add(box);edits[k]=box;read=()=>box.Text;
   }
   fields.Add(()=>{
    string value=read();
    if(!(part.StartsWith("*")&&String.IsNullOrWhiteSpace(value))&&!Data.Valid(k,value)){error.Text=Lang.T("請檢查「")+title+Lang.T("」。");return false;}
    values[part]=value;return true;
   });
  }
  if(v=="setPortForwarding")PortExample(panel,edits);
  if(!Data.ReadOnly(v))panel.Children.Add(new TextBlock{Text=Lang.T("請核對操作對象。一般參數會出現在程序命令列，請勿在參數中輸入密碼。"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,4)});
  row.Children.Add(new Button{Content=Lang.T("取消"),IsCancel=true,Padding=new Thickness(12,6,12,6)});
  ActionButton(row,Lang.T("下一步"),()=>{if(fields.All(f=>f()))d.DialogResult=true;},true);
  return d;
 }
 void StartCommand(string verb){
  try{
   if(busy)return;
   var spec=catalog[verb];bool global=Data.Global(verb);
   if(!global&&current==null){Status(Lang.T("請先選取虛擬機。"));return;}
   var values=new Dictionary<string,string>();var args=new List<string>();
   bool guest=spec[0].StartsWith("客體");
   if(verb=="listSnapshots")args.Add("showTree");
   else if(verb=="listPortForwardings"&&Data.Valid("網路名稱",net.Text))args.Add(net.Text);
   else if(guest||spec.Length>3){
    if(Form(spec,values,false).ShowDialog()!=true)return;
    if(guest)account=values["客體登入帳戶"];
    foreach(string key in spec.Skip(3)){
     string value=values[key];if(String.IsNullOrWhiteSpace(value))continue;
     if(key.Contains("每行"))args.AddRange(value.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries));
     else args.Add(key.EndsWith("=")?key.Substring(1)+value:value);
    }
   }
   var a=new List<string>{"-T","ws"};
   if(guest){a.Add("-gu");a.Add(account);}
   a.Add(verb);if(!global)a.Add(current.FilePath);a.AddRange(args);
   string cmd=String.Join(" ",a.Select(Kit.Args));
   ShowRaw(Run,cmd,false);
   string subject=global?Environment.MachineName:current.Name+"\n"+current.FilePath;
   if(!Data.ReadOnly(verb)&&!Confirm(subject+"\n"+Lang.T(spec[2])+Lang.T(Lang.T("？"))+"\n"+Box("Raw").Text.Substring(0,Math.Min(420,Box("Raw").Text.Length))))return;
   bool temp=false;
   if(verb=="deleteVM"&&Ask(Lang.T("永久刪除"),subject+Lang.T("\n請輸入完整 VMX 路徑。所有虛擬磁碟也會刪除。"),false,ref temp,false)!=current.FilePath)return;
   var page=pages[PageId(spec[0])];
   Execute(async vm=>{
    if(verb=="deleteVM"||verb=="upgradevm")await Off(vm.FilePath);
    if(verb=="setPortForwarding"||verb=="deletePortForwarding"){
     var nets=Data.Parse("listHostNetworks",await InvokeTool(Run,"-T ws listHostNetworks",null));
     var selected=nets.FirstOrDefault(r=>r[0].Equals(args[0],StringComparison.OrdinalIgnoreCase)&&r[1].Equals("nat",StringComparison.OrdinalIgnoreCase));
     if(verb=="setPortForwarding"&&selected!=null&&!OnSubnet(args[3],selected[3],selected[4]))throw new IOException(PortText("這個 IP 不在所選 NAT 網段。請先確認虛擬機網卡與 IP。","The address is outside the selected NAT subnet. Check the VM adapter and IP.","此 IP 不在所选 NAT 网段。请先确认虚拟机网卡和 IP。"));
     if(selected==null)throw new IOException(Lang.T("請指定 VMware NAT 網路。"));
    }
    string pass=global?null:await Unlock(vm,false);
    string gp=guest?Ask(Lang.T("客體登入"),account+Lang.T(" 的客體密碼（不儲存）"),true,ref temp,false):null;
    if(guest&&String.IsNullOrEmpty(gp))throw new ArgumentException(Lang.T("客體密碼不可空白。"));
    if(verb=="deleteVM"||verb=="upgradevm")await Off(vm.FilePath);
    if(verb=="stop"||verb=="reset")await VerifyTools(vm,pass);
    string result=await InvokeTool(Run,cmd,pass,gp);
    if(verb=="pause")paused.Add(vm.FilePath);if(verb=="unpause")paused.Remove(vm.FilePath);
    Present(verb,args,result,page);
    Status(Lang.T(spec[2])+Lang.T(" 已完成。"));
   },global);
  }catch(OperationCanceledException){Status(Lang.T("已取消。"));}catch(Exception e){Status(e.Message);}
 }
}

