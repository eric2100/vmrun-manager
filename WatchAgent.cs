using System;
using System.IO;
using System.Diagnostics;
using System.Management;
using System.Threading;
using System.Text;
using System.Web.Script.Serialization;
using System.Security.Principal;
using System.Reflection;

sealed partial class WatchStore {
 static string TaskName{get{return "VmrunManager-Monitor-"+WindowsIdentity.GetCurrent().User.Value;}}
 static dynamic TaskFolder(){
  dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
  scheduler.Connect();return scheduler.GetFolder("\\");
 }
 public bool AutoAgent{
  get{
   if(!Installed)return true;
   dynamic t=TaskFolder().GetTask(TaskName);
   return t.Definition.Triggers[1].Enabled;
  }
  set{
   dynamic folder=TaskFolder(),t=folder.GetTask(TaskName),spec=t.Definition;
   for(int i=1;i<=spec.Triggers.Count;i++)spec.Triggers[i].Enabled=value;
   folder.RegisterTaskDefinition(TaskName,spec,4,WindowsIdentity.GetCurrent().User.Value,null,(int)spec.Principal.LogonType,null);
  }
 }
 public static bool AutoWindow{
  get{using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return key!=null&&key.GetValue("VmrunManager")!=null;}
  set{using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
   if(value)key.SetValue("VmrunManager","\""+Assembly.GetExecutingAssembly().Location+"\"");
   else key.DeleteValue("VmrunManager",false);
  }}
 }
 public bool Install(){
  Directory.CreateDirectory(root);
  string path=FileAt("VmrunMonitor.exe");
  string sid=WindowsIdentity.GetCurrent().User.Value;
  string taskName="VmrunManager-Monitor-"+sid;
  dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
  scheduler.Connect();
  dynamic folder=scheduler.GetFolder("\\");
  dynamic spec=scheduler.NewTask(0);
  spec.RegistrationInfo.Description="vmrun Manager - VMware GUI launch monitor";
  spec.Settings.ExecutionTimeLimit="PT0S";
  spec.Settings.DisallowStartIfOnBatteries=false;
  spec.Settings.StopIfGoingOnBatteries=false;
  spec.Settings.StartWhenAvailable=true;
  spec.Settings.MultipleInstances=2;
  spec.Settings.RestartInterval="PT1M";spec.Settings.RestartCount=20;
  bool admin=new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
  int kind=admin?2:3; // S4U at boot, otherwise interactive at logon.
  spec.Principal.UserId=sid;spec.Principal.LogonType=kind;
  spec.Principal.RunLevel=0;
  if(admin)spec.Triggers.Create(8);
  dynamic login=spec.Triggers.Create(9);login.UserId=sid;
  dynamic action=spec.Actions.Create(0);
  action.Path=path;action.Arguments="--watch-agent";action.WorkingDirectory=root;
  if(Installed&&Live)return true;
  Write("VmrunMonitor.exe",File.ReadAllBytes(Assembly.GetExecutingAssembly().Location));
  dynamic registered=folder.RegisterTaskDefinition(taskName,spec,6,sid,null,kind,null);
  registered.Run(null);
  for(int i=0;i<60;i++){Thread.Sleep(150);if(Live)return true;}
  return false;
 }
 readonly object sync=new object();
 void Log(string line){
  lock(sync){
   string file=FileAt("watch.log");
   if(File.Exists(file)&&new FileInfo(file).Length>1048576){
    for(int i=3;i>=1;i--){
     string from=i==1?file:file+"."+(i-1),to=file+"."+i;
     if(File.Exists(to))File.Delete(to);
     if(File.Exists(from))File.Move(from,to);
    }
   }
   File.AppendAllText(file,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" "+line+Environment.NewLine);
  }
 }
 bool Notify{get{return Enabled("monitor")&&Enabled("telegram")&&Configured;}}
 public void Alert(string kind,string text){
  if(!Installed||!Wants(kind)||!Notify)return;
  Write("pending-"+kind+"-"+Guid.NewGuid().ToString("N")+".msg",Encoding.UTF8.GetBytes(text));
 }
 void Power(object sender,EventArrivedEventArgs e){
  try{
   bool started=e.NewEvent.ClassPath.ClassName=="Win32_ProcessStartTrace";
   string type=started?"start":"stop";
   if(!Enabled("monitor")||!Wants(type))return;
   string msg=Environment.MachineName+" · "+(started?"VM 執行程序啟動":"VM 執行程序結束")+" · vmware-vmx.exe PID "+e.NewEvent["ProcessID"]+"\n"+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
   Alert(type,msg);
  }catch(Exception){}
 }
 void Capture(object sender,EventArrivedEventArgs args){
  try{
   var ev=args.NewEvent;
   if(!Enabled("monitor")||!String.Equals(Convert.ToString(ev["ProcessName"]),"vmware.exe",StringComparison.OrdinalIgnoreCase))return;
   int pid=Convert.ToInt32(ev["ProcessID"]),parent=Convert.ToInt32(ev["ParentProcessID"]);
   long stamp=Convert.ToInt64(ev["TIME_CREATED"]);
   string time=DateTime.FromFileTime(stamp).ToString("yyyy-MM-dd HH:mm:ss"),source="unknown";
   try{using(var p=Process.GetProcessById(parent)){if(p.StartTime.ToFileTime()<=stamp)source=p.ProcessName+".exe";}}catch(Exception){}
   Log("vmware.exe "+new JavaScriptSerializer().Serialize(new {time=time,pid=pid,parent=source,ppid=parent}));
   if(!Wants("gui")||!Notify){Log("muted pid="+pid);return;}
   string message="⚠ "+Environment.MachineName+" · vmware.exe\n"+time+"\n"+source+" (PID "+parent+") → vmware.exe (PID "+pid+")";
   Alert("gui",message);
  }catch(Exception){try{Log("event error");}catch{}}
 }
 void Deliver(){
  while(true){
   try{
    foreach(string path in Directory.GetFiles(root,"pending-*.msg")){
     bool sent=false;
     if(DateTime.UtcNow-File.GetLastWriteTimeUtc(path)<TimeSpan.FromHours(1)){
      foreach(int delay in new[]{0,15,60,300}){
       Thread.Sleep(delay*1000);
       if(!Notify||!Wants(Path.GetFileName(path).Split('-')[1]))break;
       var text=File.ReadAllText(path);
       if(Send(Credentials(),text)){sent=true;break;}
      }
     }
     File.Delete(path);
     Log((sent?"sent ":"not sent ")+Path.GetFileName(path));
    }
   }catch(Exception){}
   Thread.Sleep(1000);
  }
 }
 int Work(){
  using(var lease=new FileStream(FileAt("worker.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
  using(var start=new ManagementEventWatcher("SELECT * FROM Win32_ProcessStartTrace WHERE ProcessName='vmware-vmx.exe'"))
  using(var stop=new ManagementEventWatcher("SELECT * FROM Win32_ProcessStopTrace WHERE ProcessName='vmware-vmx.exe'"))
  using(var w=new ManagementEventWatcher("SELECT * FROM Win32_ProcessStartTrace WHERE ProcessName='vmware.exe'")){
   w.EventArrived+=Capture;start.EventArrived+=Power;stop.EventArrived+=Power;
   int pid=Process.GetCurrentProcess().Id;
   var worker=new Thread(Deliver){IsBackground=true};
   worker.Start();
   string last="";bool listening=false;
   DateTime due=DateTime.MinValue;
   while(true){
    bool on=Enabled("monitor");
    if(on!=listening){if(on){w.Start();start.Start();stop.Start();}else{w.Stop();start.Stop();stop.Stop();}listening=on;}
    string status=on?(Notify?"notify":"record"):"off";
    if(last!=status||DateTime.UtcNow>=due){
     Write("state.txt",Encoding.ASCII.GetBytes(status+" "+pid));
     if(last!=status)Log("state "+status);
     last=status;due=DateTime.UtcNow.AddSeconds(8);
    }
    Thread.Sleep(800);
   }
  }
 }
 public static int RunAgent(){
  var store=new WatchStore(Home);
  try{return store.Work();}
  catch(Exception e){try{store.Log("worker stopped "+e.GetType().Name);}catch{}return 1;}
 }
}
