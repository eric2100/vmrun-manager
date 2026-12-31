using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Collections.Generic;
using System.Text.RegularExpressions;
static class Data {
 public static bool Global(string v){return v=="list"||v=="downloadPhotonVM"||v=="listHostNetworks"||v.Contains("PortForwarding");}
 public static bool ReadOnly(string v){return v.StartsWith("list")||v.Contains("ExistsInGuest")||v=="readVariable"||v=="getGuestIPAddress"||v=="checkToolsState";}
 public static string Join(string folder,string item){
  if(Path.IsPathRooted(item))return item;
  return folder.StartsWith("/")?folder.TrimEnd('/')+"/"+item:Path.Combine(folder,item);
 }
 public static bool Valid(string k,string s){
  int n;IPAddress ip;
  if(k.EndsWith("埠"))return int.TryParse(s,out n)&&n>0&&n<65536&&Regex.IsMatch(s,@"\A[0-9]+\z");
  if(k=="程序 ID")return int.TryParse(s,out n)&&n>0;
  if(k=="客體 IP")return Regex.IsMatch(s,@"^\d+\.\d+\.\d+\.\d+$")&&IPAddress.TryParse(s,out ip);
  if(k=="網路名稱")return Regex.IsMatch(s,@"^vmnet\d+$",RegexOptions.IgnoreCase);
  return !String.IsNullOrWhiteSpace(s);
 }
 public static List<string[]> Parse(string verb,string raw){
  var rows=new List<string[]>();
  if(verb=="listDirectoryInGuest"){
   // Only the first line can be a count. Everything else is a filename.
   using(var input=new StringReader(raw)){
    string line;bool first=true;
    int count=-1;
    var names=new HashSet<string>(StringComparer.Ordinal);
    const string invalid="Ambiguous directory listing";
    while((line=input.ReadLine())!=null){
     var header=first?Regex.Match(line,@"^Total files(?: in directory)?:\s*(\d+)\s*$",RegexOptions.IgnoreCase):Match.Empty;
     first=false;
     if(header.Success){
      if(!int.TryParse(header.Groups[1].Value,out count))throw new InvalidDataException(invalid);
     }else if(line.Length!=0){
      if(!names.Add(line))throw new InvalidDataException(invalid);
      rows.Add(new[]{line});
     }
    }
    if(count>=0&&rows.Count!=count)throw new InvalidDataException(invalid);
   }
   return rows;
  }
  foreach(string orig in raw.Replace("\r","").Split('\n')){
   string s=orig.Trim();
   if(s.Length==0||Regex.IsMatch(s,@"^(Total .*?:\s*\d+|INDEX\s+NAME|Protocol\s+Host|Host port\s+|[-=]{4})",RegexOptions.IgnoreCase))continue;
   var cols=Regex.Split(s,@"\s+");
   if(verb=="listHostNetworks"&&cols.Length>=6&&Regex.IsMatch(cols[0],@"^\d+$"))rows.Add(cols.Skip(1).Take(5).ToArray());
   else if(verb=="listProcessesInGuest"){
    Match m=Regex.Match(s,@"^pid\s*=\s*(\d+),\s*owner\s*=\s*(.*?),\s*cmd\s*=\s*(.*)$",RegexOptions.IgnoreCase);
    if(m.Success)rows.Add(new[]{m.Groups[1].Value,m.Groups[2].Value,m.Groups[3].Value});
   }else if(verb=="listPortForwardings"){
    var m=Regex.Match(s,@"^(?:\d+\s+)?(tcp|udp)\s+(\d+)\s+([\d.]+)\s+(\d+)\s*(.*)$",RegexOptions.IgnoreCase);
    if(m.Success)rows.Add(m.Groups.Cast<Group>().Skip(1).Select(g=>g.Value).ToArray());
   }else if(verb=="listSnapshots")rows.Add(new[]{orig.TrimEnd()});
   else if(verb=="list")rows.Add(new[]{s});
  }
  return rows;
 }
 public static bool SameRuleKey(string[] rule,string protocol,string port){
  return String.Equals(rule[0],protocol,StringComparison.OrdinalIgnoreCase)&&rule[1].TrimStart('0')==port.TrimStart('0');
 }
 public static bool RuleUnchanged(string raw,string protocol,string port,string[] expected){
  var rows=Parse("listPortForwardings",raw);
  int count=-1,seen=0;
  foreach(var line in raw.Split('\n').Select(s=>s.Trim())){
   if(line==""||Regex.IsMatch(line,@"^(INDEX\s+NAME|Protocol\s+Host|Host port\s+|[-=]{4})",RegexOptions.IgnoreCase))continue;
   var header=Regex.Match(line,@"^Total port forwardings:\s*(\d+)$",RegexOptions.IgnoreCase);
   if(header.Success){
    if(count!=-1||!int.TryParse(header.Groups[1].Value,out count))return false;
   }else seen++;
  }
  if(seen!=rows.Count||(count==-1?seen==0:count!=seen))return false;
  var matches=rows.Where(r=>SameRuleKey(r,protocol,port)).ToArray();
  return expected==null?matches.Length==0:matches.Length==1&&SameRuleKey(expected,protocol,port)&&matches[0].Skip(2).SequenceEqual(expected.Skip(2));
 }
 public static bool RuleApplied(string raw,IList<string> args,bool deleted){
  string[] expected=deleted?null:new[]{args[1],args[2],args[3],args[4].TrimStart('0'),args.Count>5?args[5].Trim():""};
  return RuleUnchanged(raw,args[1],args[2],expected);
 }
 public static Dictionary<string,string> Config(string file){
  var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  var encoding=System.Text.Encoding.UTF8;
  if(File.ReadLines(file).Take(2).Any(l=>l.ToLowerInvariant().Contains("big5")))encoding=System.Text.Encoding.GetEncoding(950);
  foreach(string l in File.ReadLines(file,encoding)){
   int pos=l.IndexOf('=');
   if(pos<1)continue;
   var key=l.Substring(0,pos).Trim();
   if(Regex.IsMatch(key,@"^(ethernet\d+|sharedFolder\d+|(?:nvme|sata|scsi|ide)\d+(?::\d+)?|usb|sound|floppy\d+|serial\d+|svga|mks)\.(present|enabled|hostPath|guestName|readAccess|writeAccess|fileName|deviceType|connectionType|vnet|startConnected|virtualDev|enable3d|graphicsMemoryKB|readOnly)$",RegexOptions.IgnoreCase))
    d[key]=l.Substring(pos+1).Trim().Trim('"');
  }
  return d;
 }
}
