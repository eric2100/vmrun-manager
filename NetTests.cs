using System;
using System.Linq;
using System.Threading.Tasks;
class NetTests{
 static void Check(bool pass,string label){if(!pass)throw new Exception(label);}
 public static int Main(){try{Run();return 0;}catch(Exception e){Console.WriteLine(e.Message);return 1;}} static void Run(){
 var n=Nic.Parse("devices:\n  - address: ''\n    connectionStatus: connected\n    connectionType: nat\n    label: ethernet0\n    vnet: ''\n  - address: ''\n    connectionStatus: disconnected\n    connectionType: bridged\n    label: ethernet1");
 Check(n.Length==2&&n[0].Mode=="nat"&&n[0].Live&&!n[1].Live,"adapter mapping");
 Check(Nic.IP("ip: '192.168.56.128'")=="192.168.56.128"&&Nic.IP("ip: ''")=="","tools");
 Check(Nic.Gateway("ip = 192.168.56.2/24\ndevice = vmnet8","192.168.56.128")=="192.168.56.2"&&Nic.Gateway("ip = 192.168.56.2/24","198.51.100.42")=="","gateway");
 Check(!Forward.Valid("0.0.0.0","1","192.168.1.3","20")&&!Forward.Valid("127.0.0.1","-1","1.2.3.4","8080")&&!Forward.Valid("127.0.0.1","20","localhost","1"),"unsafe");
 Check(!Forward.Valid("127.0.0.1","55","127.0.0.1","55")&&!Forward.Valid("127.0.0.1","55","1.1.1.1","65536"),"loop");
 Check(Forward.Valid("192.0.2.10","18080","192.168.56.128","8080"),"valid");
 string state="nat";bool live=true;int errors=0;
 Func<Task<Nic>> get=()=>Task.FromResult(new Nic{Id="ethernet0",Mode=state,Live=live,Mac=""});
 Func<bool,Task> link=x=>{live=x;return Task.FromResult(0);};
 Func<string,Task> set=x=>{Check(!live,"disconnect first");state=x;return Task.FromResult(0);};
 Nic.Change(n[0],"hostonly",get,link,set).GetAwaiter().GetResult();
 Check(live&&state=="hostonly","hot");
 try{Nic.Change(get().Result,"nat",get,x=>{if(x&&state=="nat")throw new Exception("reconnect failed");return link(x);},set).GetAwaiter().GetResult();}catch{errors++;}
 Check(errors==1&&live&&state=="hostonly","rollback");
 try{Nic.Change(n[0],"bridged",get,link,set).GetAwaiter().GetResult();}catch{errors++;}
 Check(errors==2&&live&&state=="hostonly","stale");
 Console.WriteLine("IP / gateway / multiple adapters / hot switch / rollback / stale state / port validation OK");
 }
}


