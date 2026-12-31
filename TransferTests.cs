using System;
using System.IO;
class TransferTests {
 static void Check(bool ok){if(!ok)throw new Exception("Transfer test failed");}
 static void Main(){
  Check(Transfer.Target("100.64.1.2","5900")=="100.64.1.2::5900");
  foreach(var s in new[]{"-config","1.2.3.4 -foo","::","", "0.0.0.0","1.2.3"})Check(Transfer.Target(s,"5900")==null);
  foreach(var p in new[]{"0","65536","-5","5900 -pass"})Check(Transfer.Target("127.0.0.1",p)==null);
  foreach(var d in new[]{"", @"\\server\share", @"C:\", @"..\test", @"C:\a\..\b", @"C:\bad:ads"}) Check(!Transfer.Local(d));
  var temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
  Check(Transfer.Local(temp)&&!Directory.Exists(temp));
  try{Transfer.Create(temp);Transfer.Create(temp);Check(Directory.Exists(temp));}finally{if(Directory.Exists(temp))Directory.Delete(temp);}
  Check(Transfer.Copy(true,false)=="CopyFileFromHostToGuest"&&Transfer.Copy(false,true)=="CopyFileFromGuestToHost"&&Transfer.Copy(true,true)==null);
  Check(!Transfer.ConsoleMode(new string[0])&&!Transfer.ConsoleMode(new[]{"1.2.3.4","5900"}));
  Check(Transfer.ConsoleMode(new[]{"1.2.3.4","5900","console"}));
  Check(!Transfer.ConsoleMode(new[]{"1.2.3.4","5900","invalid"}));
  Check(Transfer.Endpoint(new[]{"100.65.0.1","5908","ultra"})=="100.65.0.1::5908");
  Check(Transfer.Endpoint(new[]{"-config","5900"})==null);
  Check(Transfer.Banner("RFB 003.008\n")&&!Transfer.Banner("RFB invalid\n")&&!Transfer.Banner("HTTP 200 OK"));
  Check(Transfer.PrivatePeer("100.64.1.2")&&Transfer.PrivatePeer("192.168.42.7")&&!Transfer.PrivatePeer("8.8.8.8")&&!Transfer.PrivatePeer("*"));
  Check(Transfer.OnlySource("192.0.2.7/255.255.255.255","192.0.2.7"));
  Check(Transfer.OnlySource("192.0.2.7","192.0.2.7"));
  Check(!Transfer.OnlySource("192.0.2.7/24","192.0.2.7"));
  Check(!Transfer.OnlySource("192.0.2.7,192.0.2.8","192.0.2.7"));
  Check(Transfer.IncludesPort("5900-6000,7000",5908)&&!Transfer.IncludesPort("5900,7000",5908));
  Check(Transfer.IncludesPort("*",5910));
  Console.WriteLine("Transfer OK");
 }
}
