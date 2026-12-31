using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Threading.Tasks;
partial class Manager {
 void BuildExtra(){
  foreach(string item in new[]{"顯示卡","網路卡","磁碟","控制器"})
   ActionButton(Find<WrapPanel>("Extra"),Lang.T(item),()=>EditExtra(item));
  ActionButton(pages["Devices"].bar,Lang.T("調整解析度"),()=>EditExtra("解析度"));
  ActionButton(pages["Shared"].bar,Lang.T("讀取 VMX"),()=>{try{LoadConfig();}catch(Exception e){Status(e.Message);}});
 }
 void EditExtra(string mode){
  if(current==null||busy)return;
  if(mode!="解析度"&&!Btn("Apply").IsEnabled){Status(Lang.T("請先正常關機再修改硬體。"));return;}
  var body=new StackPanel{Margin=new Thickness(20)};
  var d=new Window{Background=window.Background,Foreground=window.Foreground,Owner=window,Title=Lang.T(mode)+"  ·  "+current.Name,Content=body,Width=480,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=window.FontFamily,FontSize=15};
  var ops=new List<string>();
  var original=new Dictionary<string,string>(config,StringComparer.OrdinalIgnoreCase);
  Func<string,string[],ComboBox> pick=(label,items)=>{
   body.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,8,0,4)});
   var box=new ComboBox{ItemsSource=items,SelectedIndex=0,Padding=new Thickness(6)};body.Children.Add(box);return box;
  };
  Func<string,string,TextBox> field=(label,value)=>{
   body.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,8,0,4)});
   var b=new TextBox{Text=value,Padding=new Thickness(6)};body.Children.Add(b);return b;
  };
  Func<bool> build;
  if(mode=="顯示卡"){
   var accel=new CheckBox{Content=Lang.T("啟用 3D 加速"),IsChecked=Cfg("mks.enable3d").Equals("true",StringComparison.OrdinalIgnoreCase)};body.Children.Add(accel);
   int kb;int.TryParse(Cfg("svga.graphicsMemoryKB"),out kb);
   var mem=field(Lang.T("顯示記憶體 (MB)，留白保留原值"),kb>0?(kb/1024).ToString():"");
   build=()=>{int n;if(mem.Text!=""){if(!int.TryParse(mem.Text,out n)||n<4||n>8192)return false;ops.Add("MKS SetGraphicsMemoryKB "+n*1024);}
    ops.Add("MKS SetAccel3d "+(accel.IsChecked==true?"true":"false"));return true;};
  }else if(mode=="解析度"){
   var width=field(Lang.T("寬度 (px)"),"1280");var height=field(Lang.T("高度 (px)"),"720");
   build=()=>{int x,y;if(!int.TryParse(width.Text,out x)||!int.TryParse(height.Text,out y)||x<640||y<480||x>8192||y>8192)return false;ops.Add("MKS SetGuestResolution "+x+" "+y);return true;};
  }else if(mode=="網路卡"){
   var card=pick(Lang.T("虛擬網路卡"),Keys(@"^ethernet\d+$"));
   string[] values={"bridged","nat","hostonly","custom"};
   var type=pick(Lang.T("連線模式"),new[]{Lang.T("橋接"),"NAT",Lang.T("僅主機"),Lang.T("自訂 VMnet")});
   var name=field(Lang.T("自訂網路名稱"),"VMnet8");
   var start=new CheckBox{Content=Lang.T("開機時連線"),Margin=new Thickness(0,8,0,0)};body.Children.Add(start);
   Action fill=()=>{
    string id=card.Text;if(card.SelectedItem!=null)id=card.SelectedItem.ToString();
    type.SelectedIndex=Array.IndexOf(values,Cfg(id+".connectionType","bridged").ToLowerInvariant());
    name.Text=Cfg(id+".vnet","VMnet8");start.IsChecked=!Cfg(id+".startConnected").Equals("false",StringComparison.OrdinalIgnoreCase);
   };card.SelectionChanged+=delegate{fill();};type.SelectionChanged+=delegate{name.IsEnabled=type.SelectedIndex==3;};fill();name.IsEnabled=type.SelectedIndex==3;
   build=()=>{
    if(card.SelectedIndex<0||type.SelectedIndex<0||type.SelectedIndex==3&&!Data.Valid("網路名稱",name.Text))return false;
    ops.Add("Ethernet SetConnectionType "+card.Text+" "+values[type.SelectedIndex]);
    if(type.SelectedIndex==3)ops.Add("ConfigParams SetEntry "+card.Text+".vnet "+name.Text);
    ops.Add("Ethernet SetStartConnected "+card.Text+" "+(start.IsChecked==true?"true":"false"));return true;
   };
  }else if(mode=="控制器"){
   var devices=Keys(@"^(sata|nvme)\d+$").Concat(new[]{"sata0","nvme0"}).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   var id=pick(Lang.T("SATA / NVMe 控制器"),devices);
   var toggle=pick(Lang.T("狀態"),new[]{Lang.T("啟用"),Lang.T("停用（只允許空控制器）")});
   build=()=>{
    if(toggle.SelectedIndex==1&&config.Keys.Any(k=>k.StartsWith(id.Text+":",StringComparison.OrdinalIgnoreCase)))return false;
    ops.Add((id.Text.StartsWith("sata",StringComparison.OrdinalIgnoreCase)?"Sata":"Nvme")+" SetPresent "+id.Text+" "+(toggle.SelectedIndex==0?"true":"false"));return true;};
  }else{
   var disks=Keys(@"^(nvme|sata|ide|scsi)\d+:\d+$").Where(k=>Cfg(k+".fileName").EndsWith(".vmdk",StringComparison.OrdinalIgnoreCase)).ToArray();
   var disk=pick(Lang.T("虛擬磁碟"),disks);
   var path=new TextBlock{TextWrapping=TextWrapping.Wrap};body.Children.Add(path);
   Action fill=()=>{path.Text=disks.Length==0?Lang.T("找不到已掛載的 VMDK。"):Cfg(disk.SelectedItem+".fileName");};
   disk.SelectionChanged+=delegate{fill();};fill();
   var option=pick(Lang.T("變更項目"),new[]{Lang.T("開機時連線"),Lang.T("開機時不連線"),Lang.T("設為唯讀"),Lang.T("允許寫入")});
   build=()=>{if(disk.SelectedIndex<0)return false;
    ops.Add("Disk "+(option.SelectedIndex<2?"SetStartConnected ":"SetReadOnly ")+disk.Text+(option.SelectedIndex%2==0?" true":" false"));return true;};
  }
  var hint=new TextBlock{Margin=new Thickness(0,12,0,8),TextWrapping=TextWrapping.Wrap,Text=mode=="解析度"?Lang.T("需客體執行中。"):Lang.T("只變更 VMX 設定。套用前會備份，不修改虛擬磁碟內容。")};body.Children.Add(hint);
  ActionButton(body,Lang.T("檢查設定"),()=>{ops.Clear();if(!build()){hint.Text=Lang.T("設定值無效、裝置不存在，或控制器仍有裝置。");return;}d.DialogResult=true;},true);
  if(d.ShowDialog()!=true||!Confirm(current.Name+Lang.T("\n確定套用以下設定？\n")+String.Join("\n",ops)))return;
  Execute(async vm=>{
   if(mode=="解析度"){await Call(Cli,Kit.Args(vm.FilePath)+" "+ops[0],vm.Encrypted);Status(Lang.T("已送出解析度變更。"));return;}
   string f=vm.FilePath;
   await Off(f);await Unlock(vm,false);await Off(f);
   var live=Data.Config(f);
   if(live.Count!=original.Count||original.Any(pair=>!live.ContainsKey(pair.Key)||live[pair.Key]!=pair.Value))
    throw new IOException(PortText("硬體設定已變更，請重新選取虛擬機再檢查。","Hardware changed. Reselect the VM and check again.","硬件设置已更改，请重新选择虚拟机再检查。"));
   string copy=f+".before-v2-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");
   File.Copy(f,copy);
   Exception failure=null;
   try{
    foreach(string op in ops){await Off(f);await Call(Cli,Kit.Args(f)+" "+op,vm.Encrypted);}
    LoadConfig();
   }catch(Exception ex){failure=ex;}
   if(failure!=null){
    await Off(f);File.Copy(copy,copy+".restore");File.Replace(copy+".restore",f,null);LoadConfig();
    throw new IOException(Lang.T("已還原 VMX。")+failure.Message);
   }
   Status(Lang.T("已套用，備份於 ")+copy);
  });
 }
}
