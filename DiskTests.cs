using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;

class DiskTests {
 static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Block(Action a){try{a();}catch(IOException){return;}throw new Exception("guard failed");}
 static void Cancelled(Action a){try{a();}catch(OperationCanceledException){return;}throw new Exception("cancellation ignored");}
 static string Hash(string p){using(var h=SHA256.Create())using(var s=File.OpenRead(p))return Convert.ToBase64String(h.ComputeHash(s));}
 static void GuardCopy(string root,string vm,string disk){
  var dest=Directory.CreateDirectory(Path.Combine(root,"Virtual Machines")).FullName;
  string data=Path.Combine(Path.GetDirectoryName(vm),"data.bin");
  File.WriteAllBytes(data,new byte[2097152]);
  File.WriteAllText(disk,"# Disk DescriptorFile\nRW 4096 FLAT \"data.bin\" 0");
  string original=Hash(data);
  Action<string,string,string> unexpected=(tool,dir,arg)=>{throw new Exception("unexpected disk tool");};
  int onlineChecks=0;
  Block(()=>DiskLab.Work(Path.Combine(root,"unavailable.vmx"),disk,dest,"check",0,0,()=>{onlineChecks++;return false;},s=>{},invoke:unexpected));
  Assert(onlineChecks==1,"VM state must be checked before scanning source files");
  Block(()=>DiskLab.Work(vm,disk,Path.GetDirectoryName(vm),"check",0,0,()=>true,s=>{},invoke:unexpected));
  Block(()=>DiskLab.Work(vm,disk,dest,"check",0,0,()=>false,s=>{},invoke:unexpected));
  Block(()=>DiskLab.Work(vm,disk,dest,"expand",0,0,()=>true,s=>{},invoke:unexpected));
  Block(()=>DiskLab.Work(vm,disk,dest,"convert",0,9,()=>true,s=>{},invoke:unexpected));
  foreach(string item in new[]{"test.lck","other.vmss","memory.vmem","state.vmsn","old-000003.vmdk"}){
   string p=Path.Combine(Path.GetDirectoryName(vm),item);
   File.WriteAllText(p,"");
   Block(()=>DiskLab.Work(vm,disk,dest,"repair",0,0,()=>true,s=>{},invoke:unexpected));
   File.Delete(p);
  }
  int attempts=0;
  Block(()=>DiskLab.Work(vm,disk,dest,"check",0,0,()=>++attempts==1,s=>{},invoke:unexpected));
  Assert(attempts==2,"expected offline check after copying");
  long bytes=DiskLab.Scan(vm).Bytes;
  Action<string,string,string> fail=(tool,dir,arg)=>{throw new IOException("simulated tool failure");};
  Block(()=>DiskLab.Work(vm,disk,dest,"check",0,0,()=>true,s=>{},invoke:fail));
  using(var cancel=new CancellationTokenSource()){
   long reported=0;
   Cancelled(()=>DiskLab.Work(vm,disk,dest,"check",0,0,()=>true,s=>{},cancel.Token,
    (done,total)=>{if(done>0){reported=done;cancel.Cancel();}},fail));
   Assert(reported>0&&reported<bytes*2,"cancel midway through copying");
  }
  string config=File.ReadAllText(vm);
  File.AppendAllText(vm,"\nvtpm.present = \"TRUE\"");
  Block(()=>DiskLab.Work(vm,disk,dest,"check",0,0,()=>true,s=>{},invoke:unexpected));
  bool warned=false;
  Block(()=>DiskLab.Work(vm,disk,dest,"backup",0,0,()=>true,s=>{warned|=s.Contains("vTPM");},invoke:fail));
  Assert(warned,"vTPM backup must warn about unchecked disk chain");
  using(var cancel=new CancellationTokenSource()){
   int commands=0;
   Cancelled(()=>DiskLab.Work(vm,disk,dest,"backup",0,0,()=>true,s=>{},cancel.Token,null,(tool,cwd,arg)=>{
    Assert(++commands==1&&arg.StartsWith("a "),"archive command after cancellation");
    cancel.Cancel();
   }));
   Assert(commands==1,"unexpected vTPM tool sequence");
  }
  bool tested=false;
  Block(()=>DiskLab.Work(vm,disk,dest,"backup",0,0,()=>true,s=>{},invoke:(tool,cwd,arg)=>{
   Assert(tool==DiskLab.Zip,"encrypted disk chain must not be modified");
   if(arg.StartsWith("a "))File.WriteAllText(Path.Combine(Path.GetDirectoryName(cwd),"Lab.7z"),"bad archive");
   else if(arg.StartsWith("t ")){tested=true;throw new IOException("archive verification failed");}
  }));
  Assert(tested,"archive must be tested before publishing");
  File.WriteAllText(vm,config);
  foreach(string folder in Directory.GetDirectories(dest)){
   Assert(Directory.GetFiles(folder,"*.vmx").Length==0,"incomplete VM visible to discovery");
   Assert(folder.EndsWith(".partial"),"failed copy published");
  }
  Assert(Hash(data)==original,"source changed on interruption");
  long last=0;bool checkedClone=false;
  string job=DiskLab.Work(vm,disk,dest,"check",0,0,()=>Kit.Offline(vm,"Total running VMs: 0",false),s=>{},CancellationToken.None,
   (done,total)=>{Assert(total==2*bytes&&done>=last&&done<=total,"copy + verify progress");last=done;},
   (tool,cwd,arg)=>{
    Assert(cwd.StartsWith(dest)&&arg.StartsWith("-e ")&&arg.Contains(cwd),"tool must check only the staged copy");
    Assert(Directory.GetDirectories(dest).All(x=>x.EndsWith(".partial")),"published before checking tool");
    checkedClone=true;
   });
  Assert(checkedClone&&last==bytes*2&&File.Exists(Path.Combine(job,"Lab.vmx")),"verified job not published");
  Assert(Hash(Path.Combine(job,"data.bin"))==original,"copy mismatch");
  using(var cancel=new CancellationTokenSource(400)){
   Cancelled(()=>DiskLab.Run(typeof(DiskTests).Assembly.Location,root,"--sleep",cancel.Token));
  }
  try{DiskLab.Run(typeof(DiskTests).Assembly.Location,root,"--sleep",CancellationToken.None,250);throw new Exception("timeout ignored");}
  catch(TimeoutException){}
  File.Delete(data);File.Delete(disk);
 }
 static int Main(string[] args){
  if(args.SequenceEqual(new[]{"--sleep"})){Thread.Sleep(5000);return 0;}
  string temp=Path.GetFullPath(Path.GetTempPath());
  string root=Path.Combine(temp,"vm33-test-"+Guid.NewGuid().ToString("N"));
  try{
   string src=Directory.CreateDirectory(Path.Combine(root,"Lab VM")).FullName;
   string vm=Path.Combine(src,"Lab.vmx"), disk=Path.Combine(src,"test.vmdk");
   File.WriteAllText(vm,"scsi0:0.present = \"TRUE\"\nscsi0:0.fileName = \"test.vmdk\"");
   File.WriteAllText(disk,"# Disk DescriptorFile\nRW 10 FLAT \"..\\outside.vmdk\" 0");
   Block(()=>DiskLab.Scan(vm));
   File.Delete(disk);
   Block(()=>DiskLab.Scan(vm));
   GuardCopy(root,vm,disk);
   if(args.Length==0||args.SequenceEqual(new[]{"--guards"})){Console.WriteLine("Disk guards passed");return 0;}
   Assert(args.SequenceEqual(new[]{"--integration"}),"Use --guards or --integration");
   Assert(File.Exists(DiskLab.Tool),"VMware tools required for integration");
   DiskLab.Run(DiskLab.Tool,root,"-c -s 64MB -a lsilogic -t 2 seed.vmdk");
   var seed=Path.Combine(root,"seed-flat.vmdk");
   byte[] sample=new byte[4096];new Random(33).NextBytes(sample);
   using(var f=File.OpenWrite(seed)){f.Position=4096;f.Write(sample,0,sample.Length);}
   DiskLab.Run(DiskLab.Tool,root,"-r seed.vmdk -t 0 "+Kit.Args(disk));
   var before=Hash(disk);
   var m=DiskLab.Scan(vm);
   Assert(m.Disks.Length==1&&m.Capacity(disk)==64L*1024*1024,"capacity");
   Func<string,string> work=a=>DiskLab.Work(vm,disk,root,a,96,1,()=>true,Console.WriteLine);
   Block(()=>DiskLab.Work(vm,disk,src,"compact",0,0,()=>true,Console.WriteLine));
   Block(()=>DiskLab.Work(vm,disk,root,"compact",0,0,()=>false,Console.WriteLine));
   Block(()=>DiskLab.Work(vm,disk,root,"expand",1,0,()=>true,Console.WriteLine));
   Block(()=>DiskLab.Work(vm,disk,root,"convert",1,9,()=>true,Console.WriteLine));
   Block(()=>work("unknown"));
   File.WriteAllText(vm+".lck","");Block(()=>work("compact"));File.Delete(vm+".lck");
   File.WriteAllText(Path.Combine(src,"Lab.vmss"),"");Block(()=>work("compact"));File.Delete(Path.Combine(src,"Lab.vmss"));
   File.WriteAllText(Path.Combine(src,"Lab.vmsn"),"");Block(()=>work("compact"));File.Delete(Path.Combine(src,"Lab.vmsn"));
   File.WriteAllText(Path.Combine(src,"Lab.vmsd"),"snapshot.numSnapshots = \"0\"");
   File.WriteAllText(Path.Combine(src,"Lab.nvram"),"sample");
   foreach(string op in new[]{"check","defrag","compact","repair","expand","convert","slim","backup","portable"}){
    var dest=work(op);
    Assert(Hash(disk)==before&&Directory.GetFiles(src).Length==4,"source changed");
    var target=Path.Combine(dest,"test.vmdk");
    if(op=="expand")Assert(m.Capacity(target)==96L*1024*1024,"expand");
    if(op=="convert")Assert(File.Exists(Path.Combine(dest,"converted-s001.vmdk")),"split");
    if(op=="backup"||op=="portable")Assert(File.Exists(Path.Combine(dest,"Lab.7z")),"archive missing");
    if(op=="slim"){
     DiskLab.Run(DiskLab.Tool,root,"-r "+Kit.Args(target)+" -t 2 restored.vmdk");
     Assert(Hash(seed)==Hash(Path.Combine(root,"restored-flat.vmdk")),"payload");
     Console.WriteLine("PASS flat payload SHA-256");
    }
    if(op=="portable"){
     var restore=Directory.CreateDirectory(Path.Combine(root,"unpack")).FullName;
     DiskLab.Run(DiskLab.Zip,restore,"x "+Kit.Args(Path.Combine(dest,"Lab.7z")));
     foreach(string f in Directory.GetFiles(src))Assert(Hash(f)==Hash(Path.Combine(restore,Path.GetFileName(f))),"unpack");
     Console.WriteLine("PASS extracted archive SHA-256");
    }
    Console.WriteLine("PASS "+op);
   }
   File.AppendAllText(vm,"\nencryption.keySafe = \"dummy\"");Block(()=>work("slim"));
   Console.WriteLine("Isolated disk tests passed. "+root);
   return 0;
  }catch(Exception ex){Console.WriteLine(ex.Message);return 1;}
  finally{
   if(!args.Contains("--integration")&&Directory.Exists(root)&&Path.GetFullPath(root).StartsWith(temp,StringComparison.OrdinalIgnoreCase)
    &&Path.GetFileName(root).StartsWith("vm33-test-"))Directory.Delete(root,true);
  }
 }
}
