using System;
using System.Linq;
class Test2 {
 static void Check(bool b){if(!b)throw new Exception("failed");}
 public static void Main(){
 Check(Data.Parse("listHostNetworks","Total host networks: 1\nINDEX NAME TYPE DHCP SUBNET MASK\n8 vmnet8 nat true 192.168.56.0 255.255.255.0").Single()[0]=="vmnet8");
 Check(Data.Parse("listProcessesInGuest",@"pid=52, owner=ACME\admin, cmd=C:\Program Files\a.exe").Single()[0]=="52");
 Check(Data.Parse("listDirectoryInGuest","Total files: 2\n資料 夾\nread me.txt").Count==2);
 Check(Data.Parse("listPortForwardings","Total port forwardings: 0").Count==0);
 Check(Data.Parse("listPortForwardings","TCP 1234 192.168.1.2 99 App test").Single()[3]=="99");
 Check(Data.Parse("listSnapshots","Total snapshots: 2\nroot\n  child").Last()[0]=="  child");
 Check(!Data.Valid("主機埠","65536")&&!Data.Valid("客體 IP","999.1.2.3")&&Data.Valid("客體埠","65535"));
 Check(Data.Global("list")&&!Data.Global("listSnapshots")&&Data.Global("deletePortForwarding"));
 Check(!Data.ReadOnly("deleteVM")&&!Data.ReadOnly("writeVariable")&&Data.ReadOnly("listSnapshots"));
 Check(Data.Join(@"C:\tmp","one two.txt")==@"C:\tmp\one two.txt");
 Console.WriteLine("V2 tests passed");
 }
}
