using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

sealed partial class WatchStore {
 readonly string root;
 public WatchStore(string directory){root=directory;}
 string FileAt(string name){return Path.Combine(root,name);}
 public bool Installed{get{return File.Exists(FileAt("VmrunMonitor.exe"));}}
 public bool Wants(string kind){
  return kind=="gui"?!File.Exists(FileAt("gui.muted")):File.Exists(FileAt(kind+".alert"));
 }
 public void Choose(string kind,bool value){
  if(!new[]{"gui","start","stop","preview","recovery"}.Contains(kind))throw new ArgumentException();
  Directory.CreateDirectory(root);
  string path=FileAt(kind=="gui"?"gui.muted":kind+".alert");
  if(value!=(kind=="gui"))File.WriteAllText(path,"1");else File.Delete(path);
 }
 public bool Enabled(string key){return !File.Exists(FileAt(key+".off"));}
 public void Set(string key,bool enabled){
  if(key!="monitor"&&key!="telegram")throw new ArgumentException();
  Directory.CreateDirectory(root);
  if(enabled)File.Delete(FileAt(key+".off"));
  else File.WriteAllText(FileAt(key+".off"),"off");
 }
 public string State{
  get{
   try{
    string path=FileAt("state.txt");
    if(!Installed||(DateTime.UtcNow-File.GetLastWriteTimeUtc(path)).TotalSeconds>25)return "";
    using(var r=new StreamReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))){
     var s=r.ReadLine().Split(' ');
     int pid;
     if(s.Length!=2||!int.TryParse(s[1],out pid))return "";
     using(var p=System.Diagnostics.Process.GetProcessById(pid)){
      if(!p.ProcessName.Equals("VmrunMonitor",StringComparison.OrdinalIgnoreCase))return "";
     }
     return s[0];
    }
   }catch(Exception){return "";}
  }
 }
 public bool Live{get{return State!="";}}
 public static string Row(string line){
  int start=line.IndexOf(" vmware.exe {",StringComparison.Ordinal);
  if(start<0||line.Length>4096)return null;
  try{
   var fields=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(line.Substring(start+12));
   return String.Format("{0}    {1}  (PID {2})   →   vmware.exe  (PID {3})",fields["time"],fields["parent"],fields["ppid"],fields["pid"]);
  }catch(Exception){return null;}
 }
 public string[] Read(){
  var rows=new List<string>();
  for(int i=0;i<=3&&rows.Count<100;i++){
   string path=FileAt("watch.log"+(i==0?"":"."+i));
   if(!File.Exists(path))continue;
   using(var r=new StreamReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))){
    rows.AddRange(r.ReadToEnd().Split('\n').Reverse().Select(Row).Where(x=>x!=null).Take(100-rows.Count));
   }
  }
  return rows.ToArray();
 }
}
