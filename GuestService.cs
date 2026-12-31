using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Security.Principal;
using System.Diagnostics;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text;
using System.Net.NetworkInformation;
using System.Management;
using Microsoft.Win32;
partial class Manager{
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool WritePrivateProfileString(string section,string key,string value,string path);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
 static extern int GetPrivateProfileString(string section,string key,string fallback,StringBuilder dest,int size,string path);
 static string Ini(string path,string section,string key){
  var b=new StringBuilder(512);GetPrivateProfileString(section,key,"",b,b.Capacity,path);return b.ToString();
 }
 static void SetIni(string path,string key,string value){
  if(!WritePrivateProfileString("admin",key,value,path)||Ini(path,"admin",key)!=value)throw new IOException(key);
 }
 static void GuestService(Window owner){
  try{
   string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"UltraVNC\ultravnc.ini");
   string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"uvnc\UltraVNC\winvnc.exe");
   var root=new StackPanel{Margin=new Thickness(22)};
   var d=new Window{Owner=owner,Title="UltraVNC Server",Content=root,Background=owner.Background,Foreground=owner.Foreground,FontFamily=owner.FontFamily,FontSize=15,Width=530,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   Note(root,Environment.MachineName+"  ·  "+ViewerVersion(exe),true);
   string registered=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\uvnc_service","ImagePath","") as string;
   if(!File.Exists(exe)||!File.Exists(file)||String.IsNullOrEmpty(registered)||!registered.StartsWith("\""+exe+"\"",StringComparison.OrdinalIgnoreCase)){
    Note(root,PortText("此電腦未偵測到標準 UltraVNC 服務。請先安裝或核對路徑。","Standard UltraVNC service not found. Check installation and path.","此电脑未检测到标准 UltraVNC 服务，请检查安装路径。"));d.ShowDialog();return;
   }
   var svc=new ServiceController("uvnc_service");
   Note(root,"uvnc_service   ·   "+svc.Status+"   ·   TCP "+Ini(file,"admin","PortNumber"));
   if(File.Exists(Run)||!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){
    Note(root,PortText("僅供查看。請在客體內以系統管理員身分開啟，避免變更 VMware 主機。","Read only. Run as administrator inside the guest, away from the VMware host.","仅供查看。请在客户机中以管理员身份运行，以免修改 VMware 主机。"));d.ShowDialog();return;
   }
   Note(root,PortText("監聽埠","Listening port","监听端口"));
   var port=new TextBox{Text=Ini(file,"admin","PortNumber"),Padding=new Thickness(6)};root.Children.Add(port);
   Note(root,PortText("只新增以下來源的允許規則（內網或 Tailscale IPv4）","Add a rule for this peer only (private or Tailscale IPv4)","仅添加下列来源的允许规则（内网或 Tailscale IPv4）"));
   var peer=new TextBox{Padding=new Thickness(6)};root.Children.Add(peer);
   var files=new CheckBox{Content=PortText("啟用檔案傳輸","Enable file transfer","启用文件传输"),Foreground=owner.Foreground,IsChecked=Ini(file,"admin","FileTransferEnabled")=="1",Margin=new Thickness(0,12,0,8)};root.Children.Add(files);
   var msg=Note(root,PortText("保留密碼及既有規則，先備份設定，再重新啟動 UltraVNC 服務。","Keeps passwords and existing rules. Backs up settings and restarts UltraVNC.","保留密码及现有规则，先备份配置，再重新启动 UltraVNC 服务。"));
   var bar=new WrapPanel();root.Children.Add(bar);
   var apply=ActionButton(bar,PortText("備份並修復服務","Back up and repair","备份并修复服务"),()=>{},true);
   bool active=false;
   d.Closing+=(s,e)=>{e.Cancel=active;};
   apply.Click+=async delegate{
    string ip=peer.Text.Trim(),number=port.Text.Trim();
    if(!Transfer.PrivatePeer(ip)||Transfer.Target(ip,number)==null||number!=int.Parse(number).ToString()){
     msg.Text=PortText("請檢查來源 IPv4 和埠號。","Check peer IPv4 and port.","请检查来源 IPv4 和端口。");return;
    }
    if(MessageBox.Show(d,Environment.MachineName+"   TCP "+number+" ← "+ip+"\n"+PortText("會中斷此機的 UltraVNC 連線，繼續嗎？","This disconnects local UltraVNC sessions. Continue?","会断开此机的 UltraVNC 连接，继续吗？"),"UltraVNC",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    active=true;root.IsEnabled=false;bool enable=files.IsChecked==true;
    try{
     msg.Text=await Task.Run(()=>RepairGuest(file,exe,ip,number,enable));
    }catch(Exception ex){msg.Text=ex.Message;}
    finally{active=false;root.IsEnabled=true;}
   };
   d.ShowDialog();svc.Dispose();
  }catch(Exception e){MessageBox.Show(owner,e.Message);}
 }
 static bool CheckVncRules(dynamic firewall,string name,string exe,string ip,string number,out bool broader){
  broader=false;bool found=false;
  foreach(dynamic rule in firewall.Rules){
   bool named=String.Equals((string)rule.Name,name,StringComparison.OrdinalIgnoreCase);
   int proto=rule.Protocol;
   bool inbound=rule.Enabled&&rule.Direction==1&&rule.Action==1;
   string file=rule.ApplicationName;
   bool program=String.Equals(Environment.ExpandEnvironmentVariables(file??""),exe,StringComparison.OrdinalIgnoreCase);
   string ports=proto==6?rule.LocalPorts:"*";
   bool peer=Transfer.OnlySource((string)rule.RemoteAddresses,ip);
   if(named){
    if(found||!inbound||!program||!peer||proto!=6||ports!=number||(rule.Profiles&7)!=7)
     throw new IOException(PortText("同名防火牆規則不符，請先檢查。","Conflicting firewall rule. Check it first.","同名防火墙规则不符，请先检查。"));
    found=true;
   }else if(inbound&&(proto==6||proto==256)&&!peer&&(program||String.IsNullOrEmpty(file)||file=="*")
     &&Transfer.IncludesPort(ports,int.Parse(number)))broader=true;
  }
  return found;
 }
 static bool VncOwnsPort(string exe,string number){
  using(var q=new ManagementObjectSearcher(@"root\StandardCimv2","SELECT OwningProcess FROM MSFT_NetTCPConnection WHERE State=2 AND LocalPort="+number))
  using(var results=q.Get()){
   bool found=false;
   foreach(ManagementObject row in results)using(row)
   using(var p=Process.GetProcessById(Convert.ToInt32(row["OwningProcess"]))){
    if(!String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))return false;
    found=true;
   }
   return found;
  }
 }
 static string RepairGuest(string file,string exe,string ip,string number,bool enable){
  if(!System.Text.RegularExpressions.Regex.IsMatch(Ini(file,"UltraVNC","passwd"),@"^[A-Fa-f0-9]{16,}$"))throw new IOException(PortText("請先設定 VNC 密碼","Set a VNC password first","请先设置 VNC 密码"));
  if(Ini(file,"admin","LoopbackOnly")=="1")throw new IOException("LoopbackOnly = 1");
  if(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x=>x.Port==int.Parse(number))&&
     (Ini(file,"admin","PortNumber")!=number||!VncOwnsPort(exe,number)))throw new IOException("TCP "+number+" in use");
  string copy=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UltraVNC-"+Guid.NewGuid().ToString("N")+".bak");
  File.Copy(file,copy);
  string name="vmrun UltraVNC "+ip+" TCP "+number;
  dynamic firewall=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2"));
  bool added=false,broader;
  bool exists=CheckVncRules((object)firewall,name,exe,ip,number,out broader);
  using(var service=new ServiceController("uvnc_service")){
   bool running=service.Status==ServiceControllerStatus.Running;
   TimeSpan wait=TimeSpan.FromSeconds(20);
   try{
    if(running){service.Stop();service.WaitForStatus(ServiceControllerStatus.Stopped,wait);}
    if(service.Status!=ServiceControllerStatus.Stopped)throw new IOException(service.Status.ToString());
    SetIni(file,"AuthRequired","1");SetIni(file,"FileTransferEnabled",enable?"1":"0");SetIni(file,"FTUserImpersonation","1");
    SetIni(file,"AutoPortSelect","0");SetIni(file,"SocketConnect","1");SetIni(file,"PortNumber",number);
    SetIni(file,"HTTPConnect","0");
    if(!exists){
     dynamic rule=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FWRule"));
     rule.Name=name;rule.Protocol=6;rule.LocalPorts=number;rule.RemoteAddresses=ip;rule.ApplicationName=exe;rule.Direction=1;rule.Action=1;rule.Enabled=true;
     firewall.Rules.Add(rule);added=true;
    }
    if(!CheckVncRules((object)firewall,name,exe,ip,number,out broader))throw new IOException("Firewall rule missing");
    service.Start();service.WaitForStatus(ServiceControllerStatus.Running,wait);
    for(int i=0;i<15;i++){
     if(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x=>x.Port==int.Parse(number))&&VncOwnsPort(exe,number)){
      bool banner=ProbeVnc("127.0.0.1::"+number).GetAwaiter().GetResult();
      return (broader?PortText("其他防火牆規則可能允許更多來源，已保留原規則。","Other firewall rules may allow additional peers and were left unchanged.","其他防火墙规则可能允许更多来源，已保留原规则。")+"\n":"")+
       (banner?PortText("本機 VNC 回應正常。","Local VNC responded.","本机 VNC 响应正常。"):PortText("已確認監聽程序，未驗證本機 VNC 回應。請從允許的來源測試。","Listener confirmed. Local VNC response unverified. Test from the allowed peer.","已确认监听程序，未验证本机 VNC 响应。请从允许的来源测试。"))+"\n"+
       PortText("備份位置 ","Backup: ","备份位置 ")+copy;
     }
     System.Threading.Thread.Sleep(400);
    }
    throw new IOException("TCP "+number);
   }catch(Exception ex){
    var failed=new StringBuilder();
    try{if(added)firewall.Rules.Remove(name);}catch(Exception e){failed.AppendLine(e.Message);}
    try{
     service.Refresh();
     if(service.Status==ServiceControllerStatus.StartPending)service.WaitForStatus(ServiceControllerStatus.Running,wait);
     if(service.Status==ServiceControllerStatus.Running)service.Stop();
     service.WaitForStatus(ServiceControllerStatus.Stopped,wait);
     File.Copy(copy,file,true);
     if(running){service.Start();service.WaitForStatus(ServiceControllerStatus.Running,wait);}
    }catch(Exception e){failed.AppendLine(e.Message);}
    string warning=failed.Length==0?"":PortText("部分設定未能回復。","Rollback incomplete.","部分设置未能恢复。")+"\n"+failed;
    throw new IOException(ex.Message+"\n"+warning+"\n"+copy,ex);
   }
  }
 }
}
