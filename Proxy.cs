using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Diagnostics;
using System.Security.Principal;
using System.Threading.Tasks;

partial class Manager{
 readonly Grid proxyBody=new Grid();
 readonly TextBlock proxyNote=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0)};
 ListView proxyTable;
 Forward[] rules=new Forward[0];
 Button editProxy,removeProxy;
 static string[] Interfaces(){
  return NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up).SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(u=>u.Address.ToString()).Where(Forward.Address).Distinct().OrderBy(x=>x).ToArray();
 }
 DockPanel ProxyPage(){
  var root=new DockPanel();var bar=new WrapPanel{Margin=new Thickness(0,0,0,6)};DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
  ActionButton(bar,Lang.T("重新整理"),RefreshProxy);
  ActionButton(bar,PortText("＋ 新增轉送","+ Add rule","＋ 添加转发"),()=>ProxyEditor("add"),true);
  editProxy=ActionButton(bar,PortText("修改目的地","Edit target","修改目标"),()=>ProxyEditor("set"));
  removeProxy=ActionButton(bar,PortText("刪除轉送","Delete rule","删除转发"),()=>ProxyEditor("delete"));removeProxy.Foreground=Tone("#9A2436","#FFB3B7");
  editProxy.IsEnabled=removeProxy.IsEnabled=false;
  proxyNote.Foreground=Tone("#465D75","#B8CBE4");DockPanel.SetDock(proxyNote,Dock.Bottom);root.Children.Add(proxyNote);
  root.Children.Add(proxyBody);return root;
 }
 void RefreshProxy(){
  try{
   var listeners=IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
   rules=Forward.List();
   proxyBody.Children.Clear();
   proxyTable=TableView(PortText("Host 入口:210|轉送目的地:210|監聽狀態:130","Host listener:210|Forward to:210|Listener status:140","Host 入口:210|转发目标:210|监听状态:130"),
    rules.Select(r=>new[]{r.Source,r.Destination,listeners.Any(l=>l.ToString()==r.Source)?PortText("監聽中","Listening","监听中"):PortText("未確認","Unverified","未确认")}));
   proxyBody.Children.Add(proxyTable);editProxy.IsEnabled=removeProxy.IsEnabled=false;
   proxyTable.SelectionChanged+=delegate{
    int i=proxyTable.SelectedIndex;
    var rule=i<0?null:rules[i];
    editProxy.IsEnabled=removeProxy.IsEnabled=rule!=null&&Forward.Valid(rule.From,rule.Port,rule.To,rule.Target);
   };
   proxyTable.MouseDoubleClick+=delegate{if(editProxy.IsEnabled)ProxyEditor("set");};
   proxyNote.Text=PortText("Windows 主機規則  ·  IPv4 TCP。監聽中不代表外網已連通。變更不會自動開啟防火牆。","Host IPv4 TCP rules. Listening does not confirm outside access. Firewall rules stay unchanged.","Windows 主机规则  ·  IPv4 TCP。监听中不代表外网已连通。不会自动开放防火墙。");
  }catch(Exception e){proxyNote.Text=e.Message;}
 }
 void ProxyEditor(string verb){
  try{
   int index=proxyTable==null?-1:proxyTable.SelectedIndex;
   var old=verb=="add"||index<0?null:rules[index];
   if(verb!="add"&&old==null)return;
   var rule=old;
   if(verb!="delete"){
    var box=new StackPanel{Margin=new Thickness(22)};
    var dlg=new Window{Owner=window,Title="Windows PortProxy  ·  IPv4 TCP",Width=495,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=window.FontFamily,FontSize=15,Background=window.Background,Foreground=window.Foreground,Content=box};
    box.Children.Add(Note(PortText("① 外部電腦連到哪個 Host 位址？","1. Host address clients connect to","① 外部电脑连接哪个 Host 地址？")));
    var addresses=Interfaces();
    var address=new ComboBox{ItemsSource=old==null?addresses:new[]{old.From},IsEnabled=old==null,SelectedIndex=old==null?-1:0,MinHeight=32};box.Children.Add(address);
    Func<string,string,TextBox> field=(label,value)=>{box.Children.Add(Note(label));var text=new TextBox{Text=value,Padding=new Thickness(7)};box.Children.Add(text);return text;};
    var port=field(PortText("Host 連接埠","Host port","Host 端口"),old==null?"":old.Port);port.IsEnabled=old==null;
    var dest=field(PortText("② 目的地 IPv4 位址","2. Destination IPv4","② 目标 IPv4 地址"),old==null?guestIp:old.To);
    var target=field(PortText("服務連接埠","Service port","服务端口"),old==null?"":old.Target);
    var line=new TextBlock{Margin=new Thickness(0,12,0,9),FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap};box.Children.Add(line);
    Action redraw=()=>line.Text=address.SelectedItem+":"+port.Text+"   →   "+dest.Text+":"+target.Text;
    address.SelectionChanged+=delegate{redraw();};foreach(var t in new[]{port,dest,target})t.TextChanged+=delegate{redraw();};redraw();
    box.Children.Add(Note(PortText("請選定單一 IP。使用公網位址可能讓網際網路上的其他人連入。","Bind one IP. A public address may expose the service to the internet.","请选择单个 IP。使用公网地址可能允许其他互联网用户连接。")));
    var bar=new WrapPanel();box.Children.Add(bar);
    ActionButton(bar,Lang.T("取消"),()=>dlg.DialogResult=false);
    ActionButton(bar,Lang.T("下一步"),()=>{
     var r=new Forward{From=address.SelectedItem as string,Port=port.Text.Trim(),To=dest.Text.Trim(),Target=target.Text.Trim()};
     if(!Forward.Valid(r.From,r.Port,r.To,r.Target)||r.Port==r.Target&&addresses.Contains(r.To)){line.Text=PortText("請檢查 IP、連接埠與轉送迴圈。","Check both IPs, ports and forwarding loops.","请检查 IP、端口和转发循环。");return;}
     rule=r;dlg.DialogResult=true;
    },true);
    if(dlg.ShowDialog()!=true)return;
   }
   string command=rule.Args(verb);
   string exe=Path.Combine(Environment.SystemDirectory,"netsh.exe");
   ShowRaw(exe,command,false);
   string title=verb=="delete"?PortText("刪除這條轉送？","Delete this rule?","删除这条转发？"):PortText("套用這條轉送？","Apply this rule?","应用这条转发？");
   if(!Confirm(title+"\n\n"+rule.Source+"  →  "+(verb=="set"?old.Destination+"  →  ":"")+rule.Destination+"\n\n"+command))return;
   Execute(async vm=>{
    BackupRules();
    bool admin=new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
    ShowRaw(exe,command,true);
    await Task.Run(()=>ApplyProxy(verb,rule,old,admin));
    RefreshProxy();Status(Lang.T("已套用"));
   },true);
  }catch(Exception e){Status(e.Message);}
 }
 static void BackupRules(){
  var dir=Path.Combine(Folder,"PortProxy");Directory.CreateDirectory(dir);
  File.WriteAllLines(Path.Combine(dir,DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".txt"),Forward.List().Select(r=>r.Source+" -> "+r.Destination));
 }
 static void ApplyProxy(string verb,Forward rule,Forward old,bool elevated){
  string args=rule.Args(verb);var existing=Forward.List().FirstOrDefault(r=>r.Source==rule.Source);
  if(verb=="add"){
   int port=int.Parse(rule.Port);
   if(existing!=null||!Interfaces().Contains(rule.From)||IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(l=>l.Port==port&&(l.Address.ToString()==rule.From||l.Address.Equals(IPAddress.Any)||l.Address.Equals(IPAddress.IPv6Any))))
    throw new IOException(PortText("位址無效或連接埠已在使用。","Address unavailable or port in use.","地址不可用或端口已占用。"));
  }else if(old==null||existing==null||existing.Destination!=old.Destination||existing.Source!=old.Source)throw new IOException(PortText("規則已變更，請重新整理。","Rule changed. Refresh first.","规则已更改，请刷新。"));
  var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"netsh.exe"),args){UseShellExecute=!elevated,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
  if(!elevated)info.Verb="runas";
  using(var proc=Process.Start(info)){proc.WaitForExit();if(proc.ExitCode!=0)throw new IOException("netsh exit "+proc.ExitCode);}
  var after=Forward.List().FirstOrDefault(r=>r.Source==rule.Source);
  if(verb=="delete"?after!=null:after==null||after.Destination!=rule.Destination)throw new IOException(PortText("無法確認結果，請重新整理。","Could not verify change. Refresh rules.","无法确认结果，请刷新。"));
 }
}
