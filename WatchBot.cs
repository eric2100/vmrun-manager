using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;

sealed partial class WatchStore {
 public static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VmrunManager","Monitor");
 public static bool Valid(string token,string chat){
  long n;
  return Regex.IsMatch(token??"",@"\A[1-9][0-9]{3,18}:[A-Za-z0-9_-]{25,100}\z")&&
   Regex.IsMatch(chat??"",@"\A-?[1-9][0-9]{0,18}\z")&&long.TryParse(chat,out n);
 }
 public bool Configured{get{try{return Credentials()!=null;}catch{return false;}}}
 public string[] Credentials(){
  var plain=ProtectedData.Unprotect(File.ReadAllBytes(FileAt("telegram.bin")),null,DataProtectionScope.CurrentUser);
  try{
   var fields=Encoding.UTF8.GetString(plain).Split('\n');
   if(fields.Length!=2||!Valid(fields[0],fields[1]))throw new InvalidDataException();
   return fields;
  }finally{Array.Clear(plain,0,plain.Length);}
 }
 public void Save(string token,string chat){
  if(String.IsNullOrEmpty(token))token=Credentials()[0];
  if(!Valid(token,chat))throw new ArgumentException();
  Directory.CreateDirectory(root);
  byte[] plain=Encoding.UTF8.GetBytes(token+"\n"+chat);
  try{Write("telegram.bin",ProtectedData.Protect(plain,null,DataProtectionScope.CurrentUser));}
  finally{Array.Clear(plain,0,plain.Length);}
 }
 void Write(string name,byte[] bytes){
  var path=FileAt(name);var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllBytes(tmp,bytes);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static bool Send(string[] config,string text){
  try{
   if(!Valid(config[0],config[1]))return false;
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   var req=(HttpWebRequest)WebRequest.Create("https://api.telegram.org/bot"+config[0]+"/sendMessage");
   req.Method="POST";req.AllowAutoRedirect=false;req.Timeout=12000;req.ReadWriteTimeout=12000;
   req.ContentType="application/x-www-form-urlencoded; charset=utf-8";
   byte[] data=Encoding.UTF8.GetBytes("chat_id="+config[1]+"&text="+Uri.EscapeDataString(text));
   req.ContentLength=data.Length;
   using(var s=req.GetRequestStream())s.Write(data,0,data.Length);
   using(var res=req.GetResponse())
   using(var r=new StreamReader(res.GetResponseStream())){
    var obj=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(r.ReadToEnd());
    return Object.Equals(obj["ok"],true);
   }
  }catch(WebException e){if(e.Response!=null)e.Response.Close();return false;}
   catch(Exception){return false;}
 }
}
