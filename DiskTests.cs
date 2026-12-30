using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

class DiskTests {
 static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Block(Action a){try{a();}catch(IOException){return;}throw new Exception("guard failed");}
 static string Hash(string p){using(var h=SHA256.Create())using(var s=File.OpenRead(p))return Convert.ToBase64String(h.ComputeHash(s));}
 static int Main(){
  try{
   string root=Path.Combine(Path.GetTempPath(),"vm33-test-"+Guid.NewGuid().ToString("N"));
   string src=Directory.CreateDirectory(Path.Combine(root,"Lab VM")).FullName;
   string vm=Path.Combine(src,"Lab.vmx"), disk=Path.Combine(src,"test.vmdk");
   File.WriteAllText(vm,"scsi0:0.present = \"TRUE\"\nscsi0:0.fileName = \"test.vmdk\"");
   File.WriteAllText(disk,"# Disk DescriptorFile\nRW 10 FLAT \"..\\outside.vmdk\" 0");
   Block(()=>DiskLab.Scan(vm));
   File.Delete(disk);
   Block(()=>DiskLab.Scan(vm));
   if(!File.Exists(DiskLab.Tool)){Console.WriteLine("guards only; VMware absent");return 0;}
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
 }
}