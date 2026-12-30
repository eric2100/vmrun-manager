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
  Console.WriteLine("Transfer OK");
 }
}