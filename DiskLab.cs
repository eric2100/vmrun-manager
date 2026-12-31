using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Threading;

sealed class DiskLab {
 public static readonly string Tool=Path.Combine(Machine.Root,"vmware-vdiskmanager.exe");
 public static readonly string Zip=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"7-Zip\7z.exe");
 public string[] Files,Disks;
 public bool Snap,Encrypted;
 public long Bytes;
 public static string L(string t,string e,string c){return Lang.Index==0?t:Lang.Index==1?e:c;}
 static void Require(bool ok,string msg){if(!ok)throw new IOException("! "+msg);}
 static string UnsafePath{get{return L("路徑或磁碟鏈不安全，僅支援獨立的本機資料夾。","Use a self-contained local folder. Unsafe path or chain.","路径或磁盘链不安全，仅支持独立的本地目录。");}}
 static void Local(string path){
  Require(Path.IsPathRooted(path)&&!path.StartsWith(@"\\")&&new DriveInfo(Path.GetPathRoot(path)).DriveType==DriveType.Fixed,UnsafePath);
  for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)
   Require(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)==0,UnsafePath);
 }
 static string Member(string root,string name){
  Require(!String.IsNullOrWhiteSpace(name)&&name==Path.GetFileName(name)&&name.IndexOfAny(Path.GetInvalidFileNameChars())<0&&!name.Contains("|")&&name.TrimEnd(' ','.')==name,UnsafePath);
  var p=Path.Combine(root,name);
  Require(File.Exists(p)&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0,UnsafePath+" "+name);
  return p;
 }
 static string Header(string p){
  using(var f=File.OpenRead(p))using(var r=new BinaryReader(f)){
   Require(f.Length>=4,UnsafePath);
   int n=65536;
   if(r.ReadUInt32()==0x564d444b){
    f.Position=28;long off=r.ReadInt64(),count=r.ReadInt64();
    Require(off>0&&off<f.Length/512&&count>0&&count<=2048,UnsafePath);
    f.Position=off*512;n=(int)count*512;
   }else f.Position=0;
   return Encoding.UTF8.GetString(r.ReadBytes(n)).Split('\0')[0];
  }
 }
 public string Kind(string p){return Regex.Match(Header(p),@"(?im)^createType\s*=\s*""([^""]+)""").Groups[1].Value;}
 public long Capacity(string p){
  return Regex.Matches(Header(p),@"(?im)^(?:RW|RDONLY|NOACCESS)\s+(\d+)\s+").Cast<Match>().Sum(m=>checked(long.Parse(m.Groups[1].Value)*512));
 }
 static void Chain(string p,HashSet<string> seen){
  Require(seen.Add(p),UnsafePath);
  string h=Header(p);int count=0;
  foreach(var line in h.Split('\n').Select(s=>s.Trim())){
   if(Regex.IsMatch(line,@"(?i)^parentFileNameHint")){
    var parent=Regex.Match(line,@"(?i)^parentFileNameHint\s*=\s*""([^""]+)""$");
    Require(parent.Success,UnsafePath);Chain(Member(Path.GetDirectoryName(p),parent.Groups[1].Value),seen);
   }
   if(!Regex.IsMatch(line,@"(?i)^(RW|RDONLY|NOACCESS)\s"))continue;
   var part=Regex.Match(line,@"(?i)^RW\s+\d+\s+(SPARSE|FLAT)\s+""([^""]+)""(?:\s+\d+)?$");
   Require(part.Success,UnsafePath);Member(Path.GetDirectoryName(p),part.Groups[2].Value);count++;
  }
  Require(count>0,UnsafePath);
 }
 public static DiskLab Scan(string vm){
  var dir=Path.GetDirectoryName(vm);Local(dir);
  var m=new DiskLab();m.Files=Directory.GetFiles(dir);
  Require(m.Files.Count(x=>x.EndsWith(".vmx",StringComparison.OrdinalIgnoreCase))==1&&File.Exists(vm),UnsafePath);
  Require(!Directory.EnumerateFileSystemEntries(dir).Any(x=>Regex.IsMatch(x,@"(?i)\.(lck|vmss|vmem)$")),L("請先正常關機，確認沒有鎖定或掛起。","Power off first. Lock or saved state detected.","请先正常关机，确认没有锁定或挂起。"));
  Require(!Directory.EnumerateDirectories(dir).Any(),L("含子目錄，無法確認完整性。","Subfolders are not supported.","包含子目录，无法确认完整性。"));
  foreach(var f in m.Files){Member(dir,Path.GetFileName(f));m.Bytes+=new FileInfo(f).Length;}
  string cfg=File.ReadAllText(vm);if(Regex.IsMatch(cfg,@"(?im)^\.encoding.*big5"))cfg=File.ReadAllText(vm,Encoding.GetEncoding(950));
  m.Encrypted=Machine.Load(vm).Encrypted||Regex.IsMatch(cfg,@"(?im)^\s*vtpm\.present\s*=\s*""TRUE""");
  m.Snap=m.Files.Any(p=>Regex.IsMatch(p,@"(?i)(\.vmsn|-\d{6}\.vmdk)$")||
    (p.EndsWith(".vmsd",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(File.ReadAllText(p),@"(?im)^\s*snapshot\.numSnapshots\s*=\s*""?[1-9]")));
  var disks=new List<string>();
  foreach(var line in cfg.Split('\n')){
   var a=Regex.Match(line,@"(?i)^\s*([^=]+?)\s*=\s*""?([^""]+)""?\s*$");
   if(!a.Success){Require(!Regex.IsMatch(line,@"(?i)\.vmdk"),UnsafePath);continue;}
   string k=a.Groups[1].Value,v=a.Groups[2].Value.Trim();
   if(Regex.IsMatch(k,@"(?i)^(workingDir|snapshotDirectory|suspend\.directory|checkpoint\.vmState)$")&&v!=""&&v!=".")throw new IOException(UnsafePath);
   if(Regex.IsMatch(k,@"(?i)^(nvram|extendedConfigFile)$")&&v!="")Member(dir,v);
   if(!k.EndsWith(".fileName",StringComparison.OrdinalIgnoreCase))continue;
   if(!v.EndsWith(".vmdk",StringComparison.OrdinalIgnoreCase)){Require(v.IndexOf(".vmdk",StringComparison.OrdinalIgnoreCase)<0,UnsafePath);continue;}
   var p=Member(dir,v);disks.Add(p);
   if(!m.Encrypted){
    var chain=new HashSet<string>(StringComparer.OrdinalIgnoreCase);Chain(p,chain);
    if(chain.Count>1)m.Snap=true;
   }
  }
  m.Disks=disks.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
  Require(m.Disks.Length>0||m.Encrypted&&m.Files.Any(x=>x.EndsWith(".vmdk",StringComparison.OrdinalIgnoreCase)),UnsafePath);
  return m;
 }
 public static string Run(string tool,string dir,string args,CancellationToken cancel=default(CancellationToken),int timeoutMs=24*60*60*1000){
  cancel.ThrowIfCancellationRequested();
  Require(File.Exists(tool),tool);
  var info=new ProcessStartInfo(tool,args){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true};
  var guard=new WaitGuard(cancel,timeoutMs);
  guard.BeforeStart();
  using(var p=Process.Start(info)){
   p.StandardInput.Close();var a=p.StandardOutput.ReadToEndAsync();var b=p.StandardError.ReadToEndAsync();
   guard.Wait(p);guard.Drain(p,a,b);cancel.ThrowIfCancellationRequested();
   string output=(a.Result+" "+b.Result).Trim();
   Require(p.ExitCode==0,Path.GetFileName(tool)+" ("+p.ExitCode+") "+output.Substring(0,Math.Min(output.Length,750)));
   return output;
  }
 }
 static byte[] Hash(Stream input,Stream copy,byte[] buffer,CancellationToken cancel,Action<int> advance){
  using(var h=SHA256.Create()){
   while(true){
    cancel.ThrowIfCancellationRequested();
    int n=input.Read(buffer,0,buffer.Length);
    if(n==0)break;
    if(copy!=null)copy.Write(buffer,0,n);
    h.TransformBlock(buffer,0,n,null,0);
    advance(n);
   }
   h.TransformFinalBlock(buffer,0,0);
   return h.Hash;
  }
 }
 public static string Size(long bytes){return (bytes/1048576.0).ToString("N2")+" MiB";}
 public static string Work(string vm,string disk,string root,string op,int mb,int type,Func<bool> offline,Action<string> log,
  CancellationToken cancel=default(CancellationToken),Action<long,long> progress=null,Action<string,string,string> invoke=null){
  cancel.ThrowIfCancellationRequested();
  Require(new[]{"check","defrag","compact","repair","expand","convert","slim","backup","portable"}.Contains(op),op);
  Require(offline(),L("無法確認已關機。","Offline status required.","无法确认已关机。"));
  cancel.ThrowIfCancellationRequested();
  var m=Scan(vm);Local(root);
  string src=Path.GetDirectoryName(vm);
  Require(!(Path.GetFullPath(root).TrimEnd('\\')+"\\").StartsWith(Path.GetFullPath(src).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase),UnsafePath);
  bool archive=op=="backup"||op=="portable";
  Require(!m.Encrypted||op=="backup",L("加密或 vTPM 僅支援原樣封存資料夾。","Encrypted or vTPM VM: folder backup only.","加密或 vTPM 仅支持原样备份目录。"));
  if(m.Encrypted)log(L("加密或 vTPM 備份僅驗證封存，無法驗證磁碟鏈。","Encrypted or vTPM backup: archive verification only. Disk chain cannot be verified.","加密或 vTPM 备份仅验证压缩包，无法验证磁盘链。"));
  Require(archive||op=="check"||!m.Snap,L("有快照，停止變更。","Snapshots detected. Changes blocked.","存在快照，停止修改。"));
  Require(archive||op=="slim"||m.Disks.Contains(disk),UnsafePath);
  Require(type>=0&&type<=3,"0–3");
  if(op=="expand")Require(mb>0&&mb<=8388608&&mb*1048576L>m.Capacity(disk),L("請輸入更大的容量（MiB）。","Enter a larger size in MiB.","请输入更大的容量（MiB）。"));
  if(op=="compact"||op=="slim")foreach(var f in op=="slim"?m.Disks:new[]{disk})
   Require(m.Kind(f).IndexOf("sparse",StringComparison.OrdinalIgnoreCase)>=0,L("預先配置磁碟請先轉為動態配置。","Convert preallocated disks to sparse first.","预分配磁盘请先转换为动态分配。"));
  if(invoke==null){
   Require(!archive||File.Exists(Zip),Zip);
   Require(m.Encrypted||File.Exists(Tool),Tool);
   invoke=(tool,cwd,args)=>Run(tool,cwd,args,cancel);
  }
  long extra=archive?m.Bytes:Math.Max(m.Disks.Max(x=>m.Capacity(x)),op=="expand"?mb*1048576L:0);
  Require(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace>checked(m.Bytes+extra+134217728L),L("目的磁碟空間不足。","Insufficient destination space.","目标磁盘空间不足。"));
  cancel.ThrowIfCancellationRequested();
  string job=Path.Combine(root,"VM-"+op+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
  // Keep every VMX below the discovery depth until the entire job passes verification.
  string stage=job+".partial";
  var work=Directory.CreateDirectory(Path.Combine(stage,"copy")).FullName;
  log(stage);
  var handles=new List<FileStream>();
  var buffer=new byte[1024*1024];
  long done=0,total=checked(m.Bytes*2);
  Action<int> advance=n=>{done+=n;if(progress!=null)progress(done,total);};
  try{
   foreach(var f in m.Files){
    cancel.ThrowIfCancellationRequested();
    handles.Add(new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read));
   }
   for(int i=0;i<m.Files.Length;i++){
    cancel.ThrowIfCancellationRequested();
    string dest=Path.Combine(work,Path.GetFileName(m.Files[i]));
    log((i+1)+"/"+m.Files.Length+"  "+Path.GetFileName(dest));
    byte[] source;
    using(var w=new FileStream(dest,FileMode.CreateNew,FileAccess.Write))source=Hash(handles[i],w,buffer,cancel,advance);
    using(var r=File.OpenRead(dest))Require(source.SequenceEqual(Hash(r,null,buffer,cancel,advance)),"SHA-256  "+dest);
   }
   cancel.ThrowIfCancellationRequested();
   Require(done==total&&offline()&&m.Files.OrderBy(s=>s).SequenceEqual(Scan(vm).Files.OrderBy(s=>s)),UnsafePath);
  }finally{foreach(var f in handles)f.Dispose();}
  var clone=Scan(Path.Combine(work,Path.GetFileName(vm)));
  Require(m.Encrypted==clone.Encrypted&&m.Snap==clone.Snap&&m.Disks.Select(Path.GetFileName).SequenceEqual(clone.Disks.Select(Path.GetFileName)),UnsafePath);
  Action<string,string,string> execute=(tool,cwd,args)=>{
   cancel.ThrowIfCancellationRequested();
   invoke(tool,cwd,args);
   cancel.ThrowIfCancellationRequested();
  };
  Action<string> run=args=>{log("vmware-vdiskmanager "+args);execute(Tool,work,args);};
  foreach(var p in clone.Disks){
   if(m.Encrypted)break;
   if(!archive&&op!="slim"&&Path.GetFileName(p)!=Path.GetFileName(disk))continue;
   string q=Kit.Args(p);
   if(op!="repair")run("-e "+q);
   if(op=="check"||archive)continue;
   if(op=="repair")run("-R "+q);
   if(op=="defrag"||op=="slim")run("-d "+q);
   if(op=="compact"||op=="slim")run("-k "+q);
   if(op=="expand")run("-x "+mb+"MB "+q);
   if(op=="convert"){
    Require(!Directory.GetFiles(work).Any(f=>Path.GetFileName(f).StartsWith("converted",StringComparison.OrdinalIgnoreCase)),UnsafePath);
    string next=Path.Combine(work,"converted.vmdk");
    run("-r "+q+" -t "+type+" "+Kit.Args(next));q=Kit.Args(next);
    Require(clone.Capacity(next)==clone.Capacity(p),UnsafePath);
   }
   run("-e "+q);
   if(op=="expand")Require(clone.Capacity(p)==mb*1048576L,UnsafePath);
  }
  if(archive){
   string path=Path.Combine(stage,Path.GetFileNameWithoutExtension(vm)+".7z");
   string q=Kit.Args(path);
   log("7z a  "+path);
   execute(Zip,work,"a -t7z -mx="+(op=="portable"?"9 -mmt=2":"3 -mmt=2")+" -sse "+q+" *");
   log("7z t  "+path);execute(Zip,stage,"t "+q);
   log("7z  "+Size(new FileInfo(path).Length)+"   Δ "+Size(new FileInfo(path).Length-m.Bytes));
  }
  long after=Directory.GetFiles(work).Sum(x=>new FileInfo(x).Length);
  if(!archive)log(Size(m.Bytes)+" → "+Size(after)+"   Δ "+Size(after-m.Bytes));
  cancel.ThrowIfCancellationRequested();
  Directory.Move(archive?stage:work,job);
  if(!archive){
   try{Directory.Delete(stage);}
   catch(IOException){}catch(UnauthorizedAccessException){}
  }
  return job;
 }
}
