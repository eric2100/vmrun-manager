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
 public Version Version;
 public string Hash,Url;
 public int Size;
 public sealed class Asset {public string name{get;set;} public string digest{get;set;} public long id{get;set;} public int size{get;set;}}
 public sealed class Release {public string tag_name{get;set;} public bool? draft{get;set;} public bool? prerelease{get;set;} public Asset[] assets{get;set;}}
 static void Require(bool ok){if(!ok)throw new InvalidDataException("Invalid GitHub release or file.");}
 public static ReleaseInfo Parse(string json,Version current){
  var r=new JavaScriptSerializer().Deserialize<Release>(json);
  Require(r!=null&&r.draft==false&&r.prerelease==false&&Regex.IsMatch(r.tag_name??"",@"\Av[0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4}\z"));
  var v=new Version(r.tag_name.Substring(1)+".0");
  if(v<=current)return null;
  string name="Vmrun"+v.ToString(3).Replace(".","")+".exe";
  Asset a=null;
  foreach(var item in r.assets??new Asset[0])if(item!=null&&item.name==name){Require(a==null);a=item;}
  Require(a!=null&&a.id>0&&a.size>0&&a.size<=32*1024*1024&&Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-f]{64}\z"));
  return new ReleaseInfo{Version=v,Hash=a.digest.Substring(7),Size=a.size,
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
 public static ReleaseInfo Latest(){return Parse(Encoding.UTF8.GetString(Get("https://api.github.com/repos/"+Repo+"/releases/latest",1024*1024)),Current);}
 public static string Sha(string file){
  using(var h=SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
 }
 static void Identity(AssemblyName a){Require(a.Name=="Vmrun"+a.Version.ToString(3).Replace(".",""));}
 public static void Verify(string path,Version expected,string hash){
  Require(Sha(path)==hash);
  var a=AssemblyName.GetAssemblyName(path);Identity(a);Require(a.Version==expected);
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
  Require(Version>Current);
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
   Verify(helper,Version,Hash);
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
  Verify(Self,Current,args[3]);
  var old=AssemblyName.GetAssemblyName(target);Identity(old);Require(old.Version<Current);
  using(var parent=Process.GetProcessById(int.Parse(args[1]))){
   Require(String.Equals(parent.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase));
   File.Copy(Self,staged,false);
   try{
    Verify(staged,Current,args[3]);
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