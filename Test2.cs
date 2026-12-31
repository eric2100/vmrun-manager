using System;
using System.Linq;
class Test2 {
 static void Check(bool b){if(!b)throw new Exception("failed");}
 public static void Main(){
 Check(Data.Parse("listHostNetworks","Total host networks: 1\nINDEX NAME TYPE DHCP SUBNET MASK\n8 vmnet8 nat true 192.168.56.0 255.255.255.0").Single()[0]=="vmnet8");
 Check(Data.Parse("listProcessesInGuest",@"pid=52, owner=ACME\admin, cmd=C:\Program Files\a.exe").Single()[0]=="52");
 Check(Data.Parse("listDirectoryInGuest","Total files: 2\n資料 夾\nread me.txt").Count==2);
 var names=new[]{"  plan.txt ","INDEX NAME","----.csv","Protocol Host","Host port test","Total files: 1"};
 Check(Data.Parse("listDirectoryInGuest","Total files: 6\r\n"+String.Join("\r\n",names)+"\r\n").Select(r=>r[0]).SequenceEqual(names));
 Check(Data.Parse("listDirectoryInGuest","  a.txt\n").Single()[0]=="  a.txt");
 foreach(var text in new[]{"Total files: 1\nalpha\nbeta","Total files: 2\nalpha\nalpha"}){
  try{Data.Parse("listDirectoryInGuest",text);throw new Exception("ambiguous guest directory");}
  catch(System.IO.InvalidDataException){}
 }
 Check(Data.Join("/home/guest","  plan.txt ")=="/home/guest/  plan.txt ");
 Check(Data.Parse("listPortForwardings","Total port forwardings: 0").Count==0);
 Check(Data.Parse("listPortForwardings","TCP 1234 192.168.1.2 99 App test").Single()[3]=="99");
 var existing=new[]{"UDP","18080","192.0.2.11","8080","99"};
 string before="Total port forwardings: 1\nUDP 18080 192.0.2.11 8080 99";
 Check(Data.RuleUnchanged(before,"udp","18080",existing));
 Check(!Data.RuleUnchanged(before.Replace(".11",".12"),"udp","18080",existing));
 Check(!Data.RuleUnchanged(before,"udp","18080",null));
 Check(!Data.RuleUnchanged("Total port forwardings: 0","udp","18080",existing));
 Check(!Data.RuleUnchanged("Total port forwardings: 1\nunknown row","udp","18080",null));
 Check(Data.RuleUnchanged(before,"tcp","18080",null));
 var update=new[]{"vmnet8","udp","18080","192.0.2.11","8080","99"};
 Check(Data.RuleApplied(before,update,false));
 Check(!Data.RuleApplied(before.Replace("8080 99","8081 99"),update,false));
 Check(!Data.RuleApplied(before.Replace("8080 99","8080 98"),update,false));
 Check(!Data.RuleApplied(before,update,true));
 Check(Data.RuleApplied("Total port forwardings: 0",update,true));
 Check(!Data.RuleApplied("",update,true));
 Check(!Data.Valid("主機埠","+18080")&&!Data.Valid("主機埠","18080 "));
 Check(Data.Parse("listSnapshots","Total snapshots: 2\nroot\n  child").Last()[0]=="  child");
 Check(!Data.Valid("主機埠","65536")&&!Data.Valid("客體 IP","999.1.2.3")&&Data.Valid("客體埠","65535"));
 Check(Data.Global("list")&&!Data.Global("listSnapshots")&&Data.Global("deletePortForwarding"));
 Check(!Data.ReadOnly("deleteVM")&&!Data.ReadOnly("writeVariable")&&Data.ReadOnly("listSnapshots"));
 Check(Data.Join(@"C:\tmp","one two.txt")==@"C:\tmp\one two.txt");
 Console.WriteLine("V2 tests passed");
 }
}
