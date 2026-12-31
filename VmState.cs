using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Parse once per poll. A malformed or partial list is not evidence of shutdown.
sealed class VmState {
 readonly HashSet<string> running=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 public static VmState Parse(string output){
  var lines=(output??"").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
  if(lines.Length==0)return null;
  var header=Regex.Match(lines[0].Trim(),@"^Total running VMs:\s*(\d+)$",RegexOptions.CultureInvariant);
  int count;
  if(!header.Success||!int.TryParse(header.Groups[1].Value,out count)||count!=lines.Length-1)return null;
  var state=new VmState();
  for(int i=1;i<lines.Length;i++){
   string p=lines[i].Trim();
   if(!Regex.IsMatch(p,@"^(?:[a-zA-Z]:[\\/]|\\\\).+\.vmx$",RegexOptions.IgnoreCase))return null;
   try{if(!state.running.Add(Path.GetFullPath(p)))return null;}
   catch(Exception e){if(!(e is IOException||e is ArgumentException||e is NotSupportedException))throw;return null;}
  }
  return state;
 }
 public bool Active(string path){return running.Contains(Path.GetFullPath(path));}
 public bool Offline(string path){
  try{
   if(Active(path)||!File.Exists(path))return false;
   foreach(var line in File.ReadLines(path)){
    if(!Regex.IsMatch(line,@"^\s*checkpoint\.vmState\s*=",RegexOptions.IgnoreCase))continue;
    if(line.Substring(line.IndexOf('=')+1).Trim()!="\"\"")return false;
   }
   foreach(var item in Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(path))){
    if(Regex.IsMatch(item,@"\.(lck|vmss|vmem)$",RegexOptions.IgnoreCase))return false;
   }
   return true;
  }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
}
