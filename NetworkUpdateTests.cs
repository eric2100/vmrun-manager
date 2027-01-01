using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

class NetworkUpdateTests {
 static void Check(bool value,string name){if(!value)throw new Exception(name);}
 static void Reject(Action action){
  try{action();}catch(WebException){return;}catch(InvalidDataException){return;}
  throw new Exception("Invalid update accepted");
 }
 static int Main(){
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  try{
   string source="https://github.com/example?asset=123";
   string redirect="https://release-assets.githubusercontent.com/example?sig=secret-value";
   var log=new UpdateTrace(dir);
   int calls=0,wait=0;
   Action<int> delay=ms=>{wait++;};
   var body=UpdateNetwork.Fetch(source,3,log,false,(u,manual)=>{
    calls++;
    if(calls==1||calls==3){
     Check(u.AbsoluteUri==source,"restart from original URL");
     return new UpdateNetwork.Reply(302,null,redirect);
    }
    if(calls==2)throw new WebException(redirect,WebExceptionStatus.Timeout);
    return new UpdateNetwork.Reply(200,new MemoryStream(new byte[]{1,2,3}));
   },delay);
   Check(calls==4&&wait==1&&body.SequenceEqual(new byte[]{1,2,3}),"timeout then success");
   foreach(int code in new[]{408,500,502,503,504,401,403,404,429}){
    calls=0;
    Reject(()=>UpdateNetwork.Fetch(source,10,log,false,(u,m)=>{calls++;return new UpdateNetwork.Reply(code);},delay));
    Check(calls==(code==408||code>=500?2:1),"bounded HTTP "+code);
   }
   foreach(var status in new[]{WebExceptionStatus.TrustFailure,WebExceptionStatus.SecureChannelFailure,WebExceptionStatus.Timeout,WebExceptionStatus.ConnectionClosed}){
    calls=0;
    Reject(()=>UpdateNetwork.Fetch(source,10,log,false,(u,m)=>{calls++;throw new WebException(redirect,status);},delay));
    Check(calls==(status==WebExceptionStatus.Timeout||status==WebExceptionStatus.ConnectionClosed?2:1),"bounded network "+status);
   }
   calls=0;
   Reject(()=>UpdateNetwork.Fetch(source,3,log,false,(u,m)=>{calls++;return new UpdateNetwork.Reply(200,new MemoryStream(new byte[4]));},delay));
   Check(calls==1,"oversized response");
   calls=0;
   Reject(()=>UpdateNetwork.Fetch(source,3,log,false,(u,m)=>{calls++;return new UpdateNetwork.Reply(302,null,"https://example.org/");},delay));
   Check(calls==1,"redirect allowlist");
   calls=0;
   var meta=UpdateNetwork.Fetch("https://api.github.com/repos/demo/releases",200,log,true,(u,m)=>{
    Check(m,"manual revalidation");calls++;
    return calls==1?new UpdateNetwork.Reply(503):new UpdateNetwork.Reply(200,new MemoryStream(Encoding.UTF8.GetBytes("[]")));
   },delay);
   Check(calls==2&&meta.Length==2,"transient API error");
   calls=0;
   try{
    UpdateNetwork.Fetch(source,3,log,false,(u,m)=>{calls++;return new UpdateNetwork.Reply(503){RetryAfter=30};},delay);
    throw new Exception("503 accepted");
   }catch(WebException e){
    log.Error(e);
    Check(calls==1&&log.Failed.Contains("http=503"),"HTTP status must reach the error dialog without ignoring Retry-After");
   }
   calls=0;
   body=UpdateNetwork.Fetch(source,3,log,false,(u,m)=>{
    calls++;
    return new UpdateNetwork.Reply(200,new MemoryStream(calls==1?new byte[]{9}:new byte[]{1,2,3})){Length=3};
   },delay);
   Check(calls==2&&body.SequenceEqual(new byte[]{1,2,3}),"discard partial file on retry");
   var text=File.ReadAllText(Directory.GetFiles(dir).Single());
   Check(text.Contains("http=503")&&text.Contains("network=Timeout")&&text.Contains("bytes=3")&&!text.Contains("secret-value")&&!text.Contains("?asset="),"safe diagnostics");
   Console.WriteLine("GitHub updater: transient retry, redirects, permanent errors, limits and sanitized trace OK");return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}finally{Directory.Delete(dir,true);}
 }
}
