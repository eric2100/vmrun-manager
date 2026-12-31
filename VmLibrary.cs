using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

// This component only reads VM paths. It never edits a VM or opens a password store.
sealed class VmLibrary {
 readonly string folder,vmware,documents,hidden;
 public readonly string Catalog;
 static readonly StringComparer Eq=StringComparer.OrdinalIgnoreCase;
 public VmLibrary(string dir,string app,string docs){
  folder=dir;vmware=app;documents=docs;
  Catalog=Path.Combine(dir,"machines.txt");hidden=Path.Combine(dir,"excluded.txt");
 }
 static string Normalize(string raw){
  try{
   string path=raw.Trim().Trim('"');
   if(!Regex.IsMatch(path,@"^[A-Za-z]:[\\/]")||path.Substring(2).Contains(":")||
      !path.EndsWith(".vmx",StringComparison.OrdinalIgnoreCase)||path.IndexOfAny(Path.GetInvalidPathChars())>=0)return null;
   return Path.GetFullPath(path);
  }catch(ArgumentException){return null;}catch(NotSupportedException){return null;}catch(IOException){return null;}
 }
 public static bool InProgress(string path){
  return path!=null&&Regex.IsMatch(path,@"(?i)(?:^|[\\/])VM-[^\\/]+\.partial[\\/]");
 }
 static bool Local(string path){
  if(path==null||InProgress(path))return false;
  try{
   var type=new DriveInfo(Path.GetPathRoot(path)).DriveType;
   return (type==DriveType.Fixed||type==DriveType.Removable)&&File.Exists(path)&&
     (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
  }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 static string[] ReadOptional(string file){
  try{
   var lines=File.ReadAllLines(file);
   if(lines.Length>0&&lines[0].StartsWith(".encoding",StringComparison.OrdinalIgnoreCase)){
    var enc=Regex.Match(lines[0],"\"([^\"]+)\"");
    if(enc.Success)lines=File.ReadAllLines(file,Encoding.GetEncoding(enc.Groups[1].Value));
   }
   return lines;
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
  return new string[0];
 }
 static string[] Dirs(string parent,string pattern){
  try{return Directory.GetDirectories(parent,pattern).Where(Plain).ToArray();}
  catch(IOException){}catch(UnauthorizedAccessException){}
  return new string[0];
 }
 static bool Plain(string dir){
  try{return Directory.Exists(dir)&&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0;}
  catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 public List<string> Discover(Func<string> running,Action unavailable=null){
  var found=new List<string>();
  try{found.AddRange(running().Split('\n'));}
  catch(Exception ex){
   if(!(ex is IOException||ex is TimeoutException||ex is System.ComponentModel.Win32Exception))throw;
   if(unavailable!=null)unavailable();
  }
  foreach(string dir in Dirs(Path.GetDirectoryName(folder),"*-VMwareManager"))
   found.AddRange(ReadOptional(Path.Combine(dir,"machines.txt")));
  if(vmware!="")foreach(string file in new[]{"inventory.vmls","preferences.ini"}){
   foreach(var line in ReadOptional(Path.Combine(vmware,file))){
    var match=Regex.Match(line,@"(?i)^\s*(?:vmlist\d+\.config|pref\.mruVM\d+\.filename)\s*=\s*""([^""]+\.vmx)""\s*$");
    if(match.Success)found.Add(match.Groups[1].Value);
   }
  }
  if(documents!="")foreach(string name in new[]{"Virtual Machines","My Virtual Machines"}){
   string dir=Path.Combine(documents,name);
   if(!Plain(dir))continue;
   foreach(string sub in new[]{dir}.Concat(Dirs(dir,"*"))){
    try{found.AddRange(Directory.GetFiles(sub,"*.vmx"));}
    catch(IOException){}catch(UnauthorizedAccessException){}
   }
  }
  return found.Select(Normalize).Where(Local).Distinct(Eq).ToList();
 }
 static string[] Read(string file){return File.Exists(file)?File.ReadAllLines(file):new string[0];}
 static void Save(string file,IEnumerable<string> entries){
  var next=entries.ToArray();
  if(next.SequenceEqual(Read(file)))return;
  string tmp=file+"."+Guid.NewGuid().ToString("N");
  File.WriteAllLines(tmp,next,new UTF8Encoding(false));
  if(File.Exists(file))File.Replace(tmp,file,file+".bak");else File.Move(tmp,file);
 }
 public List<string> Visible(){
  return Read(Catalog).Where(x=>!InProgress(x)&&File.Exists(x)).Distinct(Eq).ToList();
 }
 public List<string> Merge(IEnumerable<string> found){return Update(found,null,false);}
 public void Change(string path,bool add){
  if(add&&InProgress(path))throw new IOException("Unfinished disk operation.");
  Update(new string[0],path,add);
 }
 List<string> Update(IEnumerable<string> found,string change,bool add){
  Directory.CreateDirectory(folder);
  using(var lease=new FileStream(Catalog+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){
   var original=Read(Catalog);
   var records=original.ToList();
   var known=new HashSet<string>(original.Select(Normalize),Eq);
   var skipped=new HashSet<string>(Read(hidden),Eq);
   if(change!=null){
    if(add){skipped.Remove(change);if(known.Add(change))records.Add(change);}
    else{skipped.Add(change);records.RemoveAll(p=>Eq.Equals(p,change)||Eq.Equals(Normalize(p),change));}
    Save(hidden,skipped.OrderBy(s=>s,Eq));
   }
   foreach(var raw in found){
    var p=Normalize(raw);
    if(Local(p)&&!skipped.Contains(p)&&known.Add(p))records.Add(p);
   }
   if(!records.SequenceEqual(original))Save(Catalog,records);
   return records.Where(x=>!InProgress(x)&&File.Exists(x)).Distinct(Eq).ToList();
  }
 }
}
