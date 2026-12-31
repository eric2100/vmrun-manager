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
 bool checking,installing;
 string CheckLabel{get{return PortText("檢查更新","Check for updates","检查更新");}}
 string UpdateLabel{get{return PortText("一鍵更新","Update now","一键更新");}}
 string FailureLabel{get{return PortText("更新失敗，請檢查網路、檔案權限或其他管理視窗。","Update failed. Check connectivity, permissions and other manager windows.","更新失败，请检查网络、文件权限或其他管理窗口。");}}
 void InitUpdates(){
  var button=Btn("Updates");button.Content=CheckLabel;
  button.Click+=delegate{UpdateDialog();};
  updates.Tick+=delegate{if(!File.Exists(updatePref))BackgroundCheck();};
  window.ContentRendered+=delegate{
   if(window.Opacity==0||!window.IsVisible)return;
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
  if(checking||installing)return;
  checking=true;
  try{
   bool optIn=ReleaseInfo.AcceptsBeta(Folder);
   var result=await Task.Run(()=>ReleaseInfo.Latest(optIn));
   if(window.IsVisible&&!File.Exists(updatePref)&&optIn==ReleaseInfo.AcceptsBeta(Folder))ShowRelease(result);
  }catch(Exception){Btn("Updates").ToolTip=FailureLabel;}
  finally{checking=false;}
 }
 void UpdateDialog(){
  if(busy||installing)return;
  var root=new StackPanel{Margin=new Thickness(22)};
  var dlg=new Window{Title=CheckLabel,Owner=window,Width=480,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=root,Background=window.Background,Foreground=window.Foreground,FontFamily=window.FontFamily};
  Note(root,"vmrun Manager  "+ReleaseInfo.Display,true);
  Note(root,"GitHub  /  eric2100/vmrun-manager");
  var auto=new CheckBox{Content=PortText("啟動時及每 24 小時自動檢查更新","Check for updates at startup and every 24 hours","启动时及每 24 小时自动检查更新"),IsChecked=!File.Exists(updatePref),Foreground=window.Foreground,Margin=new Thickness(0,14,0,10)};
  root.Children.Add(auto);
  auto.Click+=delegate{
   try{if(auto.IsChecked==true)File.Delete(updatePref);else File.WriteAllText(updatePref,"off");}
   catch(Exception){auto.IsChecked=!File.Exists(updatePref);Status(FailureLabel);}
  };
  var beta=new CheckBox{Content=PortText("接收 Beta 版更新","Include Beta updates","接收 Beta 版更新"),
   IsChecked=ReleaseInfo.AcceptsBeta(Folder),Foreground=window.Foreground,Margin=new Thickness(0,0,0,4)};
  root.Children.Add(beta);
  Note(root,PortText("預設只檢查正式版。勾選後，手動和自動檢查也會列入測試版。取消勾選不會降級。",
   "Stable releases only by default. Opt in to include test builds in both manual and automatic checks. Opting out never downgrades the app.",
   "默认只检查正式版。勾选后，手动和自动检查也会包含测试版。取消勾选不会降级。"));
  var state=Note(root,"",true);
  Note(root,PortText("更新會驗證 SHA-256，再重啟管理工具。請先儲存編輯中的內容。虛擬機會繼續執行，清單、密碼和設定都會保留。",
   "The update verifies SHA-256 and restarts the manager. Save edits first. VMs stay running. Your list, passwords and settings are preserved.",
   "更新会验证 SHA-256，再重启管理工具。请先保存正在编辑的内容。虚拟机继续运行，列表、密码和设置都会保留。"));
  var row=new WrapPanel{Margin=new Thickness(0,12,0,0)};root.Children.Add(row);
  var check=new Button{Content=CheckLabel};var install=new Button{Content=UpdateLabel,IsEnabled=false};
  row.Children.Add(check);row.Children.Add(install);
  int revision=0;
  // The background timer only updates the main button. This dialog owns its exact offer.
  ReleaseInfo offered=null;
  Func<Task> scan=async ()=>{
   int id=++revision;
   offered=null;
   state.ToolTip=null;
   ShowRelease(null);
   check.IsEnabled=install.IsEnabled=false;
   state.Text=PortText("正在檢查…","Checking…","正在检查…");
   while(checking)await Task.Delay(150);
   if(!dlg.IsVisible||id!=revision)return;
   bool optIn=ReleaseInfo.AcceptsBeta(Folder);beta.IsChecked=optIn;
   checking=true;
   try{
    var r=await Task.Run(()=>ReleaseInfo.Latest(optIn));
    if(!dlg.IsVisible||id!=revision)return;
    if(optIn!=ReleaseInfo.AcceptsBeta(Folder)){beta.IsChecked=!optIn;state.Text=CheckLabel;return;}
    offered=r;
    ShowRelease(r);
    state.ToolTip=r==null?null:"SHA-256  "+r.Hash;
    state.Text=r==null?PortText("已是最新版本","Up to date","已是最新版本"):PortText("可更新至 ","Available: ","可更新至 ")+r.Label;
    install.IsEnabled=r!=null;
   }catch(Exception){if(id==revision)state.Text=FailureLabel;}
   finally{checking=false;if(id==revision)check.IsEnabled=true;}
  };
  beta.Click+=async delegate{
   try{ReleaseInfo.SetBeta(Folder,beta.IsChecked==true);}
   catch(Exception){
    beta.IsChecked=ReleaseInfo.AcceptsBeta(Folder);
    state.Text=PortText("無法儲存更新偏好","Could not save update preferences","无法保存更新偏好");return;
   }
   await scan();
  };
  check.Click+=async delegate{await scan();};
  dlg.ContentRendered+=async delegate{await scan();};
  dlg.Closing+=(s,e)=>{if(installing)e.Cancel=true;};
  install.Click+=async delegate{
   if(offered==null||installing||busy)return;
   var next=offered;
   if(next.BetaNumber>0&&!ReleaseInfo.AcceptsBeta(Folder)){await scan();return;}
   installing=true;root.IsEnabled=false;
   state.Text=PortText("下載、驗證並測試新版…","Downloading, verifying and testing…","下载、验证并测试新版…");
   try{
    while(frames.Running||polling||detecting)await Task.Delay(100);
    if(next.BetaNumber>0&&!ReleaseInfo.AcceptsBeta(Folder))throw new OperationCanceledException();
    await Task.Run(()=>next.Prepare());
    installing=false;dlg.Close();window.Close();
   }catch(Exception){installing=false;root.IsEnabled=true;state.Text=FailureLabel;}
  };
  dlg.ShowDialog();
 }
 void UpdateStartup(string[] args){
  if(args.Length==1&&args[0]=="--rollback")window.ContentRendered+=delegate{Status(PortText("已回復上一版","Previous version restored","已恢复上一版"));};
  if(args.Length!=2||args[0]!="--updated"||!ReleaseInfo.Token(args[1]))return;
  window.ContentRendered+=async delegate{
   try{
    using(var signal=EventWaitHandle.OpenExisting("Local\\VmrunReady"+args[1]))signal.Set();
    string path=Assembly.GetExecutingAssembly().Location,helper=path+"."+args[1]+".update.exe";
    for(int i=0;i<10;i++){
     await Task.Delay(500);
     try{if(File.Exists(helper)&&ReleaseInfo.Sha(helper)==ReleaseInfo.Sha(path))File.Delete(helper);break;}catch(IOException){}
    }
   }catch(Exception){}
  };
 }
}
