using System;
using System.IO;
using System.Linq;
class LanguageTests{
 static void Check(bool ok,string key){if(!ok)throw new Exception(key);}
 public static void Main(){
  string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
  try{
   Lang.Load(path);Check(Lang.Index==0&&!Lang.Dark,"defaults");
   File.WriteAllText(path,"oops");Lang.Load(path);Check(Lang.Index==0&&!Lang.Dark,"invalid");
   for(int i=0;i<3;i++)foreach(bool dark in new[]{false,true}){
    Lang.Index=i;Lang.Dark=dark;Lang.Save(path);Lang.Index=0;Lang.Dark=false;Lang.Load(path);
    Check(Lang.Index==i&&Lang.Dark==dark,"round trip");
    Check(Lang.T("虛擬機")==new[]{"虛擬機","Virtual machines","虚拟机"}[i],"VM");
    Check(Lang.T("掛起")==new[]{"儲存執行狀態","Suspend","挂起"}[i],"suspend");
    Check(Lang.T("vmrun.exe -T ws list")=="vmrun.exe -T ws list","raw");
    foreach(var s in Kit.Commands){var a=s.Split('|');Check(Lang.T(a[2]).Length>0,"name");if(i==1)Check(Lang.T(a[2]).All(c=>c<128),a[1]);}
   }
   Console.WriteLine("6 profiles, defaults, malformed preferences, 47 actions, raw text OK");
  }finally{if(File.Exists(path))File.Delete(path);}
 }
}
