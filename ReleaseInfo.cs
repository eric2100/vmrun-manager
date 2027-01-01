using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

sealed class ReleaseInfo {
 const string Repo="eric2100/vmrun-manager";
 public static readonly Version Current=Assembly.GetExecutingAssembly().GetName().Version;
 static int InstalledBeta(AssemblyName assembly,string path){
  string value=FileVersionInfo.GetVersionInfo(path).ProductVersion??"";
  string prefix=assembly.Version.ToString(3)+"-beta.";
  if(!value.StartsWith(prefix,StringComparison.Ordinal))return 0;
  string number=value.Substring(prefix.Length);
  Require(Regex.IsMatch(number,@"\A[1-9][0-9]{0,3}\z"));
  return int.Parse(number);
 }
 static int CurrentBeta{get{return InstalledBeta(Assembly.GetExecutingAssembly().GetName(),Self);}}
 public readonly int BetaNumber;
 public string Label{get{return Version.ToString(3)+(BetaNumber==0?"":" Beta "+BetaNumber);}}
 public static bool AcceptsBeta(string folder){return File.Exists(Path.Combine(folder,"accept-beta.on"));}
 public static void SetBeta(string folder,bool enabled){
  var path=Path.Combine(folder,"accept-beta.on");
  if(enabled)File.WriteAllText(path,"on");else File.Delete(path);
 }
 static bool Newer(Version v,int n,Version old,int previous){
  return v>old||(v==old&&previous>0&&(n==0||n>previous));
 }
 public static string Display{get{return FileVersionInfo.GetVersionInfo(Self).ProductVersion.Replace("-beta."," Beta ");}}
 public readonly Version Version;
 public readonly string Hash,Url;
 public readonly int Size;
 ReleaseInfo(Version version,int betaNumber,string hash,string url,int size){
  Version=version;BetaNumber=betaNumber;Hash=hash;Url=url;Size=size;
 }
 public sealed class Asset {public string name{get;set;} public string digest{get;set;} public long id{get;set;} public int size{get;set;}}
 public sealed class Release {public string tag_name{get;set;} public bool? draft{get;set;} public bool? prerelease{get;set;} public Asset[] assets{get;set;}}
 static void Require(bool ok){if(!ok)throw new InvalidDataException("Invalid GitHub release or file.");}
 static bool Identify(Release r,out Version v,out int n){
  v=null;n=0;
  if(r==null||r.draft!=false)return false;
  var match=Regex.Match(r.tag_name??"",@"\Av([0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4})(?:-beta\.([1-9][0-9]{0,3}))?\z");
  if(!match.Success||r.prerelease!=match.Groups[2].Success)return false;
  v=new Version(match.Groups[1].Value+".0");
  if(match.Groups[2].Success)n=int.Parse(match.Groups[2].Value);
  return true;
 }
 public static ReleaseInfo Parse(string json,Version current,bool beta=false){
  var r=new JavaScriptSerializer().Deserialize<Release>(json);
  Version v;int n;
  Require(Identify(r,out v,out n)&&n==0);
  return Newer(v,n,current,beta?1:0)?FromAsset(r,v,n):null;
 }
 public static ReleaseInfo Choose(string json,Version current,int previous,bool includeBeta){
  var items=new JavaScriptSerializer{MaxJsonLength=4*1024*1024}.Deserialize<Release[]>(json);
  Require(items!=null);
  Release best=null;
  foreach(var r in items){
   Version v;int n;
   if(!Identify(r,out v,out n)||(n>0&&!includeBeta)||!Newer(v,n,current,previous))continue;
   current=v;previous=n;best=r;
  }
  return best==null?null:FromAsset(best,current,previous);
 }
 static ReleaseInfo FromAsset(Release r,Version v,int n){
  string name="Vmrun"+v.ToString(3).Replace(".","")+(n==0?"":"-beta."+n)+".exe";
  Asset a=null;
  foreach(var item in r.assets??new Asset[0])if(item!=null&&item.name==name){Require(a==null);a=item;}
  Require(a!=null&&a.id>0&&a.size>0&&a.size<=32*1024*1024&&Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-f]{64}\z"));
  return new ReleaseInfo(v,n,a.digest.Substring(7),
   "https://github.com/"+Repo+"/releases/download/"+r.tag_name+"/"+name+"?asset="+a.id,a.size);
 }
 static byte[] Get(string url,int limit,UpdateTrace trace,bool manual){
  return UpdateNetwork.Fetch(url,limit,trace,manual);
 }
 public static ReleaseInfo Latest(bool includeBeta,UpdateTrace trace,bool manual){
  string endpoint="https://api.github.com/repos/"+Repo+"/releases";
  endpoint+=includeBeta?"?per_page=100"+(manual?"&page=1":""):"/latest";
  string json=Encoding.UTF8.GetString(Get(endpoint,(includeBeta?4:1)*1024*1024,trace,manual));
  trace.Log("metadata-parse");
  return includeBeta?Choose(json,Current,CurrentBeta,true):Parse(json,Current,CurrentBeta>0);
 }
 public static string Sha(string file){
  using(var h=SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
 }
 static void Identity(AssemblyName a){Require(a.Name=="Vmrun"+a.Version.ToString(3).Replace(".",""));}
 public static void Verify(string path,Version expected,string hash,int expectedBeta=0,UpdateTrace trace=null){
  if(trace!=null)trace.Log("verify-hash");
  Require(Sha(path)==hash);
  if(trace!=null)trace.Log("verify-identity","sha256=matched");
  var a=AssemblyName.GetAssemblyName(path);Identity(a);
  if(trace!=null)trace.Log("verify-version","expected="+expected+" beta="+expectedBeta+" actual="+a.Version);
  Require(a.Version==expected&&InstalledBeta(a,path)==expectedBeta);
 }
 sealed class StartupPending:IOException {}
 // Only called for direct children launched for this attempt. Never terminate a VM or process tree.
 static void StopUnready(Process child){
  try{if(!child.HasExited)child.Kill();}
  catch(InvalidOperationException){if(!child.HasExited)throw;}
  if(!child.WaitForExit(5000))throw new StartupPending();
 }
 static bool Signaled(Process child,EventWaitHandle signal,int timeout){
  var watch=Stopwatch.StartNew();
  while(!child.HasExited){
   int left=timeout-(int)watch.ElapsedMilliseconds;
   if(signal.WaitOne(Math.Max(0,Math.Min(100,left))))return !child.HasExited;
   if(left<=0)break;
  }
  return false;
 }
 internal static void AwaitSelfTest(Process child,int timeout,UpdateTrace trace){
  trace.Log("self-test","timeoutMs="+timeout);
  if(!child.WaitForExit(timeout)){
   trace.Log("self-test-timeout");StopUnready(child);
   throw new TimeoutException("Update self-test timed out.");
  }
  if(child.ExitCode!=0){
   trace.Log("self-test-exit","exit="+child.ExitCode);
   throw new IOException("Update self-test failed.");
  }
  trace.Log("self-test-passed");
 }
 internal static void AwaitPreparation(Process child,EventWaitHandle signal,int timeout,UpdateTrace trace){
  trace.Log("helper-wait","timeoutMs="+timeout);
  if(Signaled(child,signal,timeout)){trace.Log("helper-ready");return;}
  if(child.HasExited){
   trace.Log("helper-exit","exit="+child.ExitCode);
   throw new IOException("Update helper exited before preparing the replacement.");
  }
  // The parent stays open, so the helper cannot have replaced it yet.
  trace.Log("helper-timeout");StopUnready(child);
  throw new TimeoutException("Update helper did not respond.");
 }
 internal static bool AwaitStartup(Process child,EventWaitHandle ready,int timeout,UpdateTrace trace){
  try{
   trace.Log("startup-wait","timeoutMs="+timeout);
   if(Signaled(child,ready,timeout)){trace.Log("startup-ready");return true;}
   if(child.HasExited){trace.Log("startup-exit","exit="+child.ExitCode);return false;}
   trace.Log("startup-timeout");
   if(child.CloseMainWindow()&&child.WaitForExit(2000)){trace.Log("startup-closed");return false;}
   if(!child.HasExited&&ready.WaitOne(0)&&!child.HasExited){trace.Log("startup-ready");return true;}
   StopUnready(child);trace.Log("startup-stopped");return false;
  }catch(Exception ex){
   trace.Error(ex);
   if(child.HasExited)return false;
   throw new StartupPending();
  }
 }
 // Check transient locks before replacing. Never retry File.Replace itself.
 static void CheckTarget(string target,string hash,UpdateTrace trace){
  trace.RetrySharing(()=>{
   using(var file=new FileStream(target,FileMode.Open,FileAccess.Read,FileShare.None)){}
   if(hash!=null)Require(Sha(target)==hash);
  });
 }
 static void Restore(string target,string backup,string oldHash,UpdateTrace trace){
  trace.Log("rollback-check");
  trace.RetrySharing(()=>Require(Sha(backup)==oldHash));
  CheckTarget(target,null,trace);
  trace.Log("rollback-replace");
  File.Replace(backup,target,null);
  trace.Log("rollback-verify");
  trace.RetrySharing(()=>Require(Sha(target)==oldHash));
  trace.Log("rollback-verified");
 }
 public static bool Swap(string target,string staged,Func<bool> start,UpdateTrace trace,string oldHash=null){
  string backup=target+".previous";
  trace.Log("target-check");
  if(oldHash==null)trace.RetrySharing(()=>oldHash=Sha(target));
  CheckTarget(target,oldHash,trace);
  trace.Log("replace");
  File.Replace(staged,target,backup);
  try{
   trace.Log("backup-verify");
   trace.RetrySharing(()=>Require(Sha(backup)==oldHash));
   trace.Log("startup-launch");
   if(start()){trace.Log("install-complete");return true;}
  }
  catch(StartupPending){throw;}
  catch(Exception ex){trace.Error(ex);}
  Restore(target,backup,oldHash,trace);
  return false;
 }
 static string Self{get{return Assembly.GetExecutingAssembly().Location;}}
 static Process Launch(string file,string args){
  return Process.Start(new ProcessStartInfo(file,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(file)});
 }
 static void Cleanup(string file,UpdateTrace trace,string expectedHash=null){
  string stage=trace.Stage;
  try{
   trace.Log("cleanup");
   if(expectedHash!=null)trace.RetrySharing(()=>Require(Sha(file)==expectedHash));
   trace.RetrySharing(()=>File.Delete(file));
   trace.Log("cleanup-complete");
  }catch(Exception ex){trace.Error(ex);}
  finally{trace.Log(stage,"cleanup=finished");}
 }
 public void Prepare(UpdateTrace trace){
  trace.Log("preflight");
  Require(Newer(Version,BetaNumber,Current,CurrentBeta));
  trace.Log("other-windows");
  using(var me=Process.GetCurrentProcess()){
   foreach(var p in Process.GetProcessesByName(me.ProcessName))using(p){
    if(p.Id==me.Id)continue;
    try{
     if(String.Equals(p.MainModule.FileName,Self,StringComparison.OrdinalIgnoreCase))
      throw new IOException("Close other manager windows.");
    }catch(InvalidOperationException){if(!p.HasExited)throw;}
     catch(System.ComponentModel.Win32Exception){if(!p.HasExited)throw;}
   }
  }
  trace.Log("download");
  var data=Get(Url,Size,trace,false);Require(data.Length==Size);
  var token=trace.Token;
  string helper=Self+"."+token+".update.exe";
  FileStream created=null;
  try{
   trace.Log("write-helper","bytes="+data.Length);
   trace.RetrySharing(()=>created=new FileStream(helper,FileMode.CreateNew,FileAccess.Write,FileShare.None));
   using(created)created.Write(data,0,data.Length);
   trace.Log("verify-helper");
   trace.RetrySharing(()=>Verify(helper,Version,Hash,BetaNumber,trace));
   trace.Log("self-test");
   using(var check=LaunchVerified(helper,"--check",Hash,trace))AwaitSelfTest(check,60000,trace);
   trace.Log("helper-launch");
   using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,"Local\\VmrunPrepare"+token)){
    using(var me=Process.GetCurrentProcess()){
     string arguments="--replace "+me.Id+" "+token+" "+Hash;
     using(var p=LaunchVerified(helper,arguments,Hash,trace))AwaitPreparation(p,signal,30000,trace);
    }
   }
  }catch{
   // A helper stopped before handoff may not have reached its own finally block.
   if(created!=null&&trace.Stage=="helper-timeout"&&File.Exists(helper+".new"))
    Cleanup(helper+".new",trace,Hash);
   if(created!=null)Cleanup(helper,trace);
   throw;
  }
 }
 public static bool Token(string s){return Regex.IsMatch(s??"",@"\A[0-9a-f]{32}\z");}
 public static int Replace(string[] args,Action<string> warn,int language){
  string token=args[2],suffix="."+token+".update.exe";
  Require(Token(token)&&Self.EndsWith(suffix,StringComparison.OrdinalIgnoreCase));
  var trace=UpdateTrace.ForToken(token);
  string target=Self.Substring(0,Self.Length-suffix.Length),staged=Self+".new";
  trace.Log("helper-verify");
  trace.RetrySharing(()=>Verify(Self,Current,args[3],CurrentBeta,trace));
  trace.Log("original-verify");
  string oldHash=null;
  trace.RetrySharing(()=>{
   using(new FileStream(target,FileMode.Open,FileAccess.Read,FileShare.Read)){
    var old=AssemblyName.GetAssemblyName(target);Identity(old);
    Require(Newer(Current,CurrentBeta,old.Version,InstalledBeta(old,target)));
    oldHash=Sha(target);
   }
  });
  trace.Log("parent-verify");
  using(var parent=Process.GetProcessById(int.Parse(args[1]))){
   Require(String.Equals(parent.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase));
   FileStream created=null;
   try{
    trace.Log("stage-copy");
    trace.RetrySharing(()=>created=new FileStream(staged,FileMode.CreateNew,FileAccess.Write,FileShare.None));
    using(created){
     FileStream source=null;
     trace.RetrySharing(()=>source=File.OpenRead(Self));
     using(source)source.CopyTo(created);
    }
    trace.Log("stage-verify");
    trace.RetrySharing(()=>Verify(staged,Current,args[3],CurrentBeta,trace));
    trace.Log("helper-signal");
    using(var e=EventWaitHandle.OpenExisting("Local\\VmrunPrepare"+token))Require(e.Set());
    trace.Log("parent-wait","timeoutMs=30000");
    if(!parent.WaitForExit(30000)){
     trace.Log("parent-timeout");
     warn((language==1?"The previous manager did not close. Close its windows and retry the update.":
      language==2?"旧版管理工具尚未关闭，请关闭它的窗口后重试更新。":"舊版管理工具尚未關閉，請關閉它的視窗後重試更新。")+"\n#"+trace.Id);
     return 2;
    }
    trace.Log("parent-exit");
    try{
     using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,"Local\\VmrunReady"+token)){
      if(Swap(target,staged,()=>{
       using(var p=LaunchVerified(target,"--updated "+token,args[3],trace))return AwaitStartup(p,ready,30000,trace);
      },trace,oldHash))return 0;
     }
     trace.Log("rollback-launch");
     using(LaunchVerified(target,"--rollback",oldHash,trace)){}
     trace.Log("rollback-launched");
     return 3;
    }catch(Exception ex){
     trace.Error(ex);
     string backup=target+".previous";
     string message=language==1?"Update failed. Close all manager windows to release file locks. If the EXE does not match the old SHA-256, restore it from .previous only if that backup matches. Leave your VMs running.":
      language==2?"更新失败。请关闭所有管理工具窗口，解除文件锁定。若 EXE 与旧版 SHA-256 不符，仅在 .previous 备份符合时才用它还原。无需关闭虚拟机。":
      "更新失敗。請關閉所有管理工具視窗，解除檔案鎖定。若 EXE 與舊版 SHA-256 不符，僅在 .previous 備份相符時才用它回復。無需關閉虛擬機。";
     warn(message+"\n\n"+target+"\n"+backup+"\nSHA-256  "+oldHash+"\n"+trace.Failed);
     return 4;
    }
   }catch(Exception ex){trace.Error(ex);throw;}
   finally{if(created!=null&&File.Exists(staged))Cleanup(staged,trace);}
  }
 }
 internal static Process LaunchVerified(string target,string arguments,string expectedHash,UpdateTrace trace){
  // Pin the verified file until Process.Start has opened it. All Betas share AssemblyVersion.
  FileStream pinned=null;
  trace.RetrySharing(()=>pinned=new FileStream(target,FileMode.Open,FileAccess.Read,FileShare.Read));
  using(pinned){
   trace.RetrySharing(()=>Require(Sha(target)==expectedHash));
   return Launch(target,arguments);
  }
 }
}
