using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Security.Cryptography;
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
 public static int Limit(string args){
  string s=args.Replace("\"","").ToLowerInvariant();
  if(s.StartsWith("-t ws checktoolsstate "))return 12;
  if(s.StartsWith("-t ws list")||s.StartsWith("-t ws getguestipaddress "))return 30;
  if(s.StartsWith("-t ws stop ")||s.StartsWith("-t ws reset "))return 90;
  if(s.StartsWith("-t ws start ")||s.StartsWith("-t ws pause ")||s.StartsWith("-t ws unpause "))return 120;
  return 3600;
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
