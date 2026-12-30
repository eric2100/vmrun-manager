using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
partial class Manager{
 void TestInternet(){ProbeWithReport(null);}
 void ProbeWithReport(Action<string> report){
  if(current==null||busy)return;
  bool remember=false;
  try{
   string name=Ask(PortText("在虛擬機內測試","Test inside VM","在虚拟机内测试"),PortText("輸入虛擬機的 Windows 帳號。透過 VMware Tools 讀取預設閘道並測試 https://example.com，不儲存登入密碼。","Enter the Windows guest account. VMware Tools will read the default gateway and test https://example.com. Your login password is not saved.","输入虚拟机的 Windows 账号。通过 VMware Tools 读取默认网关并测试 https://example.com，不保存登录密码。"),false,ref remember,false);
   if(String.IsNullOrWhiteSpace(name)||name.StartsWith("-")||name.IndexOfAny(new[]{'\r','\n','"'})>=0)return;
   var gp=Ask(Lang.T("客體登入"),name+Lang.T(" 的客體密碼（不儲存）"),true,ref remember,false);
   if(String.IsNullOrEmpty(gp))return;
   Execute(async vm=>{
    probeResult=testedGateway="";ShowAdapter();
    string pass=await Unlock(vm,false);
    await GetNetwork(vm,pass);
    var id="vmrun31-"+Guid.NewGuid().ToString("N")+".txt";
    string local=Path.Combine(Folder,id);
    string remote=@"C:\Users\Public\"+id;
    Func<string,string[],Task<string>> run=(v,args)=>InvokeTool(Run,"-T ws -gu "+Kit.Args(name)+" "+v+" "+Kit.Args(vm.FilePath)+" "+String.Join(" ",args.Select(Kit.Args)),pass,gp);
    string script=@"$ErrorActionPreference='Stop';$gw='';$ip='';$ok=0;try{$n=Get-NetIPConfiguration | Where-Object {$_.IPv4DefaultGateway -and $_.NetAdapter.Status -eq 'Up'} | Sort-Object {$_.IPv4DefaultGateway.RouteMetric+$_.NetIPv4Interface.InterfaceMetric} | Select-Object -First 1;$gw=$n.IPv4DefaultGateway.NextHop;$ip=$n.IPv4Address[0].IPAddress;[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12;$r=Invoke-WebRequest -UseBasicParsing -Uri 'https://example.com/' -Method Head -TimeoutSec 10;if($r.StatusCode -eq 200){$ok=1}}catch{};[IO.File]::WriteAllText('"+remote+"',($ip+'|'+$gw+'|'+$ok))";
    bool created=false;Exception failure=null;
    try{
     await run("runProgramInGuest",new[]{@"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe","-NoProfile","-NonInteractive","-Command",script});
     created=true;
     await run("CopyFileFromGuestToHost",new[]{remote,local});
     var data=File.ReadAllText(local).Trim().Split('|');
     if(data.Length!=3||!new[]{"1","0"}.Contains(data[2]))throw new IOException(Lang.T("未傳回內容。"));
     if(Forward.Address(data[0]))guestIp=data[0];
     if(Forward.Address(data[1]))testedGateway=data[1];
     probeIp=guestIp;probeResult=(data[2]=="1"?PortText("可上網","Online","可以上网"):PortText("HTTPS 未通過","HTTPS test failed","HTTPS 未通过"))+"  ·  "+DateTime.Now.ToString("HH:mm:ss");
     ShowAdapter();Status(probeResult);if(report!=null)report("IPv4   "+guestIp+"   "+gatewayLabel.Text+"   "+gatewayText.Text+"   "+probeResult);
    }catch(Exception ex){failure=ex;}finally{
     if(File.Exists(local))File.Delete(local);
    }
    if(created)await run("deleteFileInGuest",new[]{remote});
    if(failure!=null)throw failure;
   });
  }catch(OperationCanceledException){Status(Lang.T("已取消。"));}
 }
}
