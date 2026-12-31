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
 static byte[] Get(string url,int limit){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  for(int hop=0;hop<5;hop++){
   var u=new Uri(url);
   Require(u.Scheme=="https"&&u.IsDefaultPort&&(u.Host=="api.github.com"||u.Host=="github.com"||u.Host=="release-assets.githubusercontent.com"||u.Host=="objects.githubusercontent.com"));
   var req=(HttpWebRequest)WebRequest.Create(u);
   req.UserAgent="vmrun-manager/"+Current.ToString(3);req.Timeout=15000;req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
   req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
   using(var response=(HttpWebResponse)req.GetResponse()){
    if((int)response.StatusCode/100==3){url=response.Headers["Location"];continue;}
    Require(response.StatusCode==HttpStatusCode.OK&&response.ContentLength<=limit);
    using(var input=response.GetResponseStream())using(var buf=new MemoryStream()){
     byte[] block=new byte[32768];int n;
     while((n=input.Read(block,0,block.Length))>0){Require(buf.Length+n<=limit);buf.Write(block,0,n);}
     return buf.ToArray();
    }
   }
  }
  throw new IOException("GitHub redirect limit");
 }
 public static ReleaseInfo Latest(bool includeBeta=false){
  string endpoint="https://api.github.com/repos/"+Repo+"/releases";
  if(!includeBeta)return Parse(Encoding.UTF8.GetString(Get(endpoint+"/latest",1024*1024)),Current,CurrentBeta>0);
  return Choose(Encoding.UTF8.GetString(Get(endpoint+"?per_page=100",4*1024*1024)),Current,CurrentBeta,true);
 }
 public static string Sha(string file){
  using(var h=SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
 }
 static void Identity(AssemblyName a){Require(a.Name=="Vmrun"+a.Version.ToString(3).Replace(".",""));}
 public static void Verify(string path,Version expected,string hash,int expectedBeta=0){
  Require(Sha(path)==hash);
  var a=AssemblyName.GetAssemblyName(path);Identity(a);Require(a.Version==expected&&InstalledBeta(a,path)==expectedBeta);
 }
 sealed class StartupPending:IOException {}
 // The only process we can stop is the unready manager just launched by this helper.
 internal static bool AwaitStartup(Process child,EventWaitHandle ready,int timeout){
  try{
   var timer=Stopwatch.StartNew();
   while(timer.ElapsedMilliseconds<timeout){
    if(ready.WaitOne(100))return true;
    if(child.HasExited)return false;
   }
   if(ready.WaitOne(0))return true;
   if(!child.HasExited&&child.CloseMainWindow()&&child.WaitForExit(2000))return false;
   if(ready.WaitOne(0))return true;
   if(!child.HasExited)child.Kill();
   if(child.WaitForExit(5000))return false;
  }catch(Exception){
   if(child.HasExited)return false;
  }
  throw new StartupPending();
 }
 static void Restore(string target,string backup,string oldHash){
  for(int attempt=0;;attempt++){
   try{
    Require(Sha(backup)==oldHash);
    File.Replace(backup,target,null);
    break;
   }catch(IOException){if(attempt>=10)throw;}
   catch(UnauthorizedAccessException){if(attempt>=10)throw;}
   Thread.Sleep(100);
  }
  Require(Sha(target)==oldHash);
 }
 public static bool Swap(string target,string staged,Func<bool> start,string oldHash=null){
  string backup=target+".previous";
  if(oldHash==null)oldHash=Sha(target);
  else Require(Sha(target)==oldHash);
  File.Replace(staged,target,backup);
  try{
   Require(Sha(backup)==oldHash);
   if(start())return true;
  }
  catch(StartupPending){throw;}
  catch(Exception){/* Launch failed before the manager could signal readiness. */}
  Restore(target,backup,oldHash);
  return false;
 }
 static string Self{get{return Assembly.GetExecutingAssembly().Location;}}
 static Process Launch(string file,string args){
  return Process.Start(new ProcessStartInfo(file,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(file)});
 }
 public void Prepare(){
  Require(Newer(Version,BetaNumber,Current,CurrentBeta));
  using(var me=Process.GetCurrentProcess()){
   foreach(var p in Process.GetProcessesByName(me.ProcessName))using(p){
    if(p.Id!=me.Id&&String.Equals(p.MainModule.FileName,Self,StringComparison.OrdinalIgnoreCase))
     throw new IOException("Close other manager windows.");
   }
  }
  var data=Get(Url,Size);Require(data.Length==Size);
  var token=Guid.NewGuid().ToString("N");
  string helper=Self+"."+token+".update.exe";
  using(var f=new FileStream(helper,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(data,0,data.Length);
  try{
   Verify(helper,Version,Hash,BetaNumber);
   using(var check=Launch(helper,"--check")){
    if(!check.WaitForExit(30000)||check.ExitCode!=0)throw new IOException("Update self-test failed");
   }
   using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,"Local\\VmrunPrepare"+token)){
    using(var p=Launch(helper,"--replace "+Process.GetCurrentProcess().Id+" "+token+" "+Hash)){
     if(!signal.WaitOne(12000))throw new IOException("Close other manager windows and retry.");
    }
   }
  }catch{try{File.Delete(helper);}catch{}throw;}
 }
 public static bool Token(string s){return Regex.IsMatch(s??"",@"\A[0-9a-f]{32}\z");}
 public static int Replace(string[] args,Action<string> warn,int language){
  string token=args[2],suffix="."+token+".update.exe";
  Require(Token(token)&&Self.EndsWith(suffix,StringComparison.OrdinalIgnoreCase));
  string target=Self.Substring(0,Self.Length-suffix.Length),staged=Self+".new";
  Verify(Self,Current,args[3],CurrentBeta);
  var old=AssemblyName.GetAssemblyName(target);Identity(old);Require(Newer(Current,CurrentBeta,old.Version,InstalledBeta(old,target)));
  string oldHash=Sha(target);
  using(var parent=Process.GetProcessById(int.Parse(args[1]))){
   Require(String.Equals(parent.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase));
   File.Copy(Self,staged,false);
   try{
    Verify(staged,Current,args[3],CurrentBeta);
    using(var e=EventWaitHandle.OpenExisting("Local\\VmrunPrepare"+token))e.Set();
    if(!parent.WaitForExit(30000)){
     warn(language==1?"The previous manager did not close. Close its windows and retry the update.":
      language==2?"旧版管理工具尚未关闭，请关闭它的窗口后重试更新。":"舊版管理工具尚未關閉，請關閉它的視窗後重試更新。");
     return 2;
    }
    try{
     using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,"Local\\VmrunReady"+token)){
      if(Swap(target,staged,()=>{
       using(var p=LaunchVerified(target,"--updated "+token,args[3]))return AwaitStartup(p,ready,30000);
      },oldHash))return 0;
     }
     using(LaunchVerified(target,"--rollback",oldHash)){}
     return 3;
    }catch(Exception){
     string backup=target+".previous";
     string message=language==1?"Update failed. Close all manager windows to release file locks. If the EXE does not match the old SHA-256, restore it from .previous only if that backup matches. Leave your VMs running.":
      language==2?"更新失败。请关闭所有管理工具窗口，解除文件锁定。若 EXE 与旧版 SHA-256 不符，仅在 .previous 备份符合时才用它还原。无需关闭虚拟机。":
      "更新失敗。請關閉所有管理工具視窗，解除檔案鎖定。若 EXE 與舊版 SHA-256 不符，僅在 .previous 備份相符時才用它回復。無需關閉虛擬機。";
     warn(message+"\n\n"+target+"\n"+backup+"\nSHA-256  "+oldHash);
     return 4;
    }
   }finally{if(File.Exists(staged))File.Delete(staged);}
  }
 }
 internal static Process LaunchVerified(string target,string arguments,string expectedHash){
  // Pin the verified file until Process.Start has opened it. All Betas share AssemblyVersion.
  using(new FileStream(target,FileMode.Open,FileAccess.Read,FileShare.Read)){
   Require(Sha(target)==expectedHash);
   return Launch(target,arguments);
  }
 }
}
