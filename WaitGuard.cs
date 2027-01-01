using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
static class PreviewSafety {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
 [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr module,string name);
 public static readonly bool Gui=GetProcAddress(GetModuleHandle("user32.dll"),"SetDialogDpiChangeBehavior")!=IntPtr.Zero;
 public static string Mode(string args,bool gui){
  if(gui||!String.Equals(WaitGuard.Verb(args),"start",StringComparison.OrdinalIgnoreCase))return args;
  var m=System.Text.RegularExpressions.Regex.Match(args,@"\s+""?(no)?gui""?\s*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
  if(!m.Success)return args+" nogui";
  return m.Groups[1].Success?args:args.Substring(0,m.Index)+" nogui";
 }
}
// Private, non-inheritable job for one screenshot helper. Never attach VM power commands.
sealed class CaptureJob : IDisposable {
 [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr CreateJobObject(IntPtr attributes,string name);
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool SetInformationJobObject(IntPtr job,int kind,byte[] info,int size);
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool AssignProcessToJobObject(IntPtr job,IntPtr child);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 IntPtr job;
 public CaptureJob(Process child){
  try{
   job=CreateJobObject(IntPtr.Zero,null);
   // JOBOBJECT_EXTENDED_LIMIT_INFORMATION, LimitFlags = KILL_ON_JOB_CLOSE.
   byte[] info=new byte[IntPtr.Size==8?144:112];
   BitConverter.GetBytes(0x2000).CopyTo(info,16);
   if(job==IntPtr.Zero||!SetInformationJobObject(job,9,info,info.Length)||
      (!child.HasExited&&!AssignProcessToJobObject(job,child.Handle)&&!child.HasExited))
    throw new IOException("Capture isolation failed");
  }catch{Dispose();if(!child.HasExited)child.Kill();throw;}
 }
 public void Dispose(){if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}}
}
sealed class WaitGuard {
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly CancellationToken cancel;
 readonly int limit;
 public WaitGuard(CancellationToken token,int ms){cancel=token;limit=ms;}
 public static bool Ready(string state){return String.Equals((state??"").Trim(),"running",StringComparison.OrdinalIgnoreCase);}
 public static bool Ready(string state,string address){
  if(Ready(state))return true;
  System.Net.IPAddress ip;
  if(!String.Equals((state??"").Trim(),"installed",StringComparison.OrdinalIgnoreCase)||
     !System.Net.IPAddress.TryParse((address??"").Trim(),out ip))return false;
  return !System.Net.IPAddress.IsLoopback(ip)&&!ip.Equals(System.Net.IPAddress.Any)&&
         !ip.Equals(System.Net.IPAddress.IPv6Any)&&!ip.Equals(System.Net.IPAddress.Broadcast);
 }
 public static string Verb(string args){
  var m=System.Text.RegularExpressions.Regex.Match(args,@"^\s*""?-T""?\s+""?ws""?\s+(?:""?-gu""?\s+(?:""(?:\\.|[^""\\])*""|\S+)\s+)?""?(\w+)""?(?:\s|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
  return m.Groups[1].Value;
 }
 public static int Limit(string args){
  string s=Verb(args).ToLowerInvariant();
  if(s=="checktoolsstate")return 12;
  if(s.StartsWith("list")||s=="getguestipaddress"||s.EndsWith("existsinguest")||s=="readvariable")return 30;
  if(s=="stop"||s=="reset")return 90;
  if(s=="start"||s=="pause"||s=="unpause"||s=="suspend")return 120;
  return 3600;
 }
 public void BeforeStart(){
  cancel.ThrowIfCancellationRequested();
  if(watch.ElapsedMilliseconds>=limit)throw new TimeoutException();
 }
 public System.Threading.Tasks.Task Delay(int ms){
  BeforeStart();return System.Threading.Tasks.Task.Delay(ms,cancel);
 }
 public static FileStream Lease(string folder,string path){
  using(var sha=SHA256.Create()){
   string id=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant())));
   return new FileStream(Path.Combine(folder,id+".busy"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose);
  }
 }
 public void Check(Process child){
  if(!cancel.IsCancellationRequested&&watch.ElapsedMilliseconds<limit)return;
  // Only the exact command process created by this operation, never its VM or process tree.
  try{if(!child.HasExited)child.Kill();}catch(InvalidOperationException){}
  if(!child.WaitForExit(2500))throw new IOException("CLI still running");
  cancel.ThrowIfCancellationRequested();
  throw new TimeoutException();
 }
 public void Drain(Process child,params System.Threading.Tasks.Task[] output){
  while(!System.Threading.Tasks.Task.WaitAll(output,100))Check(child);
 }
 public void Wait(Process child){while(!child.WaitForExit(100))Check(child);}
}
sealed class FrameGate {
 public static string Saved(bool encrypted,string selectedPath,Func<string,string> read){
  return encrypted?read(selectedPath):null;
 }
 bool pending;
 public bool Running{get{return running;}}
 public static int Seconds(string raw){
  int n;return int.TryParse(raw,out n)&&n>=1&&n<=300?n:5;
 }
 public void Select(){pending=true;}
 public void Schedule(long now,int interval){due=now+interval*1000L;}
 long due=5000;
 bool running;
 public bool Begin(long ms,bool visible){
  return Begin(ms,visible,true,5);
 }
 public bool Begin(long ms,bool visible,bool enabled,int interval){
  if(running||!visible||(!pending&&(!enabled||ms<due)))return false;
  pending=false;running=true;Schedule(ms,interval);return true;
 }
 public void Reset(){due=5000;}
 public void End(){running=false;}
}
