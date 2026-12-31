using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;

class MigrationTests {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static int Main(){
  string root=Path.Combine(Path.GetTempPath(),Path.GetRandomFileName());
  root=Path.Combine(root,new string('x',Math.Max(1,119-root.Length)));
  try{
   var old=Directory.CreateDirectory(Path.Combine(root,"Legacy-VMwareManager")).FullName;
   var dest=Directory.CreateDirectory(Path.Combine(root,"VmrunManager")).FullName;
   var vm=Path.Combine(root,"Lab 測試.vmx");
   File.WriteAllText(vm,"encryption.keySafe = \"test\"");
   string name=Path.GetFileName(Kit.Key(vm)),from=Path.Combine(old,name),to=Path.Combine(dest,name);
   Func<bool> migrate=()=>Kit.ImportKey(vm,root);
   Check(!migrate(),"missing");
   File.WriteAllText(from,"bad");
   Check(!migrate()&&!File.Exists(to),"corruption");
   byte[] id;
   using(var h=SHA256.Create())id=h.ComputeHash(Encoding.UTF8.GetBytes(vm.ToUpperInvariant()));
   var clear=Guid.NewGuid().ToByteArray();
   File.WriteAllBytes(from,ProtectedData.Protect(clear,new byte[]{1},DataProtectionScope.CurrentUser));
   Check(!migrate()&&!File.Exists(to),"wrong entropy");
   var valid=ProtectedData.Protect(Encoding.UTF8.GetBytes(Guid.NewGuid().ToString()),id,DataProtectionScope.CurrentUser);
   File.WriteAllBytes(from,valid);
   Check(migrate()&&File.ReadAllBytes(to).SequenceEqual(valid),"ciphertext transfer");
   File.WriteAllText(to,"leave untouched");
   Check(!migrate()&&File.ReadAllText(to)=="leave untouched","no overwrite");
   Kit.ForgetKey(to);
   Check(!migrate()&&!File.Exists(to)&&File.ReadAllBytes(from).SequenceEqual(valid),"forget and restart");
   File.Delete(to+".skip");
   File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(Path.Combine(root,"Other-VMwareManager")).FullName,name),valid);
   Check(!migrate()&&!File.Exists(to),"ambiguous");
   Console.WriteLine("Migration OK: absent, corrupt, path binding, DPAPI copy, no overwrite, forget, ambiguous");
   return 0;
  }catch(Exception e){Console.WriteLine(e.Message);return 1;}
  finally{if(Directory.Exists(root))Directory.Delete(root,true);Directory.Delete(Path.GetDirectoryName(root));}
 }
}
