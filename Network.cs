using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
partial class Manager {
 readonly TabControl networkTabs=new TabControl{BorderThickness=new Thickness(0),Padding=new Thickness(0,8,0,0)};
 readonly ComboBox nicSelect=new ComboBox{MinWidth=126,VerticalAlignment=VerticalAlignment.Center};
 readonly ComboBox newMode=new ComboBox{MinWidth=140,VerticalAlignment=VerticalAlignment.Center};
 readonly TextBlock modeText=new TextBlock(),ipText=new TextBlock(),gatewayText=new TextBlock(),onlineText=new TextBlock(),netNote=new TextBlock(),gatewayLabel=new TextBlock();
 readonly string[] modeCodes={"nat","bridged","hostonly"};
 Nic[] adapters=new Nic[0];string guestIp="",natConfig="",testedGateway="",probeIp="",probeResult="";
 Button switchBtn;
 string ModeName(string mode){
  switch(mode){case "nat":return "NAT";case "hostonly":return Lang.T("僅主機");case "bridged":return Lang.T("橋接");case "custom":return Lang.T("自訂 VMnet");default:return mode;}
 }
 static TextBlock Note(string s){return new TextBlock{Text=s,TextWrapping=TextWrapping.Wrap,Foreground=Tone("#465D75","#B8CBE4"),Margin=new Thickness(0,5,0,6),FontSize=14};}
 void ResetNetwork(){
  adapters=new Nic[0];guestIp=testedGateway=probeIp=probeResult="";
  nicSelect.ItemsSource=null;modeText.Text=ipText.Text=gatewayText.Text=onlineText.Text="—";
  switchBtn.IsEnabled=false;
  netNote.Text=PortText("選擇虛擬機，再按「讀取網卡」。","Select a VM, then read its adapter.","选择虚拟机，再点击“读取网卡”。");
 }
 void BuildNetworkTabs(PanelView p){
  var host=Find<Grid>("Networks");host.Children.Remove(p.root);
  host.Children.Add(networkTabs);networkTabs.Background=window.Background;
  var page=new StackPanel();
  networkTabs.Items.Add(new TabItem{Header=PortText("虛擬機網卡","VM adapter","虚拟机网卡"),Content=new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  networkTabs.Items.Add(new TabItem{Header=PortText("VMware NAT 轉送","VMware NAT","VMware NAT 转发"),Content=p.root});
  networkTabs.Items.Add(new TabItem{Header="Windows PortProxy",Content=ProxyPage()});
  var row=new WrapPanel();page.Children.Add(row);row.Children.Add(nicSelect);nicSelect.Margin=new Thickness(0,0,8,0);
  ActionButton(row,PortText("讀取網卡","Read adapter","读取网卡"),()=>ReadAdapter(true),true);
  ActionButton(row,PortText("測試上網","Test internet","测试上网"),TestInternet);
  ActionButton(row,PortText("如何開放連接埠？","Port setup","如何开放端口？"),PortHelp);
  var metrics=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,7,0,7)};
  page.Children.Add(metrics);
  Action<TextBlock,TextBlock> cell=(label,value)=>{
   var panel=new StackPanel();label.FontSize=13;label.Margin=new Thickness(0,0,0,3);
   value.FontSize=17;value.FontWeight=FontWeights.SemiBold;value.TextWrapping=TextWrapping.Wrap;
   panel.Children.Add(label);panel.Children.Add(value);
   metrics.Children.Add(new Border{Child=panel,Background=Tone("#EFF4FC","#1C2C43"),Margin=new Thickness(0,0,5,5),Padding=new Thickness(13,8,10,9),CornerRadius=new CornerRadius(5)});
  };
  cell(Note(PortText("實際模式與連線","Current adapter","实际模式与连接")),modeText);
  cell(Note(PortText("虛擬機 IPv4  ·  VMware Tools","Guest IPv4  ·  VMware Tools","虚拟机 IPv4  ·  VMware Tools")),ipText);
  gatewayLabel.Foreground=Tone("#465D75","#B8CBE4");gatewayLabel.Text=PortText("閘道","Gateway","网关");cell(gatewayLabel,gatewayText);
  cell(Note(PortText("上網狀態  ·  HTTPS","Internet  ·  HTTPS","上网状态  ·  HTTPS")),onlineText);
  var change=new WrapPanel();page.Children.Add(change);
  change.Children.Add(new TextBlock{Text=PortText("切換到   ","Switch to   ","切换到   "),VerticalAlignment=VerticalAlignment.Center});
  newMode.ItemsSource=modeCodes.Select(ModeName).ToArray();newMode.Margin=new Thickness(0,0,8,0);change.Children.Add(newMode);
  switchBtn=ActionButton(change,PortText("套用網卡模式","Apply mode","应用网卡模式"),ChangeMode,true);
  netNote.TextWrapping=TextWrapping.Wrap;netNote.Margin=new Thickness(0,7,0,4);netNote.Foreground=gatewayLabel.Foreground;page.Children.Add(netNote);
  page.Children.Add(Note(PortText("切換時只有這張虛擬網卡會短暫斷線。上網測試需要虛擬機內的 Windows 帳號。","Only this VM adapter briefly disconnects. The internet test requires a Windows guest login.","切换时只有这张虚拟网卡会短暂断开。上网测试需要虚拟机内的 Windows 账号。")));
  nicSelect.SelectionChanged+=delegate{ShowAdapter();};
  newMode.SelectionChanged+=delegate{EnableSwitch();};
  networkTabs.SelectionChanged+=(s,e)=>{if(e.OriginalSource!=networkTabs)return;
   if(networkTabs.SelectedIndex==2)RefreshProxy();
   if(networkTabs.SelectedIndex==0&&networkTabs.IsVisible&&window.Opacity>0&&window.IsLoaded)ReadAdapter(false);
  };
  networkTabs.IsVisibleChanged+=delegate{
   if(networkTabs.IsVisible&&window.IsLoaded&&window.Opacity>0){
    if(networkTabs.SelectedIndex==0)window.Dispatcher.BeginInvoke(new Action(()=>ReadAdapter(false)));
    if(networkTabs.SelectedIndex==2)RefreshProxy();
   }
  };
  networkTabs.SelectedIndex=0;
 }
 Nic ActiveNic(){int i=nicSelect.SelectedIndex;return i<0||i>=adapters.Length?null:adapters[i];}
 void EnableSwitch(){var a=ActiveNic();switchBtn.IsEnabled=a!=null&&Nic.Standard(a.Mode)&&newMode.SelectedIndex>=0&&modeCodes[newMode.SelectedIndex]!=a.Mode;}
 void ShowAdapter(){
  var nic=ActiveNic();if(nic==null){switchBtn.IsEnabled=false;return;}
  modeText.Text=ModeName(nic.Mode)+(nic.Mode=="custom"?" "+nic.Network:"")+"  ·  "+(nic.Live?PortText("已連線","Connected","已连接"):Lang.T("未連線"));
  modeText.Foreground=nic.Live?Tone("#116E50","#60DEBA"):Tone("#925619","#FFD686");
  ipText.Text=guestIp==""?PortText("尚未取得","Unavailable","尚未获取"):guestIp;
  string gateway=nic.Mode=="nat"?Nic.Gateway(natConfig,guestIp):"";
  bool verified=testedGateway!=""&&probeIp==guestIp;
  gatewayLabel.Text=verified?PortText("Windows 預設閘道","Windows default gateway","Windows 默认网关"):gateway!=""?PortText("NAT 閘道  ·  VMware 設定","NAT gateway  ·  VMware settings","NAT 网关  ·  VMware 设置"):PortText("閘道","Gateway","网关");
  gatewayText.Text=verified?testedGateway:gateway!=""?gateway:PortText("請按「測試上網」","Run internet test","请点击“测试上网”");
  onlineText.Text=probeResult!=""&&probeIp==guestIp?probeResult:PortText("尚未測試","Not tested","尚未测试");
  newMode.SelectedIndex=Array.IndexOf(modeCodes,nic.Mode);
  netNote.Text=DateTime.Now.ToString("HH:mm:ss")+"   "+nic.Id+"   "+nic.Mac+(adapters.Length>1?PortText("  ·  IP 是虛擬機主要位址，不一定屬於這張網卡。","  ·  The primary IP may belong to another adapter.","  ·  IP 是虚拟机主要地址，不一定属于此网卡。"):"");
  EnableSwitch();
 }
 void ReadAdapter(bool manual){
  if(current==null||busy)return;
  if(!manual&&current.Encrypted&&!File.Exists(Kit.Key(current.FilePath))){netNote.Text=PortText("請按「讀取網卡」並輸入加密密碼。","Choose Read adapter to enter the encryption password.","请点击“读取网卡”并输入加密密码。");return;}
  Execute(async vm=>{
   ResetNetwork();
   string password=manual?await Unlock(vm,false):vm.Encrypted?Kit.Read(vm.FilePath):null;
   if(vm.Encrypted&&password==null)return;
   await GetNetwork(vm,password);
   Status(PortText("已讀取網卡。","Adapter refreshed.","已读取网卡。"));
  });
 }
 async Task<Nic[]> ReadNics(Machine vm,string pw){
  return Nic.Parse(await InvokeTool(Cli,Kit.Args(vm.FilePath)+" Ethernet query",pw));
 }
 async Task GetNetwork(Machine vm,string pw){
  string old=nicSelect.SelectedItem as string;
  var n=await ReadNics(vm,pw);
  guestIp="";natConfig="";
  if(Machine.Running(vm.FilePath,await Task.Run(()=>Inventory()))){
   try{guestIp=Nic.IP(await InvokeTool(Cli,Kit.Args(vm.FilePath)+" Guest query",pw));}catch(IOException){guestIp="";}
  }
  string f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"VMware\vmnetnat.conf");
  if(File.Exists(f))natConfig=File.ReadAllText(f);
  adapters=n;nicSelect.ItemsSource=n.Select(a=>a.Id).ToArray();
  if(n.Length==0){netNote.Text=PortText("找不到網卡。","No adapter found.","找不到网卡。");return;}
  nicSelect.SelectedIndex=Math.Max(0,Array.FindIndex(n,a=>a.Id==old));ShowAdapter();
 }
 async Task SwitchCore(Machine vm,Nic selected,string mode,string pw){
  string path=Kit.Args(vm.FilePath);
  Func<Task<Nic>> read=async ()=>{
   var found=(await ReadNics(vm,pw)).SingleOrDefault(a=>a.Id==selected.Id);
   if(found==null)throw new IOException("Adapter unavailable");
   return found;
  };
  Func<bool,Task> link=async connected=>{await InvokeTool(Run,"-T ws "+(connected?"connect":"disconnect")+"NamedDevice "+path+" "+selected.Id,pw);};
  Func<string,Task> change=async target=>{await InvokeTool(Cli,path+" Ethernet SetConnectionType "+selected.Id+" "+target,pw);};
  await Nic.Change(selected,mode,read,link,change);
 }
 void ChangeMode(){
  var nic=ActiveNic();if(nic==null||newMode.SelectedIndex<0||current==null)return;
  string mode=modeCodes[newMode.SelectedIndex];
  if(!Confirm(current.Name+"   "+nic.Id+"\n"+ModeName(nic.Mode)+"  →  "+ModeName(mode)+"\n\n"+PortText("這張網卡會短暫斷線，IP 可能改變。原有的連接埠轉送不會自動更新。確定切換？","The adapter may briefly disconnect and its IP may change. Forwarding rules will not follow the new IP. Continue?","此网卡会短暂断开，IP 可能改变。原有端口转发不会自动更新。确定切换？")))return;
  Execute(async vm=>{
   string pass=await Unlock(vm,false);
   string backup=Path.Combine(Folder,"adapter-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".vmx.bak");
   File.Copy(vm.FilePath,backup);
   switchBtn.IsEnabled=false;probeResult=testedGateway="";
   await SwitchCore(vm,nic,mode,pass);
   await Task.Delay(1600);
   await GetNetwork(vm,pass);
   Status(PortText("模式已切換，請等 DHCP 配發位址後重新讀取。","Mode changed. Refresh after DHCP assigns an address.","模式已切换，请等待 DHCP 分配地址后刷新。"));
  });
 }
}
