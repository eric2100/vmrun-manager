using System;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Collections.Generic;
using System.Text;
static class Lang {
 public static int Index;
 public static bool Dark;
 public static readonly Dictionary<string,string[]> Words=new Dictionary<string,string[]>();
 static Lang(){
  using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Labels.tsv"),Encoding.UTF8)){
   while(!r.EndOfStream){
    var a=r.ReadLine().Replace("\\n","\n").Split('\t');
    if(a.Length!=4||a.Any(string.IsNullOrEmpty))throw new InvalidDataException("Labels.tsv");
    Words.Add(a[0],a.Skip(1).ToArray());
   }
  }
 }
 public static string T(string key){string[] values;return Words.TryGetValue(key,out values)?values[Index]:key;}
 public static void Load(string path){
  Index=0;Dark=false;
  try{
   if(!File.Exists(path))return;
   string s=File.ReadAllText(path);
   if(s.Length==2&&s[0]>='0'&&s[0]<='2'&&(s[1]=='0'||s[1]=='1')){Index=s[0]-'0';Dark=s[1]=='1';}
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 public static void Save(string path){
  var tmp=path+Guid.NewGuid().ToString("N");
  try{File.WriteAllText(tmp,Index.ToString()+(Dark?"1":"0"));
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
