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
  Func<int,string> beta=n=>json.Replace("3.3.10","3.3.10-beta."+n).Replace("3310.exe","3310-beta."+n+".exe").Replace("\"prerelease\":false","\"prerelease\":true");
  var same=new Version(3,3,10,0);
  string list="["+beta(2)+","+beta(10)+"]";
  Check(ReleaseInfo.Choose(list,here,0,false)==null);
  var best=ReleaseInfo.Choose(list,here,0,true);
  Check(best.Label=="3.3.10 Beta 10"&&best.Url.Contains("v3.3.10-beta.10/Vmrun3310-beta.10.exe?"));
  Check(ReleaseInfo.Choose(list,same,0,true)==null);
  Check(ReleaseInfo.Choose(list,same,10,true)==null);
  Check(ReleaseInfo.Choose(list,same,2,true).BetaNumber==10);
  Check(ReleaseInfo.Choose("["+beta(10)+","+json+"]",here,0,true).BetaNumber==0);
  Check(ReleaseInfo.Choose("["+json+"]",same,10,false).BetaNumber==0);
  Check(ReleaseInfo.Choose("["+json+"]",new Version(3,4,0,0),1,false)==null);
  Check(ReleaseInfo.Choose("["+beta(0)+","+beta(2).Replace("false","true")+","+beta(10).Replace("true","false")+"]",here,0,true)==null);
  Reject(()=>ReleaseInfo.Choose("["+beta(10).Replace("3310-beta.10.exe","3310.exe")+"]",here,0,true));
  var next=ReleaseInfo.Parse(json,here);
  Check(next.Version==new Version(3,3,10,0)&&next.Hash==digest);
  Check(ReleaseInfo.Parse(json,next.Version,true).Version==next.Version);
  Check(ReleaseInfo.Parse(json,next.Version)==null&&ReleaseInfo.Parse(json,new Version(4,0,0,0))==null);
  Reject(()=>ReleaseInfo.Parse(json.Replace("false","true"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("v3.3.10","v3.3.10-beta"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("Vmrun","../Vmrun"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace(digest,"bad"),here));
  Reject(()=>ReleaseInfo.Parse(json.Replace("12345","999999999"),here));
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  Check(!ReleaseInfo.AcceptsBeta(dir));
  ReleaseInfo.SetBeta(dir,true);Check(ReleaseInfo.AcceptsBeta(dir));
  ReleaseInfo.SetBeta(dir,false);Check(!ReleaseInfo.AcceptsBeta(dir));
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