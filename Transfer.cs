using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
static class Transfer {
 public static bool OnlySource(string addresses,string ip){
  return addresses==ip||addresses==ip+"/32"||addresses==ip+"/255.255.255.255";
 }
 public static bool IncludesPort(string ports,int port){
  if(String.IsNullOrWhiteSpace(ports)||ports=="*")return true;
  foreach(string section in ports.Split(',')){
   var ends=section.Split('-');int first,last;
   if(!int.TryParse(ends[0],out first))continue;
   if(ends.Length==1&&port==first)return true;
   if(ends.Length==2&&int.TryParse(ends[1],out last)&&port>=first&&port<=last)return true;
  }
  return false;
 }
 public static bool ConsoleMode(string[] profile){return profile.Length>=3&&profile[2]=="console";}
 public static string Endpoint(string[] profile){return profile.Length<2?null:Target(profile[0],profile[1]);}
 public static bool Banner(string s){return Regex.IsMatch(s,@"\ARFB [0-9]{3}\.[0-9]{3}\n\z");}
 public static bool PrivatePeer(string s){
  if(Target(s,"5908")==null)return false;
  var a=IPAddress.Parse(s).GetAddressBytes();
  return a[0]==10||(a[0]==172&&a[1]>=16&&a[1]<=31)||(a[0]==192&&a[1]==168)||(a[0]==100&&a[1]>=64&&a[1]<=127);
 }
 public static string Target(string address,string port){
  int n;IPAddress ip;
  if(!IPAddress.TryParse(address,out ip)||ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork||
     ip.ToString()!=address||ip.GetAddressBytes()[0]==0||ip.GetAddressBytes()[0]>=224||
     !int.TryParse(port,out n)||n<1||n>65535)return null;
  return ip+"::"+n;
 }
 public static bool Local(string path){
  try{
   return Regex.IsMatch(path,@"^[a-zA-Z]:\\[^:]+$")&&Path.GetFullPath(path)==path&&
    new DriveInfo(path.Substring(0,3)).DriveType==DriveType.Fixed;
  }catch{return false;}
 }
 public static void Create(string path){
  if(!Local(path))throw new ArgumentException("Invalid local directory");
  Directory.CreateDirectory(path);
 }
 public static string Copy(bool fromHost,bool toHost){
  return fromHost==toHost?null:fromHost?"CopyFileFromHostToGuest":"CopyFileFromGuestToHost";
 }
}
