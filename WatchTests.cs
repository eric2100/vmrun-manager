using System;
using System.IO;
class WatchTests{
 static void Check(bool ok){if(!ok)throw new Exception("watch regression");}
 static void Main(){
  string d=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  try{
   var a=new WatchStore(d);
   Check(a.Wants("gui")&&!a.Wants("start")&&!a.Wants("stop")&&!a.Wants("preview")&&!a.Wants("recovery"));
   a.Choose("gui",false);a.Choose("stop",true);
   Check(!a.Wants("gui")&&a.Wants("stop")&&!a.Wants("start"));
   a.Choose("gui",true);a.Choose("stop",false);
   Check(!a.Installed);
   Check(!a.Configured);
   Check(!WatchStore.Valid("bad","123"));
   string fake="123456789:"+new string('z',35);
   Check(WatchStore.Valid(fake,"-10000001234")&&!WatchStore.Valid(fake,"0")&&!WatchStore.Valid(fake,"abc"));
   Check(!WatchStore.Valid(fake+"/sendMessage","12")&&!WatchStore.Valid(fake,"1\n"));
   a.Save(fake,"-10000001234");
   Check(a.Configured&&a.Credentials()[0]==fake&&a.Credentials()[1]=="-10000001234");
   Check(!File.ReadAllText(Path.Combine(d,"telegram.bin")).Contains(fake));
   a.Save("","1234");Check(a.Credentials()[0]==fake&&a.Credentials()[1]=="1234");
   File.WriteAllText(Path.Combine(d,"telegram.bin"),"bad");
   Check(!a.Configured);
   a.Save(fake,"1234");
   Check(a.Enabled("monitor")&&a.Enabled("telegram"));
   a.Set("telegram",false);Check(!a.Enabled("telegram")&&a.Enabled("monitor"));
   a.Set("monitor",false);a.Set("telegram",true);Check(!a.Enabled("monitor")&&a.Enabled("telegram"));
   a.Set("monitor",true);
   Check(WatchStore.Row("bad vmware.exe {")==null);
   var row=WatchStore.Row("2027 vmware.exe {\"time\":\"2027-01-01 10:00:00\",\"pid\":42,\"ppid\":7,\"parent\":\"example.exe\",\"secret\":\"hidden\"}");
   Check(row.Contains("example.exe")&&row.Contains("42")&&!row.Contains("hidden"));
   Check(WatchStore.Row("2027 listening vmware.exe pid=1")==null);
   Check(!a.Live);
   Console.WriteLine("Watch toggles, stale status, filtered history OK");
  }finally{Directory.Delete(d,true);}
 }
}
