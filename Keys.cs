using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text.RegularExpressions;

partial class Manager {
 readonly Dictionary<string,string> keys=new Dictionary<string,string>{
 {"Ctrl+O","Add"},{"F5","Refresh"},{"Ctrl+Shift+V","Vnc"},{"Ctrl+Shift+S","snapshot"},
 {"Ctrl+H","History"},{"Ctrl+Shift+D","Mode"},{"Ctrl+Shift+C","CopyRaw"},
 {"Ctrl+K","SearchAll"},{"F1","Guide"},{"Ctrl+L","Machines"},{"Ctrl+F","MachineFilter"}};
 TextBox commandSearch;
 static bool wired;
 static string Icon(string s){
  string[] rules={"Ⅱ儲存執行狀態|保存运行状态|suspend","◎測試上網|测试上网|test internet","×刪|删|移除|delete|remove|kill|終止|终止","↻重新整理|刷新|refresh|更新|讀取|读取|read|reload","+新增|建立|新建|create|add|take snapshot","↺重新啟動|重启|restart|還原|还原|restore","□關機|关机|stop|shut","↗VNC|開啟|打开|open|browse|瀏覽|浏览","≡紀錄|记录|history|list|列出|全部|all ","✓套用|apply|儲存|保存|save|確定|确定|^ok$|執行|执行|run","⇄轉送|转发|forward|切換|切换","▣複製|复制|copy|快照|snapshot","?如何|help|port setup|快捷鍵|快捷键|shortcuts","◎搜尋|搜索|search|find","◇設定|設置|设置|settings|edit|修改","↓掛起|挂起|suspend","←取消|cancel|close|關閉|关闭"};
  if(Regex.IsMatch(s,@"^[＋+▷Ⅱ☀☾▶←↗]|→$"))return "";
  foreach(var rule in rules)if(Regex.IsMatch(s,rule.Substring(1),RegexOptions.IgnoreCase))return rule[0].ToString();
  return "›";
 }
 class IconConverter:System.Windows.Data.IValueConverter {
  public object Convert(object v,Type type,object param,System.Globalization.CultureInfo culture){
   var s=v as string;if(String.IsNullOrEmpty(s))return "";
   var icon=Icon(s);return icon==""?"":icon+" ";
  }
  public object ConvertBack(object v,Type type,object param,System.Globalization.CultureInfo culture){return System.Windows.Data.Binding.DoNothing;}
 } void InitKeys(){
  if(!wired){
   wired=true;
   
   EventManager.RegisterClassHandler(typeof(Window),Keyboard.KeyDownEvent,new KeyEventHandler((s,e)=>{
    var w=(Window)s;
    if(e.Key==Key.Escape&&w.Owner!=null&&w.IsEnabled&&!e.IsRepeat&&!(e.OriginalSource is ComboBox)){e.Handled=true;w.Close();}
   }));
  }
  var tabs=Find<TabControl>("Pages");
  Btn("SearchAll").Content=PortText("搜尋指令","Search","搜索指令")+"   Ctrl+K";
  Btn("Guide").Content=PortText("快捷鍵","Shortcuts","快捷键")+"   F1";
  Btn("Guide").Click+=delegate{ShowGuide();};
  Btn("SearchAll").Click+=delegate{
   tabs.SelectedIndex=8;commandSearch.Text=" ";
   window.Dispatcher.BeginInvoke(new Action(()=>{commandSearch.Focus();commandSearch.SelectAll();}));
  };
  string[] symbols={"▣","⚙","◉","◎","▤","≡","⇄","⌨","◇","◆","◫","✦"};
  for(int i=0;i<tabs.Items.Count;i++){
   var t=(TabItem)tabs.Items[i];var chord=i==10?"Ctrl+Alt+D":i==11?"Ctrl+Alt+U":"Alt+"+((i+1)%10);
   keys.Add(chord,"page"+i);
   t.ToolTip=t.Header+"   "+chord;
   t.Header=symbols[i]+" "+t.Header;
  }
  int j=0;
  foreach(TabItem t in networkTabs.Items)t.Header=new[]{"◎ ","⇄ ","↗ "}[j++]+t.Header;
  foreach(var pair in keys){
   var b=window.FindName(pair.Value) as Button;
   if(b!=null&&b.Name!="SearchAll"&&b.Name!="Guide")b.ToolTip=(b.ToolTip??b.Content)+"   "+pair.Key;
  }
  window.PreviewKeyDown+=(s,e)=>{
   var key=e.Key==Key.System?e.SystemKey:e.Key;
   var mod=Keyboard.Modifiers;
   
   string chord=(mod.HasFlag(ModifierKeys.Control)?"Ctrl+":"")+(mod.HasFlag(ModifierKeys.Shift)?"Shift+":"")+(mod.HasFlag(ModifierKeys.Alt)?"Alt+":"")+
    ((int)key>=(int)Key.D0&&(int)key<=(int)Key.D9?((int)key-(int)Key.D0).ToString():key.ToString());
   string id;
   if(mod.HasFlag(ModifierKeys.Windows)||!keys.TryGetValue(chord,out id)||e.OriginalSource is PasswordBox)return;
   if(e.OriginalSource is System.Windows.Controls.Primitives.TextBoxBase&&key!=Key.F1&&chord!="Ctrl+K"&&chord!="Ctrl+F"&&mod!=ModifierKeys.Alt)return;
   if(e.OriginalSource is ComboBox&&((ComboBox)e.OriginalSource).IsDropDownOpen)return;
   e.Handled=true;
   if(!e.IsRepeat&&!busy&&window.IsEnabled)InvokeKey(id);
  };
 }
 void InvokeKey(string id){
  var tabs=Find<TabControl>("Pages");
  if(id.StartsWith("page")){var t=(TabItem)tabs.Items[int.Parse(id.Substring(4))];if(t.IsEnabled)t.IsSelected=true;return;}
  if(id=="Machines"){if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);list.Focus();return;}
  if(id=="MachineFilter"){var field=Box(id);field.Focus();field.SelectAll();return;}
  if(id=="snapshot"){if(current!=null){tabs.SelectedIndex=2;buttons[id]();}return;}
  if(id=="Refresh"&&tabs.SelectedIndex!=0&&tabs.SelectedIndex!=3){if(tabs.SelectedIndex==2&&current!=null)buttons["listSnapshots"]();else Poll();return;}
  if(id=="Refresh"&&tabs.SelectedIndex==3){
   if(networkTabs.SelectedIndex==0)ReadAdapter(true);
   else if(networkTabs.SelectedIndex==2)RefreshProxy();
   else buttons["listHostNetworks"]();
   return;
  }
  var b=Btn(id);
  if(b.IsEnabled)b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
 void ShowGuide(){
  var root=new DockPanel{Background=window.Background,Margin=new Thickness(20)};
  var w=new Window{Owner=window,Background=window.Background,Foreground=window.Foreground,Title=Btn("Guide").Content.ToString(),Content=root,Width=530,Height=Math.Min(630,SystemParameters.WorkArea.Height),WindowStartupLocation=WindowStartupLocation.CenterOwner,FontSize=15};
  var filter=new TextBox{Padding=new Thickness(8),Margin=new Thickness(0,0,0,10)};
  var hint=new TextBlock{Text=PortText("搜尋功能或按鍵   ·   Esc 關閉","Filter shortcuts   ·   Esc to close","搜索功能或按键   ·   Esc 关闭"),Margin=new Thickness(0,0,0,8)};
  foreach(var c in new FrameworkElement[]{hint,filter}){DockPanel.SetDock(c,Dock.Top);root.Children.Add(c);}
  var rows=new StackPanel();root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  Action render=()=>{
   rows.Children.Clear();
   foreach(var p in keys){
    string id=p.Value;
    string name=id=="MachineFilter"?PortText("尋找虛擬機","Find VM","查找虚拟机"):id.StartsWith("page")?((TabItem)Find<TabControl>("Pages").Items[int.Parse(id.Substring(4))]).Header.ToString():
     id=="Machines"?Lang.T("虛擬機"):id=="snapshot"?Lang.T("建立快照"):id=="Refresh"?PortText("更新主控台、網路、快照或狀態","Refresh console, network, snapshots or status","刷新控制台、网络、快照或状态"):Btn(id).Content.ToString().Replace("   "+p.Key,"");
    if((name+" "+p.Key).IndexOf(filter.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
    var row=new DockPanel{Margin=new Thickness(4,6,4,6)};
    var shortcut=new TextBlock{Text=p.Key,Width=146,Foreground=Tone("#225ECC","#95CBFF"),FontWeight=FontWeights.SemiBold};
    row.Children.Add(shortcut);row.Children.Add(new TextBlock{Text=name});rows.Children.Add(row);
   }
   if(rows.Children.Count==0)rows.Children.Add(new TextBlock{Text=Lang.T("沒有符合的功能。")});
  };
  filter.TextChanged+=delegate{render();};render();w.Loaded+=delegate{filter.Focus();};w.ShowDialog();
 }
}

partial class Manager {
 void TestKeys(){
  var tabs=Find<System.Windows.Controls.TabControl>("Pages");
  if(keys["Ctrl+Alt+D"]!="page10"||keys["Ctrl+Alt+U"]!="page11"||keys["Ctrl+F"]!="MachineFilter"||keys.Count!=23||catalog.Count!=47||keys.ContainsValue("Stop")||keys.ContainsValue("Restart"))throw new System.Exception("unsafe keys");
  for(int i=0;i<10;i++)if(keys["Alt+"+((i+1)%10)]!="page"+i||tabs.Items.Count!=12)throw new System.Exception("navigation");
  var button=Btn("Vnc");
  var original=button.Content;
  button.ApplyTemplate();
  foreach(string title in new[]{"↗ UltraVNC","↗ VMware"}){
   button.Content=title;
   var glyph=(TextBlock)button.Template.FindName("Glyph",button);
   glyph.GetBindingExpression(TextBlock.TextProperty).UpdateTarget();
   if(glyph.Text!=""||(string)button.Content!=title)throw new Exception("VNC template icon");
  }
  button.Content=original;
  if(Icon("↗ UltraVNC")!=""||Icon("↗ VMware")!=""||Icon("UltraVNC")!="↗")throw new System.Exception("duplicate VNC icon");
  if(Icon("刪除")!="×"||Icon("Refresh")!="↻"||Icon("新增")!="+"||Icon("Delete")!="×")throw new System.Exception("icons");
 }
}



