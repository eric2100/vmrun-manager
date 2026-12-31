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
 public int BetaNumber;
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
 public Version Version;
 public string Hash,Url;
 public int Size;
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
  return new ReleaseInfo{Version=v,BetaNumber=n,Hash=a.digest.Substring(7),Size=a.size,
   Url="https://github.com/"+Repo+"/releases/download/"+r.tag_name+"/"+name+"?asset="+a.id};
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
 public static bool Swap(string target,string staged,Func<bool> start){
  string backup=target+".previous";
  File.Replace(staged,target,backup);
  bool ready=false;
  try{ready=start();return ready;}
  finally{if(!ready)File.Replace(backup,target,null);}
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
 public static int Replace(string[] args){
  string token=args[2],suffix="."+token+".update.exe";
  Require(Token(token)&&Self.EndsWith(suffix,StringComparison.OrdinalIgnoreCase));
  string target=Self.Substring(0,Self.Length-suffix.Length),staged=Self+".new";
  Verify(Self,Current,args[3],CurrentBeta);
  var old=AssemblyName.GetAssemblyName(target);Identity(old);Require(Newer(Current,CurrentBeta,old.Version,InstalledBeta(old,target)));
  using(var parent=Process.GetProcessById(int.Parse(args[1]))){
   Require(String.Equals(parent.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase));
   File.Copy(Self,staged,false);
   try{
    Verify(staged,Current,args[3],CurrentBeta);
    using(var e=EventWaitHandle.OpenExisting("Local\\VmrunPrepare"+token))e.Set();
    if(!parent.WaitForExit(30000))return 2;
    try{
     using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,"Local\\VmrunReady"+token)){
      if(Swap(target,staged,()=>{
       using(var p=Launch(target,"--updated "+token)){
        for(int i=0;i<300;i++){
         if(ready.WaitOne(100))return true;
         if(p.HasExited)return false;
        }
        if(!p.HasExited)throw new IOException("Manager startup pending");
        return false;
       }
      }))return 0;
     }
    }catch{if(!File.Exists(target)||AssemblyName.GetAssemblyName(target).Version!=old.Version)throw;}
    Launch(target,"--rollback");return 3;
   }finally{if(File.Exists(staged))File.Delete(staged);}
  }
 }
}