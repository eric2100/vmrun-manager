using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Collections.Generic;
using System.Windows.Media;

partial class Manager {
 string sessionPassword;
 void InitPlus(){
  Commands("Snapshots",true);Commands("Tools",false);
  Btn("Apply").Click+=delegate{Execute(ApplyHardware);};
  Btn("Remember").Click+=delegate{Execute(async vm=>{
   sessionPassword=await Unlock(vm,true);SavedState();
   var stored=Kit.Read(vm.FilePath);
   if(stored==null){Status(Lang.T("驗證成功，本次未保存。"));return;}
   await InvokeTool(Run,"-T ws listSnapshots "+Kit.Args(vm.FilePath),stored);
   Status(Lang.T("已驗證密碼，從 Windows 加密儲存重新讀取並通過 vmrun 複驗。"));
  });};
  Btn("Forget").Click+=delegate{
   if(current==null||!Confirm(Lang.T("清除 ")+current.Name+Lang.T(" 在此 Windows 帳戶儲存的密碼？")))return;
   try{Kit.Clear(current.FilePath);sessionPassword=null;SavedState();Status(PortText("已清除新版密碼，舊版檔案保留且不再自動匯入。","Forgot this password. Older files are retained and will not be imported again.","已清除新版密码，旧版文件保留且不再自动导入。"));}catch(Exception e){Status(e.Message);}
  };
 }
 void SavedState(){
  bool enc=current!=null&&current.Encrypted;
  bool saved=enc&&File.Exists(Kit.Key(current.FilePath));
  Text("Saved").Text=current==null?Lang.T("請先選取虛擬機"):!enc?Lang.T("未偵測到 VMX 加密"):saved?Lang.T("此帳戶已記住密碼"):Lang.T("尚未記住密碼");
  Btn("Remember").IsEnabled=enc;Btn("Forget").IsEnabled=saved;
  Btn("Remember").Content=saved?Lang.T("重新驗證或更換密碼"):Lang.T("驗證並記住密碼");
 }
 string Ask(string title,string label,bool secret,ref bool store,bool allow){
  var panel=new StackPanel{Margin=new Thickness(22)};
  var dialog=new Window{Background=window.Background,Foreground=window.Foreground,Title=title,Width=445,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,Owner=window,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel,FontSize=15,FontFamily=window.FontFamily,ShowInTaskbar=false};
  panel.Children.Add(new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap});
  var pass=new PasswordBox();var text=new TextBox();Control input=secret?(Control)pass:text;
  input.Margin=new Thickness(0,12,0,12);input.Padding=new Thickness(6);panel.Children.Add(input);
  var save=new CheckBox{Content=Lang.T("在此 Windows 帳戶記住密碼"),IsChecked=store};
  if(allow)panel.Children.Add(save);
  var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,15,0,0)};
  var cancel=new Button{Content=Lang.T("取消"),IsCancel=true,Padding=new Thickness(16,6,16,6)};
  var ok=new Button{Content=Lang.T("確認"),IsDefault=true,Margin=new Thickness(8,0,0,0),Padding=cancel.Padding};
  ok.Click+=delegate{dialog.DialogResult=true;};row.Children.Add(cancel);row.Children.Add(ok);panel.Children.Add(row);
  dialog.Loaded+=delegate{input.Focus();};
  if(dialog.ShowDialog()!=true)throw new OperationCanceledException();
  store=save.IsChecked==true;
  return secret?pass.Password:text.Text;
 }
 static string Redact(string text,string password,string guest){
  foreach(var v in new[]{password,guest})if(!String.IsNullOrEmpty(v))text=text.Replace(v,"••••");
  return text;
 }
 async Task<string> RunCommand(string file,string args,string password,string guest,WaitGuard guard){
  if(file==Run)args=PreviewSafety.Mode(args,PreviewSafety.Gui);
  ShowRaw(file,args,true);
  var info=new ProcessStartInfo(file,args){UseShellExecute=false,WorkingDirectory=Machine.Root,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true};
  if(password!=null||guest!=null){
   while(frames.Running)await guard.Delay(75);
   return await Task.Run(()=>{
    string text;
    int exit=VmConsole.Run(info,password,guest,guard,out text);
    if(exit==0&&WaitGuard.Verb(args)=="listDirectoryInGuest")return text;
    text=Redact(text,password,guest);
    if(exit!=0)throw new IOException(Lang.T("VMware 操作失敗 (")+exit+")\n"+text.Substring(0,Math.Min(480,text.Length)));
    return text;
   });
  }
  guard.BeforeStart();
  using(var p=Process.Start(info)){
   var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
   p.StandardInput.Close();
   await Task.Run(()=>{guard.Wait(p);guard.Drain(p,stdout,stderr);});
   string result=((await stdout)+"\n"+(await stderr)).Trim();
   if(p.ExitCode!=0)throw new IOException(Lang.T("VMware 操作失敗 (")+p.ExitCode+")\n"+result.Substring(0,Math.Min(480,result.Length)));
   return result;
  }
 }
 async Task<string> Unlock(Machine vm,bool change){
  if(!vm.Encrypted)return null;
  if(!change&&sessionPassword!=null)return sessionPassword;
  string saved=Kit.Read(vm.FilePath),value=change?null:saved;
  bool remember=change||saved!=null;
  string label=vm.Name+Lang.T(" 的 VMware 加密密碼");
  for(int attempt=0;attempt<2;attempt++){
   if(value==null)value=Ask(Lang.T("開機密碼"),label,true,ref remember,true);
   if(String.IsNullOrEmpty(value))throw new ArgumentException(Lang.T("密碼不可空白。"));
   try{
    await InvokeTool(Run,"-T ws listSnapshots "+Kit.Args(vm.FilePath),value);
   }catch(IOException){
    if(attempt!=0)throw;
    value=null;label=Lang.T("無法驗證 ")+vm.Name+Lang.T(" 的密碼。請重新輸入，或取消以保留原設定。");continue;
   }
   if(remember&&value!=saved)Kit.Save(vm.FilePath,value);
   if(!remember&&saved!=null)Kit.Clear(vm.FilePath);
   sessionPassword=value;SavedState();return value;
  }
  throw new IOException(Lang.T("密碼驗證失敗"));
 }
 async Task Call(string file,string args,bool encrypted){
  string pass=encrypted?await Unlock(current,false):null;
  await InvokeTool(file,args,pass);
 }
 TextBox Box(string id){return Find<TextBox>(id);}
 void HardwareState(bool enabled){
  Find<WrapPanel>("Extra").IsEnabled=Find<UniformGrid>("Hardware").IsEnabled=Btn("Apply").IsEnabled=enabled;
  Text("LockHint").Text=enabled?Lang.T("已關機。套用後於下次啟動生效。"):Lang.T("僅完整關機且狀態確認後可修改。執行、暫停及掛起時保持鎖定。");
 }
 void FillHardware(){
  SavedState();HardwareState(false);
  foreach(var key in new[]{"Cpu","Cores","Ram"})Box(key).Clear();
  if(current==null)return;
  Box("Cpu").Text=current.Cpu;
  var lines=File.ReadAllLines(current.FilePath);
  Func<string,string,string> read=(key,def)=>lines.Where(l=>Regex.IsMatch(l,@"^\s*"+Regex.Escape(key)+@"\s*=",RegexOptions.IgnoreCase)).Select(l=>l.Substring(l.IndexOf('=')+1).Trim().Trim('"')).LastOrDefault()??def;
  Box("Ram").Text=read("memsize","");Box("Cores").Text=read("cpuid.coresPerSocket","1");
 }
 static async Task Off(string path){
  if(!Kit.Offline(path,await Task.Run<string>(()=>Inventory()),false))throw new IOException(Lang.T("無法確認已完整關機，取消修改。"));
 }
 async Task ApplyHardware(Machine vm){
  int cpu,ram,cores;
  if(!int.TryParse(Box("Cpu").Text,out cpu)||!int.TryParse(Box("Ram").Text,out ram)||!int.TryParse(Box("Cores").Text,out cores)||!Kit.Valid(cpu,ram,cores))throw new ArgumentException(Lang.T("請檢查核心數、每插槽核心數與記憶體。"));
  string path=vm.FilePath;
  await Off(path);
  if(!Confirm(vm.Name+Lang.T(" 將使用 ")+cpu+Lang.T(" 顆虛擬 CPU，每插槽 ")+cores+Lang.T(" 核，記憶體 ")+ram+Lang.T(" MB。確定套用？")))throw new OperationCanceledException();
  await Unlock(vm,false);await Off(path);
  string backup=path+".before-hardware-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");
  File.Copy(path,backup);
  Exception failure=null;
  try{
   foreach(string arg in new[]{"SetCoresPerSocket 1","SetVCpuCount "+cpu,"SetCoresPerSocket "+cores,"SetMemSize "+ram}){
    await Off(path);
    await Call(Cli,Kit.Args(path)+" Chipset "+arg,vm.Encrypted);
   }
   current=Machine.Load(path);FillHardware();
   if(Box("Cpu").Text!=cpu.ToString()||Box("Cores").Text!=cores.ToString()||Box("Ram").Text!=ram.ToString())throw new IOException(Lang.T("讀回數值不符。"));
  }catch(Exception e){failure=e;}
  if(failure!=null){
   await Off(path);File.Copy(backup,backup+".restore");File.Replace(backup+".restore",path,null);
   current=Machine.Load(path);FillHardware();throw new IOException(Lang.T("已還原設定。")+failure.Message);
  }
  Text("Specs").Text=Specs(current);Status(Lang.T("硬體已更新，備份於 ")+backup);
 }
 string Specs(Machine vm){return String.Join("     │     ",vm.Os,vm.Cpu+Lang.T(" 核心"),vm.Memory,vm.Encrypted?Lang.T("已加密"):Lang.T("未加密"));}
}
