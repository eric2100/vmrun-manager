using System;
using System.IO;
using System.Reflection;
class UpdateTests{
 static void Check(bool x){if(!x)throw new Exception("update regression");}
 static void Reject(Action f){try{f();}catch(InvalidDataException){return;}throw new Exception("accepted unsafe update");}
 static void Main(){
  var here=new Version(3,3,7,0);
  string digest=new string('a',64);
  string json="{\"tag_name\":\"v3.3.10\",\"draft\":false,\"prerelease\":false,\"assets\":[{\"name\":\"Vmrun3310.exe\",\"id\":10,\"size\":12345,\"digest\":\"sha256:"+digest+"\"}]}";
  var next=ReleaseInfo.Parse(json,here);
  Check(next.Version==new Version(3,3,10,0)&&next.Hash==digest);
  Check(ReleaseInfo.Parse(json,next.Version)==null&&ReleaseInfo.Parse(json,new Version(4,0,0,0))==null);
  Reject(()=>ReleaseInfo.Parse(json.Replace("false","true"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("v3.3.10","v3.3.10-beta"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("Vmrun","../Vmrun"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace(digest,"bad"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("12345","999999999"),here));
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  string target=Path.Combine(dir,"Manager test.exe"),candidate=target+".new",data=Path.Combine(dir,"machines.txt");
  File.WriteAllText(data,"unchanged");File.WriteAllText(target,"old");File.WriteAllText(candidate,"bad");
  Reject(()=>ReleaseInfo.Verify(candidate,next.Version,digest));
  string self=Assembly.GetExecutingAssembly().Location;
  Reject(()=>ReleaseInfo.Verify(self,here,ReleaseInfo.Sha(self)));
  Check(!ReleaseInfo.Swap(target,candidate,()=>false)&&File.ReadAllText(target)=="old");
  File.WriteAllText(candidate,"new");
  Check(ReleaseInfo.Swap(target,candidate,()=>true)&&File.ReadAllText(target)=="new"&&File.ReadAllText(target+".previous")=="old");
  Check(File.ReadAllText(data)=="unchanged");
  foreach(string file in new[]{target,candidate,target+".previous",data})if(File.Exists(file))File.Delete(file);
  Directory.Delete(dir);Console.WriteLine("Update: versions, invalid releases, hash, identity, rollback, replacement, data preservation OK");
 }
}