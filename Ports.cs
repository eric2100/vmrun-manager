using System;
using System.Net;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;
partial class Manager{
 static string PortText(string tw,string en,string cn){return Lang.Index==0?tw:Lang.Index==1?en:cn;}
 static bool OnSubnet(string ip,string network,string mask){
  IPAddress a,b,m;
  if(!IPAddress.TryParse(ip,out a)||!IPAddress.TryParse(network,out b)||!IPAddress.TryParse(mask,out m))return false;
  var x=a.GetAddressBytes();var y=b.GetAddressBytes();var z=m.GetAddressBytes();
  if(x.Length!=4||y.Length!=4||z.Length!=4)return false;
  bool allZero=true,allOnes=true;
  for(int i=0;i<4;i++){
   if((x[i]&z[i])!=(y[i]&z[i]))return false;
   allZero&=(x[i]&~z[i])==0;allOnes&=(x[i]|z[i])==255;
  }
  return !allZero&&!allOnes;
 }
 static string PortLabel(string verb,string k,string fallback){
  if(!verb.Contains("PortForwarding"))return fallback;
  if(k=="主機埠")return PortText("① 連到 Host 的連接埠","1. Incoming port on Host","① 连接到 Host 的端口");
  if(k=="客體 IP")return PortText("② 虛擬機的 IPv4 位址（在虛擬機內執行 ipconfig）","2. VM IPv4 address (run ipconfig inside the VM)","② 虚拟机的 IPv4 地址（在虚拟机内执行 ipconfig）");
  if(k=="客體埠")return PortText("③ 虛擬機內服務使用的連接埠","3. Service port inside the VM","③ 虚拟机内服务使用的端口");
  return fallback;
 }
 void PortExample(StackPanel panel,Dictionary<string,TextBox> boxes){
  var line=new TextBlock{FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,5)};
  panel.Children.Add(line);
  Action draw=()=>{
   Func<string,string> val=k=>boxes[k].Text.Length==0?"…":boxes[k].Text;
   line.Text="Host:"+val("主機埠")+"   →   "+val("客體 IP")+":"+val("客體埠");
  };
  foreach(var box in boxes.Values)box.TextChanged+=delegate{draw();};
  draw();
  panel.Children.Add(new TextBlock{TextWrapping=TextWrapping.Wrap,Text=PortText("範例：Host:18080 → 192.168.56.50:8080。請換成實際 IP 和服務埠。橋接網卡不適用。","Example: Host:18080 → 192.168.56.50:8080. Use your actual NAT guest address and port. Not for bridged adapters.","示例：Host:18080 → 192.168.56.50:8080。请换成实际 IP 和服务端口。桥接网卡不适用。")});
 }
 void PortHelp(){
  if(current==null){Status(Lang.T("請先選取虛擬機。"));return;}
  Execute(async vm=>{
   var result=await InvokeTool(Cli,Kit.Args(vm.FilePath)+" Ethernet query",await Unlock(vm,false));
   var types=Regex.Matches(result,@"(?im)^\s*connectionType:\s*['""]?(\w+)").Cast<Match>().Select(m=>m.Groups[1].Value.ToLowerInvariant()).ToArray();
   string info=vm.Name+"   ·   "+(types.Length==0?Lang.T("未知"):String.Join(", ",types.Select(t=>t=="bridged"?Lang.T("橋接"):t=="hostonly"?Lang.T("僅主機"):t)))+"\n\n";
   info+=PortText(
   "橋接：先確認虛擬機連得到所在網段的閘道。同一網路的電腦可直接連「虛擬機 IP:服務埠」，不用設定 VMnet8。\n\nNAT：在虛擬機執行 ipconfig，找出與 NAT 網路同網段的 IPv4 位址。選取 NAT 網路，按「新增或修改規則」。例如 Host:18080 → 192.168.56.50:8080。請替換為實際位址與連接埠。\n\n僅主機：預設只供主機和同一虛擬網路使用。\n\n請確認服務正在執行、防火牆只允許需要的來源，並避開已占用的連接埠。VNC 主控台連得上，不代表虛擬機內的網路正常。",
   "Bridged: Check that the VM can reach its gateway. On the same LAN, connect directly to the VM IP and service port. No VMnet8 forwarding is needed.\n\nNAT: Run ipconfig in the VM and find the IPv4 address on the NAT subnet. Select that network and choose Add or edit rule. Example: Host:18080 → 192.168.56.50:8080. Replace the address and ports with your own.\n\nHost-only: Access is local to the host and virtual network by default.\n\nCheck the service, restrict firewall access to trusted sources and avoid occupied ports. VNC console access does not verify guest networking.",
   "桥接：先确认虚拟机能连接所在网段的网关。同一网络的电脑可以直接连接“虚拟机 IP:服务端口”，不需要设置 VMnet8。\n\nNAT：在虚拟机运行 ipconfig，找到与 NAT 网络同一网段的 IPv4 地址。选择 NAT 网络，点击“添加或修改规则”。示例 Host:18080 → 192.168.56.50:8080。请替换为实际地址和端口。\n\n仅主机：默认仅供主机和同一虚拟网络使用。\n\n请确认服务正在运行，防火墙只允许必要的来源，并避开已占用的端口。能连接 VNC 控制台并不代表虚拟机内的网络正常。");
   Detail(PortText("如何開放連接埠？","Port setup","如何开放端口？"),info);Status(Lang.T("已完成"));
  });
 }
}
