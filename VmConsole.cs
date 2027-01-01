using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.IO;
static class VmConsole {
 [DllImport("kernel32.dll")] static extern bool AllocConsole();
 [DllImport("kernel32.dll")] static extern bool FreeConsole();
 [DllImport("kernel32.dll")] static extern IntPtr GetConsoleWindow();
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int n);
 [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int n);
 [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr h,out uint mode);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool WriteConsoleInputW(IntPtr h,Input[] data,uint n,out uint written);
 [StructLayout(LayoutKind.Explicit,Size=20)]
 struct Input{
  [FieldOffset(0)]public ushort type;
  [FieldOffset(4)]public int down;
  [FieldOffset(8)]public ushort repeat;
  [FieldOffset(10)]public ushort vk;
  [FieldOffset(14)]public ushort ch;
 }
 static void Send(string value){
  var data=new Input[(value.Length+1)*2];
  try{
   for(int i=0;i<data.Length;i++){
    char ch=i/2==value.Length?'\r':value[i/2];
    data[i]=new Input{type=1,repeat=1,down=1-i%2,ch=ch,vk=(ushort)(ch=='\r'?13:231)};
   }
   uint n;
   if(!WriteConsoleInputW(GetStdHandle(-10),data,(uint)data.Length,out n)||n!=data.Length)throw new IOException(Lang.T("無法傳遞密碼。"));
  }finally{Array.Clear(data,0,data.Length);}
 }

 public static int Run(ProcessStartInfo info,string password,string guest,WaitGuard guard,out string output){
  if(!AllocConsole())throw new IOException(Lang.T("無法建立專用 VMware 輸入視窗。請從桌面開啟管理工具。"));
  try{
   ShowWindow(GetConsoleWindow(),0);
   info.CreateNoWindow=false;
   info.RedirectStandardInput=false;
    guard.BeforeStart();
    using(var p=Process.Start(info))
    using(var job=Path.GetFileName(info.FileName).Equals("vmcli.exe",StringComparison.OrdinalIgnoreCase)&&
     info.Arguments.Contains("\" MKS captureScreenshot \"")?new CaptureJob(p):null){
    var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
    bool supplied=false;
    foreach(string value in new[]{password,guest}){
     if(String.IsNullOrEmpty(value))continue;
     if(value.IndexOfAny(new[]{'\r','\n','\0'})>=0)throw new ArgumentException(Lang.T("密碼格式不支援"));
     var clock=Stopwatch.StartNew();
     while(!p.WaitForExit(20)){
     guard.Check(p);
      uint mode;
      if(GetConsoleMode(GetStdHandle(-10),out mode)&&(mode&4)==0){
       Send(value);supplied=true;
       if(guest!=null&&password!=null)Thread.Sleep(350);
       break;
      }
      if(clock.ElapsedMilliseconds>25000)break;
     }
    }
    while(!p.WaitForExit(250)){
     guard.Check(p);
     uint mode;
     if(GetConsoleMode(GetStdHandle(-10),out mode)&&(mode&4)==0&&p.WaitForExit(750)==false){
      if(GetConsoleMode(GetStdHandle(-10),out mode)&&(mode&4)==0)Send("");
     }
    }
    guard.Drain(p,stdout,stderr);
    output=p.ExitCode==0&&WaitGuard.Verb(info.Arguments)=="listDirectoryInGuest"?stdout.Result:(stdout.Result+"\n"+stderr.Result).Trim();
    if(!supplied&&p.ExitCode==0&&password!=null)throw new IOException(Lang.T("VMware 未要求解密，未驗證密碼。"));
    return p.ExitCode;
   }
  }finally{FreeConsole();}
 }
}
