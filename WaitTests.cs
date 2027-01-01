using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
class WaitTests{
 static void Check(bool b){if(!b)throw new Exception("wait regression");}
 static Process Child(string mode){
  return Process.Start(new ProcessStartInfo(typeof(WaitTests).Assembly.Location,mode){UseShellExecute=false,CreateNoWindow=true});
 }
 static void Main(string[] args){
  if(args.Length!=0){if(args[0]=="hang")Thread.Sleep(30000);return;}
  Check(PreviewSafety.Mode("-T ws start \"a b.vmx\" gui",false)=="-T ws start \"a b.vmx\" nogui");
  Check(PreviewSafety.Mode("\"-T\" \"ws\" \"start\" \"a.vmx\"",false).EndsWith(" nogui"));
  Check(PreviewSafety.Mode("-T ws start a.vmx gui",true).EndsWith(" gui"));
  Check(PreviewSafety.Mode("-T ws stop a.vmx soft",false).EndsWith(" soft"));
  Check(PreviewSafety.Mode("-T ws start a.vmx nogui",false)=="-T ws start a.vmx nogui");
  using(var test=Child("hang")){
   try{using(var job=new CaptureJob(test)){} Check(test.WaitForExit(3000));}
   finally{if(!test.HasExited)test.Kill();}
  }
  int reads=0;
  Func<string,string> lookup=path=>{reads++;return path=="selected"?"fixture":null;};
  Check(FrameGate.Saved(false,"selected",lookup)==null&&reads==0);
  Check(FrameGate.Saved(true,"selected",lookup)=="fixture"&&reads==1);
  Check(FrameGate.Saved(true,"other",lookup)==null&&reads==2);
  var auto=new FrameGate();
  Check(FrameGate.Seconds("0")==5&&FrameGate.Seconds("301")==5&&FrameGate.Seconds("bad")==5&&FrameGate.Seconds("1")==1&&FrameGate.Seconds("300")==300);
  auto.Select();
  Check(!auto.Begin(0,false,false,5)&&auto.Begin(0,true,false,5));
  auto.End();Check(!auto.Begin(50000,true,false,5));
  auto.Select();Check(auto.Begin(50001,true,true,2));auto.Select();
  Check(!auto.Begin(50002,true,true,2));auto.End();
  Check(auto.Begin(50003,true,true,2));auto.End();
  Check(!auto.Begin(52002,true,true,2)&&auto.Begin(52003,true,true,2));
  var gate=new FrameGate();
  Check(!gate.Begin(4999,true)&&!gate.Begin(5000,false)&&gate.Begin(5000,true));
  Check(!gate.Begin(10000,true));
  gate.End();
  Check(gate.Begin(10000,true));
  gate.Reset();
  Check(!gate.Begin(5000,true));
  gate.End();
  Check(gate.Begin(5000,true));
  Check(!WaitGuard.Ready("unknown")&&!WaitGuard.Ready("not running")&&WaitGuard.Ready("running\r\n"));
  Check(!WaitGuard.Ready("installed","")&&!WaitGuard.Ready("unknown","192.0.2.5"));
  Check(WaitGuard.Ready("installed","192.0.2.5")&&!WaitGuard.Ready("installed","0.0.0.0")&&!WaitGuard.Ready("installed","Error"));
  Check(WaitGuard.Limit("-T ws stop \"x.vmx\" soft")==90&&WaitGuard.Limit("-T ws listSnapshots \"x.vmx\"")==30);
  Check(WaitGuard.Limit("\"-T\" \"ws\" \"-gu\" \"Demo User\" \"listDirectoryInGuest\" \"x.vmx\"")==30);
  Check(WaitGuard.Limit("-T ws -gu demo listProcessesInGuest \"x.vmx\"")==30);
  Check(WaitGuard.Limit("-T ws -gu demo runProgramInGuest \"x.vmx\" list")==3600);
  using(var stop=new CancellationTokenSource()){
   var guard=new WaitGuard(stop.Token,5000);stop.Cancel();
   try{guard.BeforeStart();throw new Exception("Started after cancel");}catch(OperationCanceledException){}
  }
  using(var peer=Child("hang"))try{
   using(var p=Child("ok"))new WaitGuard(CancellationToken.None,5000).Wait(p);
   foreach(bool cancel in new[]{true,false}){
    using(var c=new CancellationTokenSource())using(var p=Child("hang")){
     if(cancel)c.CancelAfter(100);
     bool caught=false;
     try{new WaitGuard(c.Token,cancel?5000:200).Wait(p);}
     catch(OperationCanceledException){caught=cancel;}
     catch(TimeoutException){caught=!cancel;}
     Check(caught&&p.HasExited&&!peer.HasExited);
    }
   }
   string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
   using(var a=WaitGuard.Lease(root,"a.vmx"))using(var b=WaitGuard.Lease(root,"b.vmx")){
    Check(a!=null&&b!=null);bool rejected=false;
    try{using(WaitGuard.Lease(root,"A.vmx")){}}catch(IOException){rejected=true;}Check(rejected);
   }
   using(WaitGuard.Lease(root,"a.vmx")){}
   Directory.Delete(root);
  }finally{if(!peer.HasExited)peer.Kill();}
  Console.WriteLine("Wait: success, timeout, cancel, peer isolation, Tools, VM locks OK");
 }
}
