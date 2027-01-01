using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;

class TraceTests {
 static void Check(bool valid,string message){if(!valid)throw new Exception(message);}
 static int Main(){
  string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  const string secret="hidden-value";
  try{
   var trace=new UpdateTrace(dir);
   trace.Log("download-request","attempt=1");
   trace.Error(new IOException(@"C:\Users\private\config.vmx",new WebException("https://host/?sig="+secret,WebExceptionStatus.Timeout)));
   Check(trace.Saved&&trace.Failed.Contains("Timeout")&&trace.Stage=="download-request","diagnostic context");
   var helper=new UpdateTrace(dir,trace.Token);
   helper.Log("self-test","exit=1");
   var file=Directory.GetFiles(dir).Single();
   string contents=File.ReadAllText(file);
   Check(!contents.Contains(secret)&&!contents.Contains("private")&&!contents.Contains(trace.Token),"sensitive data");
   Check(contents.Contains("download-request")&&contents.Contains("self-test")&&contents.Contains("Timeout")&&contents.Contains(trace.Id),"handoff correlation");
   int count=0;
   trace.RetrySharing(()=>{if(++count==1)throw new IOException("busy",unchecked((int)0x80070020));});
   Check(count==2&&trace.Stage=="download-request","sharing conflict retry");
   count=0;
   try{trace.RetrySharing(()=>{count++;throw new UnauthorizedAccessException(secret);});}catch(UnauthorizedAccessException){}
   Check(count==1,"permissions must not retry");
   var blocked=new UpdateTrace(file);
   blocked.Log("check");blocked.Error(new IOException(secret));
   Check(!blocked.Saved&&!blocked.Failed.Contains(secret),"diagnostics cannot block updates");
   var large=new UpdateTrace(dir);
   for(int i=0;i<200;i++)large.Log("check",new string('x',310));
   Check(!large.Saved&&new FileInfo(Path.Combine(dir,"update-"+large.Id+".log")).Length<=65536,"bounded log size");
   File.WriteAllText(Path.Combine(dir,"unrelated.log"),"leave");
   for(int i=0;i<35;i++)new UpdateTrace(dir).Log("check");
   Check(Directory.GetFiles(dir,"update-*.log").Length<=32&&File.Exists(Path.Combine(dir,"unrelated.log")),"retention");
   Console.WriteLine("Update log: redaction, local errors, cross-process IDs, rotation and file retries OK");
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
  finally{Directory.Delete(dir,true);}
 }
}
