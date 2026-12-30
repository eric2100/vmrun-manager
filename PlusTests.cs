using System;
using System.IO;
using System.Linq;
class PlusTests {
 static void Check(bool b){if(!b)throw new Exception("check failed");}
 public static void Main(){
  string p=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".vmx");
  try {
   Check(Kit.Commands.Length==47 && Kit.Commands.Select(x=>x.Split('|')[1]).Distinct().Count()==47);
   Check(Kit.Valid(2,4096,2)&&!Kit.Valid(3,4096,2)&&!Kit.Valid(0,0,0)&&!Kit.Valid(2,513,1));
   Check(Kit.Args("a b \"quoted\"").Contains("\\\""));
   Check(Kit.Args(@"C:\").EndsWith("\\\\\""));
   File.WriteAllText(p,"memsize = \"512\"\r\nnumvcpus = \"2\"\r\n");
   Check(Kit.Offline(p,"Total running VMs: 0",false));
   Check(!Kit.Offline(p,"Total running VMs: 1\n"+p,false)&&!Kit.Offline(p,"",false)&&!Kit.Offline(p,"Total running VMs: 0",true));
   string token=Guid.NewGuid().ToString();
   Kit.Save(p,token);
   Check(Kit.Read(p)==token&&!File.ReadAllText(Kit.Key(p)).Contains(token)&&Kit.Read(p+"2")==null);
   File.WriteAllText(Kit.Key(p),"damaged");Check(Kit.Read(p)==null);
   Kit.Clear(p);Check(Kit.Read(p)==null);
   Console.WriteLine("catalog, quoting, offline guard, CPU, RAM, DPAPI roundtrip/isolation/corruption/forget OK");
  }finally{if(File.Exists(p))File.Delete(p);Kit.Clear(p);File.Delete(Kit.Key(p)+".skip");}
 }
}
