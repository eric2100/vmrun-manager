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
 ReleaseInfo offered;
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
  offered=item;
  Btn("Updates").Content=item==null?CheckLabel:UpdateLabel+" "+item.Version.ToString(3);
 }
 async void BackgroundCheck(){
  if(checking||installing)return;
  checking=true;
  try{
   var result=await Task.Run(()=>ReleaseInfo.Latest());
   if(window.IsVisible&&!File.Exists(updatePref))ShowRelease(result);
  }catch(Exception){Btn("Updates").ToolTip=FailureLabel;}
  finally{checking=false;}
 }
 void UpdateDialog(){
  if(busy||installing)return;
  var root=new StackPanel{Margin=new Thickness(22)};
  var dlg=new Window{Title=CheckLabel,Owner=window,Width=480,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=root,Background=window.Background,Foreground=window.Foreground,FontFamily=window.FontFamily};
  Note(root,"vmrun Manager  "+ReleaseInfo.Current.ToString(3),true);
  Note(root,"GitHub  /  eric2100/vmrun-manager");
  var auto=new CheckBox{Content=PortText("啟動時及每 24 小時檢查正式版","Check stable releases at startup and every 24 hours","启动时及每 24 小时检查正式版"),IsChecked=!File.Exists(updatePref),Foreground=window.Foreground,Margin=new Thickness(0,14,0,10)};
  root.Children.Add(auto);
  auto.Click+=delegate{
   try{if(auto.IsChecked==true)File.Delete(updatePref);else File.WriteAllText(updatePref,"off");}
   catch(Exception){auto.IsChecked=!File.Exists(updatePref);Status(FailureLabel);}
  };
  var state=Note(root,"",true);
  Note(root,PortText("更新會驗證 SHA-256，再重啟管理工具。請先儲存編輯中的內容。虛擬機會繼續執行，清單、密碼和設定都會保留。",
   "The update verifies SHA-256 and restarts the manager. Save edits first. VMs stay running. Your list, passwords and settings are preserved.",
   "更新会验证 SHA-256，再重启管理工具。请先保存正在编辑的内容。虚拟机继续运行，列表、密码和设置都会保留。"));
  var row=new WrapPanel{Margin=new Thickness(0,12,0,0)};root.Children.Add(row);
  var check=new Button{Content=CheckLabel};var install=new Button{Content=UpdateLabel,IsEnabled=false};
  row.Children.Add(check);row.Children.Add(install);
  Func<Task> scan=async ()=>{
   check.IsEnabled=install.IsEnabled=false;
   state.Text=PortText("正在檢查…","Checking…","正在检查…");
   while(checking)await Task.Delay(150);
   if(!dlg.IsVisible)return;
   checking=true;
   try{
    var r=await Task.Run(()=>ReleaseInfo.Latest());ShowRelease(r);
    state.Text=r==null?PortText("已是最新版本","Up to date","已是最新版本"):PortText("可更新至 ","Available: ","可更新至 ")+r.Version.ToString(3);
    install.IsEnabled=r!=null;
   }catch(Exception){state.Text=FailureLabel;}
   finally{checking=false;check.IsEnabled=true;}
  };
  check.Click+=async delegate{await scan();};
  dlg.ContentRendered+=async delegate{await scan();};
  dlg.Closing+=(s,e)=>{if(installing)e.Cancel=true;};
  install.Click+=async delegate{
   if(offered==null||installing||busy)return;
   var next=offered;
   installing=true;root.IsEnabled=false;
   state.Text=PortText("下載、驗證並測試新版…","Downloading, verifying and testing…","下载、验证并测试新版…");
   try{
    while(frames.Running||polling||detecting)await Task.Delay(100);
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