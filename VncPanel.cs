using System;
using System.IO;
using System.Net.Sockets;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using Microsoft.Win32;
partial class Manager {
 int probeGeneration;
 static string ProfileName(Machine vm){
  return Path.Combine(Folder,"direct-"+(vm==null?"default":Path.GetFileNameWithoutExtension(Kit.Key(vm.FilePath)))+".txt");
 }
 static string[] Profile(Machine vm){
  var path=ProfileName(vm);
  return File.Exists(path)?File.ReadAllLines(path):new string[0];
 }
 void VncLabel(string s){
  var t=Text("VncStatus");t.Text=s;t.ToolTip=s;
 }
 static string ViewerVersion(string path){
  try{return FileVersionInfo.GetVersionInfo(path).ProductVersion??"?";}catch{return PortText("找不到 Viewer","Viewer missing","找不到 Viewer");}
 }
 static Task<bool> ProbeVnc(string endpoint){
  return Task.Run(()=>{
   try{
    if(endpoint==null)return false;
    var addr=endpoint.Split(new[]{"::"},StringSplitOptions.None);
    using(var client=new TcpClient()){
     if(!client.ConnectAsync(addr[0],int.Parse(addr[1])).Wait(2300))return false;
     client.ReceiveTimeout=1500;
     using(var reader=new BinaryReader(client.GetStream()))return Transfer.Banner(Encoding.ASCII.GetString(reader.ReadBytes(12)));
    }
   }catch{return false;}
  });
 }
 void InitVncPanel(){
  Btn("DirectVnc").Content=PortText("VNC 連線中心","VNC connections","VNC 连接中心");
  Btn("DirectVnc").Click+=delegate{DirectViewer();};
  Btn("BootVnc").Content=PortText("開機主控台","Boot console","开机控制台");
  Btn("BootVnc").ToolTip=PortText("VMware · 不支援傳檔","VMware · no file transfer","VMware · 不支持传输文件");
  Btn("BootVnc").Click+=delegate{Execute(Connect);};
  Btn("Vnc").Click+=async delegate{
   try{
    if(current==null)return;
    string[] p=Profile(current);
    if(Transfer.ConsoleMode(p)){Execute(Connect);return;}
    string target=Transfer.Endpoint(p);
    if(target==null){DirectViewer();return;}
    int generation=probeGeneration;
    bool online=await ProbeVnc(target);
    if(generation!=probeGeneration||busy||!window.IsVisible)return;
    if(!online){Status(OfflineVnc());DirectViewer();return;}
    LaunchViewer(ViewerPath(),target);
   }catch(Exception e){Status(e.Message);}
  };
  Btn("Settings").Click+=delegate{DirectViewer();};
 }
 static string OfflineVnc(){return PortText("未收到 VNC 回應，請檢查位址、服務或防火牆。","No VNC response. Check the address, service and firewall.","未收到 VNC 响应，请检查地址、服务或防火墙。");}
 void LaunchViewer(string viewer,string target){
  Process.Start(new ProcessStartInfo(viewer,target){UseShellExecute=false});
  Status("UltraVNC Viewer "+ViewerVersion(viewer)+"  ·  "+target);
 }
 static string TransferState(string[] p){
  return p.Length>3&&p[3]=="verified"?PortText("傳檔已手動確認","Transfer confirmed by user","传输已手动确认"):PortText("傳檔未驗證","Transfer unverified","传输未验证");
 }
 async void CheckEndpoint(){
  int generation=++probeGeneration;var vm=current;
  try{
   var p=Profile(vm);var target=Transfer.Endpoint(p);
   bool console=Transfer.ConsoleMode(p);
   Btn("Vnc").Content=console?"↗ VMware":"↗ UltraVNC";
   Btn("Vnc").ToolTip=console?Btn("BootVnc").ToolTip:target??PortText("設定直連位址","Set direct address","设置直连地址");
   string prefix=(console?"VMware":"UltraVNC")+" · "+ViewerVersion(ViewerPath())+" · ";
   if(console){VncLabel(prefix+PortText("不支援傳檔","No transfer","不支持传输"));return;}
   if(target==null){VncLabel(prefix+PortText("尚未設定位址","Set address","未设置地址"));return;}
   VncLabel(prefix+target);
   if(!window.IsLoaded||window.Opacity==0)return;
   bool ok=await ProbeVnc(target);
   if(generation==probeGeneration&&current==vm)VncLabel(prefix+(ok?PortText("可連線","Reachable","可连接")+" · "+TransferState(p):OfflineVnc()));
  }catch(Exception ex){VncLabel(ex.Message);}
 }
 static TextBlock Note(Panel parent,string text,bool title=false){
  var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=title?17:14,FontWeight=title?FontWeights.SemiBold:FontWeights.Normal,
   Foreground=title?Tone("#173655","#E7F0FF"):Tone("#425973","#C0D0E6"),Margin=new Thickness(0,title?14:4,0,7)};
  parent.Children.Add(t);return t;
 }
 static void Shortcut(string viewer,string target,string name){
  var pick=new SaveFileDialog{FileName=name+" - UltraVNC.lnk",Filter="Windows (*.lnk)|*.lnk",InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),OverwritePrompt=true};
  if(pick.ShowDialog()!=true)return;
  if(!Transfer.Local(pick.FileName)||!pick.FileName.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid shortcut path");
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic link=shell.CreateShortcut(pick.FileName);link.TargetPath=viewer;link.Arguments=target;link.WorkingDirectory=Path.GetDirectoryName(viewer);link.Save();
 }
 void DirectViewer(bool test=false,string audit=null){
  try{
   var vm=current;var profile=ProfileName(vm);var lines=Profile(vm);
   var root=new StackPanel{Margin=new Thickness(22,4,22,16)};
   var dlg=new Window{Owner=test?null:window,Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},Title=PortText("VNC 連線中心","VNC connections","VNC 连接中心"),Width=600,MinWidth=420,MaxHeight=Math.Min(695,SystemParameters.WorkArea.Height-35),SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=window.Background,Foreground=window.Foreground,FontFamily=window.FontFamily,FontSize=15};
   string viewer=ViewerPath();
   Note(root,(vm==null?Environment.MachineName:vm.Name)+"   /   "+PortText("預設連線","Default connection","默认连接"),true);
   var modes=new WrapPanel{Orientation=Orientation.Horizontal};root.Children.Add(modes);
   bool console=vm!=null&&Transfer.ConsoleMode(lines);
   var ultra=new RadioButton{Content=PortText("UltraVNC · 桌面與傳檔","UltraVNC · desktop and files","UltraVNC · 桌面与传输"),IsChecked=!console,Foreground=window.Foreground,Margin=new Thickness(0,6,22,6)};
   var boot=new RadioButton{Content=PortText("VMware · 開機畫面","VMware · boot screen","VMware · 开机画面"),IsChecked=console,IsEnabled=vm!=null,Foreground=window.Foreground,Margin=new Thickness(0,6,0,6)};
   modes.Children.Add(ultra);modes.Children.Add(boot);
   Note(root,PortText("客體 Windows 的 UltraVNC Server","Guest UltraVNC Server","客户机 Windows 的 UltraVNC Server"),true);
   var row=new DockPanel();root.Children.Add(row);
   var host=new TextBox{Text=lines.Length>=2?lines[0]:"",Padding=new Thickness(6),ToolTip="IPv4"};
   var port=new TextBox{Text=lines.Length>=2?lines[1]:"5900",Width=84,Padding=new Thickness(6),Margin=new Thickness(8,0,8,0),ToolTip="TCP"};
   var check=new Button{Content=PortText("測試連線","Test","测试连接"),Padding=new Thickness(11,6,11,6)};
   DockPanel.SetDock(check,Dock.Right);row.Children.Add(check);DockPanel.SetDock(port,Dock.Right);row.Children.Add(port);row.Children.Add(host);
   var state=Note(root,PortText("輸入客體或 Tailscale IPv4 和埠號。","Enter the guest or Tailscale IPv4 and port.","输入客户机或 Tailscale IPv4 和端口。"));
   var transfer=new CheckBox{Content=PortText("我已在此位址驗證雙向傳檔","I verified transfers in both directions","我已在此地址验证双向传输"),IsChecked=lines.Length>3&&lines[3]=="verified",Foreground=window.Foreground};
   root.Children.Add(transfer);
   Func<string> endpoint=()=>Transfer.Target(host.Text.Trim(),port.Text.Trim());
   TextChangedEventHandler reset=delegate{transfer.IsChecked=false;state.Text=PortText("請重新測試","Retest this address","请重新测试");};
   host.TextChanged+=reset;port.TextChanged+=reset;
   Func<Task<bool>> probe=async ()=>{
    string target=endpoint();
    if(target==null){state.Text=PortText("請檢查 IPv4 和埠號（1–65535）","Check IPv4 and port (1–65535)","请检查 IPv4 和端口（1–65535）");return false;}
    state.Text=PortText("檢查中…","Checking…","检查中…");check.IsEnabled=false;
    bool ready=await ProbeVnc(target);check.IsEnabled=true;
    if(endpoint()!=target)return false;
    state.Text=ready?PortText("已收到 VNC 回應。傳檔需登入確認。","VNC responded. Sign in to verify transfer.","已收到 VNC 响应，传输需登录确认。"):OfflineVnc();
    return ready;
   };
   check.Click+=async delegate{await probe();};
   var info=Note(root,"",true);var location=Note(root,"");
   Action version=()=>{info.Text="UltraVNC Viewer   "+ViewerVersion(viewer);location.Text=viewer;};
   version();
   var controls=new WrapPanel();root.Children.Add(controls);
   ActionButton(controls,PortText("選擇 Viewer","Choose Viewer","选择 Viewer"),()=>{
    var pick=new OpenFileDialog{Filter="Viewer (*.exe)|*.exe"};
    if(pick.ShowDialog(dlg)==true&&Transfer.Local(pick.FileName)){viewer=pick.FileName;version();}
   });
   ActionButton(controls,PortText("建立直連捷徑","Direct shortcut","创建直连快捷方式"),()=>{
    try{if(!File.Exists(viewer)||endpoint()==null){state.Text=OfflineVnc();return;}Shortcut(viewer,endpoint(),vm==null?"VNC":Path.GetFileNameWithoutExtension(vm.FilePath));}catch(Exception e){state.Text=e.Message;}
   });
   ActionButton(controls,PortText("設定開機主控台","Configure console","设置开机控制台"),()=>{dlg.Close();Execute(Settings);}).IsEnabled=vm!=null;
   Note(root,PortText("客體服務與防火牆","Guest service and firewall","客户机服务和防火墙"),true);
   Note(root,PortText("在客體 Windows 開啟本工具，再檢查服務、啟用傳檔或限制來源。","Run this tool inside the guest to manage its service, transfers and allowed peer.","在客户机 Windows 中打开本工具，检查服务、启用传输或限制来源。"));
   var repair=new WrapPanel();root.Children.Add(repair);
   ActionButton(repair,PortText("檢查這台電腦","Inspect this computer","检查这台电脑"),()=>GuestService(dlg));
   root.Children.Add(new Separator{Margin=new Thickness(0,13,0,12)});
   var bar=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};root.Children.Add(bar);
   Func<bool> save=()=>{
    try{
     if(!File.Exists(viewer)){state.Text=PortText("請選擇 Viewer","Choose Viewer","请选择 Viewer");return false;}
     if(endpoint()==null&&host.Text.Trim()!=""){state.Text="IPv4 / TCP 1–65535";return false;}
     File.WriteAllText(viewerFile,viewer);
     File.WriteAllLines(profile,new[]{host.Text.Trim(),port.Text.Trim(),boot.IsChecked==true?"console":"ultra",transfer.IsChecked==true&&endpoint()!=null?"verified":""});
     return true;
    }catch(Exception ex){state.Text=ex.Message;return false;}
   };
   ActionButton(bar,Lang.T("取消"),()=>dlg.Close());
   ActionButton(bar,PortText("儲存","Save","保存"),()=>{if(save()){dlg.Close();CheckEndpoint();}});
   var go=new Button{Content=PortText("儲存並連線","Save and connect","保存并连接"),Background=new SolidColorBrush(Color.FromRgb(32,86,181)),Foreground=Brushes.White,Padding=new Thickness(12,7,12,7)};bar.Children.Add(go);
   go.Click+=async delegate{
    try{
     if(boot.IsChecked==true){if(save()){dlg.Close();CheckEndpoint();Execute(Connect);}return;}
     go.IsEnabled=false;
     if(await probe()&&dlg.IsVisible&&save()){LaunchViewer(viewer,endpoint());dlg.Close();CheckEndpoint();}
    }catch(Exception e){state.Text=e.Message;}finally{go.IsEnabled=true;}
   };
   if(test){
    root.Background=dlg.Background;root.Measure(new Size(546,Double.PositiveInfinity));root.Arrange(new Rect(0,0,546,root.DesiredSize.Height));
    if(audit!=null){
     root.UpdateLayout();
     var img=new System.Windows.Media.Imaging.RenderTargetBitmap(546,(int)Math.Ceiling(root.DesiredSize.Height),96,96,PixelFormats.Pbgra32);
     img.Render(root);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
     enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
     using(var output=File.Create(Path.Combine(audit,"Vnc.png")))enc.Save(output);
    }
    if(root.DesiredSize.Height<=0||bar.Children.Count!=3)throw new Exception("viewer controls");
   }else dlg.ShowDialog();
  }catch(Exception ex){if(test)throw;Status(ex.Message);}
 }
}