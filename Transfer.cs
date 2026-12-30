using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
static class Transfer {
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