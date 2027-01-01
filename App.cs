using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

partial class Manager {
    static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VmrunManager");
    static bool TestMode;
    readonly VmLibrary library=new VmLibrary(Folder,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"VMware"),Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
    bool detecting;
    static readonly string Run=Path.Combine(Machine.Root,"vmrun.exe");
    static readonly string Cli=Path.Combine(Machine.Root,"vmcli.exe");
    readonly Window window;
    readonly ListBox list;
    readonly List<string> paths=new List<string>();
    readonly HashSet<string> paused=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly DispatcherTimer timer=new DispatcherTimer { Interval=TimeSpan.FromSeconds(8) };
    bool busy, polling;
    Machine current;
    T Find<T>(string id) where T:FrameworkElement { return (T)window.FindName(id); }
    Button Btn(string id) { return Find<Button>(id); }
    TextBlock Text(string id) { return Find<TextBlock>(id); }
    void Status(string text) { Text("Info").Text=text; Text("Info").ToolTip=text; }
    bool Confirm(string msg) {
        return Prompt(msg,true);
    }

    [STAThread]
    public static void Main(string[] args) {
        if(args.Length==1&&args[0]=="--watch-agent"){Environment.ExitCode=WatchStore.RunAgent();return;}
        UpdateTrace startup=null;
        try {
            if(args.Length==1&&args[0]=="--check"){
                var name=Path.GetFileName(Assembly.GetExecutingAssembly().Location);
                var match=System.Text.RegularExpressions.Regex.Match(name,@"\.([0-9a-f]{32})\.update\.exe$");
                if(match.Success){
                    startup=UpdateTrace.ForToken(match.Groups[1].Value);
                    startup.Log("self-test-startup");
                }
            }
            if(args.Length==2&&args[0]=="--updated"&&ReleaseInfo.Token(args[1])){
                startup=UpdateTrace.ForToken(args[1]);
                startup.Log("updated-startup");
            }
            if(args.Length==4&&args[0]=="--replace"){
                if(ReleaseInfo.Token(args[2])){
                    startup=UpdateTrace.ForToken(args[2]);
                    startup.Log("helper-startup");
                }
                Lang.Load(Pref);
                Environment.ExitCode=ReleaseInfo.Replace(args,message=>MessageBox.Show(message,"vmrun Manager",MessageBoxButton.OK,MessageBoxImage.Warning),Lang.Index);return;
            }
            if(args.Length>0&&new[]{"--check","--wait-test","--switch-test","--audit"}.Contains(args[0])){
                if(args.Length!=1&&!(args[0]=="--audit"&&args.Length==3)){Environment.ExitCode=2;return;}
                PrepareTestData();
            }
            var app=new Application();
            Lang.Load(Pref);
            if(args.Length==1&&args[0]=="--switch-test"){CheckSwitch(app);return;}
            if(args.Length==3&&args[0]=="--audit"){Lang.Index=int.Parse(args[1]);Lang.Dark=args[2]=="1";}
            if(args.Length==1&&args[0]=="--wait-test"){new Manager().TestWaiting();return;}
            if(args.Length==1&&args[0]=="--check"){
                if(startup!=null)startup.Log("self-test-profiles");
                CheckProfiles();
                if(startup!=null)startup.Log("self-test-complete");
                return;
            }
            var manager=new Manager();
            if(args.Length>=1&&args[0]=="--audit"){manager.TestKeys();manager.Audit();return;}
            if(args.Length==2&&args[0]=="--frame-test"){manager.TestFrames(app,args[1]);return;}
            if(args.Length==2&&args[0]=="--vm"){
                if(!manager.paths.Contains(args[1],StringComparer.OrdinalIgnoreCase))throw new IOException("VM unavailable");
                manager.initialPath=args[1];
            }
            manager.UpdateStartup(args);app.Run(manager.window);
        } catch(Exception e) {
            Environment.ExitCode=1;
            if(startup!=null){startup.Error(e);Console.Error.WriteLine(startup.Failed);}
            else if(args.Length!=0)Console.Error.WriteLine(e.ToString());else MessageBox.Show(e.Message,Lang.T("啟動失敗"));
        } finally {
            if(TestMode&&Directory.Exists(Folder)){
                try{Directory.Delete(Folder,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
    Manager() {
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
            window=ReadWindow(stream);
        list=Find<ListBox>("Machines");
        InitPlus();InitAppearance();InitMaintenance();InitKeys();
        window.Width=Math.Min(window.Width,SystemParameters.WorkArea.Width);window.Height=Math.Min(window.Height,SystemParameters.WorkArea.Height);
        Directory.CreateDirectory(Folder);
        paths.AddRange(library.Visible());
        Btn("Discover").Content=PortText("重新偵測","Rescan","重新检测");
        Btn("Discover").ToolTip=PortText("搜尋 VMware、舊版清單與預設資料夾","Find VMware VMs, older lists and default folders","搜索 VMware、旧版列表和默认目录");
        Btn("Discover").Click+=delegate{Detect(true);};
        foreach(var path in paths) AddRow(path);
        InitMachineSearch();
        InitWait();list.SelectionChanged+=delegate { PickMachine(); };
        Btn("Add").Click+=delegate {
            var dialog=new OpenFileDialog { Filter=Lang.T("VMware 虛擬機 (*.vmx)|*.vmx"), CheckFileExists=true };
            if(dialog.ShowDialog(window)!=true) return;
            try {
                string path=dialog.FileName;
                Machine.Load(path);
                int index=paths.FindIndex(item=>String.Equals(item,path,StringComparison.OrdinalIgnoreCase));
                if(index<0) {
                    library.Change(path,true); paths.Add(path); AddRow(path); index=paths.Count-1;
                }
                list.SelectedIndex=index;
            } catch(Exception e) { Status(e.Message); }
        };
        Btn("Remove").Click+=delegate {
            int index=list.SelectedIndex;
            if(index<0 || !Confirm(Lang.T("只從清單移除這台虛擬機？磁碟和設定檔會保留。"))) return;
            try {library.Change(paths[index],false);}catch(Exception e){Status(e.Message);return;}
            paths.RemoveAt(index);
            list.Items.RemoveAt(index);
            UpdateMachineCount();
            list.SelectedIndex=paths.Count-1;
        };
        Btn("Start").Click+=delegate { Power("start"); };
        Btn("Stop").Click+=delegate { Power("stop"); };
        Btn("Restart").Click+=delegate { Power("reset"); };
        Btn("Pause").Click+=delegate { if(current!=null) Power(paused.Contains(current.FilePath)?"unpause":"pause"); };
        Btn("Refresh").Click+=delegate { Execute(Preview); };
        InitVncPanel();InitUpdates();InitWatch();
        timer.Tick+=delegate { Poll(); };
        window.Loaded+=delegate {
            if(paths.Count>0) list.SelectedIndex=Math.Max(0,paths.FindIndex(p=>p==initialPath)); else SelectVm();
            timer.Start();
            if(!TestMode&&window.Opacity>0)Detect(false);
        };
        window.Closing+=(sender,e)=>{if(busy){e.Cancel=true;Status(Lang.T("請先完成或取消 VMware 操作。"));}};
    }
    async void Detect(bool manual) {
        if(detecting||busy)return;
        detecting=true;Btn("Discover").IsEnabled=false;
        try{
            bool unavailable=false;string keyProblem=null;
            var found=await Task.Run(()=>library.Discover(Inventory,()=>unavailable=true));
            if(!window.IsLoaded)return;
            var merged=library.Merge(found);
            bool imported=await Task.Run(()=>{bool changed=false;foreach(var path in merged)changed|=Kit.ImportKey(path,null,e=>keyProblem=e);return changed;});
            if(!window.IsLoaded)return;
            if(imported)SavedState();
            merged=library.Visible();
            var added=merged.Except(paths,StringComparer.OrdinalIgnoreCase).ToList();
            foreach(var path in added){paths.Add(path);AddRow(path);}
            if(list.SelectedIndex<0&&paths.Count>0&&!busy)list.SelectedIndex=0;
            if(manual||paths.Count==0||added.Count>0)
                Status(PortText("已新增 ","Added ","已添加 ")+added.Count+"   /   "+PortText("清單共 ","Total ","列表共 ")+paths.Count);
            if(unavailable)Status(PortText("執行清單無回應，已繼續偵測本機虛擬機。","Running list unavailable. Local discovery continued.","运行列表无响应，已继续检测本机虚拟机。"));
            if(keyProblem!=null)KeyWarning(keyProblem);
            if(added.Count>0)Poll();
        }catch(Exception ex){Status(ex.Message);}
        finally{detecting=false;Btn("Discover").IsEnabled=true;}
    }
    void KeyWarning(string reason){
        Status(PortText("舊密碼未匯入，請檢查路徑長度與寫入權限。","Password import failed. Check path length and permissions.","旧密码未导入，请检查路径长度与写入权限。")+" "+reason);
    }
    int MatchMachine(bool advance) {
        string query=Box("MachineFilter").Text.Trim();
        if(query.Length==0||paths.Count==0)return -1;
        int start=advance?list.SelectedIndex+1:0;
        for(int offset=0;offset<paths.Count;offset++){
            int i=(start+offset)%paths.Count;
            if(Path.GetFileNameWithoutExtension(paths[i]).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)return i;
        }
        return -1;
    }
    void UpdateMachineCount(){
        string query=Box("MachineFilter").Text.Trim();
        bool found=MatchMachine(false)>=0;
        Btn("FindNext").IsEnabled=found;
        Text("MachineCount").Text=query.Length>0&&!found?PortText("無符合項目","No match","没有匹配项"):paths.Count.ToString();
        Text("FilterHint").Visibility=Box("MachineFilter").Text.Length==0?Visibility.Visible:Visibility.Hidden;
    }
    void InitMachineSearch(){
        var field=Box("MachineFilter");
        string label=PortText("尋找虛擬機","Find VM","查找虚拟机");
        field.ToolTip=label+"   Ctrl+F";
        System.Windows.Automation.AutomationProperties.SetName(field,label);
        string next=PortText("下一筆符合項目","Next match","下一个匹配项");
        Btn("FindNext").ToolTip=next+"   Enter";
        System.Windows.Automation.AutomationProperties.SetName(Btn("FindNext"),next);
        Action jump=()=>{
            if(busy||installing)return;
            int index=MatchMachine(true);
            if(index<0)return;
            list.SelectedIndex=index;
            list.ScrollIntoView(list.SelectedItem);
        };
        field.TextChanged+=delegate{UpdateMachineCount();};
        Btn("FindNext").Click+=delegate{jump();};
        field.KeyDown+=(s,e)=>{
            if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;if(!e.IsRepeat)jump();}
            else if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;field.Clear();list.Focus();}
        };
        var rail=Find<Border>("RailPanel");
        var shell=(FrameworkElement)window.Content;
        var tabs=Find<TabControl>("Pages");
        Action fit=()=>{
            bool compact=shell.ActualWidth<960;
            Text("FilterHint").Text=compact?label:label+"   Ctrl+F";
            rail.Width=compact?184:206;
            Find<ScrollViewer>("WorkspaceScroll").Margin=compact?new Thickness(10,9,10,7):new Thickness(18,14,18,9);
            Find<DockPanel>("VmPanel").MinHeight=tabs.SelectedIndex==0?390:600;
            foreach(var key in new[]{"Start","Pause","Restart","Stop","Suspend","Vnc"}){
                var button=Btn(key);
                button.Padding=compact?new Thickness(6,5,6,5):new Thickness(12,7,12,7);
                button.FontSize=compact?13:15;
            }
            tabs.FontSize=compact?13:(Lang.Index==1?13:15);
            tabs.Margin=new Thickness(0,compact?3:9,0,0);
            foreach(TabItem t in tabs.Items){
                t.Padding=compact?new Thickness(5,5,5,5):new Thickness(Lang.Index==1?4:7,9,Lang.Index==1?4:7,9);
            }
        };
        shell.SizeChanged+=delegate{fit();};
        tabs.SelectionChanged+=(sender,e)=>{if(e.Source==tabs)fit();};
        fit();
        UpdateMachineCount();
    }
    void AddRow(string path) {
        var panel=new StackPanel { ToolTip=path };
        panel.Children.Add(new TextBlock {Text=Path.GetFileNameWithoutExtension(path),Foreground=Tone("#F1F7FF","#F1F7FF"),FontSize=16,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});
        panel.Children.Add(new TextBlock {Text=Lang.T("正在檢查"),Foreground=Tone("#C0D0E5","#C0D0E5"),FontSize=13,Margin=new Thickness(0,3,0,0)});
        list.Items.Add(panel);
        UpdateMachineCount();
    }
    void ClearPreview(string hint) {
        Text("PreviewTime").Text=Lang.T("靜態預覽");
        Find<Image>("Screen").Source=null;
        Find<StackPanel>("Empty").Visibility=Visibility.Visible;
        Text("Hint").Text=hint;
    }
    void SelectVm() {
        frameGeneration++;frameActive=false;frames.Select();
        VncLabel("");Btn("BootVnc").IsEnabled=false;
        current=null;ResetMaintenance();FillHardware();
        foreach(var reset in clearForms)reset();
        Find<DockPanel>("Actions").IsEnabled=false;
        Btn("Settings").IsEnabled=Btn("Refresh").IsEnabled=false;
        Text("VmName").Text=Lang.T("選擇虛擬機");
        Text("ScreenName").Text=Lang.T("主控台");
        Text("Location").Text=Text("Specs").Text=Text("State").Text="";
        ClearPreview(Lang.T("按左側 ＋ 匯入現有的 .vmx 檔案"));
        if(list.SelectedIndex<0) return;
        try {
            current=Machine.Load(paths[list.SelectedIndex]);
            string keyProblem=null;
            if(current.Encrypted&&window.IsLoaded&&window.Opacity>0&&!TestMode)Kit.ImportKey(current.FilePath,null,e=>keyProblem=e);
            FillHardware();LoadConfig();ResetMaintenance();
            CheckEndpoint();
            Text("VmName").Text=current.Name;
            Text("ScreenName").Text=current.Name+"    /    "+Lang.T("主控台");
            Text("Location").Text=current.FilePath;
            Text("Specs").Text=String.Join("    ·    ",current.Os,current.Cpu+Lang.T(" 核心"),current.Memory,current.Encrypted?Lang.T("已加密"):Lang.T("未加密"));
            ClearPreview(Lang.T("按「更新畫面」擷取目前畫面。")+(current.Encrypted?Lang.T("\n可在「開機密碼」記住此機密碼。"):""));
            Status(Environment.MachineName+Lang.T("  ·  正在讀取狀態"));
            if(keyProblem!=null)KeyWarning(keyProblem);
            Poll();
        } catch(Exception e) { Status(e.Message); }
    }
    static string Inventory() {
        if(TestMode)return "Total running VMs: 0";
        var info=new ProcessStartInfo(Run,"-T ws list") { UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true };
        using(var proc=Process.Start(info)) {
            var output=proc.StandardOutput.ReadToEndAsync();
            var guard=new WaitGuard(CancellationToken.None,9000);
            guard.Wait(proc);guard.Drain(proc,output);
            if(proc.ExitCode!=0) throw new IOException(Lang.T("無法讀取 VMware 執行清單。"));
            return output.Result;
        }
    }
    void QueuePoll(){window.Dispatcher.BeginInvoke(new Action(Poll));}
    async void Poll() {
        if(!window.IsLoaded || polling || busy || installing || current==null) return;
        await ReadInventory(Inventory);
    }
    async Task ReadInventory(Func<string> read) {
        polling=true;
        var selected=current;
        try {
            bool offline=false;
            var inventory=await Task.Run(()=>{
                var result=VmState.Parse(read());
                if(result==null)throw new IOException(Lang.T("無法讀取 VMware 執行清單。"));
                offline=result.Offline(selected.FilePath);
                return result;
            });
            if(busy || current==null) return;
            if(current!=selected){QueuePoll();return;}
            for(int i=0;i<paths.Count;i++) {
                bool active=inventory.Active(paths[i]);
                if(!active) paused.Remove(paths[i]);
                bool frozen=paused.Contains(paths[i]);
                var state=(TextBlock)((StackPanel)list.Items[i]).Children[1];
                state.Text=frozen?Lang.T("Ⅱ  已暫停"):active?Lang.T("●  執行中"):Lang.T("○  未執行");
                state.Foreground=frozen?Tone("#FFCE82","#FFCE82"):active?Tone("#73E4C9","#73E4C9"):Tone("#C0D0E5","#C0D0E5");
                if(i!=list.SelectedIndex) continue;
                Text("State").Text=state.Text;
                Text("State").Foreground=frozen?Tone("#94510C","#FFCE82"):active?Tone("#116E50","#60DEBA"):Tone("#536782","#ACBBD0");
                Find<DockPanel>("Actions").IsEnabled=true;
                Btn("Start").IsEnabled=!active;
                Btn("Stop").IsEnabled=Btn("Restart").IsEnabled=Btn("Refresh").IsEnabled=active && !frozen;
                Btn("Pause").IsEnabled=Btn("Vnc").IsEnabled=active;
                Btn("BootVnc").IsEnabled=active&&current.Port>0;
                Btn("Suspend").IsEnabled=active&&!frozen;
                Btn("Pause").Content=frozen?Lang.T("▷  繼續"):Lang.T("Ⅱ  暫停");
                Btn("Settings").IsEnabled=true;
                HardwareState(offline);
                frameActive=active&&!frozen;
                if(frameActive&&!TestMode)RefreshFrame();
                if(!active) ClearPreview(Lang.T("虛擬機未執行"));
                if(Text("Info").Text.Contains(Lang.T("正在讀取狀態"))) Status(Lang.T("主機  ·  ")+Environment.MachineName);
            }
        } catch(Exception e) {
            if(busy||current==null)return;
            if(current!=selected){QueuePoll();return;}
            foreach(StackPanel row in list.Items){
                var state=(TextBlock)row.Children[1];
                state.Text=Lang.T("狀態未知");
                state.Foreground=Tone("#FFCE82","#FFCE82");
            }
            Find<DockPanel>("Actions").IsEnabled=false;
            Btn("BootVnc").IsEnabled=Btn("Settings").IsEnabled=Btn("Refresh").IsEnabled=false;
            frameActive=false;frameGeneration++;
            HardwareState(false);Text("State").Text=Lang.T("狀態未知");
            Text("State").Foreground=Tone("#94510C","#FFCE82");
            ClearPreview(Lang.T("狀態未知"));
            Status(e.Message);
        } finally {polling=false;}
    }
    async void Execute(Func<Machine,Task> action,bool global=false) {
        if((current==null && !global) || busy) return;
        FileStream lease=null;
        if(!global){
            try{lease=WaitGuard.Lease(Folder,current.FilePath);}
            catch(Exception e){Status(PortText("無法取得操作權，請確認其他視窗是否正在操作此機。","Cannot lock VM. Check other windows.","无法锁定，请检查其他窗口。")+" "+e.Message);return;}
        }
        SetWorking(true);
        try {
            if(!global)current=Machine.Load(current.FilePath);
            Status(Lang.T("正在執行操作…"));
            await action(current);
        } catch(OperationCanceledException){Status(Lang.T("操作已取消")+" "+warning);
        } catch(TimeoutException){Status(PortText("等待逾時。","Wait timed out. ","等待超时。")+warning);
        } catch(Exception e) {
            Status(e.Message);
            Prompt(e.Message,false);
        } finally {sessionPassword=null;if(lease!=null)lease.Dispose();SetWorking(false);Poll();}
    }
    void Power(string verb) {
        if(current==null) return;
        if(verb!="start" && verb!="unpause" && !Confirm(Lang.T("確定要對 ")+current.Name+Lang.T(" 執行「")+(verb=="stop"?Lang.T("正常關機"):verb=="reset"?Lang.T("重新啟動"):Lang.T("暫停"))+Lang.T("」？"))) return;
        Execute(async vm=>{
            bool running=Machine.Running(vm.FilePath,await Task.Run<string>(()=>Inventory()));
            if((verb=="start")==running) throw new IOException(Lang.T("虛擬機狀態已改變，請重新確認。"));
            if(verb=="stop"||verb=="reset")await VerifyTools(vm,await Unlock(vm,false));
            await Call(Run,Machine.Command(verb,vm.FilePath),vm.Encrypted);
            if(verb=="pause") paused.Add(vm.FilePath); else paused.Remove(vm.FilePath);
            Status(Lang.T("VMware 已接受操作，請核對執行狀態。"));
        });
    }
    async Task Preview(Machine vm) {
        manualFrame=true;
        string output=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".png");
        try {
            while(frames.Running)await Task.Delay(75);
            await Call(Cli,Machine.Quote(vm.FilePath)+" MKS captureScreenshot "+Machine.Quote(output),vm.Encrypted);
            using(var file=File.OpenRead(output)) {
                var bitmap=new BitmapImage();
                bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
                bitmap.StreamSource=file;bitmap.EndInit();bitmap.Freeze();
                Find<Image>("Screen").Source=bitmap;
            }
            Find<StackPanel>("Empty").Visibility=Visibility.Collapsed;
            Text("PreviewTime").Text=DateTime.Now.ToString("HH:mm:ss");
            Status(Lang.T("畫面擷取時間  ")+DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"));
        } finally {manualFrame=false;if(File.Exists(output)) File.Delete(output);}
    }
    async Task Connect(Machine vm) {
        if(vm.Port==0) {await Settings(vm);return;}
        await Task.Run(delegate {
            using(var client=new TcpClient()) {
                if(!client.ConnectAsync("127.0.0.1",vm.Port).Wait(2000)) throw new IOException(Lang.T("VNC 等待逾時。"));
                client.ReceiveTimeout=2500;
                using(var reader=new BinaryReader(client.GetStream())) {
                    if(System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4))!="RFB ") throw new IOException(Lang.T("此連接埠未提供 VNC 服務。"));
                }
            }
        });
        Process.Start(new ProcessStartInfo(ViewerPath(),"127.0.0.1::"+vm.Port){UseShellExecute=false});
        Status(Lang.T("已開啟 UltraVNC Viewer  ·  127.0.0.1::")+vm.Port);
    }
    async Task Settings(Machine vm) {
        if(vm.Port!=0) {Status(Lang.T("本機 VNC  ·  127.0.0.1::")+vm.Port);return;}
        if(Machine.Running(vm.FilePath,await Task.Run<string>(()=>Inventory()))) {
            throw new IOException(Lang.T("尚未啟用本機 VNC。請先儲存虛擬機中的工作，正常關機後選「VNC 設定」，再啟動。"));
        }
        await Off(vm.FilePath);
        if(!Confirm(Lang.T("在 ")+vm.Name+Lang.T(" 啟用僅限 Host 本機的 VNC？本機使用者可直接操作主控台。加密虛擬機可能需分次輸入密碼。"))) {Status(Lang.T("已取消設定"));return;}
        if(File.ReadLines(vm.FilePath).Any(l=>l.TrimStart().StartsWith("RemoteDisplay.vnc.",StringComparison.OrdinalIgnoreCase)))
            throw new IOException(Lang.T("已有其他 VNC 設定，請先核對原設定。"));
        int port=5905;
        var used=System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
        while(used.Any(e=>e.Port==port) || paths.Any(path=>File.Exists(path) && Machine.Load(path).Port==port)) port++;
        await Unlock(vm,false);
        await Off(vm.FilePath);
        string copy=vm.FilePath+".before-vnc-"+DateTime.Now.ToString("yyyyMMddHHmmss");
        File.Copy(vm.FilePath,copy);
        string prefix=Machine.Quote(vm.FilePath)+" ConfigParams SetEntry RemoteDisplay.vnc.";
        Exception failure=null;
        try {
            foreach(string item in new[]{"ip 127.0.0.1","port "+port,"enabled TRUE"}) {
                await Off(vm.FilePath);
                await Call(Cli,prefix+item,vm.Encrypted);
            }
            if(Machine.Load(vm.FilePath).Port!=port) throw new IOException(Lang.T("未能驗證 VNC 設定。"));
            Status(Lang.T("設定完成，啟動後按 VNC 連線。僅限本機連接埠 ")+port);
        } catch(Exception error) {failure=error;}
        if(failure!=null){
            try{
                await Off(vm.FilePath);
                string restore=copy+".restore";
                File.Copy(copy,restore);File.Replace(restore,vm.FilePath,null);
            }catch(Exception restoreError){
                throw new IOException(failure.Message+"\n"+PortText("未能還原，請保留備份。","Could not restore. Keep the backup.","未能还原，请保留备份。")+" "+copy+"\n"+restoreError.Message,failure);
            }
            throw new IOException(failure.Message+"\n"+Lang.T("已還原 VMX。")+" "+copy,failure);
        }
    }
}

