using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Threading;
partial class Manager {
 readonly WatchStore watcher=new WatchStore(WatchStore.Home);
 void InitWatch(){
  var open=Btn("WatchGui");
  open.Content=PortText("◉ 背景監聽","◉ Monitor","◉ 后台监听");
  open.Click+=delegate{if(!installing)WatchDialog();};
 }
 void WatchDialog(){
  var panel=new DockPanel{Margin=new Thickness(20)};
  var dlg=new Window{Title=PortText("背景監聽","Background monitor","后台监听"),Owner=window,Width=Math.Min(840,SystemParameters.WorkArea.Width),Height=Math.Min(740,SystemParameters.WorkArea.Height),
   WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=window.Background,Foreground=window.Foreground,FontFamily=window.FontFamily,FontSize=14,Content=panel};
  var head=new StackPanel();
  var scroller=new ScrollViewer{Content=head,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};scroller.MaxHeight=Math.Min(485,dlg.Height-225);DockPanel.SetDock(scroller,Dock.Top);panel.Children.Add(scroller);
  var state=new TextBlock{FontSize=20,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};
  AutomationProperties.SetAutomationId(state,"WatchState");
  var band=new Border{Padding=new Thickness(16,12,16,12),CornerRadius=new CornerRadius(7),Background=Tone("#15324C","#102A41"),Child=state};
  state.Foreground=Brushes.White;head.Children.Add(band);
  var switches=new WrapPanel{Margin=new Thickness(0,14,0,8)};head.Children.Add(switches);
  var monitor=new CheckBox{Content=PortText("背景監聽 vmware.exe","Monitor vmware.exe","后台监听 vmware.exe"),Margin=new Thickness(0,0,32,6),Foreground=window.Foreground};
  var telegram=new CheckBox{Content=PortText("Telegram 私訊通知","Telegram alerts","Telegram 私信通知"),Foreground=window.Foreground};
  AutomationProperties.SetAutomationId(monitor,"WatchEnabled");AutomationProperties.SetAutomationId(telegram,"WatchTelegram");
  switches.Children.Add(monitor);switches.Children.Add(telegram);
  var help=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16),Foreground=window.Foreground};
  head.Children.Add(help);
  var close=new Button{Content=PortText("關閉","Close","关闭"),HorizontalAlignment=HorizontalAlignment.Right,Padding=new Thickness(18,6,18,6),IsCancel=true};
  DockPanel.SetDock(close,Dock.Bottom);panel.Children.Add(close);
  var fields=new Grid{Margin=new Thickness(0,0,0,8)};
  fields.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});
  fields.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});
  var left=new StackPanel{Margin=new Thickness(0,0,12,0)};
  var right=new StackPanel();Grid.SetColumn(right,1);fields.Children.Add(left);fields.Children.Add(right);head.Children.Add(fields);
  var tokenLabel=new TextBlock{Foreground=window.Foreground};
  left.Children.Add(tokenLabel);
  var token=new PasswordBox{Padding=new Thickness(8),MaxLength=130,Background=Tone("#FFFFFF","#142335"),Foreground=window.Foreground};
  AutomationProperties.SetAutomationId(token,"BotToken");AutomationProperties.SetName(token,"Bot Token");left.Children.Add(token);
  right.Children.Add(new TextBlock{Text="Chat ID",Foreground=window.Foreground});
  var chat=new TextBox{Padding=new Thickness(8),MaxLength=20,Background=token.Background,Foreground=window.Foreground};
  AutomationProperties.SetAutomationId(chat,"ChatId");AutomationProperties.SetName(chat,"Chat ID");right.Children.Add(chat);
  if(watcher.Configured)chat.Text=watcher.Credentials()[1];
  var actions=new WrapPanel();head.Children.Add(actions);
  var enable=new Button{Content=PortText("一鍵啟用監聽","Enable monitor","一键启用监听"),Background=Tone("#00675C","#08796B"),Foreground=Brushes.White};
  var save=new Button{Content=PortText("儲存設定","Save settings","保存设置")};
  var test=new Button{Content=PortText("測試通知","Send test","测试通知")};
  AutomationProperties.SetAutomationId(enable,"EnableAgent");AutomationProperties.SetAutomationId(save,"SaveBot");AutomationProperties.SetAutomationId(test,"TestBot");
  foreach(var b in new[]{enable,save,test}){b.Margin=new Thickness(0,0,8,6);b.Padding=new Thickness(12,6,12,6);actions.Children.Add(b);}
  var result=new TextBlock{Foreground=window.Foreground,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
  AutomationProperties.SetAutomationId(result,"BotResult");head.Children.Add(result);
  var startup=new WrapPanel{Margin=new Thickness(0,0,0,4)};
  head.Children.Add(startup);
  Func<WrapPanel,string,string,CheckBox> addCheck=(bar,id,label)=>{
   var c=new CheckBox{Content=label,Foreground=window.Foreground,Margin=new Thickness(0,0,16,8)};
   AutomationProperties.SetAutomationId(c,id);bar.Children.Add(c);return c;
  };
  var boot=addCheck(startup,"AutoAgent",PortText("自動啟動背景監聽","Start monitor automatically","自动启动后台监听"));
  boot.ToolTip=PortText("管理員安裝時隨開機啟動，一般帳號於登入時啟動。","Starts at boot when installed as admin, otherwise at sign-in.","管理员安装时随开机启动，一般账号在登录时启动。");
  var login=addCheck(startup,"AutoWindow",PortText("登入後開啟管理工具","Open manager at sign-in","登录后打开管理工具"));
  var select=new WrapPanel();
  head.Children.Add(new TextBlock{Text=PortText("Telegram 通知項目","Telegram notifications","Telegram 通知项目"),Foreground=window.Foreground,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)});
  head.Children.Add(select);
  bool loading=false;
  Action<CheckBox,Func<bool>,Action<bool>> bind=(c,get,put)=>{
   try{c.IsChecked=get();}catch{c.IsEnabled=false;}
   RoutedEventHandler changed=delegate{
    if(loading)return;
    try{put(c.IsChecked==true);result.Text=PortText("設定已儲存","Saved","设置已保存");}
    catch{loading=true;c.IsChecked=c.IsChecked!=true;loading=false;result.Text=PortText("變更失敗，請檢查權限。","Change failed. Check permissions.","更改失败，请检查权限。");}
   };
   c.Checked+=changed;c.Unchecked+=changed;
  };
  bind(login,()=>WatchStore.AutoWindow,v=>WatchStore.AutoWindow=v);
  bind(boot,()=>watcher.AutoAgent,v=>watcher.AutoAgent=v);
  Action<string,string> option=(key,label)=>bind(addCheck(select,"Alert"+key,label),()=>watcher.Wants(key),v=>watcher.Choose(key,v));
  option("gui",PortText("原廠介面啟動","VMware GUI starts","原厂界面启动"));
  option("start",PortText("VM 程序啟動","VM process starts","VM 进程启动"));
  option("stop",PortText("VM 程序結束","VM process exits","VM 进程结束"));
  option("preview",PortText("預覽失敗","Preview failed","预览失败"));
  option("recovery",PortText("預覽恢復","Preview restored","预览恢复"));
  head.Children.Add(new TextBlock{Text=PortText("最近 100 次原廠介面呼叫","Last 100 VMware GUI launches","最近 100 次原厂界面调用"),Foreground=window.Foreground,FontWeight=FontWeights.SemiBold});
  bool working=false;
  var history=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Tone("#F1F5FA","#142335"),Foreground=window.Foreground,Margin=new Thickness(0,8,0,12),Padding=new Thickness(10),AcceptsReturn=true};
  AutomationProperties.SetAutomationId(history,"WatchHistory");panel.Children.Add(history);
  bool rendering=false;
  string error="";
  Action refresh=delegate{
   var actual=watcher.State;
   bool on=watcher.Enabled("monitor"),notify=watcher.Enabled("telegram")&&watcher.Configured,live=actual!="";
   string expected=on?(notify?"notify":"record"):"off";
   bool configured=watcher.Configured;
   boot.IsEnabled=live&&!working;
   enable.IsEnabled=!working&&(!live||!on);
   save.IsEnabled=test.IsEnabled=token.IsEnabled=chat.IsEnabled=!working;
   tokenLabel.Text=configured?PortText("Bot Token（已儲存，留空沿用）","Bot Token (leave blank to keep)","Bot Token（已保存，留空沿用）"):"Bot Token";
   monitor.IsEnabled=live&&!working;telegram.IsEnabled=live&&on&&configured&&!working;
   rendering=true;
   monitor.IsChecked=watcher.Installed&&on;telegram.IsChecked=configured&&notify;rendering=false;
   state.Text=!live?PortText("背景監聽尚未啟動","Monitor inactive","后台监听尚未启动"):
    actual!=expected?PortText("正在套用設定…","Applying settings…","正在应用设置…"):
    !on?PortText("已暫停監聽","Monitoring paused","已暂停监听"):
    notify?PortText("監聽中  ·  Telegram 通知已開啟","Monitoring  ·  Telegram on","监听中  ·  Telegram 通知已开启"):
    PortText("監聽中  ·  僅記錄","Monitoring  ·  Log only","监听中  ·  仅记录");
   help.Text=error!=""?error:!live?PortText("可直接啟用本機紀錄。要接收 Telegram 通知，請先傳送 /start 給機器人，再填入下方兩欄。","Enable local logging, or /start the bot and enter both fields for alerts.","可直接启用本地记录。接收 Telegram 通知前请发送 /start 并填写两栏。"):
    !on?PortText("暫停期間不記錄新事件，也不傳送通知。","New launches are neither logged nor sent while paused.","暂停期间不记录新事件，也不发送通知。"):
    PortText("關閉管理工具後仍會監聽。取消 Telegram 通知仍會保留原廠介面呼叫紀錄。","Monitoring continues after the manager closes. Turn off Telegram to keep local logs only.","关闭管理工具后仍会监听。关闭通知仍保留原厂界面调用记录。");
   try{
    var rows=watcher.Read();
    string text=rows.Length==0?PortText("尚無呼叫紀錄","No launches recorded","暂无调用记录"):String.Join(Environment.NewLine,rows);
    if(history.Text!=text)history.Text=text;
   }catch(IOException){history.Text=PortText("正在重讀紀錄…","Retrying log read…","正在重新读取记录…");}
    catch(UnauthorizedAccessException){history.Text=PortText("無權讀取紀錄","Log access denied","无权读取记录");}
  };
  Action<string,bool> set=(key,value)=>{
   try{watcher.Set(key,value);error="";}catch(Exception){error=PortText("設定未儲存，請檢查權限。","Could not save. Check permissions.","设置未保存，请检查权限。");}
   refresh();
  };
  RoutedEventHandler monitorChanged=delegate{if(!rendering)set("monitor",monitor.IsChecked==true);};
  monitor.Checked+=monitorChanged;monitor.Unchecked+=monitorChanged;
  RoutedEventHandler telegramChanged=delegate{if(!rendering)set("telegram",telegram.IsChecked==true);};
  telegram.Checked+=telegramChanged;telegram.Unchecked+=telegramChanged;
  Func<string[]> read=delegate{
   string secret=token.Password.Trim();
   if(secret.Length==0&&watcher.Configured)secret=watcher.Credentials()[0];
   string id=chat.Text.Trim();
   if(!WatchStore.Valid(secret,id))throw new ArgumentException();
   return new[]{secret,id};
  };
  Func<bool> persist=delegate{
   try{
    var cfg=read();watcher.Save(cfg[0],cfg[1]);token.Clear();
    result.Text=PortText("已加密儲存。","Saved with Windows encryption.","已加密保存。");refresh();return true;
   }catch(Exception){result.Text=PortText("請檢查 Bot Token、數字 Chat ID 和寫入權限。","Check the bot token, numeric chat ID and write access.","请检查 Bot Token、数字 Chat ID 和写入权限。");return false;}
  };
  save.Click+=delegate{persist();};
  test.Click+=async delegate{
   working=true;refresh();
   try{
    var cfg=read();result.Text=PortText("傳送中…","Sending…","发送中…");
    string message="vmrun Manager · "+PortText("Telegram 測試通知，無異常。","Telegram test. No incident.","Telegram 测试通知，无异常。");
    bool ok=await System.Threading.Tasks.Task.Run(()=>WatchStore.Send(cfg,message));
    result.Text=ok?PortText("測試通知已送出","Test message sent","测试通知已发送"):PortText("傳送失敗，請確認設定、網路及是否已向機器人傳送 /start。","Check settings, network and /start the bot.","发送失败，请检查设置、网络和 /start。");
   }catch(Exception){result.Text=PortText("請輸入有效的 Bot Token 與數字 Chat ID。","Enter a valid token and numeric chat ID.","请输入有效的 Bot Token 和数字 Chat ID。");}
   finally{working=false;refresh();}
  };
  enable.Click+=async delegate{
   bool supplied=token.Password.Length>0||chat.Text.Trim()!="";
   bool existing=watcher.Configured;
   if(supplied&&!persist())return;
   working=true;refresh();
   try{
    if(!existing)watcher.Set("telegram",supplied);
    watcher.Set("monitor",true);
    result.Text=PortText("正在啟動…","Starting…","正在启动…");
    bool ok=await System.Threading.Tasks.Task.Run(()=>watcher.Install());
    if(!ok)throw new IOException();
    result.Text=PortText("已啟用，關閉管理視窗後仍會監聽。","Enabled. Monitoring continues after this window closes.","已启用，关闭窗口后仍会监听。");
   }catch(Exception){result.Text=PortText("啟用失敗，請確認工作排程器及 WMI 權限，必要時以系統管理員執行。","Check Task Scheduler and WMI permissions. Run as administrator if needed.","启用失败，请检查任务计划程序及 WMI 权限，必要时以管理员运行。");}
   finally{working=false;refresh();}
  };
  dlg.Closing+=(sender,e)=>{if(working)e.Cancel=true;};
  var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
  timer.Tick+=delegate{refresh();};refresh();timer.Start();
  try{dlg.ShowDialog();}finally{timer.Stop();}
 }
}
