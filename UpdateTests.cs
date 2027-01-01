using System;
using System.IO;
using System.Reflection;
using System.Threading;
class UpdateTests{
 static void Check(bool x){if(!x)throw new Exception("update regression");}
 static void Reject(Action f){try{f();}catch(InvalidDataException){return;}throw new Exception("accepted unsafe update");}
 static void Main(string[] args){
  if(args.Length==1&&args[0]=="--test-stall"){Thread.Sleep(10000);return;}
  if(args.Length==1&&args[0]=="--test-exit"){Environment.ExitCode=17;return;}
  if(args.Length==1&&args[0]=="--test-ok")return;
  try{TestUpdates();}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
 }
 static void TestUpdates(){
  var here=new Version(3,3,7,0);
  string digest=new string('a',64);
  string json="{\"tag_name\":\"v3.3.10\",\"draft\":false,\"prerelease\":false,\"assets\":[{\"name\":\"Vmrun3310.exe\",\"id\":10,\"size\":12345,\"digest\":\"sha256:"+digest+"\"}]}";
  Func<int,string> beta=n=>json.Replace("3.3.10","3.3.10-beta."+n).Replace("3310.exe","3310-beta."+n+".exe").Replace("\"prerelease\":false","\"prerelease\":true");
  var same=new Version(3,3,10,0);
  string list="["+beta(2)+","+beta(10)+"]";
  Check(ReleaseInfo.Choose(list,here,0,false)==null);
  var best=ReleaseInfo.Choose(list,here,0,true);
  Check(best.Label=="3.3.10 Beta 10"&&best.Url.Contains("v3.3.10-beta.10/Vmrun3310-beta.10.exe?"));
  Check(ReleaseInfo.Choose(list,same,0,true)==null);
  Check(ReleaseInfo.Choose(list,same,10,true)==null);
  Check(ReleaseInfo.Choose(list,same,2,true).BetaNumber==10);
  Check(ReleaseInfo.Choose("["+beta(10)+","+json+"]",here,0,true).BetaNumber==0);
  Check(ReleaseInfo.Choose("["+json+"]",same,10,false).BetaNumber==0);
  Check(ReleaseInfo.Choose("["+json+"]",new Version(3,4,0,0),1,false)==null);
  Check(ReleaseInfo.Choose("["+beta(0)+","+beta(2).Replace("false","true")+","+beta(10).Replace("true","false")+"]",here,0,true)==null);
  Reject(()=>ReleaseInfo.Choose("["+beta(10).Replace("3310-beta.10.exe","3310.exe")+"]",here,0,true));
  var next=ReleaseInfo.Parse(json,here);
  Check(next.Version==new Version(3,3,10,0)&&next.Hash==digest);
  Check(ReleaseInfo.Parse(json,next.Version,true).Version==next.Version);
  Check(ReleaseInfo.Parse(json,next.Version)==null&&ReleaseInfo.Parse(json,new Version(4,0,0,0))==null);
  Reject(()=>ReleaseInfo.Parse(json.Replace("false","true"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("v3.3.10","v3.3.10-beta"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("Vmrun","../Vmrun"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace(digest,"bad"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("12345","999999999"),here));
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  try{
  var trace=new UpdateTrace(dir);
  Check(!ReleaseInfo.AcceptsBeta(dir));
  ReleaseInfo.SetBeta(dir,true);Check(ReleaseInfo.AcceptsBeta(dir));
  ReleaseInfo.SetBeta(dir,false);Check(!ReleaseInfo.AcceptsBeta(dir));
  string target=Path.Combine(dir,"Manager test.exe"),candidate=target+".new",data=Path.Combine(dir,"machines.txt");
  File.WriteAllText(data,"unchanged");File.WriteAllText(target,"old");File.WriteAllText(candidate,"bad");
  Reject(()=>ReleaseInfo.Verify(candidate,next.Version,digest,0,trace));
  string self=Assembly.GetExecutingAssembly().Location;
  // A stale readiness signal must never approve a child known to have failed.
  using(var stale=new EventWaitHandle(true,EventResetMode.ManualReset))
  using(var failedChild=ReleaseInfo.LaunchVerified(self,"--test-exit",ReleaseInfo.Sha(self),trace)){
   Check(failedChild.WaitForExit(5000)&&failedChild.ExitCode==17);
   if(ReleaseInfo.AwaitStartup(failedChild,stale,250,trace))throw new Exception("Failed manager accepted as ready");
   try{ReleaseInfo.AwaitPreparation(failedChild,stale,5000,trace);throw new Exception("Unexpected handshake");}
   catch(IOException){Check(trace.Stage=="helper-exit");}
   try{ReleaseInfo.AwaitSelfTest(failedChild,5000,trace);throw new Exception("Failed self-test accepted");}
   catch(IOException){Check(trace.Stage=="self-test-exit");}
  }
  using(var healthy=ReleaseInfo.LaunchVerified(self,"--test-ok",ReleaseInfo.Sha(self),trace))
   ReleaseInfo.AwaitSelfTest(healthy,5000,trace);
  using(var pending=new EventWaitHandle(false,EventResetMode.ManualReset))
  using(var helper=ReleaseInfo.LaunchVerified(self,"--test-stall",ReleaseInfo.Sha(self),trace)){
   pending.Set();
   ReleaseInfo.AwaitPreparation(helper,pending,200,trace);
   Check(trace.Stage=="helper-ready"&&!helper.HasExited);
   pending.Reset();
   try{ReleaseInfo.AwaitPreparation(helper,pending,200,trace);throw new Exception("Unexpected handshake");}
   catch(TimeoutException){Check(trace.Stage=="helper-timeout"&&helper.HasExited);}
  }
  using(var check=ReleaseInfo.LaunchVerified(self,"--test-stall",ReleaseInfo.Sha(self),trace)){
   try{ReleaseInfo.AwaitSelfTest(check,200,trace);throw new Exception("Self-test should time out");}
   catch(TimeoutException){Check(trace.Stage=="self-test-timeout"&&check.HasExited);}
  }
  Reject(()=>ReleaseInfo.Verify(self,here,ReleaseInfo.Sha(self),0,trace));
  Check(!ReleaseInfo.Swap(target,candidate,()=>false,trace)&&File.ReadAllText(target)=="old");
  File.WriteAllText(candidate,"new");
  int launched=0;
  using(var reader=File.OpenRead(target)){
   var release=new Thread(()=>{Thread.Sleep(100);reader.Dispose();});
   release.Start();
   try{Check(ReleaseInfo.Swap(target,candidate,()=>{launched++;return true;},trace));}
   finally{release.Join();}
  }
  Check(launched==1&&File.ReadAllText(target)=="new"&&File.ReadAllText(target+".previous")=="old");
  Check(File.ReadAllText(data)=="unchanged");
  // The backup must match the original bytes, even when both binaries share AssemblyVersion.
  File.WriteAllText(candidate,"beta3");
  bool rejected=false;
  try{
   ReleaseInfo.Swap(target,candidate,()=>{File.WriteAllText(target+".previous","other beta");return false;},trace);
  }catch(InvalidDataException){rejected=true;}
  if(!rejected||File.ReadAllText(target)!="beta3"||File.ReadAllText(target+".previous")!="other beta")
   throw new Exception("Unverified backup accepted for rollback");
  foreach(var field in typeof(ReleaseInfo).GetFields(BindingFlags.Public|BindingFlags.Instance))
   if(!field.IsInitOnly)throw new Exception("Mutable update offer: "+field.Name);
  // Keep the same assembly identity while changing the file hash, like two Beta builds.
  File.Copy(self,target,true);
  File.AppendAllText(target,"previous build");
  string original=ReleaseInfo.Sha(target);
  File.Copy(self,candidate);
  Check(AssemblyName.GetAssemblyName(candidate).Version==AssemblyName.GetAssemblyName(target).Version);
  Check(ReleaseInfo.Sha(candidate)!=original);
  using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset)){
   bool timedOut=false;
   Check(!ReleaseInfo.Swap(target,candidate,()=>{
    using(var child=ReleaseInfo.LaunchVerified(target,"--test-stall",ReleaseInfo.Sha(self),trace)){
     bool ready=ReleaseInfo.AwaitStartup(child,signal,250,trace);
     timedOut=child.HasExited&&!ready;
     return ready;
    }
   },trace,original));
   Check(timedOut&&ReleaseInfo.Sha(target)==original);
  }
  File.Copy(self,candidate);
  Check(!ReleaseInfo.Swap(target,candidate,()=>{throw new IOException("Failed to launch "+target);},trace,original));
  Check(ReleaseInfo.Sha(target)==original);
  File.Copy(self,candidate);
  FileStream locked=null;
  bool failed=false;
  try{
   ReleaseInfo.Swap(target,candidate,()=>{
    locked=new FileStream(target,FileMode.Open,FileAccess.Read,FileShare.Read);
    return false;
   },trace,original);
  }catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
  finally{if(locked!=null)locked.Dispose();}
  Check(failed&&ReleaseInfo.Sha(target)!=original&&ReleaseInfo.Sha(target+".previous")==original);
  Reject(()=>ReleaseInfo.LaunchVerified(target,"--test-stall",original,trace));
  File.Copy(self,candidate);
  Reject(()=>ReleaseInfo.Swap(target,candidate,()=>true,trace,original));
  Check(File.ReadAllText(data)=="unchanged");
  var logs=Directory.GetFiles(dir,"update-*.log");
  Check(logs.Length==1);
  string log=File.ReadAllText(logs[0]);
  foreach(string key in new[]{"helper-ready","helper-exit","helper-timeout","self-test-exit","self-test-timeout","startup-timeout","rollback-verified"})
   if(!log.Contains(key))throw new Exception("Missing trace: "+key);
  Check(!log.Contains(trace.Token)&&!log.Contains(dir)&&!log.Contains("Manager test.exe"));
  }finally{
   foreach(string file in Directory.GetFiles(dir))File.Delete(file);
   Directory.Delete(dir);
  }
  Console.WriteLine("Update: versions, invalid releases, hash, identity, rollback, replacement, data preservation OK");
 }
}
