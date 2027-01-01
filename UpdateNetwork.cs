using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

// Only repeat idempotent GETs. Never reuse a partial download or a signed redirect.
static class UpdateNetwork {
 internal sealed class Reply:IDisposable {
  public readonly int Status;
  public readonly Stream Body;
  public readonly string Redirect;
  public long Length=-1,Age=-1;
  public int RetryAfter;
  internal HttpWebResponse Response;
  internal Reply(int status,Stream body=null,string redirect=null){Status=status;Body=body;Redirect=redirect;}
  public void Dispose(){try{if(Body!=null)Body.Dispose();}finally{if(Response!=null)Response.Dispose();}}
 }
 static Reply Read(Uri uri,bool manual){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create(uri);
  req.UserAgent="vmrun-manager/"+typeof(UpdateNetwork).Assembly.GetName().Version.ToString(3);
  req.Timeout=15000;req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
  req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
  if(manual)req.Headers[HttpRequestHeader.CacheControl]="no-cache, max-age=0";
  HttpWebResponse response;
  try{response=(HttpWebResponse)req.GetResponse();}
  catch(WebException e){
   response=e.Response as HttpWebResponse;
   if(response==null)throw;
  }
  try{
   int status=(int)response.StatusCode;
   var result=new Reply(status,status==200?response.GetResponseStream():null,response.Headers["Location"]){
    Response=response,Length=response.ContentLength
   };
   long age;DateTimeOffset server;
   if(long.TryParse(response.Headers["Age"],out age)&&age>=0)result.Age=age;
   else if(DateTimeOffset.TryParse(response.Headers["Date"],out server))result.Age=(long)(DateTimeOffset.UtcNow-server).TotalSeconds;
   if(response.Headers["Retry-After"]!=null&&!int.TryParse(response.Headers["Retry-After"],out result.RetryAfter))result.RetryAfter=-1;
   return result;
  }catch{response.Dispose();throw;}
 }
 static bool Transient(Exception e){
  for(;e!=null;e=e.InnerException){
   if(e is InvalidDataException)return false;
   var web=e as WebException;
   if(web!=null)switch(web.Status){
    case WebExceptionStatus.Timeout:case WebExceptionStatus.ConnectionClosed:
    case WebExceptionStatus.NameResolutionFailure:case WebExceptionStatus.ConnectFailure:
    case WebExceptionStatus.KeepAliveFailure:case WebExceptionStatus.ReceiveFailure:
    case WebExceptionStatus.SendFailure:return true;
    default:return false;
   }
   var socket=e as SocketException;
   if(socket!=null)return socket.SocketErrorCode==SocketError.TimedOut||socket.SocketErrorCode==SocketError.ConnectionReset;
  }
  return false;
 }
 static void Validate(Uri uri){
  if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo.Length!=0||
    !(uri.Host=="api.github.com"||uri.Host=="github.com"||uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com"))
   throw new InvalidDataException("Invalid update host");
 }
 internal static byte[] Fetch(string url,int limit,UpdateTrace trace,bool manual,Func<Uri,bool,Reply> read=null,Action<int> delay=null){
  if(read==null)read=Read;
  if(delay==null)delay=Thread.Sleep;
  var original=new Uri(url);
  string kind=original.Host=="api.github.com"?"metadata":"download";
  var elapsed=Stopwatch.StartNew();
  for(int attempt=1;;attempt++){
   int retryDelay=900;
   bool transientStatus=false;
   try{
    var uri=original;
    for(int hop=0;hop<5;hop++){
     trace.Log(kind+"-validate","attempt="+attempt+" hop="+hop);
     Validate(uri);
     string info="attempt="+attempt+" hop="+hop+" host="+uri.Host;
     trace.Log(kind+"-request",info+" manual="+manual);
     using(var response=read(uri,manual)){
      int status=response.Status;
      trace.Log(kind+"-response",info+" http="+status+" length="+response.Length+" ageSec="+response.Age);
      if(status==301||status==302||status==303||status==307||status==308){
       if(String.IsNullOrWhiteSpace(response.Redirect))throw new InvalidDataException("Missing redirect");
       uri=new Uri(uri,response.Redirect);continue;
      }
      if(status!=200){
       transientStatus=(status==408||status==500||status==502||status==503||status==504)&&response.RetryAfter>=0&&response.RetryAfter<=3;
       retryDelay=Math.Max(retryDelay,Math.Min(3,Math.Max(0,response.RetryAfter))*1000);
       var error=new WebException("HTTP "+status,WebExceptionStatus.ProtocolError);
       error.Data["UpdateHttpStatus"]=status;
       throw error;
      }
      if(response.Length>limit||response.Body==null)throw new InvalidDataException("Invalid response length");
      trace.Log(kind+"-read",info);
      using(var buffer=new MemoryStream()){
       byte[] block=new byte[32768];int n;
       try{
        while((n=response.Body.Read(block,0,block.Length))>0){
         if(buffer.Length+n>limit)throw new InvalidDataException("Response exceeds limit");
         if(elapsed.Elapsed.TotalSeconds>=60)throw new TimeoutException();
         buffer.Write(block,0,n);
        }
        if(response.Length>=0&&buffer.Length!=response.Length)
         throw new WebException("Incomplete transfer",WebExceptionStatus.ConnectionClosed);
        return buffer.ToArray();
       }finally{trace.Log(kind+"-read",info+" bytes="+buffer.Length);}
      }
     }
    }
    throw new InvalidDataException("GitHub redirect limit");
   }catch(Exception ex){
    if(attempt>=2||elapsed.Elapsed.TotalSeconds>=35||!(transientStatus||Transient(ex)))throw;
    trace.Log(kind+"-retry","attempt="+attempt+" waitMs="+retryDelay+" "+UpdateTrace.Describe(ex));
    delay(retryDelay);
   }
  }
 }
}
