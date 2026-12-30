using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Microsoft.Win32;
class Nic{
 public string Id,Mode,Network,Mac; public bool Live;
 public static string Field(string s,string key){
  return Regex.Match(s,@"(?im)^[ \t]*(?:-[ \t]+)?"+Regex.Escape(key)+@":[ \t]*['""]?([^'""\r\n]*)").Groups[1].Value.Trim();
 }
 public static Nic[] Parse(string raw){
  return Regex.Split(raw,@"(?m)^[ \t]*-[ \t]+(?=\w+:)").Select(s=>new Nic{Id=Field(s,"label"),Mode=Field(s,"connectionType"),Live=Field(s,"connectionStatus")=="connected",Network=Field(s,"vnet"),Mac=Field(s,"generatedAddress")}).Where(x=>Regex.IsMatch(x.Id,@"^ethernet\d+$")).ToArray();
 }
 public static string IP(string text){
  var ip=Field(text,"ip");return Forward.Address(ip)?ip:"";
 }
 public static string Gateway(string text,string ip){
  var m=Regex.Match(text,@"(?im)^[ \t]*ip\s*=\s*([\d.]+)/(\d+)");
  int bits;if(!m.Success||!int.TryParse(m.Groups[2].Value,out bits)||bits<1||bits>30||!Forward.Address(ip)||!Forward.Address(m.Groups[1].Value))return "";
  var a=IPAddress.Parse(ip).GetAddressBytes();var b=IPAddress.Parse(m.Groups[1].Value).GetAddressBytes();
  for(int i=0;i<bits;i++)if(((a[i/8]^b[i/8])&(128>>(i%8)))!=0)return "";
  return m.Groups[1].Value;
 }
 public static bool Standard(string mode){return new[]{"bridged","nat","hostonly"}.Contains(mode);}
 public static async Task Change(Nic before,string mode,Func<Task<Nic>> get,Func<bool,Task> link,Func<string,Task> set){
  if(before==null||!Standard(mode)||!Standard(before.Mode)||!Regex.IsMatch(before.Id,@"^ethernet\d+$")||before.Mode==mode)throw new ArgumentException("Adapter / mode");
  var now=await get();
  if(now.Id!=before.Id||now.Live!=before.Live||now.Mode!=before.Mode||now.Mac!=before.Mac)throw new IOException("Adapter state changed. Refresh first.");
  Exception fail=null;
  try{
   if(before.Live)await link(false);
   await set(mode);
   if(before.Live)await link(true);
   now=await get();
   if(now.Mode!=mode||now.Live!=before.Live||now.Id!=before.Id)throw new IOException("Adapter verification failed.");
  }catch(Exception e){fail=e;}
  if(fail==null)return;
  try{
   now=await get();if(now.Id!=before.Id||now.Mac!=before.Mac)throw new IOException("Adapter changed");
   if(now.Mode!=before.Mode){
    if(now.Live)await link(false);
    await set(before.Mode);
   }
   now=await get();if(now.Live!=before.Live)await link(before.Live);
   now=await get();if(now.Mode!=before.Mode||now.Live!=before.Live)throw new IOException("Rollback not confirmed.");
  }catch(Exception e){throw new IOException("Rollback failed: "+e.Message,fail);}
  throw new IOException("Original network restored. "+fail.Message,fail);
 }
}
class Forward{
 public string From,Port,To,Target;
 public string Source{get{return From+":"+Port;}}
 public string Destination{get{return To+":"+Target;}}
 public static bool Address(string ip){
  IPAddress a;
  return ip!=null&&Regex.IsMatch(ip,@"^\d{1,3}(\.\d{1,3}){3}$")&&IPAddress.TryParse(ip,out a)&&a.ToString()==ip&&a.GetAddressBytes()[0]>0&&a.GetAddressBytes()[0]<224;
 }
 static bool Number(string s){int n;return int.TryParse(s,out n)&&n>0&&n<=65535&&n.ToString()==s;}
 public static bool Valid(string a,string b,string c,string d){
  return Address(a)&&Number(b)&&Address(c)&&Number(d)&&!(a==c&&b==d);
 }
 public static Forward[] List(){
  var result=new List<Forward>();
  using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PortProxy\v4tov4\tcp")){
   if(key!=null)foreach(string name in key.GetValueNames()){
    var left=name.Split('/');var right=Convert.ToString(key.GetValue(name)).Split('/');
    if(left.Length==2&&right.Length==2)result.Add(new Forward{From=left[0],Port=left[1],To=right[0],Target=right[1]});
   }
  }
  return result.ToArray();
 }
 public string Args(string verb){
  if(!Valid(From,Port,To,Target)||!new[]{"add","set","delete"}.Contains(verb))throw new ArgumentException("Invalid IPv4 or TCP port");
  return "interface portproxy "+verb+" v4tov4 listenaddress="+From+" listenport="+Port+(verb=="delete"?"":" connectaddress="+To+" connectport="+Target)+" protocol=tcp";
 }
}
