using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.Net.NetworkInformation;

partial class Manager{
 class Maintenance{
  public TextBox Log=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(10),MinHeight=115,MaxHeight=240};
  public ProgressBar Bar=new ProgressBar{Height=5,Margin=new Thickness(0,8,0,8),Maximum=100};
  public TextBlock Progress=new TextBlock{TextWrapping=TextWrapping.Wrap};
  public Button Open;
  string output;
  public string Output{get{return output;}set{output=value;if(Open!=null)Open.IsEnabled=!String.IsNullOrWhiteSpace(value);}}
  public void Write(string s){Log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"   "+s+Environment.NewLine);Log.ScrollToEnd();}
  public void Reset(){Log.Clear();Progress.Text="";Bar.Value=0;Output=null;}
 }
 Maintenance disks=new Maintenance(),quick=new Maintenance();
 ComboBox diskChoice=new ComboBox{MinWidth=200,MaxWidth=340},diskType=new ComboBox{MinWidth=150};
 TextBox diskSize=new TextBox{Width=100,Text="65536"};
 void ResetMaintenance(){
  disks.Reset();quick.Reset();diskChoice.Items.Clear();
  if(current==null)return;
  foreach(var k in Keys(@"^(nvme|sata|ide|scsi)\d+:\d+$")){
   string v=Cfg(k+".fileName");
   if(v.EndsWith(".vmdk",StringComparison.OrdinalIgnoreCase))diskChoice.Items.Add(v);
  }
  if(diskChoice.Items.Count>0)diskChoice.SelectedIndex=0;
 }
 void InitMaintenance(){
  diskType.ItemsSource=new[]{PortText("單檔動態","Single, sparse","单文件动态"),PortText("分割動態","Split, sparse","拆分动态"),PortText("單檔預配","Single, flat","单文件预分配"),PortText("分割預配","Split, flat","拆分预分配")};
  diskType.SelectedIndex=0;
  AddMaintenance(disks,false);AddMaintenance(quick,true);
 }
 void AddMaintenance(Maintenance m,bool one){
  var root=new DockPanel{Margin=new Thickness(5)};
  var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
  var tabs=Find<TabControl>("Pages");
  tabs.Items.Add(new TabItem{Header=one?PortText("一鍵工具","Utilities","一键工具"):PortText("磁碟管理","Disks","磁盘管理"),Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  top.Children.Add(new TextBlock{Text=one?PortText("一鍵維護","Quick maintenance","一键维护"):PortText("虛擬磁碟管理","Virtual disks","虚拟磁盘管理"),FontSize=20,FontWeight=FontWeights.Bold});
  top.Children.Add(new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,8),Text=PortText("磁碟操作只處理關機後的副本。備份會包含整個資料夾，並保留工作副本。","Disk jobs require a powered-off VM. A full folder copy is retained, including for archives.","磁盘操作只处理关机后的副本。备份包含整个目录，并保留工作副本。")});
  var bar=new WrapPanel();top.Children.Add(bar);
  Action<string,string,bool> job=(id,name,main)=>ActionButton(bar,name,()=>BeginDisk(m,id,name),main);
  if(one){
   ActionButton(bar,PortText("一鍵健檢","Health check","一键检查"),()=>InspectVM(m,false),true);
   ActionButton(bar,PortText("網路診斷","Network diagnosis","网络诊断"),()=>InspectVM(m,true));
   ActionButton(bar,PortText("客體上網測試","Guest HTTPS test","客户机联网测试"),()=>{if(current!=null)ProbeWithReport(s=>m.Write(s));else Status(PortText("請先選擇虛擬機","Select a VM first","请先选择虚拟机"));});
   bar=new WrapPanel{Margin=new Thickness(0,6,0,6)};top.Children.Add(bar);
   job("slim",PortText("一鍵瘦身","Optimize all","一键瘦身"),true);
   job("backup",PortText("一鍵備份","Back up","一键备份"),false);
   job("portable",PortText("一鍵搬家","Portable archive","一键迁移"),false);
   top.Children.Add(new TextBlock{TextWrapping=TextWrapping.Wrap,Text=PortText("瘦身會重組並壓縮動態磁碟。搬家使用高壓縮率 7z，外接 ISO 與主機設定需另行處理。","Optimize defragments and compacts sparse disks. Portable uses maximum 7z compression. External ISO files and host settings are separate.","瘦身会整理并压缩动态磁盘。迁移使用高压缩率 7z，外部 ISO 和主机设置需单独处理。")});
  }else{
   diskChoice.Margin=new Thickness(0,1,7,1);diskType.Margin=new Thickness(8,1,7,1);diskSize.Margin=new Thickness(0,1,7,1);
   bar.Children.Add(diskChoice);
   ActionButton(bar,PortText("空間分析","Analyze space","空间分析"),()=>InspectVM(m,false),true);
   job("check",PortText("檢查磁碟鏈","Check chain","检查磁盘链"),false);
   bar=new WrapPanel();top.Children.Add(bar);
   job("compact",PortText("壓縮磁碟","Compact","压缩磁盘"),true);
   job("defrag",PortText("重組","Defragment","整理碎片"),false);
   job("repair",PortText("嘗試修復","Attempt repair","尝试修复"),false);
   bar=new WrapPanel();top.Children.Add(bar);
   bar.Children.Add(new TextBlock{Text=PortText("新容量 ","New size ","新容量 ")+"(MiB)  ",VerticalAlignment=VerticalAlignment.Center});
   bar.Children.Add(diskSize);
   job("expand",PortText("擴充","Expand","扩容"),false);
   bar.Children.Add(diskType);
   job("convert",PortText("另存新格式","Convert copy","转换副本"),false);
  }
  var bottom=new WrapPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
  m.Open=ActionButton(bottom,PortText("開啟輸出資料夾","Open output","打开输出目录"),()=>{
   if(m.Output!=null&&Directory.Exists(m.Output))Process.Start("explorer.exe",Kit.Args(m.Output));
   else Status(PortText("尚無輸出","No output yet","暂无输出"));
  });
  m.Open.IsEnabled=false;
  var copy=ActionButton(bottom,PortText("複製報告","Copy report","复制报告"),()=>{try{if(m.Log.Text.Length>0)Clipboard.SetText(m.Log.Text);}catch(Exception ex){Status(ex.Message);}});
  var empty=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,IsHitTestVisible=false,Margin=new Thickness(14)};
  empty.Children.Add(new TextBlock{Text=PortText("操作報告","Operation report","操作报告"),FontSize=17,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center});
  empty.Children.Add(new TextBlock{Text=one?
    PortText("先按「一鍵健檢」，查看虛擬機狀態與磁碟用量。","Start with Health check to review VM status and storage.","先点“一键检查”，查看虚拟机状态与磁盘用量。"):
    PortText("按「空間分析」查看虛擬磁碟占用的空間。","Choose Analyze space to check virtual disk usage.","点“空间分析”查看虚拟磁盘占用的空间。"),
    Foreground=Tone("#526980","#B4C9E7"),FontSize=14,Margin=new Thickness(0,6,0,0),TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center});
  m.Bar.Background=Tone("#DFE8F3","#354960");m.Bar.BorderThickness=new Thickness(0);m.Bar.Foreground=Tone("#075EBC","#73E4C9");
  m.Log.BorderBrush=Tone("#D2DFEB","#354960");m.Log.Background=Tone("#F3F7FB","#101F38");
  var region=new Grid{MinHeight=115,MaxHeight=240};region.Children.Add(m.Log);region.Children.Add(empty);
  Action reflect=()=>{
   copy.IsEnabled=m.Log.Text.Length>0;
   empty.Visibility=copy.IsEnabled?Visibility.Collapsed:Visibility.Visible;
  };
  m.Log.TextChanged+=delegate{reflect();};reflect();
  top.Children.Add(m.Bar);top.Children.Add(m.Progress);root.Children.Add(region);
 }
 Action<long,long> DiskProgress(Maintenance m){
  var clock=new Stopwatch();
  long next=0;
  return (done,total)=>{
   if(!clock.IsRunning)clock.Start();
   long ms=clock.ElapsedMilliseconds;
   if(ms<next&&done<total)return;
   next=ms+250;
   window.Dispatcher.Invoke(new Action(()=>{
    m.Bar.IsIndeterminate=done>=total;
    m.Bar.Value=100d*done/total;
    string eta=ms<1000||done<1048576||done>=total?"":"   "+PortText("預估剩餘","ETA","预计剩余")+" "+
     TimeSpan.FromSeconds(Math.Ceiling((total-done)/(double)done*ms/1000)).ToString("c");
    m.Progress.Text=PortText("複製及驗證","Copy and verify","复制及验证")+"   "+DiskLab.Size(done)+" / "+DiskLab.Size(total)+eta;
   }));
  };
 }
 void BeginDisk(Maintenance m,string op,string name){
  if(current==null||busy){Status(PortText("請先選擇虛擬機","Select a VM first","请先选择虚拟机"));return;}
  string disk=diskChoice.SelectedItem as string;
  if(m==disks&&disk==null){Status(PortText("找不到磁碟","No disk selected","未选择磁盘"));return;}
  int type=diskType.SelectedIndex,mb;
  if(!int.TryParse(diskSize.Text,out mb)&&op=="expand"){Status("MiB ?");return;}
  string dir;
  using(var picker=new System.Windows.Forms.FolderBrowserDialog{Description=PortText("選擇其他本機資料夾存放副本","Select a separate local destination","选择其他本地目录保存副本")}){
   if(picker.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
   dir=picker.SelectedPath;
  }
  var details=op=="expand"?mb+" MiB":op=="convert"?diskType.Text+" → converted.vmdk":op=="repair"?"-R":op;
  if(!Confirm(name+"    "+details+"\n"+current.FilePath+"\n"+(m==disks?disk:"")+"\n→ "+dir+"\n\n"+PortText("完整複製此資料夾（含私人檔案）。不覆寫來源。請勿在複製時啟動虛擬機。確定繼續？","Copy the entire folder including private files? Keep the VM off while copying. Originals are preserved.","复制整个目录（含私人文件），不覆盖源文件。复制时请勿启动虚拟机。继续？")))return;
  Execute(async vm=>{
   m.Reset();m.Bar.IsIndeterminate=true;m.Write(name+"   "+vm.Name);
   using(var cancel=new CancellationTokenSource()){
   // VmPanel is disabled while busy, so the disk action must live on WaitBar.
   var bar=Find<DockPanel>("WaitBar");
   var stop=new Button{Content=PortText("取消磁碟作業","Cancel disk job","取消磁盘任务")};
   stop.Click+=delegate{stop.IsEnabled=false;cancel.Cancel();};
   DockPanel.SetDock(stop,Dock.Right);bar.Children.Insert(0,stop);
   Btn("CancelWait").Visibility=Visibility.Collapsed;
   try{
    string path=vm.FilePath;
    var update=DiskProgress(m);
    Action<string> log=msg=>window.Dispatcher.Invoke(new Action(()=>{
     m.Write(msg);
     if(msg.StartsWith("vmware-vdiskmanager ")){
      m.Progress.Text=PortText("正在處理磁碟副本","Processing copied disks","正在处理磁盘副本");
      ShowRaw(DiskLab.Tool,msg.Substring("vmware-vdiskmanager ".Length),true);
     }else if(msg.StartsWith("7z "))m.Progress.Text=PortText("正在封存及驗證","Archiving and verifying","正在压缩并验证");
    }));
    m.Output=await Task.Run(()=>DiskLab.Work(path,disk==null?"":Path.Combine(Path.GetDirectoryName(path),disk),dir,op,mb,type,
      ()=>Kit.Offline(path,Inventory(),false),log,cancel.Token,update));
    m.Bar.Value=100;m.Write("✓ "+Lang.T("已完成")+"   "+m.Output);Status(m.Output);
    if(op=="convert")m.Write(PortText("新磁碟為 converted.vmdk，未變更 VMX 指向。","Output: converted.vmdk. VMX unchanged.","新磁盘为 converted.vmdk，VMX 未改变。"));
    if(op=="expand")m.Write(PortText("請在客體內另行延伸分割區。","Extend the partition inside the guest separately.","请在客户机内另行扩展分区。"));
   }catch(OperationCanceledException){m.Write(Lang.T("已取消。"));throw;}
   catch(Exception e){m.Write("× "+e.Message);throw;}
   finally{
    bar.Children.Remove(stop);Btn("CancelWait").Visibility=Visibility.Visible;
    m.Bar.IsIndeterminate=false;
    if(m.Output==null)m.Bar.Value=0;
    m.Progress.Text=m.Output!=null?"":PortText("未完成。請勿使用 .partial 資料夾內的檔案。","Incomplete. Do not use files in .partial folders.","未完成。请勿使用 .partial 目录内的文件。");
   }
   }
  });
 }
 void InspectVM(Maintenance m,bool netOnly){
  if(current==null){Status(PortText("請先選擇虛擬機","Select a VM first","请先选择虚拟机"));return;}
  Execute(async vm=>{
   m.Reset();m.Write(vm.Name);m.Bar.IsIndeterminate=true;
   try{
    var state=VmState.Parse(await Task.Run(()=>Inventory()));
    if(state==null)throw new IOException(Lang.T("無法讀取 VMware 執行清單。"));
    bool active=state.Active(vm.FilePath);
    m.Write(active?Lang.T("執行中"):Lang.T("未執行"));
    if(!netOnly){
     var dir=Path.GetDirectoryName(vm.FilePath);
     try{
      long bytes=await Task.Run(()=>Directory.EnumerateFiles(dir,"*.vmdk").Sum(x=>new FileInfo(x).Length));
      m.Write("VMDK   "+DiskLab.Size(bytes));
      if(!active){
       var info=await Task.Run(()=>DiskLab.Scan(vm.FilePath));
       m.Write(PortText("資料夾","Folder","目录")+"   "+DiskLab.Size(info.Bytes));
       foreach(string p in info.Disks)m.Write(Path.GetFileName(p)+(info.Encrypted?"   🔒":"   "+info.Kind(p)+"   "+PortText("容量","Capacity","容量")+" "+DiskLab.Size(info.Capacity(p))));
      }else m.Write(PortText("執行中，略過離線檢查。","Offline checks skipped while running.","运行中，跳过离线检查。"));
     }catch(OperationCanceledException){throw;}catch(Exception e){m.Write("! "+e.Message);}
     if(m==disks)return;
    }
    var pw=await Unlock(vm,false);
    Func<string,string,Task> read=async (label,args)=>{
     try{m.Write(label+"\n"+(await InvokeTool(Run,"-T ws "+args,pw)).Trim());}
     catch(OperationCanceledException){throw;}catch(Exception e){m.Write(label+"  ! "+e.Message);}
    };
    if(!netOnly){
     await read(Lang.T("快照"),"listSnapshots "+Kit.Args(vm.FilePath));
     if(active)await read("VMware Tools","checkToolsState "+Kit.Args(vm.FilePath));
     else m.Write("VMware Tools   —");
    }
    try{
     await GetNetwork(vm,pw);
     foreach(var nic in adapters)m.Write(nic.Id+"   "+ModeName(nic.Mode)+"   "+(nic.Live?Lang.T("已連線"):Lang.T("未連線")));
     m.Write("IPv4    "+guestIp+"   "+gatewayLabel.Text+"   "+gatewayText.Text+"\nHTTPS    "+onlineText.Text);
    }catch(OperationCanceledException){throw;}catch(Exception e){m.Write("! "+e.Message);}
    if(netOnly){
     var listeners=IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
     var rules=Forward.List();
     m.Write("Windows PortProxy   "+rules.Length);
     foreach(var r in rules)m.Write(r.Source+" → "+r.Destination+"   "+(listeners.Any(l=>l.ToString()==r.Source)?"✓ TCP":"? TCP"));
     try{m.Write("VMnet8\n"+await InvokeTool(Run,"-T ws listPortForwardings vmnet8",null));}catch(OperationCanceledException){throw;}catch(Exception e){m.Write(e.Message);}
    }
   }catch(Exception e){m.Write("× "+e.Message);throw;}
   finally{m.Bar.IsIndeterminate=false;Status(vm.Name+"   "+m.Log.LineCount);}
  });
 }
}
