using System.Text;
using Microsoft.Toolkit.Uwp.Notifications;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace JPGStudios.Voice;
public partial class MainWindow : Window {
 private string page="Calls";
 private readonly (string Name,string Icon)[] pages=[("Calls","☎"),("Messages","✉"),("Contacts","♙"),("Settings","⚙"),("About","ⓘ")];
 public MainWindow(){InitializeComponent();BuildVersionFooter.Text="v"+VoiceInstalledVersion.ToString(3)+" Alpha";VoiceCallButton.Template=PhoneButtonTemplate();DialInput.TextChanged+=(_,_)=>{FormatDialInput();RefreshVoiceCallButton();};DialInput.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter&&VoiceCallButton.IsEnabled){e.Handled=true;VoiceCallClick(VoiceCallButton,new RoutedEventArgs());}};LoadPreferences();InitVoiceTray();InitSipRecovery();StartVoiceUpdateChecks();foreach(var p in pages){var b=ButtonFor(p.Icon,()=>Navigate(p.Name));b.ToolTip=p.Name;System.Windows.Automation.AutomationProperties.SetName(b,p.Name);b.Content=MakeIcon(p.Name);b.FontSize=20;b.HorizontalContentAlignment=HorizontalAlignment.Center;b.Padding=new Thickness(6,9,6,9);Navigation.Children.Add(b);}foreach(char digit in "123456789*0#"){var b=ButtonFor(digit.ToString(),()=>{if(HasSession)DialInput.Text+=digit;});b.FontSize=26;b.Template=PhoneButtonTemplate();b.Background=Brushes.Transparent;var label=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};label.Children.Add(new TextBlock{Text=digit.ToString(),FontSize=30,FontWeight=FontWeights.Medium,TextAlignment=TextAlignment.Center});label.Children.Add(new TextBlock{Text=digit switch {'2'=>"ABC",'3'=>"DEF",'4'=>"GHI",'5'=>"JKL",'6'=>"MNO",'7'=>"PQRS",'8'=>"TUV",'9'=>"WXYZ",_=>" "},FontSize=10,Margin=new Thickness(0,3,0,0),Foreground=new SolidColorBrush(Color.FromRgb(95,99,104)),TextAlignment=TextAlignment.Center});b.Content=label;b.HorizontalContentAlignment=HorizontalAlignment.Center;b.Margin=new Thickness(2);b.Padding=new Thickness(6,4,6,4);b.MinHeight=58;Keypad.Children.Add(b);}Show("Calls");ApplyAccess();ApplyTheme();UpdateAccountHeader();Loaded+=async (_,_)=>{if(startupShown)return;startupShown=true;var boot=CreateServiceOverlay("Starting up","Loading preferences and restoring your account…",out var bootHeading,out var bootStatus,out var bootProgress,out var bootButton);startupProgress=bootProgress;var clock=System.Diagnostics.Stopwatch.StartNew();try{await RestoreRememberedSession();if(HasSession&&!sipOnline&&!autoSipBusy&&!startupSipAttempted)await AutoRegisterSip();bootHeading.Text="Preparing workspace";bootStatus.Text=HasSession?(sipOnline?"Phone connected. Preparing workspace…":"Preparing workspace — phone offline."):"Ready to sign in.";await System.Threading.Tasks.Task.Delay(Math.Max(0,10000-(int)clock.ElapsedMilliseconds));bootHeading.Text="Workspace ready";bootProgress.Value=100;await System.Threading.Tasks.Task.Delay(350);}finally{startupProgress=null;RemoveServiceOverlay(boot);}};}
 private Button ButtonFor(string label,Action action){var b=new Button{Content=label};b.Click+=(_,_)=>action();return b;}
 private void Text(string value,int size=16){BodyPanel.Children.Add(new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,14)});}
 private void Show(string name){if(!HasSession && name!="Calls" && name!="About")return;selectedCall=null;page=name;bool messaging=name=="Messages";MessageWorkspace.Visibility=messaging?Visibility.Visible:Visibility.Collapsed;BodyPanel.Visibility=messaging?Visibility.Collapsed:Visibility.Visible;DialWorkspace.Visibility=messaging||activeCallPanel!=null?Visibility.Collapsed:Visibility.Visible;MessageSide.Visibility=Visibility.Collapsed;if(MessageSide.Parent is Grid phoneGrid && phoneGrid.Parent is Border phoneBorder){phoneBorder.Visibility=messaging&&activeCallPanel==null?Visibility.Collapsed:Visibility.Visible;}Grid.SetColumnSpan((UIElement)((Grid)MessageWorkspace.Parent).Parent,messaging&&activeCallPanel==null?2:1);NewMessageButton.Visibility=messaging?Visibility.Visible:Visibility.Collapsed;PageTitle.Text=name;ListTitle.Text=name;for(int i=0;i<Navigation.Children.Count;i++)if(Navigation.Children[i] is Button b)b.Background=pages[i].Name==name?(Brush)FindResource("Crimson"):new SolidColorBrush(Colors.Transparent);RefreshList();BodyPanel.Children.Clear();BodyPanel.VerticalAlignment=name=="Settings"||name=="Contacts"||name=="About"?VerticalAlignment.Top:VerticalAlignment.Center;switch(name){case "Calls":BuildCallsWelcome();break;case "Messages":OpenMessaging();break;case "Settings":BuildSettings();break;case "Contacts":BuildContactsHome();break;case "About":BuildAbout("Overview");break;default:BuildEmptyWorkspace(name);break;}ApplyTheme();AnimateIn(messaging?MessageWorkspace:BodyPanel,240,7);AnimateIn(ActivityList,200,4);AnimateIn(messaging?MessageSide:DialWorkspace,220,4);}
 private string aboutSection="Overview";
 private void RenderAboutTabs(){
 ActivityList.Children.Clear();
 foreach(var section in new[]{"Overview","What’s new","System information","Open-source components"}){
 var selected=section==aboutSection;
 var label=new TextBlock{Text=section,FontSize=13,FontWeight=selected?FontWeights.SemiBold:FontWeights.Normal,Foreground=selected?new SolidColorBrush(darkMode?Color.FromRgb(147,197,253):Color.FromRgb(29,78,216)):SmsInk,Margin=new Thickness(12,10,12,10)};
 var button=ButtonFor(section,()=>BuildAbout(section));button.Content=label;button.Padding=new Thickness(0);button.Margin=new Thickness(4,3,4,3);button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
 button.Background=selected?new SolidColorBrush(darkMode?Color.FromRgb(32,49,72):Color.FromRgb(219,234,254)):Brushes.Transparent;
 ActivityList.Children.Add(button);}
 }
 private void BuildAbout(string section){
 aboutSection=section;RenderAboutTabs();BodyPanel.Children.Clear();BodyPanel.VerticalAlignment=VerticalAlignment.Top;
 var panel=new StackPanel{Margin=new Thickness(24),MaxWidth=760,HorizontalAlignment=HorizontalAlignment.Stretch};
 Brush surface=new SolidColorBrush(darkMode?Color.FromRgb(36,36,36):Color.FromRgb(247,249,252));
 var accent=new SolidColorBrush(darkMode?Color.FromRgb(96,165,250):Color.FromRgb(37,99,235));
 TextBlock Label(string value,int size=13,bool bold=false,Brush? color=null)=>new TextBlock{Text=value,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Foreground=color??SmsInk,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
 StackPanel Card(string title){var inner=new StackPanel();inner.Children.Add(Label(title,16,true));panel.Children.Add(new Border{Background=surface,CornerRadius=new CornerRadius(14),Padding=new Thickness(20),Margin=new Thickness(0,0,0,12),Child=inner});return inner;}
 void ActionRow(StackPanel target,string title,string detail,Action action){var content=new StackPanel();content.Children.Add(Label(title+"  ›",14,true,accent));content.Children.Add(Label(detail,12,false,SmsMuted));var button=ButtonFor(title,action);button.Content=content;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.Padding=new Thickness(10,8,10,4);button.Margin=new Thickness(0,3,0,3);target.Children.Add(button);}
 panel.Children.Add(Label(section,26,true));panel.Children.Add(Label("JPGStudios Voice • Application information",12,false,SmsMuted));
 if(section=="Overview"){var hero=Card("JPGStudios Voice");hero.Children.Add(Label("Version "+VoiceInstalledVersion.ToString(3)+"  •  Alpha",22,true,accent));hero.Children.Add(Label("Company Communications • Group Messaging",16,true));hero.Children.Add(Label("Calls, direct messages, group conversations and employee connectivity.",14));hero.Children.Add(Label("Secure company access is managed through the JPGStudios Portal.",12,false,SmsMuted));var auth=Card("Company sign-in");auth.Children.Add(Label("Portal browser authentication",15,true));auth.Children.Add(Label("Sign in through the official JPGStudios Portal using your authorized company account. Google Workspace identity verification and the company MFA requirement are handled during the browser sign-in process.",13));auth.Children.Add(Label("After successful verification, the Portal returns you to JPGStudios Voice to complete the secure application session.",13,false,SmsMuted));var actions=Card("Quick actions");ActionRow(actions,"Software updates","Manage application updates",()=>{selectedSettings="Software Update";Navigate("Settings");});ActionRow(actions,"Release notes","Explore the latest improvements",()=>BuildAbout("What’s new"));ActionRow(actions,"System information","View and copy technical diagnostics",()=>BuildAbout("System information"));var company=Card("Developer");company.Children.Add(Label("JPGStudios Productions LLC",14,true));company.Children.Add(Label("Copyright © 2026 JPGStudios Productions LLC. All rights reserved.",12,false,SmsMuted));}
 else if(section=="What’s new"){var card=Card("Version "+VoiceInstalledVersion.ToString(3)+" Alpha");foreach(var feature in new[]{"Portal browser sign-in using your authorized JPGStudios company account","Google Workspace identity verification and mandatory company MFA during sign-in","Secure return from the Portal to Voice after authorization","PKCE-protected authorization code exchange for the desktop session","New company group chats with custom names and employee selection","Group conversations integrated into Messages","Group text messaging and conversation history","Group member directory and role labels","Group creation system messages","Redesigned group creation dialog with dark and light themes","Group name search and member counts","Existing direct messaging, image attachments and emoji keyboard"})card.Children.Add(Label("•  "+feature,14));}
 else if(section=="System information"){var card=Card("Device and application");string info="Application version: "+VoiceInstalledVersion.ToString(3)+"\\nRuntime: "+System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription+"\\nOperating system: "+System.Runtime.InteropServices.RuntimeInformation.OSDescription+"\\nArchitecture: "+System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture;info=info.Replace("\\n","\n");foreach(var line in info.Split('\n'))card.Children.Add(Label(line));ActionRow(card,"Copy system information","Copy diagnostics to your clipboard",()=>{try{Clipboard.SetText(info);}catch{}});}
 else{var card=Card("Third-party components");card.Children.Add(Label("Emoji.Wpf 0.3.4 — Sam Hocevar"));card.Children.Add(Label("SIPSorcery • NAudio • Microsoft.Toolkit.Uwp.Notifications"));ActionRow(card,"Emoji renderer project","View source and licensing information",()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/samhocevar/emoji.wpf"){UseShellExecute=true}));}
 BodyPanel.Children.Add(panel);ApplyTheme();
 }
 private bool doNotDisturb;
 private void DndChanged(object sender,RoutedEventArgs e){doNotDisturb=DndToggle.IsChecked==true;DndToggle.ToolTip=doNotDisturb?"Do not disturb is on — incoming calls are rejected":"Do not disturb is off";SipStatus(sipOnline);}
 private void BuildEmptyWorkspace(string name){
 var muted=new SolidColorBrush(Color.FromRgb(95,99,104));var accent=new SolidColorBrush(Color.FromRgb(37,99,235));
 var panel=new StackPanel{MaxWidth=420,Margin=new Thickness(24)};
 var glyph=MakeIcon(name);glyph.Width=34;glyph.Height=34;glyph.Stroke=accent;glyph.HorizontalAlignment=HorizontalAlignment.Center;glyph.VerticalAlignment=VerticalAlignment.Center;
 panel.Children.Add(new Border{Width=88,Height=88,CornerRadius=new CornerRadius(44),Background=new SolidColorBrush(Color.FromRgb(219,234,254)),HorizontalAlignment=HorizontalAlignment.Center,Child=glyph});
 panel.Children.Add(new TextBlock{Text=name=="Voicemail"?"Your voicemail": "Your company contacts",FontSize=27,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,20,0,10)});
 panel.Children.Add(new TextBlock{Text=name=="Voicemail"?"Listen to and manage voice messages here once voicemail synchronization is available.":"Your company directory will appear here once contact synchronization is available.",Foreground=muted,FontSize=14,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,20)});
 panel.Children.Add(new Border{Background=new SolidColorBrush(Color.FromRgb(247,249,252)),CornerRadius=new CornerRadius(14),Padding=new Thickness(16),Child=new TextBlock{Text="Synchronization not available yet",Foreground=muted,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap}});
 var back=ButtonFor("Return to calls",()=>Navigate("Calls"));back.Background=accent;back.Foreground=Brushes.White;back.HorizontalContentAlignment=HorizontalAlignment.Center;back.Margin=new Thickness(0,18,0,0);panel.Children.Add(back);BodyPanel.Children.Add(panel);
 }
 private TextBlock? welcomeConnection;
 private void BuildCallsWelcome(){
 var accent=new SolidColorBrush(Color.FromRgb(37,99,235));
 var muted=new SolidColorBrush(Color.FromRgb(95,99,104));
 var panel=new StackPanel{MaxWidth=480,Margin=new Thickness(24)};
 var avatar=new Border{Width=76,Height=76,CornerRadius=new CornerRadius(38),Background=new SolidColorBrush(Color.FromRgb(219,234,254)),HorizontalAlignment=HorizontalAlignment.Center,Child=new TextBlock{Text="☎",FontSize=32,Foreground=accent,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
 panel.Children.Add(avatar);
 panel.Children.Add(new TextBlock{Text="Welcome to JPGStudios Voice",FontSize=26,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,18,0,8)});
 panel.Children.Add(new TextBlock{Text=HasSession?"Your company communications, all in one place.":"Sign in to access your company communications.",FontSize=14,Foreground=muted,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,24)});
 var status=new StackPanel();
 status.Children.Add(new TextBlock{Text="PHONE SERVICE",FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=muted});
 welcomeConnection=new TextBlock{FontSize=16,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,5)};
 status.Children.Add(welcomeConnection);
 status.Children.Add(new TextBlock{Text="Company phone connection",FontSize=12,Foreground=muted});
 panel.Children.Add(new Border{Background=new SolidColorBrush(Color.FromRgb(247,249,252)),CornerRadius=new CornerRadius(16),Padding=new Thickness(18),Child=status});
 UpdateWelcomeConnection();
 var primary=ButtonFor(HasSession?"☎  Make a call":"Sign in to your company account",()=>{if(!HasSession){AccountClick(this,new RoutedEventArgs());return;}DialInput.Focus();});primary.Background=accent;primary.Foreground=Brushes.White;primary.HorizontalContentAlignment=HorizontalAlignment.Center;primary.Margin=new Thickness(0,18,0,6);panel.Children.Add(primary);
 if(HasSession){var settings=ButtonFor("Phone settings",()=>Navigate("Settings"));settings.Background=new SolidColorBrush(Color.FromRgb(247,249,252));settings.HorizontalContentAlignment=HorizontalAlignment.Center;panel.Children.Add(settings);panel.Children.Add(new TextBlock{Text="Select a recent call to view its details.",Foreground=muted,FontSize=12,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,18,0,0)});}
 BodyPanel.Children.Add(panel);
 }
 private void UpdateWelcomeConnection(){if(welcomeConnection==null)return;welcomeConnection.Text=sipOnline?"●  Connected":HasSession?"●  Offline":"●  Sign in required";welcomeConnection.Foreground=sipOnline?Brushes.SeaGreen:Brushes.DimGray;}
 private sealed record CallEntry(string Number,string Direction,string Result,DateTime Started,int Seconds);
 private CallEntry? pendingHistory;
 private string historyOwner="";
 private DateTime? historyConnected;
 private string HistoryPath(string owner)=>System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"calls-"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(owner)))+".json");
 private System.Collections.Generic.List<CallEntry> ReadHistory(string owner){try{var path=HistoryPath(owner);return System.IO.File.Exists(path)?System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<CallEntry>>(System.IO.File.ReadAllText(path))??new():new();}catch{return new();}}
 private void BeginHistory(string number,string direction){historyOwner=ProfileValue("email").Trim().ToLowerInvariant();pendingHistory=new CallEntry(number,direction,"",DateTime.UtcNow,0);historyConnected=null;}
 private void FinishHistory(string result){var entry=pendingHistory;var owner=historyOwner;pendingHistory=null;if(entry==null||string.IsNullOrWhiteSpace(owner))return;var seconds=historyConnected.HasValue?(int)Math.Max(0,(DateTime.UtcNow-historyConnected.Value).TotalSeconds):0;historyConnected=null;try{var entries=ReadHistory(owner);entries.Insert(0,entry with {Result=result,Seconds=seconds});var path=HistoryPath(owner);System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);System.IO.File.WriteAllText(path+".tmp",System.Text.Json.JsonSerializer.Serialize(entries));System.IO.File.Move(path+".tmp",path,true);}catch(Exception ex){System.Diagnostics.Debug.WriteLine("Call history save: "+ex);}if(page=="Calls")RefreshList();}
 private CallEntry? selectedCall;
 private void ShowCallDetails(CallEntry entry){
 if(!HasSession||page!="Calls")return;
 selectedCall=entry;BodyPanel.Children.Clear();
 var accent=new SolidColorBrush(Color.FromRgb(37,99,235));
 var muted=new SolidColorBrush(Color.FromRgb(95,99,104));
 var shell=new StackPanel{MaxWidth=460,Margin=new Thickness(24)};
 shell.Children.Add(new TextBlock{Text="CALL DETAILS",FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=muted,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,22)});
 var avatar=new Border{Width=80,Height=80,CornerRadius=new CornerRadius(40),Background=new SolidColorBrush(Color.FromRgb(219,234,254)),HorizontalAlignment=HorizontalAlignment.Center,Child=new TextBlock{Text="☎",FontSize=34,Foreground=accent,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
 shell.Children.Add(avatar);
 shell.Children.Add(new TextBlock{Text=ContactName(entry.Number),FontSize=34,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,14,0,6)});
 var failed=entry.Result=="Missed"||entry.Result=="Declined";
 shell.Children.Add(new TextBlock{Text=(entry.Direction=="Incoming"?"↙  ":"↗  ")+entry.Direction+" · "+entry.Result,FontSize=14,Foreground=failed?Brushes.Firebrick:Brushes.SeaGreen,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,24)});
 var details=new StackPanel();
 void Detail(string label,string value){var line=new Grid{Margin=new Thickness(0,10,0,10)};line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(100)});line.ColumnDefinitions.Add(new ColumnDefinition());line.Children.Add(new TextBlock{Text=label,Foreground=muted,FontSize=13});var v=new TextBlock{Text=value,FontSize=13,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Right};Grid.SetColumn(v,1);line.Children.Add(v);details.Children.Add(line);}
 Detail("Date",entry.Started.ToLocalTime().ToString("dddd, MMMM d, yyyy"));
 Detail("Time",entry.Started.ToLocalTime().ToString("h:mm:ss tt"));
 Detail("Duration",TimeSpan.FromSeconds(entry.Seconds).ToString(@"hh\:mm\:ss"));
 shell.Children.Add(new Border{Background=new SolidColorBrush(Color.FromRgb(247,249,252)),CornerRadius=new CornerRadius(16),Padding=new Thickness(18,8,18,8),Child=details});
 var actions=new Grid{Margin=new Thickness(0,20,0,0)};actions.ColumnDefinitions.Add(new ColumnDefinition());actions.ColumnDefinitions.Add(new ColumnDefinition());
 var dial=ButtonFor("☎  Call back",()=>{DialInput.Text=entry.Number;DialInput.Focus();});dial.Background=accent;dial.Foreground=new SolidColorBrush(Color.FromRgb(255,255,255));dial.HorizontalContentAlignment=HorizontalAlignment.Center;dial.Padding=new Thickness(18,14,18,14);dial.Margin=new Thickness(0,0,5,0);actions.Children.Add(dial);
 var copy=ButtonFor("Copy number",()=>Clipboard.SetText(entry.Number));copy.Background=new SolidColorBrush(Color.FromRgb(247,249,252));copy.HorizontalContentAlignment=HorizontalAlignment.Center;copy.Padding=new Thickness(18,14,18,14);copy.Margin=new Thickness(5,0,0,0);Grid.SetColumn(copy,1);actions.Children.Add(copy);
 shell.Children.Add(actions);shell.Children.Add(ButtonFor(FindVoiceContact(entry.Number)==null?"+  Add to contacts":"View contact",()=>{var contact=FindVoiceContact(entry.Number);if(contact==null)EditVoiceContact(null,entry.Number);else{Show("Contacts");ShowVoiceContact(contact);}}));BodyPanel.Children.Add(shell);RefreshList();ApplyTheme();AnimateIn(BodyPanel,180,4);
 }
 private bool showArchivedCalls;
 private string ArchivePath(string owner)=>HistoryPath(owner)+".archive";
 private List<CallEntry> ReadArchived(string owner){var p=ArchivePath(owner);try{return System.IO.File.Exists(p)?System.Text.Json.JsonSerializer.Deserialize<List<CallEntry>>(System.IO.File.ReadAllText(p))??new():new();}catch{return new();}}
 private void ChangeSelectedCall(bool archive){if(!HasSession||selectedCall==null)return;var entry=selectedCall;var owner=ProfileValue("email").Trim().ToLowerInvariant();var path=showArchivedCalls?ArchivePath(owner):HistoryPath(owner);var list=showArchivedCalls?ReadArchived(owner):ReadHistory(owner);if(!list.Remove(entry))return;if(!archive&&!ConfirmContactAction("Delete call?","This call will be permanently removed from your local history.","Delete"))return;try{if(archive){var target=showArchivedCalls?ReadHistory(owner):ReadArchived(owner);var dest=showArchivedCalls?HistoryPath(owner):ArchivePath(owner);target.Add(entry);target=target.OrderByDescending(x=>x.Started).ToList();System.IO.File.WriteAllText(dest+".tmp",System.Text.Json.JsonSerializer.Serialize(target));System.IO.File.Move(dest+".tmp",dest,true);}System.IO.File.WriteAllText(path+".tmp",System.Text.Json.JsonSerializer.Serialize(list));System.IO.File.Move(path+".tmp",path,true);selectedCall=null;Show("Calls");}catch(Exception ex){MessageBox.Show("Unable to update call history: "+ex.Message);}}
 private bool ConfirmContactAction(string title,string message,string action){
 var bg=new SolidColorBrush(darkMode?Color.FromRgb(30,30,30):Colors.White);
 var ink=new SolidColorBrush(darkMode?Colors.White:Color.FromRgb(32,33,36));
 var muted=new SolidColorBrush(darkMode?Color.FromRgb(180,180,180):Color.FromRgb(95,99,104));
 var red=new SolidColorBrush(darkMode?Color.FromRgb(248,113,113):Color.FromRgb(185,28,28));
 var dialog=new Window{Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,SizeToContent=SizeToContent.Manual,Width=ActualWidth,Height=ActualHeight,ShowInTaskbar=false};
 var panel=new StackPanel();
 var symbol=new TextBlock{Text="\uE74D",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=24,Foreground=red,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 panel.Children.Add(new Border{Width=56,Height=56,CornerRadius=new CornerRadius(28),Background=new SolidColorBrush(darkMode?Color.FromRgb(65,32,32):Color.FromRgb(254,226,226)),HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,18),Child=symbol});
 panel.Children.Add(new TextBlock{Text=title,FontSize=24,FontWeight=FontWeights.SemiBold,Foreground=ink,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap});
 panel.Children.Add(new TextBlock{Text=message,FontSize=14,Foreground=muted,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,LineHeight=22,Margin=new Thickness(8,10,8,18)});
 panel.Children.Add(new Border{Background=new SolidColorBrush(darkMode?Color.FromRgb(48,38,38):Color.FromRgb(255,247,237)),CornerRadius=new CornerRadius(10),Padding=new Thickness(12,10,12,10),Margin=new Thickness(0,0,0,22),Child=new TextBlock{Text="This action cannot be undone.",FontSize=12,Foreground=red,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap}});
 var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
 var cancel=ContactAction("Cancel",()=>dialog.DialogResult=false);cancel.IsCancel=true;cancel.MinHeight=46;cancel.Margin=new Thickness(0,0,6,0);buttons.Children.Add(cancel);
 var confirm=ContactAction(action,()=>dialog.DialogResult=true,true);confirm.Background=new SolidColorBrush(Color.FromRgb(185,28,28));confirm.MinHeight=46;confirm.Margin=new Thickness(6,0,0,0);buttons.Children.Add(confirm);panel.Children.Add(buttons);
 var modal=new Border{Background=bg,CornerRadius=new CornerRadius(24),Padding=new Thickness(30),Width=Math.Min(440,Math.Max(280,ActualWidth-48)),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Child=panel,Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=36,ShadowDepth=8,Opacity=.24}};
 var backdrop=new Grid{Background=new SolidColorBrush(Color.FromArgb(100,0,0,0))};backdrop.Children.Add(modal);dialog.Content=backdrop;
 dialog.Loaded+=(_,_)=>{cancel.Focus();AnimateIn(modal,240,10);if(motionEnabled&&SystemParameters.ClientAreaAnimation)backdrop.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)));};return dialog.ShowDialog()==true;
 }
 private void RenderCallHistory(){
 if(!HasSession){ActivityList.Children.Add(new TextBlock{Text="Sign in to view call history."});return;}
 var query=SearchBox?.Text??"";var owner=ProfileValue("email").Trim().ToLowerInvariant();showArchivedCalls=false;var entries=ReadHistory(owner);if(entries.Count>0){var clear=ContactAction("Clear call history",()=>{if(!ConfirmContactAction("Clear call history?","Remove all calls from your local call history? Server records are not affected.","Clear history"))return;try{var path=HistoryPath(owner);System.IO.File.WriteAllText(path+".tmp","[]");System.IO.File.Move(path+".tmp",path,true);selectedCall=null;Show("Calls");}catch(Exception ex){MessageBox.Show("Unable to clear history: "+ex.Message);}});clear.Margin=new Thickness(0,4,0,8);ActivityList.Children.Add(clear);}if(selectedCall!=null&&!entries.Contains(selectedCall))selectedCall=null;if(selectedCall!=null){var toolbar=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,4,0,8)};toolbar.Children.Add(ContactAction("Clear selection",()=>{selectedCall=null;Show("Calls");}));toolbar.Children.Add(ContactAction("Delete",()=>ChangeSelectedCall(false)));ActivityList.Children.Add(toolbar);}int count=0;DateTime? previousDay=null;
 foreach(var entry in entries){
 if(!ContactName(entry.Number).Contains(query,StringComparison.OrdinalIgnoreCase)&&!entry.Number.Contains(query,StringComparison.OrdinalIgnoreCase)&&!entry.Result.Contains(query,StringComparison.OrdinalIgnoreCase)&&!entry.Direction.Contains(query,StringComparison.OrdinalIgnoreCase))continue;
 var local=entry.Started.ToLocalTime();if(previousDay!=local.Date){previousDay=local.Date;ActivityList.Children.Add(new TextBlock{Text=local.Date==DateTime.Today?"Today":local.Date==DateTime.Today.AddDays(-1)?"Yesterday":local.ToString("MMMM d, yyyy"),FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=new SolidColorBrush(Color.FromRgb(95,99,104)),Margin=new Thickness(8,14,0,6)});}
 count++;
 var row=new Grid{Margin=new Thickness(12,12,12,12),MinHeight=48};row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(54)});row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(44)});
 var failed=entry.Result=="Missed"||entry.Result=="Declined"||entry.Result=="Not connected";
 var incoming=entry.Direction=="Incoming";
 var ink=new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36));
 var muted=new SolidColorBrush(darkMode?Color.FromRgb(180,180,180):Color.FromRgb(95,99,104));
 var directionBrush=new SolidColorBrush(failed?(darkMode?Color.FromRgb(248,113,113):Color.FromRgb(185,28,28)):(darkMode?Color.FromRgb(96,165,250):Color.FromRgb(37,99,235)));
 var avatar=new Border{Width=42,Height=42,CornerRadius=new CornerRadius(21),Background=new SolidColorBrush(Color.FromRgb(79,94,180)),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Child=new TextBlock{Text="\uE77B",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=21,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};var saved=FindVoiceContact(entry.Number);row.Children.Add(saved==null?avatar:ContactAvatar(saved.Name,42));
 var detail=new StackPanel{VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(detail,1);row.Children.Add(detail);
 detail.Children.Add(new TextBlock{Text=ContactName(entry.Number),FontSize=15,Foreground=ink,FontWeight=failed?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis});
 var meta=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,5,0,0)};
 meta.Children.Add(new TextBlock{Text=incoming?"↙":"↗",Foreground=directionBrush,FontSize=14,Margin=new Thickness(0,0,5,0)});
 meta.Children.Add(new TextBlock{Text=local.ToString("h:mm tt")+(failed?" · "+entry.Result:""),FontSize=12,Foreground=muted,TextTrimming=TextTrimming.CharacterEllipsis});detail.Children.Add(meta);
 var callback=ButtonFor("\uE717",()=>{DialInput.Text=entry.Number;DialInput.Focus();});callback.FontFamily=new FontFamily("Segoe MDL2 Assets");callback.FontSize=18;callback.Foreground=ink;callback.ToolTip="Dial this number";callback.Background=Brushes.Transparent;callback.Width=40;callback.Height=40;callback.Padding=new Thickness(0);callback.HorizontalContentAlignment=HorizontalAlignment.Center;callback.VerticalAlignment=VerticalAlignment.Center;callback.Opacity=0;callback.IsHitTestVisible=false;Grid.SetColumn(callback,2);row.Children.Add(callback);
 var normal=entry==selectedCall?(darkMode?Color.FromRgb(35,49,70):Color.FromRgb(224,235,252)):(darkMode?Color.FromRgb(23,23,23):Colors.White);
 var hover=darkMode?Color.FromRgb(43,43,43):Color.FromRgb(238,240,243);
 var surface=new SolidColorBrush(normal);
 var card=new Border{Child=row,CornerRadius=new CornerRadius(14),Background=surface,Margin=new Thickness(0,2,0,2),Cursor=System.Windows.Input.Cursors.Hand,Focusable=true};
 void Highlight(bool on){var target=on?hover:normal;if(motionEnabled&&SystemParameters.ClientAreaAnimation){surface.BeginAnimation(SolidColorBrush.ColorProperty,new System.Windows.Media.Animation.ColorAnimation(target,TimeSpan.FromMilliseconds(180)));callback.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(on?1:0,TimeSpan.FromMilliseconds(180)));}else{surface.Color=target;callback.Opacity=on?1:0;}callback.IsHitTestVisible=on;}
 card.MouseEnter+=(_,_)=>Highlight(true);card.MouseLeave+=(_,_)=>Highlight(card.IsKeyboardFocusWithin);card.IsKeyboardFocusWithinChanged+=(_,_)=>Highlight(card.IsMouseOver||card.IsKeyboardFocusWithin);
 card.MouseLeftButtonUp+=(_,e)=>{if(callback.IsMouseOver)return;ShowCallDetails(entry);e.Handled=true;};
 card.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter&&card.IsKeyboardFocused){ShowCallDetails(entry);e.Handled=true;}};
 ActivityList.Children.Add(card);
 }
 if(count==0)ActivityList.Children.Add(new TextBlock{Text=query.Length==0?"No calls yet.":"No matching calls.",Margin=new Thickness(4,8,4,8)});
 }

 private sealed record VoiceContact(string Id,string Name,string Number,string Email,string Notes);
 private string ContactsPath()=>HistoryPath(ProfileValue("email").Trim().ToLowerInvariant()).Replace("calls-","contacts-");
 private List<VoiceContact> ReadContacts(){if(!HasSession)return new();var p=ContactsPath();try{return System.IO.File.Exists(p)?System.Text.Json.JsonSerializer.Deserialize<List<VoiceContact>>(System.IO.File.ReadAllText(p))??new():new();}catch{return new();}}
 private bool SaveContacts(List<VoiceContact> contacts){if(!HasSession)return false;try{var p=ContactsPath();System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)!);System.IO.File.WriteAllText(p+".tmp",System.Text.Json.JsonSerializer.Serialize(contacts));System.IO.File.Move(p+".tmp",p,true);return true;}catch(Exception ex){MessageBox.Show("Unable to save contacts: "+ex.Message);return false;}}
 private string ContactKey(string number)=>new string(number.Where(char.IsDigit).ToArray());
 private VoiceContact? FindVoiceContact(string number)=>ReadContacts().FirstOrDefault(x=>ContactKey(x.Number)==ContactKey(number)&&ContactKey(number).Length>0);
 private string ContactName(string number)=>FindVoiceContact(number)?.Name??number;
 private string selectedDirectoryContact="";
 private Button DirectoryButton(string label,Action action,bool primary=false){
 var button=ContactAction(label,action,primary);button.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'><Border x:Name='Frame' Background='{TemplateBinding Background}' CornerRadius='9' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Frame' Property='Opacity' Value='0.82'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='Frame' Property='Opacity' Value='0.65'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");return button;}
 private void RenderContacts(){
 var contacts=ReadContacts().OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
 var create=DirectoryButton("+  New contact",()=>EditVoiceContact(null),true);create.Margin=new Thickness(0,4,0,16);ActivityList.Children.Add(create);
 ActivityList.Children.Add(new TextBlock{Text="SAVED CONTACTS  ·  "+contacts.Count,FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=SmsMuted,Margin=new Thickness(8,0,0,10)});
 var query=SearchBox?.Text??"";string last="";
 foreach(var contact in contacts.Where(x=>x.Name.Contains(query,StringComparison.OrdinalIgnoreCase)||x.Number.Contains(query,StringComparison.OrdinalIgnoreCase)||x.Email.Contains(query,StringComparison.OrdinalIgnoreCase))){
 var letter=contact.Name.Length>0?contact.Name.Substring(0,1).ToUpperInvariant():"#";if(letter!=last){last=letter;ActivityList.Children.Add(new TextBlock{Text=letter,Foreground=SmsMuted,FontSize=12,Margin=new Thickness(10,9,0,4)});}
 var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});row.ColumnDefinitions.Add(new ColumnDefinition());var avatar=ContactAvatar(contact.Name,40);avatar.Margin=new Thickness(0,0,12,0);row.Children.Add(avatar);var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};labels.Children.Add(new TextBlock{Text=contact.Name,FontSize=14,FontWeight=FontWeights.SemiBold,Foreground=SmsInk,TextTrimming=TextTrimming.CharacterEllipsis});labels.Children.Add(new TextBlock{Text=contact.Number,FontSize=12,Foreground=SmsMuted,Margin=new Thickness(0,3,0,0)});Grid.SetColumn(labels,1);row.Children.Add(labels);
 var button=DirectoryButton("",()=>ShowVoiceContact(contact));button.Content=row;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.Background=contact.Id==selectedDirectoryContact?new SolidColorBrush(darkMode?Color.FromRgb(43,60,84):Color.FromRgb(225,235,251)):Brushes.Transparent;button.Padding=new Thickness(10,9,10,9);button.Margin=new Thickness(0,1,0,1);ActivityList.Children.Add(button);}
 if(contacts.Count==0)ActivityList.Children.Add(new TextBlock{Text="No saved contacts yet.",Foreground=SmsMuted,Margin=new Thickness(8,16,8,0)});else if(!contacts.Any(x=>x.Name.Contains(query,StringComparison.OrdinalIgnoreCase)||x.Number.Contains(query,StringComparison.OrdinalIgnoreCase)||x.Email.Contains(query,StringComparison.OrdinalIgnoreCase)))ActivityList.Children.Add(new TextBlock{Text="No matching contacts.",Foreground=SmsMuted,Margin=new Thickness(8,16,8,0)});
 }
 private Border ContactAvatar(string name,double size){var initials=string.Concat(name.Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(2).Select(x=>char.ToUpperInvariant(x[0])));return new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size/2),Background=new SolidColorBrush(Color.FromRgb(37,99,235)),Child=new TextBlock{Text=initials,Foreground=Brushes.White,FontSize=size*.35,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};}
 private void BuildContactsHome(){var panel=new StackPanel{MaxWidth=420,Margin=new Thickness(24)};var avatar=ContactAvatar("Contacts",80);avatar.HorizontalAlignment=HorizontalAlignment.Center;panel.Children.Add(avatar);panel.Children.Add(new TextBlock{Text="Your contacts",FontSize=28,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,20,0,10)});panel.Children.Add(new TextBlock{Text="Save people and phone numbers in JPGStudios Voice. Your personal address book stays on this device.",TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,20)});panel.Children.Add(ButtonFor("+  Create contact",()=>EditVoiceContact(null)));BodyPanel.Children.Add(panel);}
 private Button ContactAction(string label,Action action,bool primary=false){var button=ButtonFor(label,action);button.Template=PhoneButtonTemplate();button.Background=new SolidColorBrush(primary?Color.FromRgb(37,99,235):darkMode?Color.FromRgb(36,36,36):Color.FromRgb(247,249,252));button.Foreground=primary?Brushes.White:new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36));button.HorizontalContentAlignment=HorizontalAlignment.Center;button.MinHeight=42;button.Padding=new Thickness(16,8,16,8);button.RenderTransformOrigin=new Point(.5,.5);var scale=new ScaleTransform(1,1);button.RenderTransform=scale;void Hover(double value){if(!motionEnabled||!SystemParameters.ClientAreaAnimation)return;var anim=new DoubleAnimation(value,TimeSpan.FromMilliseconds(150)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};scale.BeginAnimation(ScaleTransform.ScaleXProperty,anim);scale.BeginAnimation(ScaleTransform.ScaleYProperty,anim);}button.MouseEnter+=(_,_)=>Hover(1.025);button.MouseLeave+=(_,_)=>Hover(1);button.PreviewMouseLeftButtonDown+=(_,_)=>Hover(.97);button.PreviewMouseLeftButtonUp+=(_,_)=>Hover(button.IsMouseOver?1.025:1);return button;}
 private void ShowVoiceContact(VoiceContact contact){
 selectedDirectoryContact=contact.Id;RefreshList();BodyPanel.Children.Clear();var ink=new SolidColorBrush(darkMode?Colors.White:Color.FromRgb(32,33,36));var muted=new SolidColorBrush(darkMode?Color.FromRgb(180,180,180):Color.FromRgb(95,99,104));var surface=new SolidColorBrush(darkMode?Color.FromRgb(36,36,36):Color.FromRgb(245,247,250));
 var panel=new StackPanel{MaxWidth=760,Margin=new Thickness(24,24,24,24)};
 panel.Children.Add(new TextBlock{Text="CONTACT DIRECTORY  /  PROFILE",FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=muted,Margin=new Thickness(0,0,0,20)});var header=new Grid();header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(90)});header.ColumnDefinitions.Add(new ColumnDefinition());header.Children.Add(ContactAvatar(contact.Name,80));var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};labels.Children.Add(new TextBlock{Text=contact.Name,FontSize=28,FontWeight=FontWeights.SemiBold,Foreground=ink,TextWrapping=TextWrapping.Wrap});labels.Children.Add(new TextBlock{Text="Personal contact",Foreground=muted,Margin=new Thickness(0,5,0,0)});Grid.SetColumn(labels,1);header.Children.Add(labels);panel.Children.Add(new Border{Background=surface,CornerRadius=new CornerRadius(16),Padding=new Thickness(24),Child=header});
 var actions=new WrapPanel{Margin=new Thickness(0,16,0,26)};
 var call=DirectoryButton("☎  Call",()=>{DialInput.Text=contact.Number;DialInput.Focus();if(VoiceCallButton.IsEnabled&&callAgent==null)VoiceCallClick(VoiceCallButton,new RoutedEventArgs());},true);call.Margin=new Thickness(0,0,5,0);actions.Children.Add(call);
 var edit=DirectoryButton("Edit profile",()=>EditVoiceContact(contact));edit.Margin=new Thickness(5,0,5,0);actions.Children.Add(edit);
 var copy=DirectoryButton("Copy number",()=>Clipboard.SetText(contact.Number));copy.Margin=new Thickness(5,0,0,0);actions.Children.Add(copy);panel.Children.Add(actions);
 panel.Children.Add(new TextBlock{Text="Contact information",FontSize=17,FontWeight=FontWeights.SemiBold,Foreground=ink,Margin=new Thickness(0,0,0,12)});
 foreach(var item in new[]{(Label:"Phone number",Value:contact.Number),(Label:"Email",Value:contact.Email),(Label:"Notes",Value:contact.Notes)}){var line=new StackPanel();line.Children.Add(new TextBlock{Text=item.Label,FontSize=12,Foreground=muted});line.Children.Add(new TextBlock{Text=string.IsNullOrWhiteSpace(item.Value)?"Not provided":item.Value,FontSize=15,Foreground=ink,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,0)});panel.Children.Add(new Border{Background=surface,CornerRadius=new CornerRadius(12),Padding=new Thickness(16),Margin=new Thickness(0,0,0,8),Child=line});}
 var delete=DirectoryButton("Delete contact",()=>{if(ConfirmContactAction("Delete contact?","Remove "+contact.Name+" from your saved contacts? Your call history will remain.","Delete contact")){var list=ReadContacts();list.RemoveAll(x=>x.Id==contact.Id);if(SaveContacts(list))Show("Contacts");}});delete.Foreground=new SolidColorBrush(darkMode?Color.FromRgb(248,113,113):Color.FromRgb(185,28,28));delete.HorizontalAlignment=HorizontalAlignment.Right;delete.Margin=new Thickness(0,16,0,0);panel.Children.Add(delete);BodyPanel.Children.Add(panel);ApplyTheme();AnimateIn(panel,260,12);}
 private void EditVoiceContact(VoiceContact? contact,string number=""){if(!HasSession)return;var owner=ProfileValue("email");if(page!="Contacts")Show("Contacts");BodyPanel.Children.Clear();var panel=new StackPanel{MaxWidth=660,Margin=new Thickness(28,24,28,24)};var surface=new SolidColorBrush(darkMode?Color.FromRgb(36,36,36):Color.FromRgb(247,249,252));var ink=new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36));var muted=new SolidColorBrush(darkMode?Color.FromRgb(180,180,180):Color.FromRgb(95,99,104));var avatar=ContactAvatar(contact?.Name??"+",64);avatar.HorizontalAlignment=HorizontalAlignment.Left;avatar.Margin=new Thickness(0,0,0,8);panel.Children.Add(avatar);panel.Children.Add(new TextBlock{Text=contact==null?"Create contact":"Edit contact",FontSize=23,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Left,Margin=new Thickness(0,0,0,8)});panel.Children.Add(new TextBlock{Text="Keep your important numbers in one place.",Foreground=muted,TextAlignment=TextAlignment.Left,Margin=new Thickness(0,0,0,8)});
 TextBox Field(string label,string value){panel.Children.Add(new TextBlock{Text=label,Foreground=muted,FontWeight=FontWeights.Medium,Margin=new Thickness(0,7,0,4)});var box=new TextBox{Text=value,MinHeight=44,Padding=new Thickness(14,10,14,10),Foreground=ink,Background=Brushes.Transparent,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center};var frame=new Border{Background=surface,CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1),BorderBrush=new SolidColorBrush(darkMode?Color.FromRgb(72,75,80):Color.FromRgb(218,224,232)),Child=box};box.GotKeyboardFocus+=(_,_)=>frame.BorderBrush=new SolidColorBrush(Color.FromRgb(59,130,246));box.LostKeyboardFocus+=(_,_)=>frame.BorderBrush=new SolidColorBrush(darkMode?Color.FromRgb(72,75,80):Color.FromRgb(218,224,232));panel.Children.Add(frame);return box;}
 var name=Field("Name",contact?.Name??"");var phone=Field("Phone number or extension",contact?.Number??number);var email=Field("Email (optional)",contact?.Email??"");var notes=Field("Notes (optional)",contact?.Notes??"");notes.AcceptsReturn=true;notes.TextWrapping=TextWrapping.Wrap;notes.MinHeight=96;var error=new TextBlock{Foreground=Brushes.IndianRed,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)};error.Visibility=Visibility.Collapsed;error.TextWrapping=TextWrapping.Wrap;panel.Children.Add(error);
 var save=DirectoryButton("Save contact",()=>{if(!HasSession||ProfileValue("email")!=owner)return;var n=name.Text.Trim();var p=phone.Text.Trim();var dial=System.Text.RegularExpressions.Regex.Replace(p,@"[\s().-]","");if(n.Length==0||!ValidDialNumber(dial)){error.Visibility=Visibility.Visible;error.Text="Enter a name and a valid phone number or extension.";return;}var list=ReadContacts();if(list.Any(x=>x.Id!=contact?.Id&&ContactKey(x.Number)==ContactKey(p))){error.Visibility=Visibility.Visible;error.Text="This phone number is already saved.";return;}var updated=new VoiceContact(contact?.Id??Guid.NewGuid().ToString("N"),n,p,email.Text.Trim(),notes.Text.Trim());list.RemoveAll(x=>x.Id==updated.Id);list.Add(updated);if(SaveContacts(list)){RefreshList();ShowVoiceContact(updated);}},true);save.Background=new SolidColorBrush(Color.FromRgb(37,99,235));save.Foreground=Brushes.White;save.HorizontalContentAlignment=HorizontalAlignment.Center;save.MinHeight=44;save.Margin=new Thickness(0,12,0,8);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};save.Margin=new Thickness(5,0,0,0);var cancel=DirectoryButton("Cancel",()=>{if(contact==null)Show("Contacts");else ShowVoiceContact(contact);});cancel.Background=surface;cancel.Foreground=ink;cancel.HorizontalContentAlignment=HorizontalAlignment.Center;cancel.MinHeight=42;cancel.Margin=new Thickness(0,0,5,0);buttons.Children.Add(cancel);buttons.Children.Add(save);panel.Children.Add(buttons);BodyPanel.Children.Add(panel);ApplyTheme();if(BodyPanel.Parent is ScrollViewer viewer)viewer.ScrollToTop();AnimateIn(panel,260,12);}
 private void RefreshList(){if(ActivityList==null)return;if(page=="Messages"){RenderSmsList();return;}if(page=="Settings"){ActivityList.Children.Clear();foreach(var item in new[]{"Account","Audio devices","Calling & messaging","Notifications","Appearance","Software Update","Connection"}){var button=ButtonFor(item,()=>{SelectSettings(item);});button.Background=item==selectedSettings?new SolidColorBrush(darkMode?Color.FromRgb(55,55,55):Color.FromRgb(239,239,239)):Brushes.Transparent;button.FontWeight=item==selectedSettings?FontWeights.SemiBold:FontWeights.Normal;button.Padding=new Thickness(16,12,16,12);ActivityList.Children.Add(button);}return;}ActivityList.Children.Clear();if(page=="About"){RenderAboutTabs();return;}if(page=="Calls"){RenderCallHistory();return;}if(page=="Contacts"){RenderContacts();return;}ActivityList.Children.Add(new TextBlock{Text=string.IsNullOrWhiteSpace(SearchBox?.Text)?"No synchronized "+page.ToLowerInvariant()+" yet.":"No matching local records.",TextWrapping=TextWrapping.Wrap,Foreground=new SolidColorBrush(Color.FromRgb(95,99,104)),Margin=new Thickness(4,8,4,8)});}
 private void NewMessage(object sender,RoutedEventArgs e){if(!HasSession)return;smsSelected="";ClearImages();RecipientBox.Clear();MessageDraft.Clear();RenderSmsList();RenderSmsThread(false);RecipientBox.Visibility=Visibility.Visible;AnimateIn(RecipientBox,180,4);System.Windows.Input.Keyboard.ClearFocus();MessageHeading.Text="New message";UpdateSmsHeader();MessageHint.Text="Enter a company extension or phone number.";}
 private void SearchChanged(object sender,TextChangedEventArgs e)=>RefreshList();
 private bool darkMode;
 private System.Collections.Generic.Dictionary<string,string> preferences=new();
 private string PreferencesPath=>System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JPGStudios","Voice","preferences.json");
 private string DefaultVoicePage(){var value=preferences.GetValueOrDefault("startupPage","Calls");return value is "Calls" or "Messages" or "Contacts" or "Settings" or "About"?value:"Calls";}
 private void LoadPreferences(){try{if(System.IO.File.Exists(PreferencesPath))preferences=System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string,string>>(System.IO.File.ReadAllText(PreferencesPath))??new();darkMode=preferences.GetValueOrDefault("dark")=="True";motionEnabled=preferences.GetValueOrDefault("motion")!="False";loadingEnabled=preferences.GetValueOrDefault("loader")!="False";}catch{}}
 private void SavePreferences(){if(!HasSession)return;try{preferences["dark"]=darkMode.ToString();preferences["motion"]=motionEnabled.ToString();preferences["loader"]=loadingEnabled.ToString();System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PreferencesPath)!);System.IO.File.WriteAllText(PreferencesPath+".tmp",System.Text.Json.JsonSerializer.Serialize(preferences));System.IO.File.Move(PreferencesPath+".tmp",PreferencesPath,true);}catch{MessageBox.Show("Unable to save local preferences.");}}
 private StackPanel BuildPhoneSettings(){
 var root=new StackPanel();var panel=new StackPanel();
 StackPanel Card(string title){var body=new StackPanel();body.Children.Add(new TextBlock{Text=title,FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)});root.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(16),Padding=new Thickness(18),Margin=new Thickness(0,0,0,12),Child=body});return body;}
 void Label(StackPanel target,string label){target.Children.Add(new TextBlock{Text=label,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,5)});}
 void Field(StackPanel target,string key,string label){Label(target,label);var box=new TextBox{Text=preferences.GetValueOrDefault(key,""),Height=40,VerticalContentAlignment=VerticalAlignment.Center};box.TextChanged+=(_,_)=>{if(!HasSession)return;preferences[key]=box.Text;SavePreferences();};target.Children.Add(box);}
 panel=Card("FreePBX configuration");Field(panel,"sipHost","Server address");
 var pair=new Grid();pair.ColumnDefinitions.Add(new ColumnDefinition());pair.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(12)});pair.ColumnDefinitions.Add(new ColumnDefinition());var left=new StackPanel();var right=new StackPanel();Grid.SetColumn(right,2);pair.Children.Add(left);pair.Children.Add(right);Field(left,"sipPort","SIP port");Field(right,"sipExtension","Extension");panel.Children.Add(pair);
 Label(panel,"Transport protocol");var transport=new ComboBox{Style=(Style)FindResource("AudioCombo"),ItemsSource=new[]{"UDP","TCP","TLS"},SelectedItem=preferences.GetValueOrDefault("sipTransport","UDP").ToUpperInvariant(),Height=40};transport.SelectionChanged+=(_,_)=>{if(!HasSession)return;preferences["sipTransport"]=transport.SelectedItem as string??"UDP";SavePreferences();};panel.Children.Add(transport);
 Field(panel,"sipUser","SIP authentication username");Label(panel,"SIP password");
 string key="sipSecret:"+ProfileValue("email").ToLowerInvariant();
 var password=new PasswordBox{Height=42,VerticalContentAlignment=VerticalAlignment.Center};
 try{if(preferences.TryGetValue(key,out var encrypted))password.Password=System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(encrypted),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));}catch{}
 password.PasswordChanged+=(_,_)=>{if(!HasSession)return;try{if(password.Password.Length==0)preferences.Remove(key);else preferences[key]=Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(password.Password),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));SavePreferences();}catch{MessageBox.Show("Unable to encrypt SIP password.");}};var revealTip=new System.Windows.Controls.ToolTip{Content="Hover to reveal SIP password"};
 password.ToolTip=revealTip;
 System.Windows.Controls.ToolTipService.SetInitialShowDelay(password,500);
 password.ToolTipOpening+=(_,_)=>{revealTip.Content=HasSession?password.Password:"";};
 password.ToolTipClosing+=(_,_)=>{revealTip.Content="Hover to reveal SIP password";};
 panel.Children.Add(password);
 panel.Children.Add(ButtonFor("Cancel registration / disconnect",()=>{manualSipDisconnect=true;StopSip();}));var testStatus=new TextBlock{Text="Not tested",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0)};var testButton=new Button{Content="Register extension",HorizontalContentAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,16,0,0),Padding=new Thickness(14,12,14,12),Background=new SolidColorBrush(Color.FromRgb(37,99,235)),Foreground=Brushes.White};panel.Children.Add(testButton);panel.Children.Add(testStatus);
 testButton.Click+=async (_,_)=>{if(!HasSession||autoSipBusy)return;manualSipDisconnect=false;testButton.IsEnabled=false;testStatus.Text="Registering extension…";try{var result=await TestSipConnection();if(HasSession)testStatus.Text=result;}catch(OperationCanceledException){testStatus.Text="Registration cancelled or timed out after retries. "+sipDiagnostic;}catch(Exception ex){testStatus.Text="Registration failed: "+ex.Message;}finally{testButton.IsEnabled=HasSession;}};
 var sms=Card("Messaging configuration");Field(sms,"smsEndpoint","Messaging API endpoint");Field(sms,"smsNumber","Messaging number");var smsStatus=new TextBlock{Text="Not tested",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,0)};var smsTest=new Button{Content="Test messaging connection",Margin=new Thickness(0,12,0,0),Padding=new Thickness(12)};sms.Children.Add(smsTest);sms.Children.Add(smsStatus);
 async System.Threading.Tasks.Task CheckMessaging(){if(!HasSession||!smsTest.IsEnabled)return;smsTest.IsEnabled=false;smsStatus.Text="Connecting…";try{var endpoint=preferences.GetValueOrDefault("smsEndpoint","").Trim();if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="sms.jpgstudiosproductionsllc.com"||!uri.IsDefaultPort||uri.UserInfo.Length!=0){smsStatus.Text="Enter https://sms.jpgstudiosproductionsllc.com";return;}using var client=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(10)};using var response=await client.GetAsync(new Uri(uri,"/api/health"));if(!HasSession)return;if(!response.IsSuccessStatusCode){smsStatus.Text="Disconnected — HTTP "+(int)response.StatusCode;return;}using var json=System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());var data=json.RootElement;smsStatus.Text=data.TryGetProperty("service",out var service)&&service.GetString()=="JPG-Message"&&data.TryGetProperty("status",out var status)&&status.GetString()=="online"&&data.TryGetProperty("database",out var db)&&db.GetString()=="connected"?"Server connected":"Unexpected server response";if(smsStatus.Text=="Server connected"){using var auth=await MessagingRequest("/api/messages");smsStatus.Text="Messaging connected — company session verified";}}catch{smsStatus.Text="Messaging server unavailable";}finally{smsTest.IsEnabled=HasSession;}}
 smsTest.Click+=async (_,_)=>await CheckMessaging();sms.Loaded+=async (_,_)=>await CheckMessaging();return root;}

 private SIPSorcery.SIP.App.SIPUserAgent? callAgent;
 private bool callPending;
 private Grid? activeCallPanel;
 private TextBlock? activeCallStatus;
 private System.Windows.Threading.DispatcherTimer? activeCallTimer;
 private DateTime activeCallStarted;
 private bool activeHeld;
 private bool activeMuted;
 private SIPSorceryMedia.Windows.WindowsAudioEndPoint? activeAudio;
 private void ShowActiveCall(string number){
 if(DialWorkspace.Parent is not Grid parent)return;
 DialWorkspace.Visibility=Visibility.Collapsed;MessageSide.Visibility=Visibility.Collapsed;
 var panel=new Grid();activeCallPanel=panel;parent.Children.Add(panel);
 panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
 var identity=new StackPanel{VerticalAlignment=VerticalAlignment.Center};panel.Children.Add(identity);
 identity.Children.Add(new Border{Width=120,Height=120,CornerRadius=new CornerRadius(60),Background=new SolidColorBrush(Color.FromRgb(37,99,235)),HorizontalAlignment=HorizontalAlignment.Center,Child=new TextBlock{Text="\uE77B",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=48,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
 identity.Children.Add(new TextBlock{Text=number,FontSize=30,FontWeight=FontWeights.Normal,TextWrapping=TextWrapping.Wrap,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,24,0,8)});
 activeCallStatus=new TextBlock{Text="Calling…",FontSize=15,Foreground=new SolidColorBrush(darkMode?Color.FromRgb(180,180,180):Color.FromRgb(95,99,104)),HorizontalAlignment=HorizontalAlignment.Center};identity.Children.Add(activeCallStatus);
 var controls=new StackPanel{Margin=new Thickness(8,0,8,18)};Grid.SetRow(controls,1);panel.Children.Add(controls);var actions=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(0,0,0,16)};controls.Children.Add(actions);
 Button Control(string label,Action action){var button=new Button{Content=label,Margin=new Thickness(3,5,3,5),Padding=new Thickness(10,13,10,13),HorizontalContentAlignment=HorizontalAlignment.Center,Background=new SolidColorBrush(darkMode?Color.FromRgb(48,48,48):Color.FromRgb(232,237,244)),Foreground=new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36)),FontSize=22};button.Template=PhoneButtonTemplate();button.Click+=(_,_)=>action();return button;}
 void StyleAction(Button button,string glyph,string label,bool selected=false){
 var content=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
 var icon=new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=22,Foreground=selected?new SolidColorBrush(darkMode?Color.FromRgb(147,197,253):Color.FromRgb(37,99,235)):darkMode?Brushes.White:new SolidColorBrush(Color.FromRgb(35,45,60)),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 content.Children.Add(new Border{Width=44,Height=44,CornerRadius=new CornerRadius(22),Background=new SolidColorBrush(selected?(darkMode?Color.FromRgb(30,58,95):Color.FromRgb(219,234,254)):darkMode?Color.FromRgb(55,55,55):Color.FromRgb(232,237,244)),HorizontalAlignment=HorizontalAlignment.Center,Child=icon});
 content.Children.Add(new TextBlock{Text=label,FontSize=12,FontWeight=FontWeights.Medium,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,7,0,0)});
 button.Content=content;button.ToolTip=label;button.Background=Brushes.Transparent;button.Foreground=darkMode?Brushes.White:new SolidColorBrush(Color.FromRgb(35,45,60));System.Windows.Automation.AutomationProperties.SetName(button,label);
 }
 var keys=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Visibility=Visibility.Collapsed};
 foreach(char digit in "123456789*0#"){char d=digit;keys.Children.Add(Control(d.ToString(),async ()=>{if(callAgent==null||callPending||activeHeld)return;try{await callAgent.SendDtmf((byte)(d=='*'?10:d=='#'?11:d-'0'));}catch(Exception ex){MessageBox.Show(ex.Message);}}));}
 Button? hold=null;hold=Control("Hold",()=>{if(callAgent==null||callPending)return;try{if(activeHeld)callAgent.TakeOffHold();else callAgent.PutOnHold();activeHeld=!activeHeld;StyleAction(hold!,activeHeld?"\uE768":"\uE769",activeHeld?"Resume":"Hold",activeHeld);}catch(Exception ex){MessageBox.Show(ex.Message);}});StyleAction(hold,"\uE769","Hold");actions.Children.Add(hold);
 Button? mute=null;mute=Control("Mute",async ()=>{var audio=activeAudio;if(audio==null||callPending)return;mute!.IsEnabled=false;try{var method=audio.GetType().GetMethod(activeMuted?"ResumeAudio":"PauseAudio",Type.EmptyTypes);if(method==null)throw new NotSupportedException("Microphone mute is unavailable in this audio driver.");if(method.Invoke(audio,null) is System.Threading.Tasks.Task task)await task;if(activeAudio!=audio)return;activeMuted=!activeMuted;StyleAction(mute,activeMuted?"\uEC54":"\uE720",activeMuted?"Unmute":"Mute",activeMuted);}catch(Exception ex){MessageBox.Show(ex.Message);}finally{mute.IsEnabled=true;}});StyleAction(mute,"\uE720","Mute");actions.Children.Add(mute);
 Button? keypad=null;keypad=Control("Keypad",()=>{bool show=keys.Visibility!=Visibility.Visible;keys.Visibility=show?Visibility.Visible:Visibility.Collapsed;identity.Visibility=show?Visibility.Collapsed:Visibility.Visible;StyleAction(keypad!,"\uE75F","Keypad",show);});StyleAction(keypad,"\uE75F","Keypad");actions.Children.Add(keypad);controls.Children.Add(keys);foreach(Button action in actions.Children){action.Height=82;action.Padding=new Thickness(2);action.FontSize=14;action.FontWeight=FontWeights.SemiBold;}foreach(Button key in keys.Children){key.FontSize=25;key.Height=52;}
 var end=Control("End call",()=>{EndVoiceCall();SipStatus(sipOnline);});end.Background=new SolidColorBrush(Color.FromRgb(220,38,38));end.Foreground=Brushes.White;end.Content=new TextBlock{Text="\uE137",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=25};end.ToolTip="End call";end.Width=76;end.Height=60;end.Padding=new Thickness(0);end.Margin=new Thickness(0,14,0,8);end.HorizontalAlignment=HorizontalAlignment.Center;controls.Children.Add(end);
 }
 private void StartActiveCallTimer(){historyConnected=DateTime.UtcNow;activeCallStarted=DateTime.UtcNow;if(activeCallStatus!=null)activeCallStatus.Text="Connected • 00:00";activeCallTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};activeCallTimer.Tick+=(_,_)=>{if(activeCallStatus!=null)activeCallStatus.Text=(activeHeld?"On hold • ":"Connected • ")+(DateTime.UtcNow-activeCallStarted).ToString(@"hh\:mm\:ss");};activeCallTimer.Start();}
 private void CloseActiveCall(){activeCallTimer?.Stop();activeCallTimer=null;activeHeld=false;activeMuted=false;activeAudio=null;if(activeCallPanel?.Parent is Grid parent)parent.Children.Remove(activeCallPanel);activeCallPanel=null;activeCallStatus=null;DialWorkspace.Visibility=page=="Messages"?Visibility.Collapsed:Visibility.Visible;MessageSide.Visibility=page=="Messages"?Visibility.Visible:Visibility.Collapsed;}
 private void PlayEndTone(){
 try{
 const int rate=22050;const double duration=.24;int count=(int)(rate*duration);
 using var buffer=new System.IO.MemoryStream();using(var writer=new System.IO.BinaryWriter(buffer,System.Text.Encoding.ASCII,true)){
 writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
 for(int i=0;i<count;i++){double t=(double)i/rate;double local=t<.105?t:t-.125;double envelope=local<0||local>.105?0:Math.Min(1,local/.012)*Math.Min(1,(.105-local)/.035);double frequency=t<.125?660:440;writer.Write((short)(Math.Sin(2*Math.PI*frequency*local)*envelope*4500));}}
 var file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"JPGStudiosVoice-EndTone.wav");System.IO.File.WriteAllBytes(file,buffer.ToArray());var player=new System.Media.SoundPlayer(file);player.Play();
 }catch(Exception ex){System.Diagnostics.Debug.WriteLine("End tone: "+ex.Message);}
 }
 private MediaPlayer? phoneEffect;
 private void StopPhoneEffect(){phoneEffect?.Close();phoneEffect=null;}
 private void PlayPhoneEffect(string file,bool loop){StopPhoneEffect();var path=System.IO.Path.Combine(AppContext.BaseDirectory,"SFX",file);if(!System.IO.File.Exists(path))return;var player=new MediaPlayer();phoneEffect=player;player.Volume=0.65;player.MediaEnded+=(_,_)=>{if(phoneEffect!=player)return;if(loop){player.Position=TimeSpan.Zero;player.Play();}else StopPhoneEffect();};player.MediaFailed+=(_,_)=>{if(phoneEffect==player)StopPhoneEffect();};player.Open(new Uri(path));player.Play();}
 private StackPanel BuildRingtoneSettings(){
 var panel=new StackPanel{Margin=new Thickness(0,8,0,0)};
 var accent=new SolidColorBrush(Color.FromRgb(37,99,235));var muted=new SolidColorBrush(Color.FromRgb(95,99,104));
 var heading=new Grid{Margin=new Thickness(0,0,0,16)};heading.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(60)});heading.ColumnDefinitions.Add(new ColumnDefinition());
 heading.Children.Add(new Border{Width=46,Height=46,CornerRadius=new CornerRadius(23),Background=new SolidColorBrush(Color.FromRgb(219,234,254)),HorizontalAlignment=HorizontalAlignment.Left,Child=new TextBlock{Text="♫",FontSize=24,Foreground=accent,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
 var intro=new StackPanel{VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(intro,1);heading.Children.Add(intro);intro.Children.Add(new TextBlock{Text="Incoming call sound",FontSize=16,FontWeight=FontWeights.SemiBold});intro.Children.Add(new TextBlock{Text="Personalize how your phone rings.",Foreground=muted,FontSize=12,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});panel.Children.Add(heading);
 var picker=new ComboBox{Style=(Style)FindResource("AudioCombo"),MinHeight=44,Margin=new Thickness(0,6,0,12)};
 var folder=System.IO.Path.Combine(AppContext.BaseDirectory,"SFX");if(System.IO.Directory.Exists(folder))foreach(var file in System.IO.Directory.GetFiles(folder,"*.mp3").OrderBy(x=>x)){var name=System.IO.Path.GetFileName(file);if(!name.Equals("Dial Effect.mp3",StringComparison.OrdinalIgnoreCase))picker.Items.Add(name);}
 picker.SelectedItem=preferences.GetValueOrDefault("ringtone","Office 1.mp3");if(picker.SelectedIndex<0&&picker.Items.Count>0)picker.SelectedIndex=0;
 picker.IsEnabled=picker.Items.Count>0;
 picker.SelectionChanged+=(_,_)=>{if(picker.SelectedItem is string name){preferences["ringtone"]=name;SavePreferences();}};
 panel.Children.Add(new TextBlock{Text="RINGTONE",FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=muted});panel.Children.Add(picker);
 var actions=new StackPanel{Orientation=Orientation.Horizontal};var preview=ButtonFor("▶  Preview ringtone",()=>{if(callAgent==null&&declineIncoming==null&&picker.SelectedItem is string name)PlayPhoneEffect(name,false);});preview.Background=accent;preview.Foreground=Brushes.White;preview.Padding=new Thickness(18,12,18,12);preview.IsEnabled=picker.IsEnabled;actions.Children.Add(preview);
 var stop=ButtonFor("■  Stop",()=>{if(callAgent==null&&declineIncoming==null)StopPhoneEffect();});stop.Background=Brushes.White;stop.Padding=new Thickness(18,12,18,12);stop.Margin=new Thickness(8,4,0,4);actions.Children.Add(stop);panel.Children.Add(actions);
 panel.Children.Add(new TextBlock{Text=picker.IsEnabled?"Your ringtone selection is saved automatically.":"No ringtone files were found in the SFX folder.",FontSize=12,Foreground=muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0)});
 return panel;
 }
 private async void EndVoiceCall(){bool playEnd=callAgent!=null;if(callAgent!=null)FinishHistory(historyConnected.HasValue?"Completed":"Not connected");StopPhoneEffect();var agent=callAgent;bool pending=callPending;callAgent=null;callPending=false;CloseActiveCall();if(FindName("VoiceCallButton") is Button b)b.Content="Call";RefreshVoiceCallButton();if(agent==null)return;if(playEnd)PlayEndTone();try{if(pending)agent.Cancel();else agent.Hangup();}catch(Exception ex){System.Diagnostics.Debug.WriteLine("SIP termination: "+ex);}finally{await System.Threading.Tasks.Task.Delay(pending?32000:5000);try{if(agent!=incomingListener)agent.Dispose();}catch(Exception ex){System.Diagnostics.Debug.WriteLine("SIP cleanup: "+ex);}}}
 private async void VoiceCallClick(object sender,RoutedEventArgs e){
 if(callAgent!=null){EndVoiceCall();SipStatus(sipOnline);return;}
 if(!HasSession||!sipOnline){MessageBox.Show("Register your extension first.");return;}
 string number=DialNumber();
 if(!ValidDialNumber(number)){MessageBox.Show("Enter a phone number or extension.");return;}
 string host=preferences.GetValueOrDefault("sipHost",""),port=preferences.GetValueOrDefault("sipPort","26026"),user=preferences.GetValueOrDefault("sipUser","");if(string.IsNullOrWhiteSpace(user))user=preferences.GetValueOrDefault("sipExtension","");
 try{
 string secret=System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(preferences["sipSecret:"+ProfileValue("email").ToLowerInvariant()]),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
 var agent=new SIPSorcery.SIP.App.SIPUserAgent(phoneTransport!,null);callAgent=agent;callPending=true;BeginHistory(number,"Outgoing");
 agent.OnCallHungup+=_=>Dispatcher.BeginInvoke(new Action(()=>{if(callAgent==agent){EndVoiceCall();SipStatus(sipOnline);}}));
 var audio=new SIPSorceryMedia.Windows.WindowsAudioEndPoint(new SIPSorcery.Media.AudioEncoder());activeAudio=audio;
 var media=new SIPSorcery.Media.VoIPMediaSession(audio.ToMediaEndPoints());
 if(sender is Button b)b.Content="Hang up";RefreshVoiceCallButton();CallerLabel.Text="Calling "+number+"…";ShowActiveCall(DialInput.Text);DialInput.Clear();PlayPhoneEffect("Dial Effect.mp3",true);
 bool ok=await agent.Call("sip:"+number.Replace("#","%23")+"@"+host+":"+port,user,secret,media);
 if(callAgent!=agent){if(ok){try{agent.Hangup();}catch(Exception ex){System.Diagnostics.Debug.WriteLine("Late answer termination: "+ex);}}return;}StopPhoneEffect();callPending=false;
 if(ok){CallerLabel.Text="In call • "+number;StartActiveCallTimer();}else{EndVoiceCall();SipStatus(sipOnline);MessageBox.Show("Call failed or was declined.");}
 }catch(Exception ex){if(callAgent!=null){EndVoiceCall();SipStatus(sipOnline);MessageBox.Show("Call failed: "+ex.Message);}}
 }
 private System.Net.Sockets.UdpClient? sipSocket;
 private System.Threading.CancellationTokenSource? sipLifetime;
 private bool sipOnline;
 private bool manualSipDisconnect;
 private int reconnectAttempt;
 private bool reconnectBusy;
 private readonly System.Windows.Threading.DispatcherTimer reconnectTimer=new(){Interval=TimeSpan.FromSeconds(15)};
 private void InitSipRecovery(){reconnectTimer.Tick+=async (_,_)=>await RetrySipRegistration();reconnectTimer.Start();}
 private async System.Threading.Tasks.Task RetrySipRegistration(){
  if(reconnectBusy||autoSipBusy||manualSipDisconnect||sipOnline||!HasSession||phoneTransport!=null||callAgent!=null||declineIncoming!=null)return;
  reconnectBusy=true;
  try{
   if(!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())return;
   reconnectAttempt++;
   if(reconnectAttempt>1&&reconnectAttempt%4!=0)return;
   var outcome=await TestSipConnection();
   if(sipOnline){reconnectAttempt=0;TrayNotice("Phone reconnected","Your JPGStudios Voice extension is online again.");}
   else System.Diagnostics.Debug.WriteLine("SIP recovery: "+outcome);
  }catch(Exception ex){System.Diagnostics.Debug.WriteLine("SIP recovery failed: "+ex.Message);}
  finally{reconnectBusy=false;}
 }
 private string sipDiagnostic="";
 private bool formattingDial;
 private string DialNumber()=>System.Text.RegularExpressions.Regex.Replace(DialInput.Text.Trim(),@"[\s()\-]","");
 private void FormatDialInput(){if(formattingDial)return;string raw=DialNumber();if(!System.Text.RegularExpressions.Regex.IsMatch(raw,@"^[0-9]{0,10}$"))return;string formatted=raw.Length<=4?raw:raw.Length<=6?"("+raw.Substring(0,3)+") "+raw.Substring(3):"("+raw.Substring(0,3)+") "+raw.Substring(3,3)+"-"+raw.Substring(6);if(formatted==DialInput.Text)return;formattingDial=true;try{DialInput.Text=formatted;DialInput.CaretIndex=formatted.Length;}finally{formattingDial=false;}}
 private ControlTemplate PhoneButtonTemplate(){return (ControlTemplate)FindResource("VoicePhoneTemplate");}
 private bool ValidDialNumber(string number)=>System.Text.RegularExpressions.Regex.IsMatch(number,@"^(?:[0-9]{4}|[0-9]{10}|1[0-9]{10}|\+[1-9][0-9]{7,14}|911|[2-9]11|\*[0-9]{2,5}#?)$");
 private void RefreshVoiceCallButton(){if(FindName("VoiceCallButton") is Button b){bool ready=callAgent!=null||(HasSession&&sipOnline&&ValidDialNumber(DialNumber()));b.IsEnabled=ready;b.Content=new TextBlock{Text=callAgent!=null?"\uE137":"\uE717",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=19,Foreground=ready?Brushes.White:Brushes.Gray};b.ToolTip=callAgent!=null?"Hang up":!HasSession?"Sign in to place calls":!sipOnline?"Phone service is offline":!ValidDialNumber(DialNumber())?"Enter a valid phone number or extension":"Call";b.Foreground=ready?Brushes.White:Brushes.Gray;b.Background=ready?new SolidColorBrush(callAgent!=null?Color.FromRgb(185,28,28):Color.FromRgb(37,99,235)):new SolidColorBrush(darkMode?Color.FromRgb(48,48,48):Color.FromRgb(229,231,235));System.Windows.Automation.AutomationProperties.SetName(b,callAgent!=null?"Hang up":"Call");}}
 private void SipStatus(bool online){sipOnline=online;if(online)reconnectAttempt=0;UpdateConnectionSummary();UpdateWelcomeConnection();RefreshVoiceCallButton();CallerLabel.Text=online?"Extension "+preferences.GetValueOrDefault("sipExtension","")+" • Online":HasSession?"Signed in • Phone offline":"Sign in required";if(FindName("SipStatusLabel") is TextBlock t){t.Text=online?(doNotDisturb?"● DND":"● Online"):"● Offline";t.Foreground=online?(doNotDisturb?Brushes.Firebrick:Brushes.SeaGreen):Brushes.DimGray;}}
 private void StopSip(){declineIncoming?.Invoke();EndVoiceCall();phoneRegistration?.Stop();phoneRegistration=null;incomingListener=null;phoneTransport?.Shutdown();phoneTransport=null;sipLifetime?.Cancel();sipSocket?.Dispose();sipSocket=null;SipStatus(false);}

 private bool autoSipBusy;
 private bool startupSipAttempted;
 private Action<string>? sipProgress;
 private void ReportSipProgress(string message){sipDiagnostic=message;sipProgress?.Invoke(message);}
 private bool startupShown;
 private Grid CreateServiceOverlay(string title,string message,out TextBlock heading,out TextBlock status,out ProgressBar progress,out Button action){
 var root=(Grid)Content;
 var ink=new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36));
 var accent=new SolidColorBrush(darkMode?Color.FromRgb(96,165,250):Color.FromRgb(37,99,235));
 var muted=new SolidColorBrush(darkMode?Color.FromRgb(180,180,180):Color.FromRgb(95,99,104));
 var track=new SolidColorBrush(darkMode?Color.FromRgb(48,48,48):Color.FromRgb(229,231,235));
 var overlay=new Grid{Background=new LinearGradientBrush(darkMode?Color.FromRgb(15,19,29):Color.FromRgb(235,242,253),darkMode?Color.FromRgb(12,13,17):Colors.White,90),Focusable=true};
 Grid.SetRowSpan(overlay,Math.Max(1,root.RowDefinitions.Count));Grid.SetColumnSpan(overlay,Math.Max(1,root.ColumnDefinitions.Count));Panel.SetZIndex(overlay,10000);root.Children.Add(overlay);
 var panel=new StackPanel{Width=440,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};var shell=new Border{Width=510,Padding=new Thickness(30),CornerRadius=new CornerRadius(24),Background=new SolidColorBrush(darkMode?Color.FromRgb(23,29,42):Colors.White),BorderBrush=track,BorderThickness=new Thickness(1),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Child=panel};overlay.Children.Add(shell);panel.UseLayoutRounding=true;
 var emblem=new Grid{Width=132,Height=132,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,24)};
 var ring=new Grid{Width=112,Height=112,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,RenderTransformOrigin=new Point(.5,.5)};
 ring.Children.Add(new System.Windows.Shapes.Ellipse{Stroke=track,StrokeThickness=3,Margin=new Thickness(5)});
 ring.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M 56,5 A 51,51 0 0 1 107,56"),Stroke=accent,StrokeThickness=3,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
 var rotation=new RotateTransform();ring.RenderTransform=rotation;emblem.Children.Add(ring);
 if(motionEnabled&&SystemParameters.ClientAreaAnimation)rotation.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(1200)){RepeatBehavior=RepeatBehavior.Forever});
 overlay.Unloaded+=(_,_)=>rotation.BeginAnimation(RotateTransform.AngleProperty,null);
 var glyph=new System.Windows.Controls.Image{Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/JPGStudios%20Productions%20LLC..png")),Width=82,Height=82,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,SnapsToDevicePixels=true,UseLayoutRounding=true};
 RenderOptions.SetBitmapScalingMode(glyph,BitmapScalingMode.HighQuality);
 emblem.Children.Add(new Border{Width=94,Height=94,CornerRadius=new CornerRadius(47),Background=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Child=glyph});panel.Children.Add(emblem);
 panel.Children.Add(new TextBlock{Text="JPGStudios Voice",FontSize=36,FontWeight=FontWeights.SemiBold,Foreground=ink,TextAlignment=TextAlignment.Center});
 panel.Children.Add(new TextBlock{Text="YOUR WORKPLACE. CONNECTED.",FontSize=12,Foreground=muted,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,8,0,28)});
 heading=new TextBlock{Text=title,FontSize=23,FontWeight=FontWeights.SemiBold,Foreground=ink,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap};panel.Children.Add(heading);
 status=new TextBlock{Text=message,Foreground=muted,FontSize=14,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12,12,12,26)};panel.Children.Add(status);
 progress=new ProgressBar{Height=6,Maximum=100,IsIndeterminate=true,Foreground=accent,Background=track,BorderThickness=new Thickness(0),Margin=new Thickness(36,0,36,0)};
 progress.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ProgressBar'><Border Background='{TemplateBinding Background}' CornerRadius='3' ClipToBounds='True'><Grid x:Name='PART_Track'><Border x:Name='PART_Indicator' Background='{TemplateBinding Foreground}' CornerRadius='3' HorizontalAlignment='Left'/></Grid></Border></ControlTemplate>");
 var progressControl=progress;progressControl.IsIndeterminate=false;progressControl.Value=0;progressControl.Height=6;panel.Children.Add(progressControl);
 var percentage=new TextBlock{Text="Preparing…",Foreground=muted,FontSize=12,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,10,0,0)};panel.Children.Add(percentage);
 progressControl.ValueChanged+=(_,e)=>percentage.Text=e.NewValue>=100?"Ready":"Initializing services…";progressControl.IsVisibleChanged+=(_,_)=>percentage.Visibility=progressControl.Visibility;
 var elapsed=System.Diagnostics.Stopwatch.StartNew();
 var duration=title=="Starting up"?10000.0:5000.0;
 var ticker=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
 ticker.Tick+=(_,_)=>{if(progressControl.Value>=100||progressControl.Visibility!=Visibility.Visible){ticker.Stop();return;}var estimate=95*(1-Math.Exp(-elapsed.Elapsed.TotalMilliseconds/(duration/2.5)));progressControl.Value=Math.Max(progressControl.Value,Math.Min(95,estimate));};
 ticker.Start();overlay.Unloaded+=(_,_)=>ticker.Stop();
  action=new Button{Content="Cancel",Visibility=Visibility.Collapsed,Margin=new Thickness(100,30,100,0),Template=PhoneButtonTemplate(),Padding=new Thickness(12),Background=track,Foreground=ink,HorizontalContentAlignment=HorizontalAlignment.Center};panel.Children.Add(action);
 var footer=new TextBlock{Text="JPGStudios Productions LLC  •  v"+VoiceInstalledVersion.ToString(3)+" Alpha",Foreground=muted,FontSize=11,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,24)};overlay.Children.Add(footer);
 if(motionEnabled&&SystemParameters.ClientAreaAnimation){shell.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(420)));var slide=new TranslateTransform(0,14);shell.RenderTransform=slide;slide.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(14,0,TimeSpan.FromMilliseconds(450)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});}overlay.Focus();return overlay;
 }
 private void RemoveServiceOverlay(Grid overlay){if(overlay.Parent is Grid root)root.Children.Remove(overlay);}
 private ProgressBar? startupProgress;
 private async System.Threading.Tasks.Task AutoRegisterSip(){
 if(autoSipBusy||!HasSession||sipOnline)return;
 autoSipBusy=true;startupSipAttempted=true;
 var overlay=CreateServiceOverlay("Connecting your phone","Contacting FreePBX…",out var heading,out var status,out var progress,out var action);
 var parentProgress=startupProgress;if(parentProgress!=null){progress.Value=parentProgress.Value;progress.ValueChanged+=(_,e)=>parentProgress.Value=Math.Max(parentProgress.Value,e.NewValue);}
 var clock=System.Diagnostics.Stopwatch.StartNew();bool cancelled=false;action.Content="Cancel";action.Visibility=Visibility.Visible;
 action.Click+=(_,_)=>{if(cancelled)return;cancelled=true;action.IsEnabled=false;try{StopSip();}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}try{MessageBox.Show(this,"Startup canceled. JPGStudios Voice will now close.","JPGStudios Voice",MessageBoxButton.OK,MessageBoxImage.Information);}finally{Application.Current.Shutdown();Environment.Exit(0);}};
 bool retry=false;
 try{
 sipProgress=message=>{if(!cancelled)status.Text=message;};
 string result;try{result=await TestSipConnection();}catch(Exception ex){result="Phone connection failed: "+(ex is OperationCanceledException?sipDiagnostic:ex.Message);}
 if(cancelled)return;
 status.Text=sipOnline?"Registration accepted. Preparing phone service…":result;
 await System.Threading.Tasks.Task.Delay(Math.Max(0,5000-(int)clock.ElapsedMilliseconds));if(cancelled)return;
 if(sipOnline){heading.Text="Phone connected";status.Text="Extension "+preferences.GetValueOrDefault("sipExtension","")+" is registered.";progress.IsIndeterminate=false;progress.Value=parentProgress==null?100:95;progress.Foreground=parentProgress==null?Brushes.SeaGreen: new SolidColorBrush(Color.FromRgb(59,130,246));action.Visibility=Visibility.Collapsed;if(page=="Calls")Show("Calls");await System.Threading.Tasks.Task.Delay(900);}
 else{heading.Text="Unable to connect";progress.Visibility=Visibility.Collapsed;action.Visibility=Visibility.Collapsed;var completion=new System.Threading.Tasks.TaskCompletionSource<bool>();var panel=(StackPanel)((Border)overlay.Children[0]).Child;var again=new Button{Content="Retry",Margin=new Thickness(0,12,0,0),Padding=new Thickness(12)};var skip=new Button{Content="Continue offline",Margin=new Thickness(0,8,0,0),Padding=new Thickness(12)};panel.Children.Add(again);panel.Children.Add(skip);again.Click+=(_,_)=>completion.TrySetResult(true);skip.Click+=(_,_)=>completion.TrySetResult(false);retry=await completion.Task;}
 }finally{sipProgress=null;autoSipBusy=false;RemoveServiceOverlay(overlay);}
 if(retry)await AutoRegisterSip();
 }
 private async System.Threading.Tasks.Task<string> TestSipConnection(){
 if(!HasSession)return "Sign in first.";
 StopSip();sipDiagnostic="Preparing registration";
 string host=preferences.GetValueOrDefault("sipHost","").Trim(),ext=preferences.GetValueOrDefault("sipExtension","").Trim(),user=preferences.GetValueOrDefault("sipUser","").Trim();
 if(user.Length==0)user=ext;
 if(preferences.GetValueOrDefault("sipTransport","UDP").ToUpperInvariant()!="UDP")return "Registration currently supports UDP only.";
 if(Uri.CheckHostName(host)==UriHostNameType.Unknown||!int.TryParse(preferences.GetValueOrDefault("sipPort",""),out int port)||port<1||port>65535||!System.Text.RegularExpressions.Regex.IsMatch(ext,@"^[0-9]+$")||!System.Text.RegularExpressions.Regex.IsMatch(user,@"^[a-zA-Z0-9_.-]+$"))return "Check server, port, extension and username.";
 string secretKey="sipSecret:"+ProfileValue("email").ToLowerInvariant();
 if(!preferences.TryGetValue(secretKey,out var encrypted))return "Enter your SIP password.";
 string secret=System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(encrypted),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
 var lifetime=new System.Threading.CancellationTokenSource();sipLifetime=lifetime;
 var ips=await System.Net.Dns.GetHostAddressesAsync(host,lifetime.Token);var ip=Array.Find(ips,x=>x.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork);
 if(ip==null)return "IPv4 server address required.";
 using var probe=new System.Net.Sockets.UdpClient();probe.Connect(ip,port);var local=((System.Net.IPEndPoint)probe.Client.LocalEndPoint!).Address;
 var transport=new SIPSorcery.SIP.SIPTransport();phoneTransport=transport;
 transport.AddSIPChannel(new SIPSorcery.SIP.SIPUDPChannel(new System.Net.IPEndPoint(local,0)));
 transport.SIPTransportRequestReceived+=async (localEndPoint,remoteEndPoint,request)=>{
 if(request.Method==SIPSorcery.SIP.SIPMethodsEnum.OPTIONS){
 var response=SIPSorcery.SIP.SIPResponse.GetResponse(request,SIPSorcery.SIP.SIPResponseStatusCodesEnum.Ok,null);
 await transport.SendResponseAsync(response);
 }
 };
 var listener=new SIPSorcery.SIP.App.SIPUserAgent(transport,null);incomingListener=listener;
 listener.OnIncomingCall+=(ua,req)=>Dispatcher.BeginInvoke(new Action(()=>ReceivePhoneCall(ua,req)));
 var registration=new SIPSorcery.SIP.App.SIPRegistrationUserAgent(transport,user,secret,host+":"+port,120);phoneRegistration=registration;
 var completion=new System.Threading.Tasks.TaskCompletionSource<string>(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
 registration.RegistrationSuccessful+=(uri,response)=>Dispatcher.BeginInvoke(new Action(()=>{if(phoneRegistration==registration){SipStatus(true);completion.TrySetResult("Registered successfully — extension "+ext+" (UDP).");}}));
 registration.RegistrationFailed+=(uri,response,error)=>Dispatcher.BeginInvoke(new Action(()=>{if(phoneRegistration==registration){SipStatus(false);completion.TrySetResult("Registration failed: "+error);}}));
 ReportSipProgress("Contacting FreePBX…");registration.Start();
 try{var result=await completion.Task.WaitAsync(TimeSpan.FromSeconds(15),lifetime.Token);if(!sipOnline&&phoneRegistration==registration)StopSip();return result;}catch{if(phoneRegistration==registration)StopSip();throw;}
 }
 private SIPSorcery.SIP.SIPTransport? phoneTransport;
 private SIPSorcery.SIP.App.SIPRegistrationUserAgent? phoneRegistration;
 private SIPSorcery.SIP.App.SIPUserAgent? incomingListener;
 private Action? declineIncoming;
 private void ReceivePhoneCall(SIPSorcery.SIP.App.SIPUserAgent agent,SIPSorcery.SIP.SIPRequest request){
 if(agent!=incomingListener)return;
 var uas=agent.AcceptCall(request);
 if(!HasSession||!sipOnline||doNotDisturb||callAgent!=null||declineIncoming!=null){uas.Reject(SIPSorcery.SIP.SIPResponseStatusCodesEnum.BusyHere,null,null);return;}
 string number=request.Header.From.FromURI.User??"Unknown caller";
 string name=request.Header.From.FromName;
 if(string.IsNullOrWhiteSpace(name))name=number;
 TrayNotice("Incoming call",name+" • "+number+" — click to answer or decline.","Calls");
 if(DialWorkspace.Parent is not Grid parent){uas.Reject(SIPSorcery.SIP.SIPResponseStatusCodesEnum.BusyHere,null,null);return;}
 DialWorkspace.Visibility=Visibility.Collapsed;MessageSide.Visibility=Visibility.Collapsed;
 var panel=new Grid{Background=darkMode?new SolidColorBrush(Color.FromRgb(23,23,23)):Brushes.White};activeCallPanel=panel;parent.Children.Add(panel);
 panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
 var identity=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12)};panel.Children.Add(identity);
 identity.Children.Add(new Border{Width=120,Height=120,CornerRadius=new CornerRadius(60),Background=new SolidColorBrush(Color.FromRgb(37,99,235)),HorizontalAlignment=HorizontalAlignment.Center,Child=new TextBlock{Text="\uE77B",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=48,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
 identity.Children.Add(new TextBlock{Text=name,FontSize=30,FontWeight=FontWeights.Normal,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,24,0,8)});
 if(name!=number)identity.Children.Add(new TextBlock{Text=number,TextAlignment=TextAlignment.Center});
 identity.Children.Add(new TextBlock{Text="Incoming call",Foreground=new SolidColorBrush(darkMode?Color.FromRgb(96,165,250):Color.FromRgb(37,99,235)),FontWeight=FontWeights.Normal,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,8,0,0)});
 var controls=new StackPanel{Margin=new Thickness(12,0,12,24)};Grid.SetRow(controls,1);panel.Children.Add(controls);
 var neutral=new SolidColorBrush(darkMode?Color.FromRgb(42,42,42):Color.FromRgb(232,237,244));
 var muted=new SolidColorBrush(darkMode?Color.FromRgb(155,155,155):Color.FromRgb(105,115,125));
 Button Make(string label,string glyph,Brush background,bool enabled){var button=new Button{Content=new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=24,Foreground=enabled?Brushes.White:muted},ToolTip=label,Background=background,IsEnabled=enabled,Height=64,Margin=new Thickness(4),Padding=new Thickness(0)};button.Template=PhoneButtonTemplate();return button;}
 var hold=Make("Hold","\uE769",neutral,false);hold.Height=42;hold.Content=new TextBlock{Text="Ⅱ  Hold",Foreground=muted,FontSize=14};controls.Children.Add(hold);
 var actions=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,10,0,0)};controls.Children.Add(actions);
 void PendingAction(string label,string glyph){var item=new StackPanel();item.Children.Add(Make(label,glyph,neutral,false));item.Children.Add(new TextBlock{Text=label,Foreground=muted,TextAlignment=TextAlignment.Center,FontSize=12,Margin=new Thickness(0,4,0,0)});actions.Children.Add(item);}
 PendingAction("Keypad","\uE75F");PendingAction("Mute","\uE720");
 var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,20,0,0)};controls.Children.Add(buttons);
 var decline=Make("Decline","\uE137",new SolidColorBrush(Color.FromRgb(220,38,38)),true);var answer=Make("Answer","\uE717",new SolidColorBrush(Color.FromRgb(22,128,60)),true);decline.Width=80;answer.Width=80;buttons.Children.Add(decline);buttons.Children.Add(answer);
 BeginHistory(number,"Incoming");bool resolved=false;
 void Dismiss(){resolved=true;declineIncoming=null;StopPhoneEffect();CloseActiveCall();}
 declineIncoming=()=>{if(resolved)return;FinishHistory("Declined");Dismiss();uas.Reject(SIPSorcery.SIP.SIPResponseStatusCodesEnum.Decline,null,null);};
 uas.CallCancelled+=delegate { Dispatcher.BeginInvoke(new Action(()=>{if(!resolved){FinishHistory("Missed");NotifyMissedCall(number);Dismiss();}})); };
 decline.Click+=(_,_)=>declineIncoming?.Invoke();
 answer.Click+=async (_,_)=>{if(resolved)return;Dismiss();callAgent=agent;callPending=false;try{var audio=new SIPSorceryMedia.Windows.WindowsAudioEndPoint(new SIPSorcery.Media.AudioEncoder());activeAudio=audio;var media=new SIPSorcery.Media.VoIPMediaSession(audio.ToMediaEndPoints());ShowActiveCall(number);RefreshVoiceCallButton();if(await agent.Answer(uas,media)){if(callAgent==agent){CallerLabel.Text="In call • "+number;StartActiveCallTimer();}}else if(callAgent==agent)EndVoiceCall();}catch(Exception ex){EndVoiceCall();MessageBox.Show("Unable to answer: "+ex.Message);}};
 agent.OnCallHungup+=_=>Dispatcher.BeginInvoke(new Action(()=>{if(callAgent==agent){EndVoiceCall();SipStatus(sipOnline);}}));
 PlayPhoneEffect(preferences.GetValueOrDefault("ringtone","Office 1.mp3"),true);
 }
  private readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject,System.Collections.Generic.Dictionary<DependencyProperty,Brush>> themeOriginals=new();
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 protected override void OnSourceInitialized(EventArgs e){base.OnSourceInitialized(e);ApplyNativeTitleTheme();}
 private void ApplyNativeTitleTheme(){try{var hwnd=new System.Windows.Interop.WindowInteropHelper(this).Handle;if(hwnd==IntPtr.Zero)return;int value=darkMode?1:0;if(DwmSetWindowAttribute(hwnd,20,ref value,4)!=0)DwmSetWindowAttribute(hwnd,19,ref value,4);}catch(System.Exception){}}
 private void ApplyTheme(){ApplyNativeTitleTheme();Application.Current.Resources["VoiceHover"]=new SolidColorBrush(darkMode?Color.FromArgb(28,255,255,255):Color.FromArgb(22,0,0,0));Application.Current.Resources["VoicePressed"]=new SolidColorBrush(darkMode?Color.FromArgb(45,255,255,255):Color.FromArgb(36,0,0,0));Application.Current.Resources["VoiceComboSurface"]=new SolidColorBrush(darkMode?Color.FromRgb(36,36,36):Colors.White);Application.Current.Resources["VoiceComboInk"]=new SolidColorBrush(darkMode?Colors.White:Color.FromRgb(32,33,36));Application.Current.Resources["VoiceComboBorder"]=new SolidColorBrush(darkMode?Color.FromRgb(75,75,75):Color.FromRgb(213,221,231));Application.Current.Resources["VoiceComboHover"]=new SolidColorBrush(darkMode?Color.FromRgb(45,60,80):Color.FromRgb(219,234,254));void Paint(DependencyObject obj,DependencyProperty prop){if(obj.GetValue(prop) is not SolidColorBrush brush)return;var originals=themeOriginals.GetOrCreateValue(obj);if(!originals.TryGetValue(prop,out var original)){original=brush;originals[prop]=original;}if(original is not SolidColorBrush s)return;var color=s.Color;if(color.A==0)return;var hex=color.ToString();string? replacement=hex switch{"#FFFFFFFF"=>"#FF171717","#FFEEF2F7"=>"#FF101010","#FFF7F9FC"=>"#FF242424","#FF202124"=>"#FFF5F5F5","#FF000000"=>"#FFF5F5F5","#FF696969"=>"#FFB3B3B3","#FF5F6368"=>"#FFB3B3B3","#FF68717B"=>"#FFB3B3B3","#FF59636F"=>"#FFB3B3B3","#FF37414B"=>"#FFD4D4D4","#FFDBEAFE"=>"#FF172C49","#FFE5E7EB"=>"#FF333333","#FF2563EB"=>"#FF60A5FA","#FFE1E1E1"=>"#FF383838",_=>null};if(prop==Control.ForegroundProperty||prop==TextBlock.ForegroundProperty||prop==System.Windows.Shapes.Shape.StrokeProperty){if(hex=="#FFFFFFFF"||hex=="#FF000000"||hex=="#FF202124")replacement="#FFF5F5F5";if(hex=="#FFFFFFFF"&&!darkMode){obj.SetValue(prop,original);return;}}if(replacement!=null)obj.SetValue(prop,darkMode?new SolidColorBrush((Color)ColorConverter.ConvertFromString(replacement)):original);}
 void Walk(DependencyObject o){if(o is Control){Paint(o,Control.BackgroundProperty);Paint(o,Control.ForegroundProperty);if(o is ComboBox combo){combo.SetResourceReference(Control.ForegroundProperty,"VoiceComboInk");combo.SetResourceReference(Control.BackgroundProperty,"VoiceComboSurface");}}if(o is Border)Paint(o,Border.BackgroundProperty);if(o is TextBlock)Paint(o,TextBlock.ForegroundProperty);if(o is Panel)Paint(o,Panel.BackgroundProperty);if(o is System.Windows.Shapes.Shape)Paint(o,System.Windows.Shapes.Shape.StrokeProperty);foreach(var child in LogicalTreeHelper.GetChildren(o))if(child is DependencyObject d)Walk(d);}Walk(this);RefreshVoiceCallButton();foreach(var child in Navigation.Children)if(child is Button nav){bool selected=Equals(nav.ToolTip,page);nav.Background=selected?(darkMode?new SolidColorBrush(Color.FromRgb(55,55,55)):new SolidColorBrush(Color.FromRgb(219,234,254))):Brushes.Transparent;if(nav.Content is System.Windows.Shapes.Path icon)icon.Stroke=darkMode?Brushes.White: new SolidColorBrush(Color.FromRgb(55,65,75));}if(page=="Settings")foreach(var child in ActivityList.Children)if(child is Button menu){bool selected=Equals(menu.Content,selectedSettings);menu.Background=selected?new SolidColorBrush(darkMode?Color.FromRgb(55,55,55):Color.FromRgb(239,239,239)):Brushes.Transparent;menu.Foreground=darkMode?Brushes.White:Brushes.Black;}}
 private bool motionEnabled=true;
 private bool loadingEnabled=true;
 private int navigationVersion;
 private Border? loadingOverlay;
 private RotateTransform? loadingRotation;
 private async void Navigate(string name){
 if(!HasSession && name!="About" && name!="Calls"){AccountClick(this,new RoutedEventArgs());return;}
 if(name==page && loadingOverlay==null)return;
 int version=++navigationVersion;
 if(loadingOverlay!=null){loadingRotation?.BeginAnimation(RotateTransform.AngleProperty,null);if(loadingOverlay.Parent is Panel old)old.Children.Remove(loadingOverlay);loadingOverlay=null;}
 if(!loadingEnabled){Show(name);return;}
 var host=Content as Grid;
 if(host==null){Show(name);return;}
 var accent=new SolidColorBrush(darkMode?Color.FromRgb(96,165,250):Color.FromRgb(37,99,235));
 var ink=new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36));
 var muted=new SolidColorBrush(darkMode?Color.FromRgb(174,174,174):Color.FromRgb(95,99,104));
 var track=new SolidColorBrush(darkMode?Color.FromRgb(48,48,48):Color.FromRgb(229,231,235));
 var ring=new Grid{Width=76,Height=76,RenderTransformOrigin=new Point(.5,.5),HorizontalAlignment=HorizontalAlignment.Center};
 ring.Children.Add(new System.Windows.Shapes.Ellipse{Stroke=track,StrokeThickness=3,Margin=new Thickness(5)});
 ring.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M 38,5 A 33,33 0 0 1 71,38"),Stroke=accent,StrokeThickness=3,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
 loadingRotation=new RotateTransform();ring.RenderTransform=loadingRotation;
 bool animate=motionEnabled&&SystemParameters.ClientAreaAnimation;
 if(animate)loadingRotation.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(800)){RepeatBehavior=RepeatBehavior.Forever});
 var emblem=new Grid{Width=76,Height=76,HorizontalAlignment=HorizontalAlignment.Center};emblem.Children.Add(ring);
 var glyph=MakeIcon(name);glyph.Width=28;glyph.Height=28;glyph.Stroke=accent;glyph.HorizontalAlignment=HorizontalAlignment.Center;glyph.VerticalAlignment=VerticalAlignment.Center;emblem.Children.Add(glyph);
 var content=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Width=260};
 content.Children.Add(emblem);
 content.Children.Add(new TextBlock{Text="Opening "+name.ToLowerInvariant(),FontSize=21,FontWeight=FontWeights.SemiBold,Foreground=ink,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,20,0,6)});
 content.Children.Add(new TextBlock{Text="JPGStudios Voice",FontSize=12,Foreground=muted,TextAlignment=TextAlignment.Center});
 var fill=new Border{Background=accent,CornerRadius=new CornerRadius(2),Height=4,Width=animate?0:180,HorizontalAlignment=HorizontalAlignment.Left};
 content.Children.Add(new Border{Background=track,CornerRadius=new CornerRadius(2),Height=4,Width=180,Margin=new Thickness(0,22,0,0),HorizontalAlignment=HorizontalAlignment.Center,ClipToBounds=true,Child=fill});
 if(animate)fill.BeginAnimation(FrameworkElement.WidthProperty,new DoubleAnimation(0,180,TimeSpan.FromMilliseconds(1000)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
 loadingOverlay=new Border{Background=darkMode?new SolidColorBrush(Color.FromRgb(23,23,23)):Brushes.White,CornerRadius=new CornerRadius(16),Margin=new Thickness(0,0,0,0),Child=content};System.Windows.Controls.Panel.SetZIndex(loadingOverlay,100);Grid.SetRow(loadingOverlay,1);Grid.SetColumn(loadingOverlay,1);Grid.SetRowSpan(loadingOverlay,1);Grid.SetColumnSpan(loadingOverlay,Math.Max(1,host.ColumnDefinitions.Count-1));host.Children.Add(loadingOverlay);
 System.Windows.Automation.AutomationProperties.SetName(loadingOverlay,"Loading "+name);
 await System.Threading.Tasks.Task.Delay(1000);
 if(version!=navigationVersion)return;
 loadingRotation.BeginAnimation(RotateTransform.AngleProperty,null);host.Children.Remove(loadingOverlay);loadingOverlay=null;Show(name);
 }
 private readonly System.Collections.Generic.Dictionary<string,FrameworkElement> settingsSections=new();
 private string selectedSettings="Account";
 private void SelectSettings(string name){if(!HasSession)return;selectedSettings=name;RefreshList();BodyPanel.Children.Clear();BuildSettings();ApplyTheme();AnimateIn(BodyPanel,240,7);}
 private void BuildSettings(){
 settingsSections.Clear();BodyPanel.VerticalAlignment=VerticalAlignment.Top;
 var heading=new TextBlock{Text=selectedSettings,FontSize=26,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,18)};BodyPanel.Children.Add(heading);
 void Section(string title,string description,UIElement? control=null){
 if(title!=selectedSettings&&!(selectedSettings=="Notifications"&&title=="Ringtones & sounds"))return;
 var stack=new StackPanel();stack.Children.Add(new TextBlock{Text=title,FontSize=17,FontWeight=FontWeights.SemiBold});stack.Children.Add(new TextBlock{Text=description,Foreground=Brushes.DimGray,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,8)});if(control!=null)stack.Children.Add(control);
 var card=new Border{Background=new SolidColorBrush(Color.FromRgb(247,249,252)),CornerRadius=new CornerRadius(12),Padding=new Thickness(16),Margin=new Thickness(0,0,0,10),Child=stack};BodyPanel.Children.Add(card);settingsSections[title]=card;
 }
 if(selectedSettings=="Account")BodyPanel.Children.Add(BuildAccountControls());
 if(selectedSettings=="Audio devices")Section("Audio devices","Choose and test your microphone and speakers.",BuildAudioControls());
 if(selectedSettings=="Calling & messaging")Section("Calling & messaging","Register your extension with FreePBX. Manage your phone registration and transport settings.",BuildPhoneSettings());
 if(selectedSettings=="Notifications")Section("Ringtones & sounds","Manage your incoming call audio.",BuildRingtoneSettings());
 if(selectedSettings=="Appearance"){
 var options=new StackPanel();
 void Toggle(string title,string description,bool value,Action<bool> change){
 var row=new Grid{Margin=new Thickness(0,10,0,10)};row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
 var labels=new StackPanel{Margin=new Thickness(0,0,16,0)};labels.Children.Add(new TextBlock{Text=title,FontSize=15,FontWeight=FontWeights.Medium});labels.Children.Add(new TextBlock{Text=description,Foreground=Brushes.DimGray,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});row.Children.Add(labels);
 var toggle=new System.Windows.Controls.Primitives.ToggleButton{IsChecked=value,Width=46,Height=26,VerticalAlignment=VerticalAlignment.Center,ToolTip=title};
 toggle.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ToggleButton'><Border x:Name='Track' Background='#777777' CornerRadius='13' Padding='3'><Ellipse x:Name='Thumb' Fill='White' Width='20' Height='20' HorizontalAlignment='Left'/></Border><ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='Track' Property='Background' Value='#2563EB'/><Setter TargetName='Thumb' Property='HorizontalAlignment' Value='Right'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 toggle.Checked+=(_,_)=>change(true);toggle.Unchecked+=(_,_)=>change(false);Grid.SetColumn(toggle,1);row.Children.Add(toggle);options.Children.Add(row);
 }
 Toggle("Dark mode","Use a darker workspace and window title bar.",darkMode,v=>{darkMode=v;SavePreferences();ApplyTheme();});
 Toggle("Page animations","Smooth transitions when switching between pages.",motionEnabled,v=>{motionEnabled=v;SavePreferences();});
 Toggle("Loading indicator","Show the one-second page loading screen.",loadingEnabled,v=>{loadingEnabled=v;SavePreferences();});
 options.Children.Add(new TextBlock{Text="Default opening tab",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,16,0,6)});var startupTab=new ComboBox{Style=(Style)FindResource("AudioCombo"),ItemsSource=new[]{"Calls","Messages","Contacts","Settings","About"},SelectedItem=DefaultVoicePage(),Height=40};startupTab.SelectionChanged+=(_,_)=>{if(startupTab.SelectedItem is string value){preferences["startupPage"]=value;SavePreferences();}};options.Children.Add(startupTab);
 Section("Appearance","Personalize your workspace. Changes save automatically.",options);
 }
 if(selectedSettings=="Software Update")Section("Software Update","Manage application updates from GitHub Releases.",BuildVoiceUpdateSettings());
 if(selectedSettings=="Connection"){var connections=new StackPanel();connectionSummary=connections;UpdateConnectionSummary();Section("Connection","Account, phone registration and service availability.",connections);}
 }
 private readonly System.Windows.Threading.DispatcherTimer voiceUpdateTimer=new(){Interval=TimeSpan.FromMinutes(5)};
 private string voiceUpdateStatus="Not checked yet";
 private TextBlock? voiceUpdateLabel;
 private bool voiceUpdateBusy;
 private static Version VoiceInstalledVersion=>System.Reflection.Assembly.GetExecutingAssembly().GetName().Version??new Version(0,1,0);
 private void StartVoiceUpdateChecks(){voiceUpdateTimer.Tick+=async (_,_)=>{if(HasSession&&preferences.GetValueOrDefault("autoUpdateCheck","True")!="False")await CheckVoiceUpdate(true);};voiceUpdateTimer.Start();Loaded+=async (_,_)=>{await System.Threading.Tasks.Task.Delay(15000);if(HasSession&&preferences.GetValueOrDefault("autoUpdateCheck","True")!="False")await CheckVoiceUpdate(true);};}
 private StackPanel BuildVoiceUpdateSettings(){var panel=new StackPanel();panel.Children.Add(new TextBlock{Text="Installed version: "+VoiceInstalledVersion.ToString(3)+" Alpha",FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,8)});voiceUpdateLabel=new TextBlock{Text=voiceUpdateStatus,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,12)};panel.Children.Add(voiceUpdateLabel);panel.Children.Add(ButtonFor("Check for updates",async ()=>await CheckVoiceUpdate()));voiceInstallButton=ButtonFor("Download & install",async ()=>await InstallVoiceUpdate());voiceInstallButton.IsEnabled=voiceInstallerUrl!=null&&!voiceUpdateBusy;voiceInstallButton.Margin=new Thickness(0,8,0,0);panel.Children.Add(voiceInstallButton);var auto=new CheckBox{Content="Automatically check and install updates",IsChecked=preferences.GetValueOrDefault("autoUpdateCheck","True")!="False",Margin=new Thickness(0,18,0,8)};auto.Checked+=(_,_)=>{preferences["autoUpdateCheck"]="True";SavePreferences();};auto.Unchecked+=(_,_)=>{preferences["autoUpdateCheck"]="False";SavePreferences();};panel.Children.Add(auto);panel.Children.Add(new TextBlock{Text="Checks every 5 minutes while signed in. Verified updates install automatically when no call is active. Voice restarts after installation.",TextWrapping=TextWrapping.Wrap,Foreground=SmsMuted,Margin=new Thickness(0,8,0,0)});return panel;}
 private Uri? voiceInstallerUrl;
 private string voiceInstallerHash="";
 private Button? voiceInstallButton;
 private void VoiceUpdateStatus(string value){voiceUpdateStatus=value;if(voiceUpdateLabel!=null)voiceUpdateLabel.Text=value;}
 private const string VoiceReleaseRepo="JPGStudios-Development/JPGStudios-Voice";
 private static bool TrustedVoiceRelease(Uri uri)=>uri.Scheme=="https"&&uri.Host=="github.com"&&uri.IsDefaultPort&&string.IsNullOrEmpty(uri.UserInfo)&&uri.AbsolutePath.StartsWith("/"+VoiceReleaseRepo+"/releases/download/",StringComparison.OrdinalIgnoreCase);
 private async System.Threading.Tasks.Task CheckVoiceUpdate(bool automatic=false){
 if(voiceUpdateBusy||!HasSession)return;voiceUpdateBusy=true;voiceInstallerUrl=null;if(voiceInstallButton!=null)voiceInstallButton.IsEnabled=false;VoiceUpdateStatus("Checking GitHub for updates…");
 try{
 using var client=new System.Net.Http.HttpClient(){Timeout=TimeSpan.FromSeconds(20)};client.DefaultRequestHeaders.UserAgent.ParseAdd("JPGStudios-Voice/1.0");client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
 using var response=await client.GetAsync("https://api.github.com/repos/"+VoiceReleaseRepo+"/releases?per_page=30");
 if(response.StatusCode==System.Net.HttpStatusCode.NotFound){VoiceUpdateStatus("Release repository is not available yet.");return;}response.EnsureSuccessStatusCode();
 using var json=System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
 var installed=VoiceInstalledVersion;var normalized=new Version(installed.Major,installed.Minor,Math.Max(0,installed.Build));Version? best=null;Uri? bestUri=null;string bestHash="";
 foreach(var release in json.RootElement.EnumerateArray()){
 if(release.GetProperty("draft").GetBoolean())continue;
 var tag=release.GetProperty("tag_name").GetString()??"";if(!Version.TryParse(tag.TrimStart('v','V').Split('-')[0],out var latest)||latest<=normalized||(best!=null&&latest<=best))continue;
 foreach(var asset in release.GetProperty("assets").EnumerateArray()){
 var name=asset.GetProperty("name").GetString()??"";if(!name.StartsWith("JPGStudios-Voice-",StringComparison.OrdinalIgnoreCase)||!name.EndsWith("-Setup.exe",StringComparison.OrdinalIgnoreCase))continue;
 if(!Uri.TryCreate(asset.GetProperty("browser_download_url").GetString(),UriKind.Absolute,out var uri)||!TrustedVoiceRelease(uri))continue;
 if(!asset.TryGetProperty("digest",out var digest))continue;var hash=digest.GetString()??"";if(!System.Text.RegularExpressions.Regex.IsMatch(hash,"^sha256:[A-Fa-f0-9]{64}$"))continue;
 best=latest;bestUri=uri;bestHash=hash.Substring(7);break;
 }}
 if(bestUri==null){VoiceUpdateStatus("No newer verified installer found. Last checked "+DateTime.Now.ToString("g"));return;}
 voiceInstallerUrl=bestUri;voiceInstallerHash=bestHash;if(voiceInstallButton!=null)voiceInstallButton.IsEnabled=true;VoiceUpdateStatus("Version "+best+" is available. Ready to download and install.");
 }catch(Exception ex){VoiceUpdateStatus("Unable to check GitHub for updates: "+ex.Message);}finally{voiceUpdateBusy=false;}
 if(automatic&&voiceInstallerUrl!=null&&preferences.GetValueOrDefault("autoUpdateCheck","True")!="False")await InstallVoiceUpdate(true);
 }
 private async System.Threading.Tasks.Task InstallVoiceUpdate(bool automatic=false){
 if(voiceUpdateBusy||!HasSession||voiceInstallerUrl==null)return;
 if(callAgent!=null||declineIncoming!=null){VoiceUpdateStatus("Finish your call before installing an update.");return;}
 voiceUpdateBusy=true;if(voiceInstallButton!=null)voiceInstallButton.IsEnabled=false;
 string? file=null;
 try{
 var folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"JPGStudiosVoice",Guid.NewGuid().ToString("N"));System.IO.Directory.CreateDirectory(folder);file=System.IO.Path.Combine(folder,"VoiceUpdate.exe");
 using var handler=new System.Net.Http.HttpClientHandler{AllowAutoRedirect=true};using var client=new System.Net.Http.HttpClient(handler){Timeout=TimeSpan.FromMinutes(15)};
 using var response=await client.GetAsync(voiceInstallerUrl,System.Net.Http.HttpCompletionOption.ResponseHeadersRead);response.EnsureSuccessStatusCode();
 var total=response.Content.Headers.ContentLength;long received=0;using(var input=await response.Content.ReadAsStreamAsync())using(var output=System.IO.File.Create(file)){var buffer=new byte[81920];int n;while((n=await input.ReadAsync(buffer.AsMemory()))>0){received+=n;if(received>1073741824)throw new Exception("Installer exceeds size limit.");await output.WriteAsync(buffer.AsMemory(0,n));VoiceUpdateStatus(total>0?"Downloading update… "+(received*100/total)+"%":"Downloading update… "+(received/1048576)+" MB");}}
 VoiceUpdateStatus("Verifying installer…");using(var stream=System.IO.File.OpenRead(file)){var actual=Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(stream));if(!actual.Equals(voiceInstallerHash,StringComparison.OrdinalIgnoreCase))throw new Exception("Installer checksum mismatch.");}
 if(callAgent!=null||declineIncoming!=null)throw new Exception("Finish your call before installing.");
 if(!HasSession|| (automatic&&preferences.GetValueOrDefault("autoUpdateCheck","True")=="False"))return;
 if(!automatic&&MessageBox.Show(this,"The verified installer will open and Voice will close. Follow the Windows installer prompts.","Install update",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
 var start=new System.Diagnostics.ProcessStartInfo(file){UseShellExecute=true};
 if(automatic){start.Arguments="/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS";}
 System.Diagnostics.Process.Start(start);voiceExit=true;Close();
 }catch(Exception ex){VoiceUpdateStatus("Update failed: "+ex.Message);if(file!=null)try{System.IO.File.Delete(file);}catch{}}
 finally{voiceUpdateBusy=false;if(voiceInstallButton!=null)voiceInstallButton.IsEnabled=voiceInstallerUrl!=null;}
 }
 private System.Windows.Forms.NotifyIcon? voiceTray;
 private bool voiceExit, trayBaseline;
 private string notificationPage="Calls";
 private readonly System.Windows.Threading.DispatcherTimer trayPoll=new(){Interval=TimeSpan.FromSeconds(5)};
 private System.Drawing.Icon LoadCompanyTrayIcon(){
 try{
 var resource=System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/obj/Company.ico"));
 if(resource!=null){using var stream=resource.Stream;var size=System.Windows.Forms.SystemInformation.SmallIconSize;using var icon=new System.Drawing.Icon(stream,size.Width,size.Height);return (System.Drawing.Icon)icon.Clone();}
 }catch(Exception ex){System.Diagnostics.Debug.WriteLine("Company tray icon: "+ex.Message);}
 return System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath??System.Reflection.Assembly.GetExecutingAssembly().Location)??System.Drawing.SystemIcons.Application;
 }
 private void InitVoiceTray(){
 InitNativeNotifications();
 var companyIcon=LoadCompanyTrayIcon();
 voiceTray=new System.Windows.Forms.NotifyIcon{Icon=companyIcon,Text="JPGStudios Voice",Visible=false};
 var menu=new System.Windows.Forms.ContextMenuStrip();menu.Items.Add("Open JPGStudios Voice",null,(_,_)=>Dispatcher.Invoke(()=>RestoreVoiceWindow()));menu.Items.Add("Messages",null,(_,_)=>Dispatcher.Invoke(()=>{RestoreVoiceWindow();if(HasSession)Show("Messages");}));menu.Items.Add("Always ask when closing",null,(_,_)=>Dispatcher.Invoke(()=>{preferences.Remove("closeChoice");SavePreferences();}));menu.Items.Add("Exit application",null,(_,_)=>Dispatcher.Invoke(()=>{RestoreVoiceWindow();preferences.Remove("closeChoice");SavePreferences();Close();}));voiceTray.ContextMenuStrip=menu;voiceTray.DoubleClick+=(_,_)=>Dispatcher.Invoke(()=>RestoreVoiceWindow());voiceTray.BalloonTipClicked+=(_,_)=>Dispatcher.Invoke(()=>{RestoreVoiceWindow();if(HasSession){if(declineIncoming!=null||callAgent!=null)Show("Calls");else Show(notificationPage);}});
 trayPoll.Tick+=async (_,_)=>{if(HasSession&&(!IsVisible||WindowState==WindowState.Minimized||page!="Messages"))await RefreshSms();};trayPoll.Start();
 System.Windows.Application.Current.SessionEnding+=(_,_)=>{voiceExit=true;};
 }
 private void RestoreVoiceWindow(){Show();WindowState=WindowState.Normal;Activate();if(voiceTray!=null)voiceTray.Visible=false;}
 private Uri? notificationLogo;
 private void InitNativeNotifications(){
 try{
 var folder=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JPGStudios","Voice");
 System.IO.Directory.CreateDirectory(folder);
 var path=System.IO.Path.Combine(folder,"notification-logo.png");
 var resource=System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/JPGStudios%20Productions%20LLC..png"));
 if(resource!=null){using var source=resource.Stream;using var target=System.IO.File.Create(path);source.CopyTo(target);notificationLogo=new Uri(path);}
 ToastNotificationManagerCompat.OnActivated+=args=>Dispatcher.BeginInvoke(new Action(()=>{
 if(!HasSession)return;
 var values=ToastArguments.Parse(args.Argument);
 var destination=values.Contains("page")?values["page"]:"Calls";
 RestoreVoiceWindow();Show(destination=="Messages"?"Messages":"Calls");
 }));
 }catch(Exception ex){System.Diagnostics.Debug.WriteLine("Notification setup: "+ex.Message);}
 }
 private void TrayNotice(string title,string body,string destination="Calls"){
 if(doNotDisturb||!HasSession)return;
 notificationPage=destination;
 try{
 var toast=new ToastContentBuilder().AddArgument("page",destination).AddText(title).AddText(body);
 if(notificationLogo!=null)toast.AddAppLogoOverride(notificationLogo,ToastGenericAppLogoCrop.Default);
 toast.AddButton(new ToastButton().SetContent(destination=="Messages"?"Open messages":"Open calls").AddArgument("page",destination));
 toast.Show();
 }catch(Exception ex){System.Diagnostics.Debug.WriteLine("Toast fallback: "+ex.Message);if(voiceTray!=null){voiceTray.Visible=true;voiceTray.ShowBalloonTip(10000,title,body,System.Windows.Forms.ToolTipIcon.None);}}
 }
 private void NotifyMissedCall(string number){if(doNotDisturb)return;TrayNotice("Missed call",ContactName(number)+" ("+number+") called. Open Calls to return the call.");}
 private void MinimizeVoiceToTray(){if(voiceTray==null)return;voiceTray.Visible=true;Hide();TrayNotice("JPGStudios Voice","Running in the background.");_=RefreshSms();}
 private void RequestVoiceExit(){voiceExit=true;Dispatcher.BeginInvoke(new Action(Close));}
 protected override void OnClosing(System.ComponentModel.CancelEventArgs e){
 if(!voiceExit&&HasSession){
 e.Cancel=true;
 if(preferences.GetValueOrDefault("closeChoice","")=="tray"&&voiceTray!=null){MinimizeVoiceToTray();return;}
 var surface=new SolidColorBrush(darkMode?Color.FromRgb(29,30,34):Colors.White);
 var tile=new SolidColorBrush(darkMode?Color.FromRgb(42,44,49):Color.FromRgb(242,245,249));
 var ink=new SolidColorBrush(darkMode?Color.FromRgb(245,245,247):Color.FromRgb(30,33,39));
 var muted=new SolidColorBrush(darkMode?Color.FromRgb(174,180,192):Color.FromRgb(90,99,112));
 var accent=new SolidColorBrush(Color.FromRgb(37,99,235));
 var red=new SolidColorBrush(Color.FromRgb(185,28,28));
 var dialog=new Window{Owner=this,Title="Close JPGStudios Voice?",Width=510,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,Foreground=ink};
 var panel=new StackPanel{Margin=new Thickness(26)};
 dialog.Content=new Border{Background=surface,CornerRadius=new CornerRadius(22),BorderBrush=tile,BorderThickness=new Thickness(1),Margin=new Thickness(14),Child=panel,Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=26,ShadowDepth=5,Opacity=.28}};
 var top=new DockPanel{Margin=new Thickness(0,0,0,18)};
 var close=ButtonFor("×",()=>dialog.Close());close.FontSize=22;close.Width=36;close.Height=32;close.Background=Brushes.Transparent;close.Foreground=ink;close.HorizontalContentAlignment=HorizontalAlignment.Center;DockPanel.SetDock(close,Dock.Right);top.Children.Add(close);
 top.Children.Add(new TextBlock{Text="JPGSTUDIOS VOICE",Foreground=muted,FontSize=11,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});panel.Children.Add(top);
 panel.Children.Add(new TextBlock{Text="Leaving Voice?",FontSize=27,FontWeight=FontWeights.SemiBold,Foreground=ink});
 panel.Children.Add(new TextBlock{Text="Choose what happens when you close the window.",Foreground=muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,7,0,22)});
 var remember=new CheckBox{Content="Remember my choice to minimize to tray",IsChecked=false,Foreground=muted,Margin=new Thickness(2,15,0,5)};
 void Option(string glyph,string label,string description,Brush color,Action action){
 var content=new Grid();content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(48)});content.ColumnDefinitions.Add(new ColumnDefinition());
 content.Children.Add(new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=23,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center});
 var words=new StackPanel{Margin=new Thickness(4,0,0,0)};Grid.SetColumn(words,1);content.Children.Add(words);
 words.Children.Add(new TextBlock{Text=label,FontSize=15,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White});
 words.Children.Add(new TextBlock{Text=description,FontSize=12,Foreground=Brushes.White,Opacity=.9,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,0)});
 var button=ButtonFor(label,()=>{dialog.Close();action();});button.Content=content;button.Template=PhoneButtonTemplate();button.Background=color;button.Foreground=Brushes.White;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.Padding=new Thickness(12,15,14,15);button.Margin=new Thickness(0,0,0,10);panel.Children.Add(button);
 }
 Option("\uE73F","Minimize to system tray","Stay online and receive calls and messages in the background.",accent,()=>{if(remember.IsChecked==true){preferences["closeChoice"]="tray";SavePreferences();}MinimizeVoiceToTray();});
 Option("\uE7E8","Close application","End active calls and stop incoming notifications on this device.",red,RequestVoiceExit);
 panel.Children.Add(remember);
 var cancel=ButtonFor("Cancel",()=>dialog.Close());cancel.IsCancel=true;cancel.Background=tile;cancel.Foreground=ink;cancel.HorizontalContentAlignment=HorizontalAlignment.Center;cancel.Padding=new Thickness(12);cancel.Margin=new Thickness(0,12,0,0);panel.Children.Add(cancel);
 dialog.Loaded+=(_,_)=>{cancel.Focus();AnimateIn(panel,220,8);};dialog.ShowDialog();return;
 }
 base.OnClosing(e);if(!e.Cancel){trayPoll.Stop();reconnectTimer.Stop();smsTimer?.Stop();voiceUpdateTimer.Stop();try{StopSip();}catch{}voiceTray?.Dispose();voiceTray=null;}
 }
 private string smsConnectionState="Not checked";
 private StackPanel? connectionSummary;
 private void UpdateConnectionSummary(){if(connectionSummary==null)return;var panel=connectionSummary;panel.Children.Clear();
 void Row(string label,string value,bool? healthy=null){
 var grid=new Grid{Margin=new Thickness(0,5,0,5)};grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
 grid.Children.Add(new TextBlock{Text=label,Foreground=Brushes.DimGray,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});
 var text=new TextBlock{Text=value,FontWeight=FontWeights.Medium,TextAlignment=TextAlignment.Right,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};if(healthy.HasValue)text.Foreground=new SolidColorBrush(healthy.Value?(darkMode?Color.FromRgb(110,231,160):Color.FromRgb(22,101,52)):(darkMode?Color.FromRgb(253,186,116):Color.FromRgb(154,52,18)));Grid.SetColumn(text,1);grid.Children.Add(text);panel.Children.Add(grid);
 }
 void Group(string title){panel.Children.Add(new TextBlock{Text=title,FontSize=16,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,16,0,8)});}
 Group("Service status");Row("Company account",HasSession?"Signed in":"Not signed in",HasSession);Row("Phone service",sipOnline?"Registered":"Offline",sipOnline);
 Group("Phone configuration");Row("Server",preferences.GetValueOrDefault("sipHost","Not configured"));Row("SIP port",preferences.GetValueOrDefault("sipPort","Not configured"));Row("Extension",preferences.GetValueOrDefault("sipExtension","Not configured"));Row("Transport",preferences.GetValueOrDefault("sipTransport","UDP"));Row("Do not disturb",doNotDisturb?"On":"Off");
 Group("Additional services");Row("Messaging",smsConnectionState,smsConnectionState=="Connected"?true:smsConnectionState=="Unavailable"?false:null);
 var refresh=ButtonFor("Refresh connection status",async ()=>{smsConnectionState="Checking…";UpdateConnectionSummary();try{using var result=await MessagingRequest("/api/messages");smsConnectionState="Connected";}catch{smsConnectionState="Unavailable";}if(!HasSession)smsConnectionState="Not signed in";UpdateConnectionSummary();ApplyTheme();});refresh.Margin=new Thickness(0,18,0,0);panel.Children.Add(refresh);
 }
 private System.Text.Json.JsonElement? employeeProfile;
 private string ProfileValue(string key){if(employeeProfile is System.Text.Json.JsonElement p && p.TryGetProperty(key,out var v)&&v.ValueKind!=System.Text.Json.JsonValueKind.Null)return v.ValueKind==System.Text.Json.JsonValueKind.String?v.GetString()??"Not available":v.ToString();return "Not available";}
 private ImageSource? employeeAvatar;
 private async System.Threading.Tasks.Task LoadEmployeeAvatar(System.Net.Http.HttpClient client){
 employeeAvatar=null;
 try{
 var origin=new Uri("https://portal.jpgstudiosproductionsllc.com");
 if(!Uri.TryCreate(origin,ProfileValue("profilePicture"),out var uri)||uri.Scheme!="https"||uri.Host!=origin.Host||uri.Port!=443)return;
 using var response=await client.GetAsync(uri,System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
 if(!response.IsSuccessStatusCode||response.Content.Headers.ContentLength>5000000)return;
 using var stream=await response.Content.ReadAsStreamAsync();using var buffer=new System.IO.MemoryStream();
 var chunk=new byte[8192];int n;while((n=await stream.ReadAsync(chunk,0,chunk.Length))>0){if(buffer.Length+n>5000000)return;buffer.Write(chunk,0,n);}
 buffer.Position=0;var frame=System.Windows.Media.Imaging.BitmapFrame.Create(buffer,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);int orientation=1;try{if(frame.Metadata is System.Windows.Media.Imaging.BitmapMetadata metadata){var value=metadata.GetQuery("/app1/ifd/{ushort=274}");if(value!=null)orientation=Convert.ToInt32(value);}}catch{}var transforms=new TransformGroup();if(orientation is 2 or 5 or 7)transforms.Children.Add(new ScaleTransform(-1,1));if(orientation==4)transforms.Children.Add(new ScaleTransform(1,-1));double angle=orientation switch{3=>180,5=>270,6=>90,7=>90,8=>270,_=>0};if(angle!=0)transforms.Children.Add(new RotateTransform(angle));double scale=Math.Min(1,256.0/Math.Max(frame.PixelWidth,frame.PixelHeight));transforms.Children.Add(new ScaleTransform(scale,scale));var bitmap=new System.Windows.Media.Imaging.TransformedBitmap(frame,transforms);bitmap.Freeze();employeeAvatar=bitmap;
 }catch{employeeAvatar=null;}
 }
 private FrameworkElement EmployeeAvatar(double size){
 var circle=new Grid{Width=size,Height=size};
 circle.Children.Add(new System.Windows.Shapes.Ellipse{Fill=employeeAvatar!=null?new ImageBrush(employeeAvatar){Stretch=Stretch.UniformToFill}:new SolidColorBrush(Color.FromRgb(37,99,235))});
 if(employeeAvatar==null){var parts=ProfileValue("name").Split(' ',StringSplitOptions.RemoveEmptyEntries);var initials=parts.Length==0?"?":parts.Length==1?parts[0][..1]:parts[0][..1]+parts[^1][..1];circle.Children.Add(new TextBlock{Text=initials.ToUpperInvariant(),Foreground=Brushes.White,FontSize=size*.35,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});}
 return circle;
 }
 private void UpdateAccountHeader(){
 bool signed=HasSession;
 var fg=new SolidColorBrush(Color.FromRgb(32,33,36));
 var bg=new SolidColorBrush(Colors.White);
 var row=new StackPanel{Orientation=Orientation.Horizontal};
 row.Children.Add(EmployeeAvatar(42));
 var labels=new StackPanel{Margin=new Thickness(10,0,14,0),VerticalAlignment=VerticalAlignment.Center};
 int hour=DateTime.Now.Hour;
 labels.Children.Add(new TextBlock{Text=signed?(hour<12?"Good morning":hour<17?"Good afternoon":"Good evening"):"Welcome to Voice",FontSize=12,Foreground=fg,Opacity=.75});
 labels.Children.Add(new TextBlock{Text=signed?ProfileValue("name"):"Sign in",FontSize=14,FontWeight=FontWeights.SemiBold,Foreground=fg});
 row.Children.Add(labels);row.Children.Add(new TextBlock{Text="▾",Foreground=fg,VerticalAlignment=VerticalAlignment.Center});
 AccountButton.Background=bg;AccountButton.Foreground=fg;AccountButton.MinWidth=220;AccountButton.Height=58;AccountButton.Padding=new Thickness(10,5,10,5);AccountButton.Content=row;ApplyTheme();foreach(var child in labels.Children)if(child is TextBlock label)label.Foreground=darkMode?Brushes.White:Brushes.Black;
 }
 private StackPanel BuildAccountControls(){
 var panel=new StackPanel();
 StackPanel Card(string title){var s=new StackPanel();s.Children.Add(new TextBlock{Text=title,FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,12)});panel.Children.Add(new Border{Background=new SolidColorBrush(Color.FromRgb(247,249,252)),CornerRadius=new CornerRadius(14),Padding=new Thickness(18),Margin=new Thickness(0,0,0,12),Child=s});return s;}
 void Field(StackPanel card,string label,string value){card.Children.Add(new TextBlock{Text=label,FontSize=12,Foreground=Brushes.DimGray,Margin=new Thickness(0,8,0,3)});card.Children.Add(new TextBlock{Text=value,FontSize=15,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,5)});}
 var profile=Card("Employee profile");var identity=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,12)};identity.Children.Add(EmployeeAvatar(72));var details=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(14,0,0,0)};details.Children.Add(new TextBlock{Text=ProfileValue("name"),FontSize=20,FontWeight=FontWeights.SemiBold});details.Children.Add(new TextBlock{Text=ProfileValue("jobTitle"),Foreground=Brushes.DimGray});identity.Children.Add(details);profile.Children.Add(identity);Field(profile,"Company email",ProfileValue("email"));Field(profile,"Job title",ProfileValue("jobTitle"));Field(profile,"Department",ProfileValue("department"));
 var company=Card("Company account");Field(company,"Organization","JPGStudios Productions LLC");Field(company,"Account status",ProfileValue("status"));Field(company,"Role",ProfileValue("role"));Field(company,"Employee ID",ProfileValue("id"));Field(company,"Phone",ProfileValue("phone"));Field(company,"Last portal login",ProfileValue("last_login"));
 var security=Card("Session and security");Field(security,"Authentication","Company employee portal");Field(security,"Session storage","Current application session only");Field(security,"Telephone service","Not connected");security.Children.Add(ButtonFor("Open employee portal",()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://portal.jpgstudiosproductionsllc.com"){UseShellExecute=true})));var logout=ButtonFor("Sign out",()=>SignInOrOut(this,new RoutedEventArgs()));logout.Foreground=Brushes.DarkRed;security.Children.Add(logout);return panel;
 }
 private int inputDevice=0,outputDevice=0;
 private double testVolume=.25;
 private StackPanel BuildAudioControls(){
 var panel=new StackPanel();
 var accent=new SolidColorBrush(Color.FromRgb(37,99,235));
 StackPanel group=panel;
 void Card(string title){group=new StackPanel();group.Children.Add(new TextBlock{Text=title,FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,6)});panel.Children.Add(new Border{Background=Brushes.White,BorderBrush=new SolidColorBrush(Color.FromRgb(225,231,239)),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(16),Margin=new Thickness(0,8,0,8),Child=group});}
 void TestStyle(Button button){button.Background=(Brush)FindResource("Crimson");button.Foreground=accent;button.HorizontalAlignment=HorizontalAlignment.Left;button.FontWeight=FontWeights.SemiBold;button.Padding=new Thickness(18,10,18,10);}
 Card("Microphone");
 var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,Margin=new Thickness(0,8,0,8)};
 ComboBox Devices(string label,int count,Func<int,string> getName,int selected,Action<int> save){
 group.Children.Add(new TextBlock{Text=label,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,6)});
 var combo=new ComboBox{Style=(Style)FindResource("AudioCombo"),MinHeight=42,Margin=new Thickness(0,0,0,8)};
 for(int i=0;i<count;i++)combo.Items.Add(getName(i));
 combo.SelectedIndex=count>0?Math.Clamp(selected,0,count-1):-1;
 combo.IsEnabled=count>0;
 if(count==0)combo.Items.Add("No devices detected");
 combo.SelectionChanged+=(_,_)=>{if(combo.SelectedIndex>=0&&combo.IsEnabled)save(combo.SelectedIndex);};
 group.Children.Add(combo);return combo;
 }
 try{
 var mic=Devices("Microphone (input)",NAudio.Wave.WaveIn.DeviceCount,i=>NAudio.Wave.WaveIn.GetCapabilities(i).ProductName,inputDevice,i=>inputDevice=i);
 group.Children.Add(new TextBlock{Text="Input level",Foreground=Brushes.DimGray,FontSize=12});
 var meter=new ProgressBar{Style=(Style)FindResource("AudioMeter"),Minimum=0,Maximum=100,Height=9,Margin=new Thickness(0,8,0,8),Foreground=new SolidColorBrush(Color.FromRgb(37,99,235))};group.Children.Add(meter);
 var testMic=new Button{Content="Test microphone (5 seconds)",IsEnabled=mic.IsEnabled};TestStyle(testMic);group.Children.Add(testMic);
 testMic.Click+=async (_,_)=>{
 testMic.IsEnabled=false;mic.IsEnabled=false;
 try{
 using var capture=new NAudio.Wave.WaveIn{DeviceNumber=mic.SelectedIndex,WaveFormat=new NAudio.Wave.WaveFormat(16000,16,1),BufferMilliseconds=100};
 capture.DataAvailable+=(_,e)=>{int peak=0;for(int i=0;i+1<e.BytesRecorded;i+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(e.Buffer,i)));Dispatcher.BeginInvoke(new Action(()=>meter.BeginAnimation(System.Windows.Controls.Primitives.RangeBase.ValueProperty,new DoubleAnimation(meter.Value,peak*100.0/32768,TimeSpan.FromMilliseconds(90)))));};
 status.Text="Speak normally. Watch the input level.";capture.StartRecording();await System.Threading.Tasks.Task.Delay(5000);capture.StopRecording();status.Text="Microphone test finished.";
 }catch(Exception ex){status.Text="Microphone test failed: "+ex.Message;}finally{meter.BeginAnimation(System.Windows.Controls.Primitives.RangeBase.ValueProperty,null);meter.Value=0;testMic.IsEnabled=true;mic.IsEnabled=true;}
 };
 Card("Speakers");
 var speaker=Devices("Speakers (output)",NAudio.Wave.WaveOut.DeviceCount,i=>NAudio.Wave.WaveOut.GetCapabilities(i).ProductName,outputDevice,i=>outputDevice=i);
 var volumeLabel=new TextBlock{Text=$"Test playback volume · {testVolume:P0}",Margin=new Thickness(0,8,0,4)};group.Children.Add(volumeLabel);
 var volume=new Slider{Style=(Style)FindResource("AudioSlider"),Minimum=0,Maximum=1,Value=testVolume,Margin=new Thickness(0,4,0,8)};volume.ValueChanged+=(_,_)=>{testVolume=volume.Value;volumeLabel.Text=$"Test playback volume · {testVolume:P0}";};group.Children.Add(volume);
 var testSpeaker=new Button{Content="Play test sound",IsEnabled=speaker.IsEnabled};TestStyle(testSpeaker);group.Children.Add(testSpeaker);
 testSpeaker.Click+=async (_,_)=>{
 testSpeaker.IsEnabled=false;speaker.IsEnabled=false;
 try{
 using var output=new NAudio.Wave.WaveOut{DeviceNumber=speaker.SelectedIndex};
 var tone=new NAudio.Wave.SampleProviders.SignalGenerator(44100,1){Frequency=440,Gain=testVolume,Type=NAudio.Wave.SampleProviders.SignalGeneratorType.Sin};
 output.Init(new NAudio.Wave.SampleProviders.SampleToWaveProvider(tone));output.Play();status.Text="Playing test tone...";await System.Threading.Tasks.Task.Delay(1500);output.Stop();status.Text="Speaker test finished. Did you hear the tone?";
 }catch(Exception ex){status.Text="Speaker test failed: "+ex.Message;}finally{testSpeaker.IsEnabled=true;speaker.IsEnabled=true;}
 };
 panel.Unloaded+=(_,_)=>{ /* Tests are bounded and dispose their audio streams when finished. */ };
 panel.Children.Add(ButtonFor("Refresh audio devices",()=>SelectSettings("Audio devices")));
 }catch(Exception ex){status.Text="Unable to enumerate audio devices: "+ex.Message;}
 panel.Children.Add(status);
 panel.Children.Add(new TextBlock{Text="Advanced troubleshooting",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,16,0,6)});
 panel.Children.Add(ButtonFor("Open system sound settings",()=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:sound"){UseShellExecute=true});}catch{MessageBox.Show("Unable to open Windows sound settings.");}}));
 panel.Children.Add(new TextBlock{Text="Device selections apply to local tests for this session. Calling integration is pending.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,Margin=new Thickness(0,8,0,0)});
 return panel;
 }
 private int keypadTransition;
 private void ToggleKeypad(object sender,RoutedEventArgs e){
 int version=++keypadTransition;
 bool opening=KeypadToggle.Content?.ToString()?.Contains("Show")==true;
 KeypadToggle.Content=opening?"⌄  Hide keypad":"⌃  Show keypad";
 if(opening){KeypadPanel.Visibility=Visibility.Visible;KeypadPanel.IsHitTestVisible=true;AnimateIn(KeypadPanel,220,8);return;}
 KeypadPanel.IsHitTestVisible=false;
 if(!motionEnabled||!SystemParameters.ClientAreaAnimation){KeypadPanel.Visibility=Visibility.Collapsed;return;}
 var fade=new DoubleAnimation(KeypadPanel.Opacity,0,TimeSpan.FromMilliseconds(150)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
 fade.Completed+=(_,_)=>{if(version!=keypadTransition)return;KeypadPanel.Visibility=Visibility.Collapsed;KeypadPanel.BeginAnimation(OpacityProperty,null);KeypadPanel.Opacity=1;};
 KeypadPanel.BeginAnimation(OpacityProperty,fade);
 }
 private void AnimateIn(FrameworkElement element,int milliseconds=220,double offset=6){
 element.BeginAnimation(OpacityProperty,null);
 element.Opacity=1;
 var move=new TranslateTransform();element.RenderTransform=move;
 if(!motionEnabled||!SystemParameters.ClientAreaAnimation)return;
 var duration=TimeSpan.FromMilliseconds(milliseconds);
 element.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,duration){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
 move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(offset,0,duration){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
 }
 private string? sessionToken;
 private DateTimeOffset sessionExpiresUtc=DateTimeOffset.MinValue;
 private bool HasSession=>!string.IsNullOrWhiteSpace(sessionToken)&&DateTimeOffset.UtcNow<sessionExpiresUtc;
 private void ApplyAccess(){bool allowed=HasSession;DndToggle.IsEnabled=allowed;if(!allowed){doNotDisturb=false;DndToggle.IsChecked=false;}DialWorkspace.IsEnabled=allowed;MessageWorkspace.IsEnabled=allowed;SearchBox.IsEnabled=allowed;ActivityList.IsEnabled=allowed;NewMessageButton.IsEnabled=allowed;foreach(var child in Navigation.Children)if(child is Button b)b.IsEnabled=allowed||Equals(b.ToolTip,"About")||Equals(b.ToolTip,"Calls");if(!allowed){DialInput.Clear();MessageDraft.Clear();RecipientBox.Clear();UpdateAccountHeader();CallerLabel.Text="Sign in required";}}


 private System.Windows.Shapes.Path MakeIcon(string name){
 var data=name switch{
 "Calls"=>"M 5,3 L 9,3 L 11,8 L 8,10 Q 10,15 15,17 L 17,14 L 22,16 L 22,20 Q 20,24 12,20 Q 3,15 3,6 Z",
 "Messages"=>"M 3,4 H 21 V 17 H 9 L 3,22 Z M 7,9 H 17 M 7,13 H 15",
 "Voicemail"=>"M 8,12 A 4,4 0 1 1 0,12 A 4,4 0 1 1 8,12 M 24,12 A 4,4 0 1 1 16,12 A 4,4 0 1 1 24,12 M 4,16 H 20",
 "Contacts"=>"M 16,7 A 4,4 0 1 1 8,7 A 4,4 0 1 1 16,7 M 3,22 V 19 Q 12,11 21,19 V 22 Z",
 "Settings"=>"M 12,2 V 5 M 12,19 V 22 M 2,12 H 5 M 19,12 H 22 M 5,5 L 7,7 M 17,17 L 19,19 M 5,19 L 7,17 M 17,7 L 19,5 M 19,12 A 7,7 0 1 1 5,12 A 7,7 0 1 1 19,12 M 15,12 A 3,3 0 1 1 9,12 A 3,3 0 1 1 15,12",
 _=>"M 22,12 A 10,10 0 1 1 2,12 A 10,10 0 1 1 22,12 M 12,10 V 18 M 12,6 V 7"};
 return new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Stroke=new SolidColorBrush(Color.FromRgb(55,65,75)),StrokeThickness=1.7,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Width=22,Height=22,Stretch=Stretch.Uniform};
 }
 private System.Net.Http.HttpClient? portalClient;
 private System.Net.CookieContainer? messagingCookies;
 private bool smsBusy;
 private System.Windows.Threading.DispatcherTimer? smsTimer;
 private Button? smsSend;
 private async System.Threading.Tasks.Task<System.Text.Json.JsonDocument> MessagingRequest(string path, string? payload=null){
 var cookies=messagingCookies;if(!HasSession||cookies==null)throw new Exception("Company session unavailable");
 var endpoint=preferences.GetValueOrDefault("smsEndpoint","").Trim();
 if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="sms.jpgstudiosproductionsllc.com"||!uri.IsDefaultPort||uri.UserInfo.Length!=0)throw new Exception("Invalid messaging endpoint");
 using var client=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(20)};
 using var req=new System.Net.Http.HttpRequestMessage(payload==null?System.Net.Http.HttpMethod.Get:System.Net.Http.HttpMethod.Post,new Uri(uri,path));
 req.Headers.TryAddWithoutValidation("X-Portal-Session",cookies.GetCookieHeader(new Uri(PortalOrigin,"/api/me")));
 if(payload!=null)req.Content=new System.Net.Http.StringContent(payload,System.Text.Encoding.UTF8,"application/json");
 using var response=await client.SendAsync(req);if(!response.IsSuccessStatusCode)throw new Exception("Messaging HTTP "+(int)response.StatusCode);
 if(!HasSession||messagingCookies!=cookies)throw new Exception("Session changed");
 return System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
 }
 private ContextMenu VoiceMenu(){var menu=new ContextMenu{Background=new SolidColorBrush(darkMode?Color.FromRgb(38,40,44):Colors.White),Foreground=SmsInk,BorderThickness=new Thickness(0),Padding=new Thickness(6),MinWidth=205,HasDropShadow=true};menu.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'><Border Background='{TemplateBinding Background}' CornerRadius='12' Padding='5' BorderBrush='#30808080' BorderThickness='1'><ItemsPresenter/></Border></ControlTemplate>");return menu;}
 private void VoiceMenuItem(ContextMenu menu,string label,Action action){
 var item=new MenuItem{Header=label,Foreground=SmsInk,Background=Brushes.Transparent,Padding=new Thickness(12,10,12,10),HorizontalContentAlignment=HorizontalAlignment.Stretch};
 item.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='MenuItem'><Border x:Name='Row' CornerRadius='7' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter ContentSource='Header' HorizontalAlignment='Left' VerticalAlignment='Center' RecognizesAccessKey='True'/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='#20808080'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(new TextBlock{Text=label.StartsWith("Copy")?"▣":label.StartsWith("Add")?"+":"○",FontSize=16,Width=26,Foreground=SmsMuted,VerticalAlignment=VerticalAlignment.Center});row.Children.Add(new TextBlock{Text=label,FontSize=13,Foreground=SmsInk,VerticalAlignment=VerticalAlignment.Center});item.Header=row;item.Click+=(_,_)=>action();menu.Items.Add(item);}
 private Grid? smsHeader;
 private void StyleSmsHeaderAction(Button button){
 button.Width=36;button.Height=36;button.MinHeight=0;button.MinWidth=0;button.Padding=new Thickness(0);button.VerticalAlignment=VerticalAlignment.Center;button.HorizontalContentAlignment=HorizontalAlignment.Center;button.VerticalContentAlignment=VerticalAlignment.Center;button.Background=Brushes.Transparent;
 var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);border.AppendChild(presenter);button.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
 button.MouseEnter+=(_,_)=>button.Background=new SolidColorBrush(darkMode?Color.FromRgb(48,48,48):Color.FromRgb(229,235,243));button.MouseLeave+=(_,_)=>button.Background=Brushes.Transparent;
 }
 private void UpdateSmsHeader(){if(smsHeader==null)return;if(MessageHeading.Parent is Panel oldLabels)oldLabels.Children.Remove(MessageHeading);smsHeader.Children.Clear();smsHeader.ColumnDefinitions.Clear();smsHeader.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});smsHeader.ColumnDefinitions.Add(new ColumnDefinition());smsHeader.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});var number=smsSelected;var avatar=ContactAvatar(number.Length==0?"?":SmsName(number),38);avatar.Margin=new Thickness(0,0,12,0);smsHeader.Children.Add(avatar);var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};MessageHeading.Margin=new Thickness(0);MessageHeading.FontSize=16;MessageHeading.FontWeight=FontWeights.SemiBold;labels.Children.Add(MessageHeading);if(number.Length==0)labels.Children.Add(new TextBlock{Text="Start a conversation",Foreground=SmsMuted,FontSize=12,Margin=new Thickness(0,4,0,0)});if(number.Length>0)labels.Children.Add(new TextBlock{Text=IsGroup(number)?groupCounts.GetValueOrDefault(number)+" members":InternalNumber(number)?"Extension "+number:FindVoiceContact(number)!=null?SmsNumber(number):"Phone number",Foreground=SmsMuted,FontSize=12,Margin=new Thickness(0,2,0,0)});Grid.SetColumn(labels,1);smsHeader.Children.Add(labels);if(number.Length==0)return;if(IsGroup(number)){var info=ContactAction("Members",()=>ShowGroupMembers(number));info.ToolTip="View group members";Grid.SetColumn(info,2);smsHeader.Children.Add(info);return;}var actions=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};var call=ContactAction("",()=>{Navigate("Calls");DialInput.Text=number;if(VoiceCallButton.IsEnabled&&callAgent==null)VoiceCallClick(VoiceCallButton,new RoutedEventArgs());});call.Content=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 4,2 L 8,2 L 10,7 L 7,10 Q 10,16 16,17 L 19,14 L 24,16 L 24,20 Q 24,23 20,23 Q 3,21 2,5 Q 2,2 4,2"),Stroke=SmsInk,StrokeThickness=1.7,StrokeLineJoin=PenLineJoin.Round,Stretch=Stretch.Uniform,Width=19,Height=19};StyleSmsHeaderAction(call);call.ToolTip="Call this number";actions.Children.Add(call);var more=ContactAction("⋮",()=>{});StyleSmsHeaderAction(more);more.Content=new TextBlock{Text="⋯",FontSize=22,Foreground=SmsInk,VerticalAlignment=VerticalAlignment.Center};more.Margin=new Thickness(6,0,0,0);more.ToolTip="Conversation options";more.Click+=(_,_)=>{var menu=VoiceMenu();VoiceMenuItem(menu,"Copy phone number",()=>Clipboard.SetText(number));VoiceMenuItem(menu,FindVoiceContact(number)!=null?"View contact":"Add to contacts",()=>{var contact=FindVoiceContact(number);if(contact!=null){Show("Contacts");ShowVoiceContact(contact);}else{Show("Contacts");EditVoiceContact(null,number);}});menu.PlacementTarget=more;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Relative;menu.HorizontalOffset=-175;menu.VerticalOffset=38;menu.IsOpen=true;};actions.Children.Add(more);Grid.SetColumn(actions,2);smsHeader.Children.Add(actions);}
 private void OpenMessaging(){
 if(smsHeader==null&&MessageHeading.Parent is StackPanel header){header.Children.Remove(MessageHeading);smsHeader=new Grid{Margin=new Thickness(8,2,8,8)};header.Children.Insert(0,smsHeader);}UpdateSmsHeader();
 if(smsSend==null && MessageDraft.Parent is Grid composer && composer.Parent is Border border && border.Parent is Grid grid){foreach(var child in grid.Children)if(child is Button b){smsSend=b;b.Template=PhoneButtonTemplate();b.ToolTip="Send message";b.Click+=async (_,_)=>await SendSms();break;} AddEmojiPicker(composer);AddImagePicker(composer);InstallAttachmentPreview(grid);}
 if(smsScroll==null){smsThread=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom};var smsHost=new Grid();smsHost.Children.Add(smsThread);smsScroll=new ScrollViewer{Content=smsHost,VerticalContentAlignment=VerticalAlignment.Bottom,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,Margin=new Thickness(0,4,0,12)};Grid.SetRow(smsScroll,1);MessageWorkspace.Children.Insert(1,smsScroll);smsScroll.SizeChanged+=(_,_)=>{if(smsThread!=null&&smsScroll!=null)smsHost.MinHeight=Math.Max(0,smsScroll.ViewportHeight);};smsScroll.ScrollChanged+=(_,e)=>{if(smsThread!=null&&smsScroll!=null&&e.ViewportHeightChange!=0)smsHost.MinHeight=Math.Max(0,smsScroll.ViewportHeight);};MessageHint.VerticalAlignment=VerticalAlignment.Bottom;MessageHint.Margin=new Thickness(8,0,8,4);MessageHint.IsHitTestVisible=false;MessageDraft.PreviewKeyDown+=async (_,e)=>{if(e.Key==System.Windows.Input.Key.Enter&&System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.None){e.Handled=true;await SendSms();}};}
 if(smsSend!=null){smsSend.IsEnabled=HasSession;smsSend.Background=new SolidColorBrush(Color.FromRgb(37,99,235));smsSend.Foreground=Brushes.White;}
 smsSnapshot="";RenderSmsList();RenderSmsThread(true);
 if(smsTimer==null){smsTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};smsTimer.Tick+=async (_,_)=>{if(HasSession&&page=="Messages")await RefreshSms();};smsTimer.Start();}
 _=RefreshSms();
 }
 private readonly System.Collections.Generic.List<string> pendingImages=new();
 private Button? imagePicker;
 private void ClearImages(){pendingImages.Clear();RefreshAttachmentPreview();}
 private StackPanel? attachmentPreviewItems;
 private Border? attachmentPreviewHost;
 private void InstallAttachmentPreview(Grid grid){
 grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
 grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
 foreach(UIElement child in grid.Children)Grid.SetRow(child,1);
 attachmentPreviewItems=new StackPanel{Orientation=Orientation.Horizontal};
 attachmentPreviewHost=new Border{Visibility=Visibility.Collapsed,CornerRadius=new CornerRadius(12),Padding=new Thickness(8),Margin=new Thickness(0,0,0,6),Background=new SolidColorBrush(darkMode?Color.FromRgb(36,36,36):Color.FromRgb(247,249,252)),Child=new ScrollViewer{Content=attachmentPreviewItems,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled}};
 Grid.SetColumnSpan(attachmentPreviewHost,2);grid.Children.Add(attachmentPreviewHost);RefreshAttachmentPreview();
 }
 private void RefreshAttachmentPreview(){
 if(imagePicker!=null){imagePicker.Content=pendingImages.Count==0?"＋":pendingImages.Count.ToString();imagePicker.ToolTip=pendingImages.Count==0?"Attach images":pendingImages.Count+" images attached";}
 if(attachmentPreviewItems==null||attachmentPreviewHost==null)return;
 attachmentPreviewItems.Children.Clear();attachmentPreviewHost.Visibility=pendingImages.Count==0?Visibility.Collapsed:Visibility.Visible;
 attachmentPreviewHost.Background=new SolidColorBrush(darkMode?Color.FromRgb(36,36,36):Color.FromRgb(247,249,252));
 foreach(var path in pendingImages.ToArray()){
 var tile=new Grid{Width=112,Height=104,Margin=new Thickness(0,0,8,0)};
 var frame=new Border{CornerRadius=new CornerRadius(8),Background=new SolidColorBrush(Color.FromRgb(70,70,70)),ClipToBounds=true,Height=80,VerticalAlignment=VerticalAlignment.Top};
 try{var bitmap=new System.Windows.Media.Imaging.BitmapImage();using var stream=System.IO.File.OpenRead(path);bitmap.BeginInit();bitmap.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=224;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();frame.Child=new System.Windows.Controls.Image{Source=bitmap,Stretch=Stretch.UniformToFill};}
 catch{frame.Child=new TextBlock{Text="Image",Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};}
 tile.Children.Add(frame);
 var remove=new Button{Content="×",Width=24,Height=24,FontSize=16,Padding=new Thickness(0),Background=new SolidColorBrush(Color.FromRgb(35,35,35)),Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,3,3,0),ToolTip="Remove attachment"};
 remove.Click+=(_,_)=>{if(MessageDraft.IsReadOnly)return;pendingImages.Remove(path);RefreshAttachmentPreview();};tile.Children.Add(remove);
 tile.Children.Add(new TextBlock{Text=System.IO.Path.GetFileName(path),Foreground=SmsMuted,FontSize=11,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Bottom,ToolTip=System.IO.Path.GetFileName(path)});
 attachmentPreviewItems.Children.Add(tile);
 }
 }
 private void AddImagePicker(Grid composer){
 MessageDraft.Margin=new Thickness(0,0,72,0);
 imagePicker=new Button{Content="＋",Width=32,Height=32,FontSize=18,Padding=new Thickness(0),Margin=new Thickness(0,0,36,0),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Brushes.Transparent,Foreground=SmsMuted,ToolTip="Attach images"};
 composer.Children.Add(imagePicker);
 imagePicker.Click+=(_,_)=>{
 if(!HasSession||MessageDraft.IsReadOnly)return;
 var menu=VoiceMenu();
 VoiceMenuItem(menu,"Add images",()=>{
 var dialog=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Images|*.png;*.jpg;*.jpeg;*.webp"};
 if(dialog.ShowDialog()!=true)return;
 foreach(var path in dialog.FileNames){if(pendingImages.Count>=5)break;var info=new System.IO.FileInfo(path);if(info.Length>0&&info.Length<=10485760&&!pendingImages.Contains(path))pendingImages.Add(path);else MessageHint.Text="Images must be 10 MB or smaller.";}
 RefreshAttachmentPreview();
 });
 foreach(var path in pendingImages.ToArray())VoiceMenuItem(menu,"Remove "+System.IO.Path.GetFileName(path),()=>{pendingImages.Remove(path);RefreshAttachmentPreview();});
 VoiceMenuItem(menu,"Clear attachments",ClearImages);menu.PlacementTarget=imagePicker;menu.IsOpen=true;
 };
 }
 private async System.Threading.Tasks.Task<byte[]> ImageRequest(string path,System.Net.Http.HttpContent? content=null){
 var cookies=messagingCookies;if(!HasSession||cookies==null)throw new Exception("Company session unavailable");
 var endpoint=preferences.GetValueOrDefault("smsEndpoint","").Trim();
 if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="sms.jpgstudiosproductionsllc.com"||!uri.IsDefaultPort||uri.UserInfo.Length!=0)throw new Exception("Invalid messaging endpoint");
 using var client=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(150)};
 using var req=new System.Net.Http.HttpRequestMessage(content==null?System.Net.Http.HttpMethod.Get:System.Net.Http.HttpMethod.Post,new Uri(uri,path));
 req.Headers.TryAddWithoutValidation("X-Portal-Session",cookies.GetCookieHeader(new Uri(PortalOrigin,"/api/me")));req.Content=content;
 using var response=await client.SendAsync(req);if(!response.IsSuccessStatusCode)throw new Exception("Messaging HTTP "+(int)response.StatusCode);
 var bytes=await response.Content.ReadAsByteArrayAsync();if(!HasSession||messagingCookies!=cookies)throw new Exception("Session changed");return bytes;
 }
 private async System.Threading.Tasks.Task SendImages(string number,string body){
 using var form=new System.Net.Http.MultipartFormDataContent();
 form.Add(new System.Net.Http.StringContent(number),"to");form.Add(new System.Net.Http.StringContent(body),"text");
 foreach(var path in pendingImages.ToArray()){var stream=System.IO.File.OpenRead(path);if(stream.Length<1||stream.Length>10485760){stream.Dispose();throw new Exception("Image exceeds size limit");}form.Add(new System.Net.Http.StreamContent(stream),"files",System.IO.Path.GetFileName(path));}
 await ImageRequest("/api/internal/messages/send-images",form);
 }
 private async System.Threading.Tasks.Task ViewImages(long id){
 try{using var doc=await MessagingRequest("/api/internal/messages/"+id+"/attachments");var items=doc.RootElement.GetProperty("attachments").EnumerateArray().ToArray();if(items.Length==0){MessageHint.Text="No attachments in this message.";return;}
 var panel=new StackPanel{Margin=new Thickness(16)};
 foreach(var item in items){var bytes=await ImageRequest("/api/internal/attachments/"+item.GetProperty("id").GetInt64());var name=item.GetProperty("filename").GetString()??"Image";panel.Children.Add(new TextBlock{Text=name,Foreground=SmsInk,Margin=new Thickness(0,8,0,4)});
 try{var bitmap=new System.Windows.Media.Imaging.BitmapImage();using var stream=new System.IO.MemoryStream(bytes);bitmap.BeginInit();bitmap.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();panel.Children.Add(new System.Windows.Controls.Image{Source=bitmap,MaxHeight=420,Stretch=Stretch.Uniform});}catch{panel.Children.Add(new TextBlock{Text="Preview unavailable for this image format.",Foreground=SmsMuted});}
 var save=new Button{Content="Save image",Foreground=SmsInk,Background=Brushes.Transparent};save.Click+=(_,_)=>{var dialog=new Microsoft.Win32.SaveFileDialog{FileName=name};if(dialog.ShowDialog()==true)try{System.IO.File.WriteAllBytes(dialog.FileName,bytes);}catch(Exception ex){MessageHint.Text=ex.Message;}};panel.Children.Add(save);}
 var window=new Window{Title="Message attachments",Owner=this,Width=650,Height=600,Background=new SolidColorBrush(darkMode?Color.FromRgb(23,23,23):Colors.White),Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},WindowStartupLocation=WindowStartupLocation.CenterOwner};window.ShowDialog();
 }catch(Exception ex){MessageHint.Text=ex.Message;}
 }
 private readonly System.Collections.Generic.List<string> recentEmoji=new();
 private void AddEmojiPicker(Grid composer){
 var button=new Button{Content="☺",FontSize=20,Width=32,Height=32,Padding=new Thickness(0),Margin=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Brushes.Transparent,Foreground=SmsMuted,ToolTip="Emoji keyboard"};
 MessageDraft.Margin=new Thickness(0,0,36,0);composer.Children.Add(button);
 button.Click+=(_,_)=>{
 if(!HasSession||MessageDraft.IsReadOnly)return;
 var categories=new (string Name,string Icon,string Items)[]{
 ("Recent","◷",""),
 ("Smileys","😀","😀 😃 😄 😁 😆 😅 😂 🤣 🥲 😊 😇 🙂 🙃 😉 😌 😍 🥰 😘 😗 😙 😚 😋 😛 😜 🤪 😝 🤑 🤗 🤭 🤫 🤔 🫡 🤐 🤨 😐 😑 😶 😏 😒 🙄 😬 😮 😯 😲 😳 🥺 😦 😧 😨 😰 😥 😢 😭 😱 😖 😣 😞 😓 😩 😫 😤 😡 😠 🤬 😈 👿 💀 ☠️ 💩 🤡 👻 👽 🤖 😴 🤤 😷 🤒 🤕 🤢 🤮 🤧 🥵 🥶 🥴 😵 🤯 🤠 🥳 😎 🤓 🧐"),
 ("People","👋","👋 🤚 🖐️ ✋ 🖖 👌 🤌 🤏 ✌️ 🤞 🤟 🤘 🤙 👈 👉 👆 👇 ☝️ 👍 👎 ✊ 👊 🤛 🤜 👏 🙌 👐 🤲 🤝 🙏 💪 🦾 🦵 🦶 👂 👃 🧠 👀 👁️ 👅 👄 👶 🧒 👦 👧 🧑 👨 👩 🧓 👴 👵 👮 👷 💂 🕵️ 👩‍💻 👨‍💻 🧑‍🎨 🧑‍🚀"),
 ("Animals","🐻","🐶 🐱 🐭 🐹 🐰 🦊 🐻 🐼 🐨 🐯 🦁 🐮 🐷 🐸 🐵 🐔 🐧 🐦 🐤 🦆 🦅 🦉 🦇 🐺 🐗 🐴 🦄 🐝 🐛 🦋 🐌 🐞 🐜 🕷️ 🦂 🐢 🐍 🦎 🦖 🐙 🦑 🦐 🦀 🐠 🐟 🐬 🐳 🦈 🌵 🌲 🌳 🌴 🌱 🌿 🍀 🌷 🌹 🌻 🌸 🌼"),
 ("Food","🍔","🍏 🍎 🍐 🍊 🍋 🍌 🍉 🍇 🍓 🫐 🍒 🍑 🥭 🍍 🥝 🍅 🥑 🍆 🥔 🥕 🌽 🌶️ 🥒 🥬 🥦 🍄 🥜 🍞 🥐 🥖 🧀 🥚 🍳 🥓 🥞 🍗 🍖 🌭 🍔 🍟 🍕 🥪 🌮 🌯 🥗 🍝 🍜 🍲 🍣 🍱 🍦 🍩 🍪 🎂 🍰 🍫 🍿 ☕ 🥤 🧋"),
 ("Activities","⚽","⚽ 🏀 🏈 ⚾ 🥎 🎾 🏐 🏉 🎱 🏓 🏸 🥊 🥋 🎯 🛹 🛼 🏆 🥇 🥈 🥉 🎮 🕹️ 🎲 🧩 🎨 🎬 🎤 🎧 🎼 🎹 🥁 🎷 🎸 🎻 🎺 🎭 🎪 🎟️ 🎉 🎊 🎈 🎁"),
 ("Travel","🚗","🚗 🚕 🚙 🚌 🚎 🏎️ 🚓 🚑 🚒 🚐 🛻 🚚 🚛 🚜 🏍️ 🛵 🚲 🛴 🚨 🚔 🚍 🚘 🚆 🚇 🚊 🚉 ✈️ 🛫 🛬 🚁 🚀 🛸 🚢 ⛵ ⚓ 🗺️ 🏠 🏢 🏨 🏫 🏥 🏦 🏪 🏰 🗼 🗽 ⛲ 🌋 🏔️ 🏕️ 🏖️ 🌅 🌃"),
 ("Objects","💡","⌚ 📱 💻 ⌨️ 🖥️ 🖨️ 🖱️ 💾 💿 📷 📸 📹 🎥 📞 ☎️ 📺 📻 🎙️ ⏰ ⌛ 🔋 🔌 💡 🔦 🕯️ 💸 💵 💳 💎 🔧 🔨 ⚙️ 🧰 🔑 🔒 🔓 📚 📖 📝 ✏️ 📌 📎 📁 📂 📅 📊 📈 📉 📦 ✉️ 📬 🛒 🧸"),
 ("Symbols","❤️","❤️ 🧡 💛 💚 💙 💜 🖤 🤍 🤎 💔 ❤️‍🔥 💕 💞 💓 💗 💖 💘 💝 ✨ ⭐ 🌟 💫 🔥 💯 ✅ ❌ ❗ ❓ ⚠️ 🚫 ⛔ ♻️ 🔴 🟠 🟡 🟢 🔵 🟣 ⚫ ⚪ 🟤 🔺 🔻 🔷 🔶 ➕ ➖ ➗ ✖️ ✔️ ☑️ ♾️ 🎵 🎶")};
 var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=button,Placement=System.Windows.Controls.Primitives.PlacementMode.Top,HorizontalOffset=-310,StaysOpen=false,AllowsTransparency=true};
 var root=new DockPanel{Width=350,Margin=new Thickness(12)};
 var title=new TextBlock{Text="Emoji",FontSize=16,FontWeight=FontWeights.SemiBold,Foreground=SmsInk,Margin=new Thickness(4,0,0,8)};DockPanel.SetDock(title,Dock.Top);root.Children.Add(title);
 var tabs=new System.Windows.Controls.Primitives.UniformGrid{Columns=categories.Length,Margin=new Thickness(0,0,0,8)};DockPanel.SetDock(tabs,Dock.Top);root.Children.Add(tabs);
 var heading=new TextBlock{Foreground=SmsMuted,FontSize=12,Margin=new Thickness(4,0,0,6)};DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
 var panel=new System.Windows.Controls.Primitives.UniformGrid{Columns=8};
 var scroll=new ScrollViewer{Content=panel,Height=250,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};root.Children.Add(scroll);
 void ShowCategory(int index){
 heading.Text=categories[index].Name;panel.Children.Clear();scroll.ScrollToTop();
 var items=index==0?recentEmoji.ToArray():categories[index].Items.Split(' ',StringSplitOptions.RemoveEmptyEntries);
 foreach(var emoji in items){var item=new Button{Content=new Emoji.Wpf.TextBlock{Text=emoji,FontSize=24},FontFamily=new System.Windows.Media.FontFamily("Segoe UI Emoji"),FontSize=24,Height=40,Padding=new Thickness(0),Margin=new Thickness(1),Background=Brushes.Transparent,Foreground=SmsInk,HorizontalContentAlignment=HorizontalAlignment.Center,ToolTip=emoji};
 item.Click+=(_,_)=>{if(!MessageDraft.IsReadOnly){int pos=MessageDraft.SelectionStart;MessageDraft.SelectedText=emoji;MessageDraft.Select(pos+emoji.Length,0);recentEmoji.Remove(emoji);recentEmoji.Insert(0,emoji);if(recentEmoji.Count>32)recentEmoji.RemoveAt(32);}};panel.Children.Add(item);}
 }
 for(int i=0;i<categories.Length;i++){int index=i;var tab=new Button{Content=new Emoji.Wpf.TextBlock{Text=categories[i].Icon,FontSize=19},ToolTip=categories[i].Name,FontFamily=new System.Windows.Media.FontFamily("Segoe UI Emoji"),FontSize=19,Height=36,Padding=new Thickness(0),Margin=new Thickness(1),Background=Brushes.Transparent,Foreground=SmsInk,HorizontalContentAlignment=HorizontalAlignment.Center};tab.Click+=(_,_)=>ShowCategory(index);tabs.Children.Add(tab);}
 popup.Child=new Border{Background=new SolidColorBrush(darkMode?Color.FromRgb(36,36,36):Colors.White),BorderBrush=SmsMuted,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Child=root};ShowCategory(1);popup.IsOpen=true;
 };
 }
 private record SmsEntry(string Number,string Body,bool Outgoing,DateTimeOffset Time,string Status,string Employee,long InternalId=0);
 private System.Collections.Generic.List<SmsEntry> smsEntries=new();
 private string smsSelected="",smsSnapshot="";
 private readonly System.Collections.Generic.Dictionary<string,string> internalNames=new();
 private bool InternalNumber(string n)=>System.Text.RegularExpressions.Regex.IsMatch(n,@"^[0-9]{4}$");
 private string SmsName(string n)=>internalNames.TryGetValue(n,out var name)?name:FindVoiceContact(n)?.Name??SmsNumber(n);
 private ScrollViewer? smsScroll;
 private StackPanel? smsThread;
 private Brush SmsInk=>new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36));
 private Brush SmsMuted=>new SolidColorBrush(darkMode?Color.FromRgb(175,175,175):Color.FromRgb(95,99,104));
 private string SmsNumber(string n)=>n.Length==12&&n.StartsWith("+1")?$"({n.Substring(2,3)}) {n.Substring(5,3)}-{n.Substring(8,4)}":n;
 private readonly System.Collections.Generic.Dictionary<string,int> groupCounts=new();
 private readonly System.Collections.Generic.Dictionary<string,string> groupCreators=new();
 private System.Windows.Controls.Primitives.Popup? groupPopup;
 private async void ShowGroupMembers(string key){
 if(groupPopup?.IsOpen==true){groupPopup.IsOpen=false;return;}
 try{using var doc=await MessagingRequest(GroupPath(key)+"/members");using var groups=await MessagingRequest("/api/internal/groups");
 var group=groups.RootElement.GetProperty("groups").EnumerateArray().First(x=>"group:"+x.GetProperty("id").GetInt64()==key);
 var role=group.GetProperty("role").GetString();bool manage=role=="owner"||role=="admin";
 var surface=new SolidColorBrush(darkMode?Color.FromRgb(24,24,24):Colors.White);var card=new SolidColorBrush(darkMode?Color.FromRgb(38,38,38):Color.FromRgb(241,245,249));
 var panel=new StackPanel{Margin=new Thickness(16)};panel.Children.Add(new TextBlock{Text="Group members",FontSize=19,Foreground=SmsInk,FontWeight=FontWeights.SemiBold});panel.Children.Add(new TextBlock{Text=SmsName(key)+" · "+groupCounts.GetValueOrDefault(key)+" members",Foreground=SmsMuted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,12)});
 var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=smsHeader,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,HorizontalOffset=Math.Max(0,(smsHeader?.ActualWidth??360)-360),StaysOpen=false,AllowsTransparency=true,PopupAnimation=System.Windows.Controls.Primitives.PopupAnimation.Fade};groupPopup=popup;
 var members=doc.RootElement.GetProperty("members").EnumerateArray().ToArray();
 if(manage){var rename=ButtonFor("Rename group",()=>{});rename.Background=Brushes.Transparent;rename.Foreground=SmsInk;rename.Click+=(_,_)=>{var editor=new StackPanel{Margin=new Thickness(22)};var input=new TextBox{Text=SmsName(key),MaxLength=100,Height=40,Padding=new Thickness(8),Background=card,Foreground=SmsInk};editor.Children.Add(new TextBlock{Text="Rename group",FontSize=22,Foreground=SmsInk,Margin=new Thickness(0,0,0,12)});editor.Children.Add(input);var dialog=new Window{Owner=this,Title="Rename group",Width=420,Height=210,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=surface,Content=editor};var save=ButtonFor("Save name",()=>{});save.Background=new SolidColorBrush(Color.FromRgb(37,99,235));save.Foreground=Brushes.White;save.Margin=new Thickness(0,12,0,0);editor.Children.Add(save);save.Click+=async (_,_)=>{if(string.IsNullOrWhiteSpace(input.Text))return;save.IsEnabled=false;try{using var result=await MessagingRequest(GroupPath(key)+"/rename",System.Text.Json.JsonSerializer.Serialize(new{name=input.Text.Trim()}));internalNames[key]=input.Text.Trim();if(smsSelected==key){MessageHeading.Text=SmsName(key);UpdateSmsHeader();}dialog.Close();RenderSmsList();await RefreshSms();}catch(Exception ex){MessageBox.Show(ex.Message);save.IsEnabled=true;}};popup.IsOpen=false;dialog.ShowDialog();};rename.HorizontalContentAlignment=HorizontalAlignment.Left;rename.Padding=new Thickness(10,8,10,8);panel.Children.Add(rename);var add=ButtonFor("+ Add members",()=>{});add.Foreground=new SolidColorBrush(Color.FromRgb(96,165,250));add.Background=Brushes.Transparent;add.Click+=async (_,_)=>{try{using var directory=await MessagingRequest("/api/internal/directory");var menu=VoiceMenu();foreach(var person in directory.RootElement.GetProperty("employees").EnumerateArray()){var ext=person.GetProperty("extension").GetString()??"";if(members.Any(x=>x.GetProperty("extension").GetString()==ext))continue;var name=person.GetProperty("display_name").GetString()??ext;VoiceMenuItem(menu,name,async ()=>{try{using var result=await MessagingRequest(GroupPath(key)+"/members/add",System.Text.Json.JsonSerializer.Serialize(new{extension=ext}));popup.IsOpen=false;await RefreshSms();ShowGroupMembers(key);}catch(Exception ex){MessageBox.Show(ex.Message);}});}if(menu.Items.Count==0)VoiceMenuItem(menu,"All employees are already members",()=>{});menu.PlacementTarget=add;menu.IsOpen=true;}catch(Exception ex){MessageBox.Show(ex.Message);}};add.HorizontalContentAlignment=HorizontalAlignment.Left;add.Padding=new Thickness(10,8,10,8);panel.Children.Add(add);panel.Children.Add(new Border{Height=1,Background=card,Margin=new Thickness(0,6,0,10)});}
 var list=new StackPanel();foreach(var m in members.OrderBy(x=>x.GetProperty("role").GetString()=="owner"?0:1)){
 var name=m.GetProperty("display_name").GetString()??"";var ext=m.GetProperty("extension").GetString()??"";var memberRole=m.GetProperty("role").GetString()??"member";var row=new DockPanel{LastChildFill=true};var avatar=ContactAvatar(name,32);DockPanel.SetDock(avatar,Dock.Left);row.Children.Add(avatar);
 if(manage&&memberRole!="owner"&&(role=="owner"||memberRole!="admin")){var more=ButtonFor("⋯",()=>{});more.Background=Brushes.Transparent;more.Foreground=SmsInk;more.Width=34;more.Height=32;more.FontSize=20;more.Padding=new Thickness(0);more.VerticalAlignment=VerticalAlignment.Center;more.ToolTip="Member options";DockPanel.SetDock(more,Dock.Right);row.Children.Add(more);more.Click+=(_,_)=>{var menu=VoiceMenu();VoiceMenuItem(menu,"Remove member",async ()=>{if(MessageBox.Show("Remove "+name+" from this group?","Remove member",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;try{using var result=await MessagingRequest(GroupPath(key)+"/members/remove",System.Text.Json.JsonSerializer.Serialize(new{extension=ext}));popup.IsOpen=false;await RefreshSms();ShowGroupMembers(key);}catch(Exception ex){MessageBox.Show(ex.Message);}});menu.PlacementTarget=more;menu.IsOpen=true;};}
 var labels=new StackPanel{Margin=new Thickness(10,0,8,0),VerticalAlignment=VerticalAlignment.Center};labels.Children.Add(new TextBlock{Text=name,Foreground=SmsInk,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});labels.Children.Add(new TextBlock{Text=(memberRole=="owner"?"Owner":memberRole=="admin"?"Administrator":"Member")+" · "+ext,Foreground=SmsMuted,FontSize=11});row.Children.Add(labels);list.Children.Add(new Border{Background=card,CornerRadius=new CornerRadius(9),Padding=new Thickness(10,6,8,6),Margin=new Thickness(0,0,0,4),Child=row});}
 panel.Children.Add(new ScrollViewer{Content=list,MaxHeight=400,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden});popup.Child=new Border{Width=360,Background=surface,BorderBrush=card,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),Child=panel};popup.IsOpen=true;
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 private bool IsGroup(string n)=>n.StartsWith("group:")&&long.TryParse(n.Substring(6),out _);
 private string GroupPath(string n)=>"/api/internal/groups/"+long.Parse(n.Substring(6));
 private async void CreateVoiceGroup(){
 try{using var directory=await MessagingRequest("/api/internal/directory");
 var surface=new SolidColorBrush(darkMode?Color.FromRgb(24,24,24):Colors.White);
 var card=new SolidColorBrush(darkMode?Color.FromRgb(38,38,38):Color.FromRgb(241,245,249));
 var blue=new SolidColorBrush(Color.FromRgb(37,99,235));
 var panel=new StackPanel{Margin=new Thickness(24)};
 TextBlock Label(string t,int size,Brush ink)=>new TextBlock{Text=t,FontSize=size,Foreground=ink,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
 var top=new DockPanel();var close=ButtonFor("×",()=>System.Windows.Window.GetWindow(panel)?.Close());close.Width=32;close.Height=32;close.Background=Brushes.Transparent;close.Foreground=SmsMuted;close.FontSize=22;DockPanel.SetDock(close,Dock.Right);top.Children.Add(close);top.Children.Add(Label("Create a group",24,SmsInk));panel.Children.Add(top);panel.Children.Add(Label("Bring your team together in one conversation.",13,SmsMuted));
 panel.Children.Add(Label("Group name",13,SmsInk));
 var name=new TextBox{Height=42,MaxLength=100,FontSize=15,Padding=new Thickness(10,8,10,8),Background=card,Foreground=SmsInk,BorderBrush=SmsMuted,CaretBrush=SmsInk,Margin=new Thickness(0,0,0,18)};panel.Children.Add(name);
 panel.Children.Add(Label("Select members",16,SmsInk));var counter=Label("0 selected · Choose at least two coworkers",12,SmsMuted);panel.Children.Add(counter);
 var choices=new System.Collections.Generic.List<CheckBox>();
 var members=new StackPanel();
 var own=preferences.GetValueOrDefault("sipExtension","");var ownName=ProfileValue("name");
 foreach(var p in directory.RootElement.GetProperty("employees").EnumerateArray()){
 var ext=p.GetProperty("extension").GetString()??"";var display=p.GetProperty("display_name").GetString()??ext;if(ext==own||string.Equals(display,ownName,StringComparison.OrdinalIgnoreCase))continue;
 var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(ContactAvatar(display,32));var labels=new StackPanel{Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center};labels.Children.Add(new TextBlock{Text=display,FontSize=13,Foreground=SmsInk,FontWeight=FontWeights.SemiBold});labels.Children.Add(new TextBlock{Text="Extension "+ext,FontSize=11,Foreground=SmsMuted,Margin=new Thickness(0,3,0,0)});row.Children.Add(labels);
 var cb=new CheckBox{Content=row,Tag=ext,Foreground=SmsInk,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(8,2,8,2),Margin=new Thickness(0)};choices.Add(cb);members.Children.Add(new Border{Background=card,CornerRadius=new CornerRadius(10),Padding=new Thickness(10,5,10,5),Margin=new Thickness(0,0,0,5),Child=cb});}
 panel.Children.Add(new ScrollViewer{Content=members,MaxHeight=340,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden});
 var dialog=new Window{Title="New group • JPGStudios Voice",Owner=this,Width=480,Height=690,MinHeight=440,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brushes.Transparent,Foreground=SmsInk,Content=new Border{Background=surface,CornerRadius=new CornerRadius(20),BorderBrush=card,BorderThickness=new Thickness(1),Child=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden}}};
 top.MouseLeftButtonDown+=(_,e)=>{if(e.ButtonState==System.Windows.Input.MouseButtonState.Pressed)dialog.DragMove();};var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};
 var cancel=ButtonFor("Cancel",()=>dialog.Close());cancel.Background=card;cancel.Foreground=SmsInk;cancel.Padding=new Thickness(20,10,20,10);cancel.Margin=new Thickness(0,0,8,0);actions.Children.Add(cancel);
 var create=new Button{Content="Create group",Height=42,Padding=new Thickness(20,0,20,0),Background=blue,Foreground=Brushes.White,Template=PhoneButtonTemplate(),IsEnabled=false};actions.Children.Add(create);panel.Children.Add(actions);
 void Validate(){int n=choices.Count(x=>x.IsChecked==true);counter.Text=n+" selected · Choose at least two coworkers";create.IsEnabled=n>=2&&!string.IsNullOrWhiteSpace(name.Text);}
 name.TextChanged+=(_,_)=>Validate();foreach(var cb in choices){cb.Checked+=(_,_)=>Validate();cb.Unchecked+=(_,_)=>Validate();}
 create.Click+=async (_,_)=>{create.IsEnabled=false;cancel.IsEnabled=false;try{using var result=await MessagingRequest("/api/internal/groups/create",System.Text.Json.JsonSerializer.Serialize(new{name=name.Text.Trim(),members=choices.Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag).ToArray()}));dialog.Close();await RefreshSms();}catch(Exception ex){MessageBox.Show(ex.Message);cancel.IsEnabled=true;Validate();}};dialog.ShowDialog();
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 private void RenderSmsList(){
 ActivityList.Children.Clear();var newGroup=ButtonFor("+  New group",()=>CreateVoiceGroup());newGroup.Background=Brushes.Transparent;newGroup.Foreground=new SolidColorBrush(darkMode?Color.FromRgb(96,165,250):Color.FromRgb(37,99,235));newGroup.HorizontalContentAlignment=HorizontalAlignment.Left;newGroup.Padding=new Thickness(12,9,12,9);newGroup.Margin=new Thickness(0,0,0,6);ActivityList.Children.Add(newGroup);var query=SearchBox?.Text??"";
 foreach(var group in smsEntries.GroupBy(m=>m.Number).OrderByDescending(g=>g.Max(m=>m.Time))){
 var latest=group.OrderBy(m=>m.Status=="group-system"?1:0).ThenByDescending(m=>m.Time).First();var number=group.Key;
 if(!string.IsNullOrWhiteSpace(query)&&!SmsName(number).Contains(query,StringComparison.OrdinalIgnoreCase)&&!SmsNumber(number).Contains(query,StringComparison.OrdinalIgnoreCase)&&!number.Contains(query)&&!group.Any(m=>m.Body.Contains(query,StringComparison.OrdinalIgnoreCase)))continue;
 var row=new DockPanel{LastChildFill=true};var avatar=ContactAvatar(SmsName(number),40);DockPanel.SetDock(avatar,Dock.Left);row.Children.Add(avatar);
 var stamp=new TextBlock{Text=latest.Time.ToLocalTime().Date==DateTime.Today?latest.Time.ToLocalTime().ToString("h:mm tt"):latest.Time.ToLocalTime().ToString("MMM d"),Foreground=SmsMuted,FontSize=11,Margin=new Thickness(8,2,0,0),VerticalAlignment=VerticalAlignment.Top};DockPanel.SetDock(stamp,Dock.Right);row.Children.Add(stamp);
 var labels=new StackPanel{Margin=new Thickness(12,0,0,0)};labels.Children.Add(new TextBlock{Text=SmsName(number),FontWeight=FontWeights.SemiBold,Foreground=SmsInk,FontSize=14});labels.Children.Add(new TextBlock{Text=(latest.Outgoing?"You: ":"")+latest.Body,Foreground=SmsMuted,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=240,Margin=new Thickness(0,4,0,0)});row.Children.Add(labels);
 var b=ButtonFor("",()=>{ClearImages();smsSelected=number;RecipientBox.Text=number;RecipientBox.Visibility=Visibility.Collapsed;MessageHeading.Text=SmsName(number);UpdateSmsHeader();MessageHint.Text="";RenderSmsList();RenderSmsThread(true);});b.Content=row;b.Background=new SolidColorBrush(number==smsSelected?(darkMode?Color.FromRgb(48,58,72):Color.FromRgb(218,224,232)):Colors.Transparent);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(12);b.Margin=new Thickness(0,2,0,2);ActivityList.Children.Add(b);}
 if(ActivityList.Children.Count==0)ActivityList.Children.Add(new TextBlock{Text="No conversations",Foreground=SmsMuted,Margin=new Thickness(12)});
 }
 private TextBlock SmsBody(string body){
 var t=new Emoji.Wpf.TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=15,Foreground=SmsInk};
 var menu=VoiceMenu();menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;VoiceMenuItem(menu,"Copy message",()=>{try{Clipboard.SetText(body);}catch{}});t.ContextMenu=menu;
 int offset=0;foreach(System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(body,@"https?://[^\s<>]+",System.Text.RegularExpressions.RegexOptions.IgnoreCase)){
 if(match.Index>offset)t.Inlines.Add(new System.Windows.Documents.Run(body.Substring(offset,match.Index-offset)));
 if(Uri.TryCreate(match.Value,UriKind.Absolute,out var uri)&&(uri.Scheme=="https"||uri.Scheme=="http")){
 var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(match.Value));link.Click+=(_,_)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}catch{}};t.Inlines.Add(link);
 }else t.Inlines.Add(new System.Windows.Documents.Run(match.Value));offset=match.Index+match.Length;}
 if(offset<body.Length)t.Inlines.Add(new System.Windows.Documents.Run(body.Substring(offset)));return t;
 }
 private string smsRenderedNumber="";
 private SmsEntry[] smsRendered=Array.Empty<SmsEntry>();
 private bool smsRenderedDark;
 private void AnimateSms(FrameworkElement element,double distance){if(!motionEnabled||!SystemParameters.ClientAreaAnimation)return;var shift=new TranslateTransform(0,distance);element.RenderTransform=shift;var ease=new CubicEase{EasingMode=EasingMode.EaseOut};element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)){EasingFunction=ease});shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(distance,0,TimeSpan.FromMilliseconds(220)){EasingFunction=ease});}
 private readonly System.Collections.Generic.Dictionary<long,long[]> messageAttachmentIds=new();
 private readonly System.Collections.Generic.Dictionary<long,System.Windows.Media.Imaging.BitmapImage> attachmentThumbnails=new();
 private static int EmojiOnlyCount(string body){
 var elements=System.Globalization.StringInfo.GetTextElementEnumerator(body.Trim());int count=0;
 while(elements.MoveNext()){
 string element=elements.GetTextElement();if(string.IsNullOrWhiteSpace(element))continue;
 bool emoji=false;foreach(var rune in element.EnumerateRunes()){int v=rune.Value;if((v>=0x1F000&&v<=0x1FAFF)||(v>=0x2600&&v<=0x27BF)||v==0x20E3||v==0xFE0F||v==0x00A9||v==0x00AE||v==0x203C||v==0x2049||v==0x2122||v==0x2139||v==0x2B50||v==0x2B55)emoji=true;}
 if(!emoji)return 0;count++;
 }return count;
 }
 private StackPanel BuildMessageContent(SmsEntry m,bool grouped){
 var panel=new StackPanel();var caption=SmsBody(m.Body);var bubble=new Border{CornerRadius=grouped?(m.Outgoing?new CornerRadius(18,5,18,18):new CornerRadius(5,18,18,18)):new CornerRadius(18),Padding=new Thickness(12,8,12,8),Background=new SolidColorBrush(m.Outgoing?(darkMode?Color.FromRgb(43,74,119):Color.FromRgb(209,225,252)):darkMode?Color.FromRgb(52,55,60):Color.FromRgb(237,242,248)),Child=caption};int emojis=EmojiOnlyCount(m.Body);if(emojis>0){caption.FontSize=emojis switch{1=>48,2=>42,3=>36,4=>30,_=>18};bubble.Background=Brushes.Transparent;bubble.Padding=new Thickness(0,2,0,2);}bubble.HorizontalAlignment=m.Outgoing?HorizontalAlignment.Right:HorizontalAlignment.Left;panel.Children.Add(bubble);
 if(m.InternalId>0)_=PopulateMessageImages(m,panel,bubble);
 return panel;
 }
 private async System.Threading.Tasks.Task PopulateMessageImages(SmsEntry m,StackPanel panel,Border caption){
 var session=messagingCookies;
 try{
 if(!messageAttachmentIds.TryGetValue(m.InternalId,out var ids)){
 using var doc=await MessagingRequest("/api/internal/messages/"+m.InternalId+"/attachments");
 ids=doc.RootElement.GetProperty("attachments").EnumerateArray().Select(x=>x.GetProperty("id").GetInt64()).ToArray();
 if(!HasSession||messagingCookies!=session)return;
 if(messageAttachmentIds.Count>=2000)messageAttachmentIds.Clear();messageAttachmentIds[m.InternalId]=ids;
 }
 if(ids.Length==0)return;
 if(m.Body=="[Image]")caption.Visibility=Visibility.Collapsed;
 foreach(var id in ids){
 if(!attachmentThumbnails.TryGetValue(id,out var bitmap)){
 var bytes=await ImageRequest("/api/internal/attachments/"+id);
 if(!HasSession||messagingCookies!=session)return;
 try{bitmap=new System.Windows.Media.Imaging.BitmapImage();using var stream=new System.IO.MemoryStream(bytes);bitmap.BeginInit();bitmap.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=480;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();if(attachmentThumbnails.Count>=80)attachmentThumbnails.Clear();attachmentThumbnails[id]=bitmap;}catch{bitmap=null;}
 }
 if(!HasSession||messagingCookies!=session)return;
 var button=new Button{Padding=new Thickness(0),Margin=new Thickness(0,4,0,2),Background=Brushes.Transparent,BorderThickness=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Left,ToolTip="Open image"};
 if(bitmap!=null){double scale=Math.Min(320.0/bitmap.PixelWidth,240.0/bitmap.PixelHeight);var tile=new Border{Width=bitmap.PixelWidth*scale,Height=bitmap.PixelHeight*scale,CornerRadius=new CornerRadius(12),Background=new ImageBrush(bitmap){Stretch=Stretch.UniformToFill}};button.Content=tile;button.Template=new ControlTemplate(typeof(Button)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))};}else button.Content=new TextBlock{Text="Open image",Foreground=SmsInk};
 button.Click+=async (_,_)=>await ViewImages(m.InternalId);panel.Children.Insert(panel.Children.IndexOf(caption),button);
 }
 }catch{ /* Keep ordinary message text visible when attachments cannot be loaded. */ }
 }
 private void RenderSmsThread(bool bottom){
 if(smsThread==null||smsScroll==null)return;var current=smsEntries.Where(m=>m.Number==smsSelected&&(!IsGroup(m.Number)||m.Body.Length>0)).OrderBy(m=>m.Time).ToArray();bool switched=smsRenderedNumber!=smsSelected;bool same=!switched&&smsRenderedDark==darkMode;bool follow=bottom||smsScroll.ScrollableHeight-smsScroll.VerticalOffset<60;double offset=smsScroll.VerticalOffset;bool append=same&&smsRendered.Length>0&&smsThread.Children.Count>0&&current.Length>=smsRendered.Length&&current.Take(smsRendered.Length).SequenceEqual(smsRendered);if(append&&current.Length==smsRendered.Length){if(bottom)smsScroll.ScrollToEnd();return;}int start=append?smsRendered.Length:0;if(!append)smsThread.Children.Clear();if(current.Length==0&&IsGroup(smsSelected)){smsThread.Children.Add(new TextBlock{Text="Your group is ready. Start the conversation!",Foreground=SmsMuted,FontSize=14,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,24)});}DateTime? day=start>0?current[start-1].Time.ToLocalTime().Date:null;
 for(int index=start;index<current.Length;index++){var m=current[index];bool grouped=index>0&&current[index-1].Outgoing==m.Outgoing&&current[index-1].Employee==m.Employee&&current[index-1].Time.ToLocalTime().Date==m.Time.ToLocalTime().Date&&(m.Time-current[index-1].Time).TotalMinutes<=2;
 var local=m.Time.ToLocalTime();if(day!=local.Date){day=local.Date;smsThread.Children.Add(new TextBlock{Text=day==DateTime.Today?"Today":local.ToString("MMMM d, yyyy"),Foreground=SmsMuted,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,18,0,12),FontSize=12});}
 if(m.Status=="group-system"){smsThread.Children.Add(new TextBlock{Text=m.Body,Foreground=SmsMuted,FontSize=12,TextAlignment=TextAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12,10,12,18)});continue;}
 var stack=new StackPanel{HorizontalAlignment=m.Outgoing?HorizontalAlignment.Right:HorizontalAlignment.Left,Margin=new Thickness(22,grouped?1:12,22,2),MaxWidth=Math.Max(160,Math.Min(520,MessageWorkspace.ActualWidth*.7))};
 if(IsGroup(m.Number)&&!m.Outgoing&&!grouped)stack.Children.Add(new TextBlock{Text=m.Employee,Foreground=SmsMuted,FontSize=12});if(m.Body.Length>0)stack.Children.Add(BuildMessageContent(m,grouped));
 if(grouped&&smsThread.Children.Count>0&&smsThread.Children[smsThread.Children.Count-1] is StackPanel previous&&previous.Children.Count>1 )previous.Children[previous.Children.Count-1].Visibility=Visibility.Collapsed;
 stack.Children.Add(new TextBlock{Text=local.ToString("h:mm tt")+(m.Outgoing&&!string.IsNullOrWhiteSpace(m.Employee)?" · "+m.Employee:"")+(m.Outgoing?m.Status=="read"?" · Read":m.Status=="delivered"?" · Delivered":m.Status=="sent"?" · Sent":"":"")+(m.Outgoing&&(m.Status.Contains("fail",StringComparison.OrdinalIgnoreCase)||m.Status.Contains("undeliver",StringComparison.OrdinalIgnoreCase))?" · Not delivered":""),Foreground=SmsMuted,FontSize=11,HorizontalAlignment=m.Outgoing?HorizontalAlignment.Right:HorizontalAlignment.Left,Margin=new Thickness(5,4,5,0)});smsThread.Children.Add(stack);if(append)AnimateSms(stack,8);}
 smsRendered=current;smsRenderedNumber=smsSelected;smsRenderedDark=darkMode;if(switched)AnimateSms(smsThread,5);
 var selected=smsSelected;Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>{if(page!="Messages"||smsSelected!=selected||smsScroll==null)return;if(follow)smsScroll.ScrollToEnd();else if(!append)smsScroll.ScrollToVerticalOffset(offset);}));
 }
 private async System.Threading.Tasks.Task RefreshSms(){
 if(smsBusy||!HasSession)return;smsBusy=true;var session=messagingCookies;
 try{using var result=await MessagingRequest("/api/messages");if(!HasSession||messagingCookies!=session)return;
 var entries=new System.Collections.Generic.List<SmsEntry>();
 void AddEntries(System.Text.Json.JsonDocument doc,bool internalMessage){foreach(var item in doc.RootElement.GetProperty("messages").EnumerateArray()){
 string Get(string key)=>item.TryGetProperty(key,out var v)&&v.ValueKind==System.Text.Json.JsonValueKind.String?v.GetString()??"":"";
 bool outgoing=Get("direction")=="outbound";DateTimeOffset.TryParse(Get("created_at"),out var time);long id=internalMessage&&item.TryGetProperty("id",out var value)&&value.TryGetInt64(out var parsed)?parsed:0;entries.Add(new SmsEntry(outgoing?Get("recipient"):Get("sender"),Get("body"),outgoing,time,Get("status"),Get("employee_email"),id));}}
 AddEntries(result,false);
 try{if(internalNames.Count==0){using var directory=await MessagingRequest("/api/internal/directory");foreach(var person in directory.RootElement.GetProperty("employees").EnumerateArray()){var ext=person.GetProperty("extension").GetString();if(ext!=null)internalNames[ext]=person.GetProperty("display_name").GetString()??ext;}}
 using var internalResult=await MessagingRequest("/api/internal/messages");AddEntries(internalResult,true);
 foreach(var m in entries.Where(m=>m.InternalId>0&&!m.Outgoing)){bool read=IsVisible&&IsActive&&page=="Messages"&&smsSelected==m.Number&&m.Status!="read";if(read||m.Status=="sent"){using var ack=await MessagingRequest("/api/internal/messages/"+m.InternalId+(read?"/read":"/delivered"),"{}");}}
 smsConnectionState="Connected";
 }catch(Exception ex){if(!HasSession||messagingCookies!=session)return;entries.RemoveAll(m=>m.InternalId>0);entries.AddRange(smsEntries.Where(m=>m.InternalId>0));smsConnectionState="Internal messaging unavailable";if(page=="Messages")MessageHint.Text=ex.Message;}
 if(!HasSession||messagingCookies!=session)return;
 try{using var groups=await MessagingRequest("/api/internal/groups");
 foreach(var g in groups.RootElement.GetProperty("groups").EnumerateArray()){
 var key="group:"+g.GetProperty("id").GetInt64();internalNames[key]=g.GetProperty("name").GetString()??key;groupCounts[key]=g.GetProperty("member_count").GetInt32();if(!groupCreators.ContainsKey(key)){using var members=await MessagingRequest(GroupPath(key)+"/members");var owner=members.RootElement.GetProperty("members").EnumerateArray().FirstOrDefault(x=>x.GetProperty("role").GetString()=="owner");if(owner.ValueKind!=System.Text.Json.JsonValueKind.Undefined)groupCreators[key]=owner.GetProperty("display_name").GetString()??"The group owner";}
 using var history=await MessagingRequest(GroupPath(key)+"/messages");
 int count=0;foreach(var m in history.RootElement.GetProperty("messages").EnumerateArray()){
 count++;bool outgoing=m.GetProperty("direction").GetString()=="outbound";DateTimeOffset.TryParse(m.GetProperty("created_at").GetString(),out var time);
 entries.Add(new SmsEntry(key,m.GetProperty("body").GetString()??"",outgoing,time,outgoing?"Read by "+m.GetProperty("read_count").GetInt64()+" of "+m.GetProperty("recipient_count").GetInt64():"",m.GetProperty("sender_name").GetString()??""));
 }
 DateTimeOffset.TryParse(g.GetProperty("created_at").GetString(),out var created);entries.Add(new SmsEntry(key,groupCreators.GetValueOrDefault(key,"The group owner")+" created the group.",false,created,"group-system",""));
 }}catch(Exception ex){if(page=="Messages")MessageHint.Text="Groups: "+ex.Message;entries.RemoveAll(x=>IsGroup(x.Number));}
 if(!HasSession||messagingCookies!=session)return;
 var raw=System.Text.Json.JsonSerializer.Serialize(entries);
 {var incoming=entries.Where(m=>!m.Outgoing&&(trayBaseline||m.InternalId>0&&m.Status=="sent")&&!smsEntries.Any(old=>m.InternalId>0?old.InternalId==m.InternalId:old.Number==m.Number&&old.Time==m.Time&&old.Body==m.Body)).ToList();if(incoming.Count>0){var latest=incoming.OrderByDescending(m=>m.Time).First();var preview=latest.Body??"";if(preview.Length>140)preview=preview.Substring(0,140)+"…";TrayNotice("New text • "+SmsName(latest.Number),preview,"Messages");}}trayBaseline=true;
 var listChanged=!smsEntries.GroupBy(m=>m.Number).Select(g=>g.OrderByDescending(m=>m.Time).First()).OrderBy(m=>m.Number).SequenceEqual(entries.GroupBy(m=>m.Number).Select(g=>g.OrderByDescending(m=>m.Time).First()).OrderBy(m=>m.Number));smsEntries=entries;smsSnapshot=raw;if(!IsVisible||page!="Messages")return;if(listChanged||ActivityList.Children.Count==0)RenderSmsList();RenderSmsThread(false);if(smsSelected==""&&RecipientBox.Visibility!=Visibility.Visible)MessageHint.Text="Select a conversation or start a new message.";
 }catch(Exception ex){smsConnectionState="Unavailable";if(page=="Messages"&&HasSession)MessageHint.Text=ex.Message;}finally{smsBusy=false;}
 }
 private async System.Threading.Tasks.Task SendSms(){
 if(smsBusy||!HasSession||smsSend==null)return;var number=RecipientBox.Text.Trim();var body=MessageDraft.Text.Trim();if(pendingImages.Count>0&&!InternalNumber(number)){MessageHint.Text="Images require a company extension.";return;}if(number.Length==0||(body.Length==0&&pendingImages.Count==0)){MessageHint.Text="Enter a recipient and message.";return;}smsBusy=true;smsSend.IsEnabled=false;MessageHint.Text="";MessageDraft.IsReadOnly=true;
 try{if(pendingImages.Count>0)await SendImages(number,body);else{using var result=await MessagingRequest(IsGroup(number)?GroupPath(number)+"/messages/send":InternalNumber(number)?"/api/internal/messages/send":"/api/messages/send",System.Text.Json.JsonSerializer.Serialize(new{to=number,text=body}));}ClearImages();MessageDraft.Clear();smsSelected=number.Length==10&&number.All(char.IsDigit)?"+1"+number:number;RecipientBox.Visibility=Visibility.Collapsed;MessageHeading.Text=SmsName(smsSelected);UpdateSmsHeader();MessageHint.Text="";smsSnapshot="";}catch(Exception ex){MessageHint.Text=ex.Message.Contains("HTTP 400")?"The messaging service rejected this recipient or message. Your draft has been kept.":ex.Message+" — check history before retrying.";}finally{smsBusy=false;smsSend.IsEnabled=HasSession;MessageDraft.IsReadOnly=false;if(page=="Messages")MessageDraft.Focus();}await RefreshSms();
 }

 private bool accountBusy;
 private string? pendingEnterpriseState;
 private string? pendingEnterpriseVerifier;
 private Window? enterpriseLoginDialog;
 private TextBlock? enterpriseLoginStatus;
 private bool keepEnterpriseSessionOnDevice;
 private bool rememberEnterpriseEmail;

 private System.Windows.Controls.Primitives.Popup? accountPopup;
 private void AccountClick(object sender,RoutedEventArgs e){
 if(accountPopup?.IsOpen==true){accountPopup.IsOpen=false;return;}
 bool signed=HasSession;
 var foreground=new SolidColorBrush(darkMode?Color.FromRgb(245,245,245):Color.FromRgb(32,33,36));
 var surface=new SolidColorBrush(darkMode?Color.FromRgb(23,23,23):Colors.White);
 var panel=new StackPanel{Width=290,Margin=new Thickness(18)};
 var identity=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
 if(signed)identity.Children.Add(EmployeeAvatar(64));else{var circle=new Border{Width=64,Height=64,CornerRadius=new CornerRadius(32),Background=(Brush)FindResource("Crimson"),Child=new TextBlock{Text="?",FontSize=28,Foreground=Brushes.DarkRed,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};identity.Children.Add(circle);}
 var hour=DateTime.Now.Hour;var greeting=hour<12?"Good morning":hour<17?"Good afternoon":"Good evening";
 var first=ProfileValue("name").Split(' ',StringSplitOptions.RemoveEmptyEntries);
 identity.Children.Add(new TextBlock{Text=signed?greeting+", "+(first.Length>0?first[0]:"")+"!":"Welcome to JPGStudios Voice",FontSize=19,FontWeight=FontWeights.SemiBold,Foreground=foreground,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,6)});
 identity.Children.Add(new TextBlock{Text=signed?ProfileValue("email"):"Sign in with your company account.",Foreground=foreground,FontSize=12,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center});
 panel.Children.Add(identity);panel.Children.Add(new Separator{Margin=new Thickness(0,16,0,8)});
 void Item(string title,Action action,bool primary=false){var button=ButtonFor(title,()=>{if(accountPopup!=null)accountPopup.IsOpen=false;action();});button.Background=primary?(Brush)FindResource("Crimson"):surface;button.Foreground=primary?Brushes.DarkRed:foreground;button.Padding=new Thickness(14,11,14,11);panel.Children.Add(button);}
 if(signed){Item("Manage account",()=>{selectedSettings="Account";Show("Settings");});Item("Settings",()=>Navigate("Settings"));Item("Employee portal",()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://portal.jpgstudiosproductionsllc.com"){UseShellExecute=true}));panel.Children.Add(new Separator{Margin=new Thickness(0,8,0,8)});Item("Sign out",()=>SignInOrOut(sender,e),true);}else{Item("Sign in",()=>SignInOrOut(sender,e),true);}
 panel.Children.Add(new TextBlock{Text="JPGStudios Productions LLC",FontSize=11,Foreground=foreground,Opacity=.7,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,14,0,0)});
 var frame=new Border{Background=surface,CornerRadius=new CornerRadius(20),BorderBrush=new SolidColorBrush(Color.FromRgb(180,190,205)),BorderThickness=new Thickness(1),Margin=new Thickness(12),Child=panel,Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=22,ShadowDepth=4,Opacity=.22}};
 accountPopup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=AccountButton,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,HorizontalOffset=Math.Min(0,AccountButton.ActualWidth-340),AllowsTransparency=true,StaysOpen=false,PopupAnimation=motionEnabled?System.Windows.Controls.Primitives.PopupAnimation.Fade:System.Windows.Controls.Primitives.PopupAnimation.None,Child=frame};accountPopup.IsOpen=true;
 }
 private string RememberedEmailPath=>System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JPGStudios","Voice","remembered-email.txt");
 private string ReadRememberedEmail(){try{return System.IO.File.Exists(RememberedEmailPath)?System.IO.File.ReadAllText(RememberedEmailPath).Trim():"";}catch{return "";}}
 private void StoreRememberedEmail(string? value){try{if(string.IsNullOrWhiteSpace(value)){System.IO.File.Delete(RememberedEmailPath);return;}System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RememberedEmailPath)!);System.IO.File.WriteAllText(RememberedEmailPath,value.Trim());}catch{MessageBox.Show("Unable to update remembered email.","JPGStudios Voice");}}
 private static readonly Uri PortalOrigin=new("https://portal.jpgstudiosproductionsllc.com");
 private string SessionPath=>System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JPGStudios","Voice","session.dat");
 private sealed record SavedCookie(string Name,string Value,string Path,string Domain,bool Secure,bool HttpOnly,DateTime Expires);
 private sealed record SavedSession(DateTimeOffset Expires,SavedCookie[] Cookies);
 private void ClearRememberedSession(){try{System.IO.File.Delete(SessionPath);}catch{MessageBox.Show("Unable to remove saved session from this computer.");}}
 private void SaveRememberedSession(System.Net.CookieContainer cookies,DateTimeOffset expires){try{var list=new System.Collections.Generic.List<SavedCookie>();foreach(System.Net.Cookie cookie in cookies.GetAllCookies()){if(cookie.Expired)continue;list.Add(new(cookie.Name,cookie.Value,cookie.Path,cookie.Domain,cookie.Secure,cookie.HttpOnly,cookie.Expires));}if(list.Count==0)return;var data=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new SavedSession(expires,list.ToArray()));System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SessionPath)!);System.IO.File.WriteAllBytes(SessionPath,System.Security.Cryptography.ProtectedData.Protect(data,null,System.Security.Cryptography.DataProtectionScope.CurrentUser));}catch{MessageBox.Show("Signed in, but unable to save your session securely.");}}
 private async System.Threading.Tasks.Task RestoreRememberedSession(){if(accountBusy||HasSession||!System.IO.File.Exists(SessionPath))return;accountBusy=true;System.Net.Http.HttpClient? client=null;try{var data=System.Security.Cryptography.ProtectedData.Unprotect(System.IO.File.ReadAllBytes(SessionPath),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);var saved=System.Text.Json.JsonSerializer.Deserialize<SavedSession>(data);if(saved==null||saved.Expires<=DateTimeOffset.UtcNow){ClearRememberedSession();return;}var cookies=new System.Net.CookieContainer();foreach(var item in saved.Cookies){var cookie=new System.Net.Cookie(item.Name,item.Value,item.Path,item.Domain){Secure=item.Secure,HttpOnly=item.HttpOnly,Expires=item.Expires};if(!cookie.Expired)cookies.Add(cookie);}client=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{CookieContainer=cookies,UseCookies=true,AllowAutoRedirect=false}){BaseAddress=PortalOrigin,Timeout=TimeSpan.FromSeconds(15)};using var me=await client.GetAsync("/api/me");if(!me.IsSuccessStatusCode){ClearRememberedSession();return;}using var profile=System.Text.Json.JsonDocument.Parse(await me.Content.ReadAsStringAsync());if(!profile.RootElement.TryGetProperty("status",out var state)||!string.Equals(state.GetString(),"active",StringComparison.OrdinalIgnoreCase)){ClearRememberedSession();return;}employeeProfile=profile.RootElement.Clone();await LoadEmployeeAvatar(client);portalClient=client; messagingCookies=cookies;client=null;sessionToken="verified-cookie-session";sessionExpiresUtc=saved.Expires;ApplyAccess();UpdateAccountHeader();Show(DefaultVoicePage());await AutoRegisterSip();}catch{ /* Remain signed out when portal validation is unavailable. */ }finally{client?.Dispose();accountBusy=false;}}

 private static string Base64Url(byte[] value) =>
     Convert.ToBase64String(value).TrimEnd('=').Replace('+','-').Replace('/','_');

 private async System.Threading.Tasks.Task BeginEnterpriseSignInAsync(){
     pendingEnterpriseVerifier=Base64Url(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
     pendingEnterpriseState=Base64Url(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
     var challenge=Base64Url(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(pendingEnterpriseVerifier)));
     var query=string.Join("&",new[]{
         "client_id="+Uri.EscapeDataString("jpgstudios-voice"),
         "redirect_uri="+Uri.EscapeDataString("jpgstudios-voice://auth/callback"),
         "response_type=code",
         "state="+Uri.EscapeDataString(pendingEnterpriseState),
         "code_challenge="+Uri.EscapeDataString(challenge),
         "code_challenge_method=S256"
     });
     var destination=new Uri(PortalOrigin,"/enterprise/authorize?"+query);
     enterpriseLoginStatus!.Text="Opening your secure JPGStudios sign-in page…";
     System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(destination.ToString()){UseShellExecute=true});
     enterpriseLoginStatus.Text="Complete sign-in and company MFA in your browser. JPGStudios Voice will open automatically when verification finishes.";
 }

 private static System.Collections.Generic.Dictionary<string,string> ReadCallbackQuery(Uri uri){
     var values=new System.Collections.Generic.Dictionary<string,string>(StringComparer.Ordinal);
     foreach(var part in uri.Query.TrimStart('?').Split('&',StringSplitOptions.RemoveEmptyEntries)){
         var pair=part.Split('=',2);
         var key=Uri.UnescapeDataString(pair[0].Replace("+"," "));
         var value=pair.Length>1?Uri.UnescapeDataString(pair[1].Replace("+"," ")):"";
         values[key]=value;
     }
     return values;
 }

 public async System.Threading.Tasks.Task HandleEnterpriseCallbackAsync(string callback){
     if(!Dispatcher.CheckAccess()){
         await Dispatcher.InvokeAsync(()=>HandleEnterpriseCallbackAsync(callback));
         return;
     }
     if(string.IsNullOrWhiteSpace(pendingEnterpriseState)||string.IsNullOrWhiteSpace(pendingEnterpriseVerifier))return;
     System.Net.Http.HttpClient? client=null;
     try{
         if(!Uri.TryCreate(callback,UriKind.Absolute,out var callbackUri)||
            callbackUri.Scheme!="jpgstudios-voice"||
            callbackUri.Host!="auth"||
            callbackUri.AbsolutePath!="/callback"){
             throw new Exception("The sign-in callback was not recognized.");
         }
         var values=ReadCallbackQuery(callbackUri);
         if(!values.TryGetValue("state",out var returnedState)||
            !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(returnedState),
                System.Text.Encoding.UTF8.GetBytes(pendingEnterpriseState))){
             throw new Exception("The sign-in response could not be verified. Please try again.");
         }
         if(values.TryGetValue("error",out var oauthError)){
             throw new Exception(oauthError=="access_denied"?"Sign-in was cancelled.":"The company portal could not complete sign-in.");
         }
         if(!values.TryGetValue("code",out var code)||string.IsNullOrWhiteSpace(code))
             throw new Exception("The company portal did not return an authorization code.");

         var verifier=pendingEnterpriseVerifier;
         pendingEnterpriseState=null;
         pendingEnterpriseVerifier=null;
         enterpriseLoginStatus!.Text="Verifying your company authorization…";

         var cookies=new System.Net.CookieContainer();
         var handler=new System.Net.Http.HttpClientHandler{
             CookieContainer=cookies,
             UseCookies=true,
             AllowAutoRedirect=false
         };
         client=new System.Net.Http.HttpClient(handler){BaseAddress=PortalOrigin,Timeout=TimeSpan.FromSeconds(30)};
         using var form=new System.Net.Http.FormUrlEncodedContent(new System.Collections.Generic.Dictionary<string,string>{
             ["grant_type"]="authorization_code",
             ["client_id"]="jpgstudios-voice",
             ["redirect_uri"]="jpgstudios-voice://auth/callback",
             ["code"]=code,
             ["code_verifier"]=verifier
         });
         using var tokenResponse=await client.PostAsync("/enterprise/voice/token",form);
         if(!tokenResponse.IsSuccessStatusCode){
             var status=(int)tokenResponse.StatusCode;
             throw new Exception(status==401?"The authorization code expired or was already used. Please sign in again.":"The portal could not establish your Voice session (HTTP "+status+").");
         }
         using var tokenDocument=System.Text.Json.JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
         var tokenRoot=tokenDocument.RootElement;
         if(!tokenRoot.TryGetProperty("authenticated",out var authenticated)||authenticated.ValueKind!=System.Text.Json.JsonValueKind.True)
             throw new Exception("The portal did not confirm the Voice session.");
         if(!tokenRoot.TryGetProperty("expiresAt",out var expiryValue)||!expiryValue.TryGetInt64(out var expiryMilliseconds))
             throw new Exception("The portal returned an invalid session expiration.");
         var expires=DateTimeOffset.FromUnixTimeMilliseconds(expiryMilliseconds);
         var now=DateTimeOffset.UtcNow;
         if(expires<=now||expires>now.AddHours(8).AddMinutes(2))
             throw new Exception("The portal returned an unexpected session lifetime.");
         if(string.IsNullOrWhiteSpace(cookies.GetCookieHeader(new Uri(PortalOrigin,"/api/me"))))
             throw new Exception("The portal did not issue a desktop session cookie.");

         enterpriseLoginStatus.Text="Loading your employee profile…";
         using var me=await client.GetAsync("/api/me");
         me.EnsureSuccessStatusCode();
         using var profile=System.Text.Json.JsonDocument.Parse(await me.Content.ReadAsStringAsync());
         if(!profile.RootElement.TryGetProperty("status",out var accountStatus)||
            !string.Equals(accountStatus.GetString(),"active",StringComparison.OrdinalIgnoreCase))
             throw new Exception("Your company account is not active.");

         employeeProfile=profile.RootElement.Clone();
         await LoadEmployeeAvatar(client);
         portalClient=client;
         messagingCookies=cookies;
         client=null;
         sessionToken="enterprise-voice-session";
         sessionExpiresUtc=expires;
         if(keepEnterpriseSessionOnDevice)SaveRememberedSession(cookies,expires);
         else ClearRememberedSession();
         StoreRememberedEmail(rememberEnterpriseEmail?ProfileValue("email"):null);
         ApplyAccess();
         UpdateAccountHeader();
         CallerLabel.Text="Signed in • Phone starting";
         Show(DefaultVoicePage());
         enterpriseLoginStatus.Text="Company identity verified. Connecting your phone…";
         enterpriseLoginDialog?.Close();
         enterpriseLoginDialog=null;
         enterpriseLoginStatus=null;
         await AutoRegisterSip();
     }catch(Exception ex){
         pendingEnterpriseState=null;
         pendingEnterpriseVerifier=null;
         accountBusy=false;
         if(enterpriseLoginStatus!=null)
             enterpriseLoginStatus.Text=ex.Message+" You can close this window and try again.";
         else
             MessageBox.Show(ex.Message,"JPGStudios Voice sign-in",MessageBoxButton.OK,MessageBoxImage.Warning);
         if(enterpriseLoginDialog==null)enterpriseLoginStatus=null;
     }finally{
         client?.Dispose();
         if(HasSession)accountBusy=false;
     }
 }

 private async void SignInOrOut(object sender,RoutedEventArgs e){
     if(accountBusy)return;
     if(sessionToken!=null){
         StopSip();ClearRememberedSession();var oldClient=portalClient;portalClient=null;messagingCookies=null;trayBaseline=false;ClearImages();messageAttachmentIds.Clear();attachmentThumbnails.Clear();internalNames.Clear();groupCounts.Clear();groupCreators.Clear();smsRendered=Array.Empty<SmsEntry>();smsRenderedNumber="";smsEntries.Clear();smsSelected="";smsSnapshot="";smsThread?.Children.Clear();RecipientBox.Clear();MessageDraft.Clear();MessageHint.Text="";employeeProfile=null;employeeAvatar=null;sessionToken=null;sessionExpiresUtc=DateTimeOffset.MinValue;navigationVersion++;if(loadingOverlay?.Parent is Panel host)host.Children.Remove(loadingOverlay);loadingRotation?.BeginAnimation(RotateTransform.AngleProperty,null);loadingOverlay=null;ApplyAccess();Show("Calls");if(oldClient!=null){try{using var response=await oldClient.PostAsync("/logout",null);if(!response.IsSuccessStatusCode&&(int)response.StatusCode!=302&&(int)response.StatusCode!=303)throw new Exception();}catch{MessageBox.Show("Local session cleared. Server logout could not be confirmed.");}finally{oldClient.Dispose();}}return;
     }

     var dialog=new Window{
         Title="JPGStudios Voice — Company sign-in",
         Owner=this,Width=480,WindowStyle=WindowStyle.None,AllowsTransparency=true,
         ShowInTaskbar=false,SizeToContent=SizeToContent.Height,
         WindowStartupLocation=WindowStartupLocation.CenterOwner,
         ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,
         FontFamily=new FontFamily("Segoe UI"),FontSize=14,Foreground=Brushes.Black
     };
     var panel=new StackPanel{Margin=new Thickness(30,18,30,26)};
     var frame=new DockPanel();
     var top=new Grid{Height=42,Background=Brushes.Transparent};
     var brand=new TextBlock{Text="JPGStudios Voice",Foreground=Brushes.DimGray,FontSize=12,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(18,0,0,0)};
     top.Children.Add(brand);
     var close=new Button{Content="×",FontSize=22,Width=38,Height=34,HorizontalAlignment=HorizontalAlignment.Right,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Brushes.Transparent,Margin=new Thickness(0,0,8,0)};
     close.Click+=(_,_)=>dialog.Close();
     top.Children.Add(close);
     top.MouseLeftButtonDown+=(_,args)=>{if(args.OriginalSource is DependencyObject source&&(source==top||source==brand))dialog.DragMove();};
     DockPanel.SetDock(top,Dock.Top);frame.Children.Add(top);frame.Children.Add(panel);
     dialog.Content=new Border{Background=Brushes.White,CornerRadius=new CornerRadius(22),BorderBrush=new SolidColorBrush(Color.FromRgb(220,226,234)),BorderThickness=new Thickness(1),Margin=new Thickness(16),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=24,ShadowDepth=4,Opacity=.20},Child=frame};
     var mark=new Border{Background=(Brush)FindResource("Crimson"),Width=48,Height=48,CornerRadius=new CornerRadius(14),HorizontalAlignment=HorizontalAlignment.Center,Child=MakeIcon("Calls")};
     panel.Children.Add(mark);
     panel.Children.Add(new TextBlock{Text="Welcome to JPGStudios Voice",FontSize=23,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,16,0,6)});
     panel.Children.Add(new TextBlock{Text="Sign in securely using your JPGStudios company account.",Foreground=Brushes.DimGray,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,20)});
     panel.Children.Add(new TextBlock{Text="Your default browser will open the official JPGStudios Employee Portal. Complete your company sign-in and required authenticator verification there; Voice will reconnect automatically.",Foreground=Brushes.DimGray,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,18)});
     var keep=new CheckBox{Content="Keep me signed in on this device (up to 8 hours)",IsChecked=false,Foreground=Brushes.DimGray,Margin=new Thickness(0,0,0,18)};
     panel.Children.Add(keep);
     var rememberEmail=new CheckBox{Content="Remember my email",IsChecked=!string.IsNullOrWhiteSpace(ReadRememberedEmail()),Foreground=Brushes.DimGray,Margin=new Thickness(0,0,0,12)};
     panel.Children.Add(rememberEmail);
     var status=new TextBlock{Text="Your password is never entered or stored in JPGStudios Voice.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,Margin=new Thickness(0,8,0,10),TextAlignment=TextAlignment.Center};
     panel.Children.Add(status);
     var submit=new Button{Content="Continue to company sign-in",Height=46,Padding=new Thickness(12,8,12,8),Background=new SolidColorBrush(Color.FromRgb(37,99,235)),Foreground=Brushes.White,HorizontalContentAlignment=HorizontalAlignment.Center,IsDefault=true};
     panel.Children.Add(submit);
     var cancel=new Button{Content="Back to Voice",HorizontalContentAlignment=HorizontalAlignment.Center,IsCancel=true,Padding=new Thickness(8)};
     panel.Children.Add(cancel);
     enterpriseLoginDialog=dialog;enterpriseLoginStatus=status;
     dialog.Loaded+=(_,_)=>AnimateIn(panel,260,8);
     dialog.Closed+=(_,_)=>{
         if(ReferenceEquals(enterpriseLoginDialog,dialog)){
             enterpriseLoginDialog=null;enterpriseLoginStatus=null;
             pendingEnterpriseState=null;pendingEnterpriseVerifier=null;
             if(!HasSession)accountBusy=false;
         }
     };
     cancel.Click+=(_,_)=>dialog.Close();
     submit.Click+=async (_,_)=>{
         if(accountBusy)return;
         accountBusy=true;keepEnterpriseSessionOnDevice=keep.IsChecked==true;rememberEnterpriseEmail=rememberEmail.IsChecked==true;
         submit.IsEnabled=false;close.IsEnabled=false;cancel.IsEnabled=false;
         try{await BeginEnterpriseSignInAsync();}
         catch(Exception ex){pendingEnterpriseState=null;pendingEnterpriseVerifier=null;accountBusy=false;status.Text="Unable to open the company sign-in page: "+ex.Message;submit.IsEnabled=true;close.IsEnabled=true;cancel.IsEnabled=true;}
     };
     dialog.ShowDialog();
 }
 private void Backspace(object sender,RoutedEventArgs e){if(!HasSession)return;var raw=DialNumber();if(raw.Length>0)DialInput.Text=raw[..^1];}
}