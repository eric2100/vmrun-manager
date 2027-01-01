using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// One bounded file per operation, shared by the manager, self-test and replacement helper.
// Never log exception messages, command lines, response bodies, paths, raw URLs or event tokens.
sealed class UpdateTrace {
 const int Limit=65536;
 static readonly object Gate=new object();
 static readonly Encoding Utf8=new UTF8Encoding(false);
 static string Root{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VmrunManager","UpdateLogs");}}
 static readonly Regex OwnFile=new Regex(@"\Aupdate-[a-f0-9]{16}\.log\z");
 static readonly Regex Code=new Regex(@"\A[A-Za-z0-9_.-]{1,64}\z");
 static readonly Regex Fields=new Regex(@"\A[A-Za-z0-9_ +.=,:/-]{0,320}\z");
 static readonly string Product=FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).ProductVersion??"unknown";
 readonly Stopwatch timer=Stopwatch.StartNew();
 readonly string directory,file;
 readonly int pid;
 bool initialized;
 public readonly string Token,Id;
 public string Stage{get;private set;}
 public bool Saved{get;private set;}
 public string Failed{get;private set;}
 public UpdateTrace(string dir=null,string token=null){
  Token=token??Guid.NewGuid().ToString("N");
  if(!Regex.IsMatch(Token,@"\A[0-9a-f]{32}\z"))throw new ArgumentException("Invalid trace identifier");
  using(var sha=SHA256.Create())Id=BitConverter.ToString(sha.ComputeHash(Utf8.GetBytes(Token)),0,8).Replace("-","").ToLowerInvariant();
  directory=dir??Root;file=Path.Combine(directory,"update-"+Id+".log");
  using(var p=Process.GetCurrentProcess())pid=p.Id;
  Stage="start";Failed=Id;
 }
 public static UpdateTrace ForToken(string token){return new UpdateTrace(null,token);}
 static FileInfo[] Files(string path){
  return new DirectoryInfo(path).GetFiles("update-*.log")
   .Where(f=>OwnFile.IsMatch(f.Name)&&(f.Attributes&FileAttributes.ReparsePoint)==0)
   .OrderByDescending(f=>f.LastWriteTimeUtc).ToArray();
 }
 public static string Recent(){
  try{
   if(!Directory.Exists(Root))return "";
   var result=new StringBuilder();
   foreach(var f in Files(Root).Take(8)){
    if(f.Length>Limit)continue;
    using(var stream=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
    using(var reader=new StreamReader(stream,Utf8))result.AppendLine(reader.ReadToEnd());
   }
   return result.ToString();
  }catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}
 }
 public void Log(string stage,string details=""){
  Stage=Code.IsMatch(stage) ? stage : "unknown";
  var line=DateTimeOffset.Now.ToString("o")+" id="+Id+" pid="+pid+" version="+(Code.IsMatch(Product)?Product:"unknown")+
   " elapsedMs="+timer.ElapsedMilliseconds+" stage="+Stage+" "+(Fields.IsMatch(details)?details:"redacted")+"\r\n";
  lock(Gate){
   Saved=false;
   try{
    if(!initialized){
     Directory.CreateDirectory(directory);
     foreach(var f in Files(directory).Where(f=>f.FullName!=file).Skip(31)){
      try{f.Delete();}catch(IOException){}catch(UnauthorizedAccessException){}
     }
     initialized=true;
    }
    byte[] bytes=Utf8.GetBytes(line);
    for(int n=0;;n++){
     try{
      using(var stream=new FileStream(file,FileMode.Append,FileAccess.Write,FileShare.Read)){
       if(stream.Length+bytes.Length>Limit)return;
       stream.Write(bytes,0,bytes.Length);
      }
      Saved=true;break;
     }catch(IOException e){if(n>=3||!Sharing(e))break;Thread.Sleep(10);}
    }
   }catch(Exception){/* Logging must not turn a successful replacement into a rollback. */}
  }
 }
 public static string Describe(Exception error){
  var b=new StringBuilder();
  for(int i=0;i<4&&error!=null;i++,error=error.InnerException){
   var name=error.GetType().Name;
   b.Append(i==0?"error=":" inner=").Append(Code.IsMatch(name)?name:"Exception");
   b.Append(" hresult=0x").Append(error.HResult.ToString("X8"));
   var native=error as Win32Exception;
   if(native!=null)b.Append(" win32=").Append(native.NativeErrorCode);
   var web=error as WebException;
   if(web!=null){
    b.Append(" network=").Append(web.Status);
    var resp=web.Response as HttpWebResponse;
    if(resp!=null)b.Append(" http=").Append((int)resp.StatusCode);
    else if(web.Data["UpdateHttpStatus"] is int)b.Append(" http=").Append((int)web.Data["UpdateHttpStatus"]);
   }
  }
  return b.ToString();
 }
 public void Error(Exception error){
  var info=Describe(error);
  Failed=Stage+"  "+info+"  #"+Id;
  Log(Stage,info);
 }
 static bool Sharing(Exception e){
  var n=e as Win32Exception;
  return n!=null?n.NativeErrorCode==32||n.NativeErrorCode==33:
   e is IOException&&(e.HResult==unchecked((int)0x80070020)||e.HResult==unchecked((int)0x80070021));
 }
 // Caller must supply an idempotent file action. Never retry the actual swap or an install.
 public void RetrySharing(Action operation){
  for(int attempt=1;;attempt++){
   try{operation();return;}
   catch(Exception e){
    if(attempt>=3||!Sharing(e))throw;
    Log(Stage,"retry="+attempt+" "+Describe(e));Thread.Sleep(attempt*200);
   }
  }
 }
}
