using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
partial class Manager {
 readonly DispatcherTimer ticker=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
 readonly Stopwatch elapsed=new Stopwatch(),phase=new Stopwatch();
 CancellationTokenSource pending;
 int seconds,originalIndex;
 string step;
 bool restoring;
 string warning {get{return PortText("已送出的要求仍可能生效，請先核對狀態。","Submitted requests may still take effect. Check state before retrying.","已发送的请求仍可能生效，请先核对状态。");}}
 void TestWaiting(){
  SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(window.Dispatcher));
  if(paths.Count==0)list.SelectedIndex=-1;else list.SelectedIndex=0;
  var frame=new DispatcherFrame();
  var watchdog=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};
  watchdog.Tick+=delegate{frame.Continue=false;};watchdog.Start();
  bool clicked=false;
  string launched=null;
  openOther=path=>launched=path;
  Execute(async vm=>{
   using(var src=new CancellationTokenSource()){
    pending=src;seconds=90;phase.Restart();RefreshWait();
    try{
     await Task.Delay(150);
     if(!list.IsEnabled||Find<DockPanel>("VmPanel").IsEnabled||!Btn("CancelWait").IsEnabled) return;
     if(paths.Count>1){
      var before=current;
      list.SelectedIndex=1;
      if(launched!=paths[1]||current!=before||list.SelectedIndex!=0)return;
     }
     Btn("CancelWait").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     clicked=src.IsCancellationRequested;
     src.Token.ThrowIfCancellationRequested();
    }finally{pending=null;ScheduleExit(frame);}
   }
  },current==null);
  Dispatcher.PushFrame(frame);watchdog.Stop();
  if(!clicked||busy||!Find<DockPanel>("VmPanel").IsEnabled||ticker.IsEnabled)throw new Exception("wait UI did not recover "+clicked+" busy "+busy+" tick "+ticker.IsEnabled+" list "+list.IsEnabled+" cancel "+Btn("CancelWait").IsEnabled);
  if(current!=null)using(WaitGuard.Lease(Folder,current.FilePath)){}
 }
 void ScheduleExit(DispatcherFrame frame){
  window.Dispatcher.InvokeAsync(new Action(()=>frame.Continue=false),DispatcherPriority.ApplicationIdle);
 }
 Action<string> openOther=path=>Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--vm "+Kit.Args(path)){UseShellExecute=false});
 void InitWait(){
  Btn("CancelWait").Content=PortText("取消等待","Cancel wait","取消等待");
  Btn("CancelWait").ToolTip=warning;
  Btn("CancelWait").Click+=delegate{if(pending!=null){pending.Cancel();Btn("CancelWait").IsEnabled=false;}};
  ticker.Tick+=delegate{RefreshWait();};
  InitAutoFrame();
 }
 readonly Stopwatch frameClock=Stopwatch.StartNew();
 readonly DispatcherTimer frameTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
 int frameInterval=5;
 bool autoFrame=true,frameActive,manualFrame;
 void InitAutoFrame(){
  var box=Find<CheckBox>("AutoFrame");var field=Find<TextBox>("FrameSeconds");
  var prefs=Path.Combine(Folder,"preview.txt");
  try{
   if(File.Exists(prefs)){
    var lines=File.ReadAllLines(prefs);
    if(lines.Length==2){autoFrame=lines[0]!="0";frameInterval=FrameGate.Seconds(lines[1]);}
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  box.Content=PortText("自動更新畫面","Auto-refresh","自动刷新画面");
  box.Foreground=window.Foreground;
  Text("FrameUnit").Text=PortText("秒","seconds","秒");
  Text("FrameHint").Text=PortText("切換虛擬機時更新一次","Refresh once on VM switch","切换虚拟机时刷新一次");
  box.IsChecked=autoFrame;field.Text=frameInterval.ToString();field.IsEnabled=autoFrame;
  Action save=()=>{
   autoFrame=box.IsChecked==true;field.IsEnabled=autoFrame;
   int parsed;
   if(!int.TryParse(field.Text,out parsed)||parsed<1||parsed>300)Status(PortText("請輸入 1 到 300 秒","Enter 1 to 300 seconds","请输入 1 到 300 秒"));
   else frameInterval=parsed;
   field.Text=frameInterval.ToString();
   frames.Schedule(frameClock.ElapsedMilliseconds,frameInterval);
   try{File.WriteAllLines(prefs,new[]{autoFrame?"1":"0",field.Text});}catch(Exception ex){Status(ex.Message);}
  };
  box.Click+=delegate{save();};
  field.LostKeyboardFocus+=delegate{save();};
  field.KeyDown+=(sender,e)=>{if(e.Key==System.Windows.Input.Key.Enter){save();e.Handled=true;}};
  frameTimer.Tick+=delegate{RefreshFrame();};
  window.Loaded+=delegate{frameTimer.Start();if(!TestMode&&!watcher.Installed)Task.Run((Action)WatchGui);};
  window.Closed+=delegate{lock(traceLock){traceClosed=true;if(guiTrace!=null)guiTrace.Dispose();}};
  window.Closed+=delegate{frameTimer.Stop();frameGeneration++;};
 }
 void PickMachine(){
  if(!busy){SelectVm();return;}
  if(restoring)return;
  int i=list.SelectedIndex;
  restoring=true;
  try{
   list.SelectedIndex=originalIndex;
   if(i>=0&&i!=originalIndex)openOther(paths[i]);
  }catch(Exception e){Status(e.Message);}finally{restoring=false;}
 }
 void SetWorking(bool value){
  busy=value;frameGeneration++;frames.Schedule(frameClock.ElapsedMilliseconds,frameInterval);
  if(!busy&&Text("PreviewTime").Text.Contains(" · "))Text("PreviewTime").Text=Text("PreviewTime").Text.Split('·')[1].Trim();
  Find<DockPanel>("VmPanel").IsEnabled=!busy;
  foreach(var id in new[]{"Add","Remove","SearchAll","Discover"})Btn(id).IsEnabled=!busy;
  Find<DockPanel>("WaitBar").Visibility=busy?Visibility.Visible:Visibility.Collapsed;
  if(busy){
   originalIndex=list.SelectedIndex;elapsed.Restart();ticker.Start();RefreshWait();
  }else{ticker.Stop();elapsed.Stop();}
 }
 void TestFrames(Application app,string path){
  initialPath=paths.Find(p=>String.Equals(p,path,StringComparison.OrdinalIgnoreCase));
  if(initialPath==null)throw new IOException("VM unavailable");
  window.ShowInTaskbar=false;window.ShowActivated=false;window.Opacity=0;
  window.ContentRendered+=async delegate{
   int code=1;
   try{
    if(current==null||current.FilePath!=initialPath)throw new Exception("VM mismatch");
    var panel=Find<Image>("Screen");
    frameActive=true;autoFrame=true;frameInterval=5;frames.Select();
    await Task.Delay(4100);
    var first=panel.Source;string stamp=Text("PreviewTime").Text;
    await Task.Delay(5700);
    string next=Text("PreviewTime").Text;
    if(first==null||panel.Source==null||first==panel.Source||stamp==next)throw new Exception("Preview refresh failed: "+stamp+" / "+next);
    Console.WriteLine(stamp+" / "+next);
    if(!current.Encrypted){
     if(!await ToolsResponding(current,null))throw new IOException("Tools did not respond");
     Console.WriteLine("Tools preflight passed");
    }
    code=0;
   }catch(Exception e){Console.Error.WriteLine(e.Message);}
   finally{SetWorking(false);app.Shutdown(code);}
  };
  Environment.ExitCode=app.Run(window);
 }
 readonly object traceLock=new object();
 bool traceClosed;
 System.Management.ManagementEventWatcher guiTrace;
 static void TraceGui(string message){
  try{File.AppendAllText(Path.Combine(Folder,"gui-source.log"),DateTime.Now.ToString("o")+" "+message+Environment.NewLine);}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void WatchGui(){
  try{
   var watcher=new System.Management.ManagementEventWatcher("SELECT * FROM Win32_ProcessStartTrace WHERE ProcessName='vmware.exe'");
   watcher.EventArrived+=(sender,e)=>{
    try{
     int pid=Convert.ToInt32(e.NewEvent["ParentProcessID"]);
     string name="unknown";
     try{using(var p=Process.GetProcessById(pid)){
      if(p.StartTime.ToFileTime()<=Convert.ToInt64(e.NewEvent["TIME_CREATED"]))name=p.ProcessName;
     }}catch(Exception){}
     TraceGui("vmware.exe parent="+name+" pid="+pid);
    }catch(Exception){TraceGui("source unavailable");}
   };
   watcher.Start();
   lock(traceLock){if(traceClosed)watcher.Dispose();else guiTrace=watcher;}
   TraceGui("watching gui="+PreviewSafety.Gui);
  }catch(Exception ex){TraceGui("watch unavailable "+ex.GetType().Name);}
 }
 readonly FrameGate frames=new FrameGate();
 string failedPreview;
 void PreviewNotice(Machine vm,bool failure){
  if(failure?(failedPreview==vm.FilePath):(failedPreview!=vm.FilePath))return;
  failedPreview=failure?vm.FilePath:null;
  try{watcher.Alert(failure?"preview":"recovery",Environment.MachineName+" · "+vm.Name+" · "+(failure?"自動預覽失敗":"自動預覽已恢復")+" "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));}catch(Exception){}
 }
 int frameGeneration;
 async void RefreshFrame(){
  Machine vm=current;
  int id=frameGeneration;
  if(installing||vm!=null&&vm.Encrypted&&busy)return;
  if(!frames.Begin(frameClock.ElapsedMilliseconds,frameActive&&!manualFrame&&vm!=null&&window.IsVisible&&window.WindowState!=WindowState.Minimized&&Find<System.Windows.Controls.TabControl>("Pages").SelectedIndex==0&&step!="vmcli.exe",autoFrame,frameInterval))return;
  try{
   var image=await Task.Run(()=>ReadFrame(vm));
   if(id!=frameGeneration||vm!=current||!frameActive)return;
   Find<Image>("Screen").Source=image;
   if(autoFrame&&!TestMode)PreviewNotice(vm,false);
   Find<StackPanel>("Empty").Visibility=Visibility.Collapsed;
   Text("PreviewTime").Text=DateTime.Now.ToString("HH:mm:ss");
  }catch(Exception ex){
   if(id==frameGeneration&&current==vm){
    if(autoFrame&&!TestMode)PreviewNotice(vm,true);
    string why=ex is TimeoutException?PortText("擷取逾時","Timed out","截取超时"):
     ex is System.Security.Authentication.AuthenticationException?PortText("未儲存密碼","No saved password","未保存密码"):
     ex is System.ComponentModel.Win32Exception?PortText("無法啟動 vmcli","Cannot start vmcli","无法启动 vmcli"):
     PortText("擷取失敗","Capture failed","截取失败");
    Text("PreviewTime").Text=why+(autoFrame?PortText("，將重試"," • retrying","，将重试"):"");
    frames.Schedule(frameClock.ElapsedMilliseconds,frameInterval);
   }
  }finally{frames.End();}
 }
 static System.Windows.Media.Imaging.BitmapImage ReadFrame(Machine vm){
  string path=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".png");
  try{
   var info=new ProcessStartInfo(Cli,Machine.Quote(vm.FilePath)+" MKS captureScreenshot "+Machine.Quote(path)){
    UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Machine.Root,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
   if(vm.Encrypted){
    string password=FrameGate.Saved(vm.Encrypted,vm.FilePath,Kit.Read);
    if(String.IsNullOrEmpty(password))throw new System.Security.Authentication.AuthenticationException();
    string ignored;
    if(VmConsole.Run(info,password,null,new WaitGuard(CancellationToken.None,4000),out ignored)!=0)
     throw new IOException("Capture unavailable");
   }else using(var p=Process.Start(info))using(var job=new CaptureJob(p)){
    p.StandardInput.Close();
    var a=p.StandardOutput.ReadToEndAsync();var b=p.StandardError.ReadToEndAsync();
    var guard=new WaitGuard(CancellationToken.None,4000);
    guard.Wait(p);guard.Drain(p,a,b);
    if(p.ExitCode!=0)throw new IOException("Capture unavailable");
   }
   using(var stream=File.OpenRead(path)){
    var image=new System.Windows.Media.Imaging.BitmapImage();
    image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
    image.StreamSource=stream;image.EndInit();image.Freeze();return image;
   }
  }finally{if(File.Exists(path))File.Delete(path);}
 }
 void RefreshWait(){
  var progress=Find<ProgressBar>("WaitProgress");
  progress.IsIndeterminate=pending==null;
  progress.Maximum=Math.Max(1,seconds);
  progress.Value=pending==null?0:Math.Min(seconds,phase.Elapsed.TotalSeconds);
  Btn("CancelWait").IsEnabled=pending!=null&&!pending.IsCancellationRequested;
  var label=Text("WaitText");
  label.Text=(current==null?"":current.Name+"  ·  ")+(step??Lang.T("正在執行操作…"))+"  "+elapsed.Elapsed.ToString(@"hh\:mm\:ss")+
   (pending==null?"":"  ·  "+PortText("剩餘等待 ","Wait remaining ","剩余等待 ")+Math.Max(0,seconds-(int)phase.Elapsed.TotalSeconds)+" s")+
   PortText("  ·  點另一台可另開視窗","  ·  Select another VM to open a window","  ·  点击另一台可另开窗口");
  label.ToolTip=label.Text;
 }
 async Task<string> InvokeTool(string file,string args,string password,string guest=null){
  if(pending!=null)throw new InvalidOperationException("VMware command already running");
  using(var source=new CancellationTokenSource()){
   seconds=WaitGuard.Limit(args);
   step=WaitGuard.Verb(args);
   if(step.Length==0)step=Path.GetFileName(file);
   pending=source;phase.Restart();RefreshWait();
   try{
    return await RunCommand(file,args,password,guest,new WaitGuard(source.Token,seconds*1000));
   }finally{pending=null;step=null;phase.Stop();RefreshWait();}
  }
 }
 async Task<bool> ToolsResponding(Machine vm,string password){
  try{
   string result=await InvokeTool(Run,"-T ws checkToolsState "+Kit.Args(vm.FilePath),password);
   if(!String.Equals(result.Trim(),"installed",StringComparison.OrdinalIgnoreCase))return WaitGuard.Ready(result);
   string address=await InvokeTool(Run,"-T ws getGuestIPAddress "+Kit.Args(vm.FilePath),password);
   return WaitGuard.Ready(result,address);
  }catch(IOException){return false;}
 }
 async Task VerifyTools(Machine vm,string password){
  if(!await ToolsResponding(vm,password)&&!Confirm(vm.Name+"\n"+PortText("無法確認 VMware Tools 正在運作。正常關機或重新啟動可能沒有回應。仍要送出要求嗎？","VMware Tools is not confirmed running. A graceful shutdown or restart may not respond. Send anyway?","无法确认 VMware Tools 正在运行。正常关机或重新启动可能没有响应。仍要发送请求吗？")))throw new OperationCanceledException();
 }
}
