using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
partial class Manager{
 readonly DispatcherTimer updates=new DispatcherTimer{Interval=TimeSpan.FromHours(24)};
 static string updatePref{get{return Path.Combine(Folder,"update-check.off");}}
 bool updateDialogOpen,installing;
 sealed class UpdateScan {
  public readonly UpdateTrace Trace=new UpdateTrace();
  public Task<ReleaseInfo> Result;
 }
 readonly UpdateScan[] scans=new UpdateScan[2];
 // Calls originate on the dispatcher. Only coalesce requests while a matching query is in flight.
 UpdateScan StartScan(bool beta,string source,bool force){
  int channel=beta?1:0;
  var active=scans[channel];
  if(!force&&active!=null&&!active.Result.IsCompleted)return active;
  var scan=new UpdateScan();
  var trace=scan.Trace;
  scan.Result=Task.Run(()=>{
   trace.Log("scan","source="+source+" channel="+(beta?"beta":"stable"));
   try{
    var item=ReleaseInfo.Latest(beta,trace,source!="background");
    trace.Log("scan-result",item==null?"current":"offer="+item.Label);
    return item;
   }catch(Exception ex){trace.Error(ex);throw;}
  });
  scans[channel]=scan;
  return scan;
 }
 string CheckLabel{get{return PortText("檢查更新","Check for updates","检查更新");}}
 string UpdateLabel{get{return PortText("一鍵更新","Update now","一键更新");}}
 string UpdateFailure(UpdateTrace trace){
  string stage=trace.Stage??"";
  string hint;
  if(stage=="metadata-parse"||stage.StartsWith("verify"))
   hint=PortText("新版資料或檔案未通過驗證。請重新檢查更新。","Release or file verification failed. Check for updates again.","新版信息或文件未通过验证。请重新检查更新。");
  else if(stage.StartsWith("metadata")||stage.StartsWith("download"))
   hint=PortText("無法從 GitHub 取得更新。請確認連線，稍後再試。","Could not fetch the update from GitHub. Check connectivity and retry later.","无法从 GitHub 获取更新。请确认连接，稍后再试。");
  else if(stage.StartsWith("self-test"))
   hint=PortText("新版自我測試未通過。請保留目前版本並查看紀錄。","The new version failed its self-test. Keep this version and review the log.","新版自检未通过。请保留当前版本并查看记录。");
  else if(stage.StartsWith("helper-"))
   hint=PortText("更新程式未就緒。請關閉其他管理視窗，查看紀錄後再試。","The updater was not ready. Close other manager windows and check the log before retrying.","更新程序未就绪。请关闭其他管理窗口，查看记录后再试。");
  else if(stage=="wait-idle")
   hint=PortText("背景工作尚未完成。請稍後再按更新。","Background work is still running. Retry shortly.","后台任务尚未完成。请稍后再更新。");
  else if(stage=="channel")
   hint=PortText("更新偏好已變更。請重新檢查。","Update preferences changed. Check again.","更新偏好已更改。请重新检查。");
  else if(stage=="other-windows")
   hint=PortText("請關閉其他管理視窗後重試，虛擬機可繼續執行。","Close other manager windows and retry. Leave VMs running.","请关闭其他管理窗口后重试，虚拟机可继续运行。");
  else if(stage=="preferences")
   hint=PortText("無法儲存更新偏好。請檢查寫入權限。","Could not save preferences. Check write access.","无法保存更新偏好。请检查写入权限。");
  else
   hint=PortText("無法啟動更新。請檢查程式資料夾的寫入權限與更新紀錄。","Could not start the update. Check folder permissions and the update log.","无法启动更新。请检查程序文件夹的写入权限与更新记录。");
  return hint+"\n"+trace.Failed+(trace.Saved?"":"\n"+PortText("紀錄未儲存","Log not saved","记录未保存"));
 }
 void InitUpdates(){
  var button=Btn("Updates");button.Content=CheckLabel;
  button.Click+=delegate{
   if(TestMode||updateDialogOpen)return;
   updateDialogOpen=true;
   try{UpdateDialog();}finally{updateDialogOpen=false;}
  };
  updates.Tick+=delegate{if(!File.Exists(updatePref))BackgroundCheck();};
  window.ContentRendered+=delegate{
   if(TestMode||window.Opacity==0||!window.IsVisible)return;
   updates.Start();if(!File.Exists(updatePref))BackgroundCheck();
  };
  window.Closing+=(sender,e)=>{if(installing)e.Cancel=true;};
  window.Closed+=delegate{updates.Stop();};
 }
 void ShowRelease(ReleaseInfo item){
  Btn("Updates").ToolTip=null;
  Btn("Updates").Content=item==null?CheckLabel:UpdateLabel+" "+item.Label;
 }
 async void BackgroundCheck(){
  if(TestMode||installing||updateDialogOpen)return;
  bool optIn=ReleaseInfo.AcceptsBeta(Folder);
  var scan=StartScan(optIn,"background",false);
  try{
   var result=await scan.Result;
   if(window.IsVisible&&!updateDialogOpen&&!File.Exists(updatePref)&&optIn==ReleaseInfo.AcceptsBeta(Folder)&&scan==scans[optIn?1:0])ShowRelease(result);
  }catch(Exception){if(!updateDialogOpen&&scan==scans[optIn?1:0])Btn("Updates").ToolTip=UpdateFailure(scan.Trace);}
 }
 void UpdateDialog(){
  if(busy||installing)return;
  var root=new StackPanel{Margin=new Thickness(22)};
  var dlg=new Window{Title=CheckLabel,Owner=window,Width=480,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
   MaxHeight=SystemParameters.WorkArea.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},Background=window.Background,Foreground=window.Foreground,FontFamily=window.FontFamily};
  Note(root,"vmrun Manager  "+ReleaseInfo.Display,true);
  Note(root,"GitHub  /  eric2100/vmrun-manager");
  var auto=new CheckBox{Content=PortText("啟動時及每 24 小時自動檢查更新","Check for updates at startup and every 24 hours","启动时及每 24 小时自动检查更新"),IsChecked=!File.Exists(updatePref),Foreground=window.Foreground,Margin=new Thickness(0,14,0,10)};
  root.Children.Add(auto);
  var beta=new CheckBox{Content=PortText("接收 Beta 版更新","Include Beta updates","接收 Beta 版更新"),
   IsChecked=ReleaseInfo.AcceptsBeta(Folder),Foreground=window.Foreground,Margin=new Thickness(0,0,0,4)};
  root.Children.Add(beta);
  Note(root,PortText("預設只檢查正式版。勾選後，手動和自動檢查也會列入測試版。取消勾選不會降級。",
   "Stable releases only by default. Opt in to include test builds in both manual and automatic checks. Opting out never downgrades the app.",
   "默认只检查正式版。勾选后，手动和自动检查也会包含测试版。取消勾选不会降级。"));
  var state=Note(root,"",true);
  Action<Exception> preferenceError=ex=>{
   var trace=new UpdateTrace();trace.Log("preferences");trace.Error(ex);
   state.Text=UpdateFailure(trace);
  };
  auto.Click+=delegate{
   try{if(auto.IsChecked==true)File.Delete(updatePref);else File.WriteAllText(updatePref,"off");}
   catch(Exception ex){auto.IsChecked=!File.Exists(updatePref);preferenceError(ex);}
  };
  Note(root,PortText("更新會驗證 SHA-256，再重啟管理工具。請先儲存編輯中的內容。虛擬機會繼續執行，清單、密碼和設定都會保留。",
   "The update verifies SHA-256 and restarts the manager. Save edits first. VMs stay running. Your list, passwords and settings are preserved.",
   "更新会验证 SHA-256，再重启管理工具。请先保存正在编辑的内容。虚拟机继续运行，列表、密码和设置都会保留。"));
  var row=new WrapPanel{Margin=new Thickness(0,12,0,0)};root.Children.Add(row);
  var check=new Button{Content=CheckLabel};var install=new Button{Content=UpdateLabel,IsEnabled=false};
  row.Children.Add(check);row.Children.Add(install);
  var logs=new Button{Content=PortText("更新紀錄","Update log","更新记录")};row.Children.Add(logs);
  logs.Click+=delegate{
   string text;
   try{text=UpdateTrace.Recent();}catch(Exception){text=PortText("無法讀取紀錄。","Cannot read the log.","无法读取记录。");}
   Detail(logs.Content.ToString(),String.IsNullOrEmpty(text)?PortText("尚無紀錄。","No entries yet.","暂无记录。"):text);
  };
  int revision=0;
  // The background timer only updates the main button. This dialog owns its exact offer.
  ReleaseInfo offered=null;
  string offerScan=null;
  Func<bool,Task> scan=async force=>{
   int id=++revision;
   offered=null;
   state.ToolTip=null;
   ShowRelease(null);
   check.IsEnabled=install.IsEnabled=false;
   state.Text=PortText("正在檢查…","Checking…","正在检查…");
   if(!dlg.IsVisible||id!=revision)return;
   bool optIn=ReleaseInfo.AcceptsBeta(Folder);beta.IsChecked=optIn;
   var query=StartScan(optIn,force?"manual":"dialog",force);
   try{
    var r=await query.Result;
    if(!dlg.IsVisible||id!=revision)return;
    if(optIn!=ReleaseInfo.AcceptsBeta(Folder)){beta.IsChecked=!optIn;state.Text=CheckLabel;return;}
    offered=r;offerScan=query.Trace.Id;
    ShowRelease(r);
    state.ToolTip=r==null?null:"SHA-256  "+r.Hash;
    state.Text=r==null?PortText("已是最新版本","Up to date","已是最新版本"):PortText("可更新至 ","Available: ","可更新至 ")+r.Label;
    install.IsEnabled=r!=null;
   }catch(Exception){if(id==revision&&dlg.IsVisible)state.Text=UpdateFailure(query.Trace);}
   finally{if(id==revision)check.IsEnabled=true;}
  };
  beta.Click+=async delegate{
   try{ReleaseInfo.SetBeta(Folder,beta.IsChecked==true);}
   catch(Exception ex){
    beta.IsChecked=ReleaseInfo.AcceptsBeta(Folder);
    preferenceError(ex);return;
   }
   await scan(false);
  };
  check.Click+=async delegate{await scan(true);};
  dlg.ContentRendered+=async delegate{await scan(false);};
  dlg.Closing+=(s,e)=>{if(installing)e.Cancel=true;};
  install.Click+=async delegate{
   if(offered==null||installing||busy)return;
   var next=offered;
   var trace=new UpdateTrace();
   trace.Log("install","scan="+offerScan+" offer="+next.Label);
   if(next.BetaNumber>0&&!ReleaseInfo.AcceptsBeta(Folder)){trace.Log("channel","beta-disabled");await scan(true);return;}
   installing=true;root.IsEnabled=false;
   state.Text=PortText("下載、驗證並測試新版…","Downloading, verifying and testing…","下载、验证并测试新版…");
   try{
    trace.Log("wait-idle","preview="+frames.Running+" poll="+polling+" discovery="+detecting);
    var timer=System.Diagnostics.Stopwatch.StartNew();
    while(frames.Running||polling||detecting){
     if(timer.ElapsedMilliseconds>=20000)throw new TimeoutException();
     await Task.Delay(100);
    }
    trace.Log("channel");
    if(next.BetaNumber>0&&!ReleaseInfo.AcceptsBeta(Folder))throw new OperationCanceledException();
    await Task.Run(()=>next.Prepare(trace));
    installing=false;dlg.Close();window.Close();
   }catch(Exception ex){installing=false;root.IsEnabled=true;trace.Error(ex);state.Text=UpdateFailure(trace);}
  };
  dlg.ShowDialog();
 }
 void UpdateStartup(string[] args){
  if(TestMode)return;
  if(args.Length==1&&args[0]=="--rollback")window.ContentRendered+=delegate{Status(PortText("已回復上一版","Previous version restored","已恢复上一版"));};
  if(args.Length!=2||args[0]!="--updated"||!ReleaseInfo.Token(args[1]))return;
  window.ContentRendered+=async delegate{
   var trace=UpdateTrace.ForToken(args[1]);
   try{
    trace.Log("updated-signal");
    using(var signal=EventWaitHandle.OpenExisting("Local\\VmrunReady"+args[1]))signal.Set();
    trace.Log("updated-ready");
    trace.Log("updated-cleanup");
    string path=Assembly.GetExecutingAssembly().Location,helper=path+"."+args[1]+".update.exe";
    for(int i=0;i<10;i++){
     await Task.Delay(500);
     try{
      if(!File.Exists(helper)){trace.Log("updated-complete","helper=absent");return;}
      if(ReleaseInfo.Sha(helper)!=ReleaseInfo.Sha(path))throw new InvalidDataException();
      File.Delete(helper);trace.Log("updated-complete","helper=removed");return;
     }catch(IOException){if(i==9)throw;}
     catch(UnauthorizedAccessException){if(i==9)throw;}
    }
   }catch(Exception ex){trace.Error(ex);}
  };
 }
}
