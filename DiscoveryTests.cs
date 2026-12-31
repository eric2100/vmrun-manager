using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
class DiscoveryTests {
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 static int Main(){
  var root=Path.Combine(Path.GetTempPath(),"vm-discovery-"+Guid.NewGuid().ToString("N"));
  try{
   var local=Directory.CreateDirectory(Path.Combine(root,"Local")).FullName;
   var app=Directory.CreateDirectory(Path.Combine(root,"Roaming","VMware")).FullName;
   var docs=Directory.CreateDirectory(Path.Combine(root,"Docs")).FullName;
   var db=new VmLibrary(Path.Combine(local,"VmrunManager"),app,docs);
   Func<string,string> vm=x=>{var p=Path.Combine(root,x+".vmx");Directory.CreateDirectory(Path.GetDirectoryName(p));File.WriteAllText(p,"displayName = \"Lab\"");return p;};
   string live=vm("active"),old=vm("legacy"),inv=vm("資料 庫"),recent=vm("recent"),standard=vm(@"Docs\Virtual Machines\Offline\Offline"),missing=Path.Combine(root,"missing.vmx");
   var legacy=Path.Combine(Directory.CreateDirectory(Path.Combine(local,"Lab-VMwareManager")).FullName,"machines.txt");
   File.WriteAllLines(legacy,new[]{old,live.ToUpperInvariant(),missing,"broken","bad.exe"});
   string backup=File.ReadAllText(legacy);
   File.WriteAllLines(Path.Combine(app,"inventory.vmls"),new[]{"vmlist3.config = \""+inv+"\"","vmlist4.config = \""+old+"\""});
   File.WriteAllLines(Path.Combine(app,"preferences.ini"),new[]{"pref.mruVM0.filename = \""+recent+"\""});
   var detected=db.Discover(()=>"Total running VMs: 1\n"+live);
   Check(db.Discover(()=>{throw new TimeoutException();}).Contains(standard),"timeout: lost defaults");
   var incomplete=vm(@"Docs\Virtual Machines\VM-compact-demo.partial\unfinished");
   Check(!db.Discover(()=>incomplete).Contains(incomplete),"unfinished disk imported");
   var paths=db.Merge(detected);
   Check(paths.Count==5&&new[]{live,old,inv,recent,standard}.All(p=>paths.Contains(p,StringComparer.OrdinalIgnoreCase)),"fresh discovery");
   Check(File.ReadAllText(legacy)==backup,"legacy changed");
   db.Change(old,false);
   Check(!db.Merge(detected).Contains(old),"removed returned");
   db.Change(old,true);
   Check(db.Merge(detected).Count==5,"manual restore");
   File.Move(old,old+".off");
   Check(db.Merge(db.Discover(()=>{throw new IOException();})).Count==4,"offline");
   Check(File.ReadAllLines(db.Catalog).Contains(old),"offline entry dropped");
   File.Move(old+".off",old);
   Check(db.Merge(new string[0]).Count==5,"offline restore");
   Check(File.Exists(db.Catalog+".bak"),"backup");
   var solo=new VmLibrary(Path.Combine(root,"empty","app"),"", "");
   Check(solo.Merge(solo.Discover(()=>"Total running VMs: 1\n"+live)).Single()==live,"running only");
   Check(solo.Merge(new[]{@"\\server\share\file.vmx",legacy,"relative.vmx"}).Count==1,"invalid path");
   Console.WriteLine("Discovery: inventory, legacy, preferences, running, default folder, dedup, offline, restore, backup OK");
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{if(Directory.Exists(root))Directory.Delete(root,true);}
 }
}
