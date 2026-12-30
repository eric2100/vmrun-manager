using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
static class Kit {
 public static readonly string[] Commands=@"電源|start|啟動|模式=nogui,gui
電源|stop|正常關機|模式=soft
電源|reset|正常重新啟動|模式=soft
電源|suspend|掛起至磁碟|模式=soft
電源|pause|暫停
電源|unpause|繼續
快照|listSnapshots|列出快照|?showTree
快照|snapshot|建立快照|快照名稱
快照|deleteSnapshot|刪除快照|快照名稱|?andDeleteChildren
快照|revertToSnapshot|還原快照|快照名稱
主機網路|listHostNetworks|列出主機網路
主機網路|listPortForwardings|列出連接埠轉送|網路名稱
主機網路|setPortForwarding|設定連接埠轉送|網路名稱|協定=tcp,udp|主機埠|客體 IP|客體埠|*說明
主機網路|deletePortForwarding|移除連接埠轉送|網路名稱|協定=tcp,udp|主機埠
客體程序|runProgramInGuest|執行程式|?-noWait|?-activeWindow|?-interactive|程式完整路徑|*參數（每行一項）
客體檔案|fileExistsInGuest|檢查檔案|客體檔案
客體檔案|directoryExistsInGuest|檢查資料夾|客體資料夾
共用資料夾|setSharedFolderState|修改共用|共用名稱|主機路徑|權限=readonly,writable
共用資料夾|addSharedFolder|新增共用|共用名稱|主機路徑
共用資料夾|removeSharedFolder|移除共用|共用名稱
共用資料夾|enableSharedFolders|啟用共用|?runtime
共用資料夾|disableSharedFolders|停用共用|?runtime
客體程序|listProcessesInGuest|列出程序
客體程序|killProcessInGuest|終止程序|程序 ID
客體程序|runScriptInGuest|執行腳本|直譯器路徑|腳本內容
客體檔案|deleteFileInGuest|刪除檔案|客體檔案
客體檔案|createDirectoryInGuest|建立資料夾|客體路徑
客體檔案|deleteDirectoryInGuest|刪除資料夾|客體路徑
客體檔案|CreateTempfileInGuest|建立暫存檔
客體檔案|listDirectoryInGuest|列出目錄|客體路徑
客體檔案|CopyFileFromHostToGuest|傳入虛擬機|主機檔案|客體檔案
客體檔案|CopyFileFromGuestToHost|從虛擬機複製|客體檔案|主機檔案
客體檔案|renameFileInGuest|重新命名|原路徑|新路徑
客體程序|typeKeystrokesInGuest|傳送按鍵|按鍵文字
裝置與畫面|connectNamedDevice|連接裝置|裝置名稱
裝置與畫面|disconnectNamedDevice|中斷裝置|裝置名稱
裝置與畫面|captureScreen|儲存螢幕截圖|主機檔案
變數|writeVariable|寫入變數|類型=guestVar,guestEnv,runtimeConfig|名稱|值
變數|readVariable|讀取變數|類型=guestVar,guestEnv,runtimeConfig|名稱
VMware Tools|getGuestIPAddress|查詢客體 IP|?-wait
虛擬機|list|列出執行中的虛擬機
虛擬機|upgradevm|升級虛擬硬體
VMware Tools|installTools|安裝 VMware Tools
VMware Tools|checkToolsState|檢查 Tools 狀態
虛擬機|deleteVM|刪除虛擬機及檔案
虛擬機|clone|複製虛擬機|新 VMX 路徑|方式=full,linked|*-snapshot=|*-cloneName=
虛擬機|downloadPhotonVM|下載 Photon 虛擬機|新虛擬機路徑".Replace("\r","").Split('\n');
 public static bool Valid(int c,int m,int cores){return c>=1&&c<=128&&cores>0&&c%cores==0&&m>=256&&m<=1048576&&m%4==0;}
 public static bool Offline(string p,string output,bool locked){
  var lines=output.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
  int n;
  return !locked&&lines.Length>0&&int.TryParse(lines[0].Split(':').Last(),out n)&&n==lines.Length-1&&!Machine.Running(p,output)&&!Directory.Exists(p+".lck")&&!File.Exists(p+".lck")&&!File.Exists(Path.ChangeExtension(p,".vmss"));
 }
 public static string Args(string s){
  if(s.Contains("\0"))throw new ArgumentException("參數無效");
  return "\""+Regex.Replace(s,@"(\\*)(""|$)",m=>new string('\\',m.Groups[1].Length*2)+(m.Groups[2].Length>0?"\\\"":""))+"\"";
 }
 static byte[] Id(string p){using(var sha=SHA256.Create())return sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(p).ToUpperInvariant()));}
 public static string Key(string p){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VmrunManager",BitConverter.ToString(Id(p))+".dpapi");}
 public static void Save(string p,string s){
  if(String.IsNullOrEmpty(s)||s.IndexOfAny(new[]{'\r','\n','\0'})>=0)throw new ArgumentException(Lang.T("密碼無效"));
  string path=Key(p),tmp=path+Guid.NewGuid().ToString("N");
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  byte[] b=Encoding.UTF8.GetBytes(s);
  try{File.WriteAllBytes(tmp,ProtectedData.Protect(b,Id(p),DataProtectionScope.CurrentUser));
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
  finally{Array.Clear(b,0,b.Length);if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static string Read(string p){
  if(!File.Exists(Key(p)))return null;
  try{var b=ProtectedData.Unprotect(File.ReadAllBytes(Key(p)),Id(p),DataProtectionScope.CurrentUser);
   try{return Encoding.UTF8.GetString(b);}finally{Array.Clear(b,0,b.Length);}}
  catch(CryptographicException){return null;}
 }
 static bool Regular(string p){
  return (File.GetAttributes(p)&FileAttributes.ReparsePoint)==0;
 }
 static FileStream Guard(string key){
  return new FileStream(key+".lock",FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose);
 }
 public static bool ImportKey(string p,string local=null){
  try{
   if(local==null)local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   string name=Path.GetFileName(Key(p)),dir=Path.Combine(local,"VmrunManager"),target=Path.Combine(dir,name);
   if(File.Exists(target)||File.Exists(target+".skip")||!File.Exists(p))return false;
   var matches=Directory.EnumerateDirectories(local,"*-VMwareManager")
    .Where(Regular).Select(d=>Path.Combine(d,name)).Where(File.Exists).Take(2).ToArray();
   if(matches.Length!=1||!Regular(matches[0]))return false;
   Directory.CreateDirectory(dir);
   if(!Regular(dir))return false;
   using(Guard(target)){
    if(File.Exists(target)||File.Exists(target+".skip"))return false;
    byte[] data;
    using(var s=File.OpenRead(matches[0])){
     if(s.Length==0||s.Length>65536)return false;
     using(var reader=new BinaryReader(s))data=reader.ReadBytes((int)s.Length);
    }
    // Validate the Windows account and VM path in memory. Copy only the original ciphertext.
    byte[] plain=ProtectedData.Unprotect(data,Id(p),DataProtectionScope.CurrentUser);
    try{
     if(plain.Length==0||plain.Any(x=>x==0||x==10||x==13))return false;
     new UTF8Encoding(false,true).GetCharCount(plain);
    }finally{Array.Clear(plain,0,plain.Length);}
    string tmp=target+"."+Guid.NewGuid().ToString("N");
    try{
     using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(data,0,data.Length);
     File.Move(tmp,target);
    }finally{if(File.Exists(tmp))File.Delete(tmp);}
    return true;
   }
  }catch(CryptographicException){}catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
  return false;
 }
 internal static void ForgetKey(string key){
  Directory.CreateDirectory(Path.GetDirectoryName(key));
  using(Guard(key)){
   if(!File.Exists(key+".skip"))using(File.Open(key+".skip",FileMode.CreateNew,FileAccess.Write)){}
   File.Delete(key);
  }
 }
 public static void Clear(string p){ForgetKey(Key(p));}
}
