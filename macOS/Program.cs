using Avalonia;
using Avalonia.Threading;
using SIPSorcery.SIP;
using SIPSorcery.SIP.App;
using SIPSorcery.Media;
using SIPSorceryMedia.Abstractions;
using System.Net;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
namespace JPGStudios.Voice.Mac;
internal static class Program {
 [STAThread] public static void Main(string[] args)=>AppBuilder.Configure<VoiceApp>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
}
public sealed class VoiceApp:Application {
 public override void Initialize()=>Styles.Add(new FluentTheme());
 public override void OnFrameworkInitializationCompleted(){
 if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)desktop.MainWindow=new VoiceWindow();
 base.OnFrameworkInitializationCompleted();
 }
}
public sealed class VoiceWindow:Window {
 SIPTransport? transport;
 SIPRegistrationUserAgent? registration;
 SIPUserAgent? agent;
 bool online;
 string server="", user="", secret="";
 readonly TextBox hostBox=new(){Text="192.168.1.67:26026"};
 readonly TextBox userBox=new(){Watermark="Extension / authentication username"};
 readonly TextBox secretBox=new(){Watermark="SIP password",PasswordChar='●'};
 readonly Button callButton=new(){Content="Call (signaling test)",IsEnabled=false};
 readonly Button endButton=new(){Content="End call",IsEnabled=false};
 readonly TextBox dial=new(){Watermark="Enter a name or number"};
 readonly TextBlock heading=new(){Text="Welcome to JPGStudios Voice",FontSize=24};
 readonly TextBlock status=new(){Text="Phone offline — macOS development preview"};
 readonly StackPanel details=new(){Spacing=12,Margin=new Thickness(24)};
 readonly StackPanel activity=new(){Spacing=8};
 readonly TextBlock listTitle=new(){FontWeight=FontWeight.SemiBold,FontSize=14};
 readonly TextBlock caller=new(){Text="No account connected"};
 static SolidColorBrush ColorOf(string hex)=>new(Color.Parse(hex));
 static Border Panel(Control child)=>new(){Background=Brushes.White,CornerRadius=new CornerRadius(16),Padding=new Thickness(12),Child=child};
 static Button Btn(string label)=>new(){Content=label,Background=Brushes.White,Foreground=ColorOf("#202124"),CornerRadius=new CornerRadius(16),HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Center,Padding=new Thickness(8)};
 public VoiceWindow(){
 Title="JPGStudios Voice — JPGStudios Productions LLC";Width=1440;Height=800;MinWidth=1000;MinHeight=650;Background=ColorOf("#EEF2F7");Foreground=ColorOf("#202124");FontSize=14;
 var root=new Grid{RowDefinitions=new RowDefinitions("Auto,*,22"),Margin=new Thickness(8)};
 var header=new Grid{ColumnDefinitions=new ColumnDefinitions("205,*,Auto"),Margin=new Thickness(8,4,8,10),MinHeight=64};root.Children.Add(header);
 header.Children.Add(new TextBlock{Text="JPGStudios Voice",FontSize=20,FontWeight=FontWeight.SemiBold,VerticalAlignment=VerticalAlignment.Center});
 var search=new TextBox{Watermark="Search calls, messages and contacts",Background=Brushes.White,CornerRadius=new CornerRadius(24),MaxWidth=680,Height=42,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(search,1);header.Children.Add(search);
 var account=new StackPanel{Orientation=Orientation.Horizontal,Spacing=14,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(16,0,0,0)};Grid.SetColumn(account,2);header.Children.Add(account);status.Text="● Offline";status.VerticalAlignment=VerticalAlignment.Center;account.Children.Add(status);var accountButton=Btn("Hi, sign in  ▾");accountButton.MinHeight=58;accountButton.Click+=(_,_)=>ShowPage("Account");account.Children.Add(accountButton);
 var columns=new Grid{ColumnDefinitions=new ColumnDefinitions("54,1.05*,2.05*,0.79*")};Grid.SetRow(columns,1);root.Children.Add(columns);
 var nav=new StackPanel{Spacing=8,Margin=new Thickness(0,0,6,0)};
 foreach(var p in new[]{("Calls","☎"),("Messages","✉"),("Voicemail","◎"),("Contacts","♙"),("Settings","⚙"),("About","ⓘ")}){var b=Btn(p.Item2);b.FontSize=20;ToolTip.SetTip(b,p.Item1);b.Click+=(_,_)=>ShowPage(p.Item1);nav.Children.Add(b);}columns.Children.Add(nav);
 var list=new DockPanel();DockPanel.SetDock(listTitle,Dock.Top);listTitle.Margin=new Thickness(0,4,0,14);list.Children.Add(listTitle);list.Children.Add(new ScrollViewer{Content=activity});var left=Panel(list);left.Margin=new Thickness(0,0,12,0);Grid.SetColumn(left,1);columns.Children.Add(left);
 details.VerticalAlignment=VerticalAlignment.Center;var center=Panel(new ScrollViewer{Content=details});center.Margin=new Thickness(0,0,12,0);Grid.SetColumn(center,2);columns.Children.Add(center);
 var phone=new Grid{RowDefinitions=new RowDefinitions("Auto,*,Auto,Auto")};var right=Panel(phone);right.MinWidth=260;Grid.SetColumn(right,3);columns.Children.Add(right);
 var top=new StackPanel{Spacing=8};phone.Children.Add(top);top.Children.Add(new TextBlock{Text="Call as",FontSize=13});top.Children.Add(caller);top.Children.Add(new Separator());
 var dialRow=new Grid{ColumnDefinitions=new ColumnDefinitions("*,84")};top.Children.Add(dialRow);dialRow.Children.Add(dial);callButton.Content="Call";callButton.HorizontalAlignment=HorizontalAlignment.Stretch;Grid.SetColumn(callButton,1);dialRow.Children.Add(callButton);top.Children.Add(new Separator());top.Children.Add(endButton);
 var suggestions=new StackPanel{Spacing=12,Margin=new Thickness(0,12)};suggestions.Children.Add(new TextBlock{Text="SUGGESTIONS",FontSize=11,Foreground=ColorOf("#59636F")});suggestions.Children.Add(new TextBlock{Text="Company contacts will appear here.",TextWrapping=TextWrapping.Wrap,Foreground=ColorOf("#59636F")});Grid.SetRow(suggestions,1);phone.Children.Add(suggestions);
 var keypadPanel=new StackPanel();Grid.SetRow(keypadPanel,2);phone.Children.Add(keypadPanel);keypadPanel.Children.Add(new Separator());
 var keypad=new Grid{ColumnDefinitions=new ColumnDefinitions("*,*,*"),RowDefinitions=new RowDefinitions("Auto,Auto,Auto,Auto")};keypadPanel.Children.Add(keypad);
 string[] letters={"","ABC","DEF","GHI","JKL","MNO","PQRS","TUV","WXYZ","","",""};
 for(int i=0;i<12;i++){char digit="123456789*0#"[i];var b=Btn("");b.Background=ColorOf("#F7F9FC");b.Margin=new Thickness(6);var label=new StackPanel();label.Children.Add(new TextBlock{Text=digit.ToString(),FontSize=30,TextAlignment=TextAlignment.Center});label.Children.Add(new TextBlock{Text=letters[i],FontSize=10,TextAlignment=TextAlignment.Center});b.Content=label;b.Click+=(_,_)=>dial.Text=(dial.Text??"")+digit;Grid.SetRow(b,i/3);Grid.SetColumn(b,i%3);keypad.Children.Add(b);}
 var erase=Btn("⌫");erase.Click+=(_,_)=>{var value=dial.Text??"";if(value.Length>0)dial.Text=value[..^1];};keypadPanel.Children.Add(erase);
 var toggle=Btn("⌄  Hide keypad");toggle.Foreground=ColorOf("#982344");Grid.SetRow(toggle,3);phone.Children.Add(toggle);toggle.Click+=(_,_)=>{keypadPanel.IsVisible=!keypadPanel.IsVisible;toggle.Content=keypadPanel.IsVisible?"⌄  Hide keypad":"⌃  Show keypad";};
 callButton.Click+=async (_,_)=>await Call();endButton.Click+=(_,_)=>{agent?.Hangup();agent?.Cancel();};Closed+=(_,_)=>Disconnect();
 var footer=new DockPanel{Margin=new Thickness(8,6,8,0)};var version=new TextBlock{Text="v0.1.0 Alpha",Foreground=ColorOf("#A52A49"),FontSize=12};DockPanel.SetDock(version,Dock.Right);footer.Children.Add(version);footer.Children.Add(new TextBlock{Text="© 2026 JPGStudios Productions LLC",FontSize=12,Foreground=ColorOf("#59636F")});Grid.SetRow(footer,2);root.Children.Add(footer);Content=root;ShowPage("Calls");
 }
 void ShowPage(string name){
 listTitle.Text=name;activity.Children.Clear();details.Children.Clear();heading.Text=name=="Calls"?"Welcome to JPGStudios Voice":name;heading.HorizontalAlignment=HorizontalAlignment.Center;details.Children.Add(heading);
 if(name=="Settings"){foreach(var section in new[]{"Account","Calling & Messaging","Audio","Appearance","About"}){var b=Btn(section);activity.Children.Add(b);b.Click+=(_,_)=>{if(section=="Calling & Messaging")ShowPage("Settings");else ShowPage(section);};}details.Children.Add(new TextBlock{Text="Calling & Messaging — FreePBX development connection"});details.Children.Add(hostBox);details.Children.Add(userBox);details.Children.Add(secretBox);var connect=Btn("Register extension");connect.Click+=async (_,_)=>await Connect();details.Children.Add(connect);var disconnect=Btn("Disconnect");disconnect.Click+=(_,_)=>Disconnect();details.Children.Add(disconnect);return;}
 if(name=="Calls")activity.Children.Add(new TextBlock{Text="No recent calls",Foreground=ColorOf("#59636F")});
 details.Children.Add(new TextBlock{Text=name=="Calls"?"Select a call or enter a number to get started.":name=="About"?"JPGStudios Voice • v0.1.0 Alpha":"This feature is not yet ported.",TextWrapping=TextWrapping.Wrap,HorizontalAlignment=HorizontalAlignment.Center});
 }
 void Disconnect(){
 online=false;callButton.IsEnabled=false;endButton.IsEnabled=false;
 try{agent?.Hangup();registration?.Stop();transport?.Shutdown();}catch{}
 agent=null;registration=null;transport=null;secret="";status.Text="Phone offline";
 }
 async Task Connect(){
 Disconnect();
 try{
 server=hostBox.Text?.Trim()??"";user=userBox.Text?.Trim()??"";secret=secretBox.Text??"";
 var uri=new Uri("udp://"+server);if(uri.Port<=0||user.Length==0||secret.Length==0)throw new Exception("Enter server:port, extension and password.");
 var ip=(await Dns.GetHostAddressesAsync(uri.Host)).First(x=>x.AddressFamily==AddressFamily.InterNetwork);
 using var probe=new UdpClient();probe.Connect(ip,uri.Port);var local=((IPEndPoint)probe.Client.LocalEndPoint!).Address;
 var t=new SIPTransport();transport=t;t.AddSIPChannel(new SIPUDPChannel(new IPEndPoint(local,0)));
 t.SIPTransportRequestReceived+=async (_,_,request)=>{if(request.Method==SIPMethodsEnum.OPTIONS)await t.SendResponseAsync(SIPResponse.GetResponse(request,SIPResponseStatusCodesEnum.Ok,null));};
 var reg=new SIPRegistrationUserAgent(t,user,secret,server,120);registration=reg;
 reg.RegistrationSuccessful+=(u,r)=>Dispatcher.UIThread.Post(()=>{if(registration!=reg)return;online=true;status.Text="● Online";caller.Text=user;callButton.IsEnabled=true;});
 reg.RegistrationFailed+=(u,r,e)=>Dispatcher.UIThread.Post(()=>{if(registration!=reg)return;online=false;callButton.IsEnabled=false;status.Text="Registration failed: "+e;});
 status.Text="Registering…";reg.Start();
 }catch(Exception e){Disconnect();status.Text=e.Message;}
 }
 async Task Call(){
 if(!online||transport==null||agent!=null)return;
 var number=new string((dial.Text??"").Where(char.IsDigit).ToArray());if(number.Length==0)return;
 var a=new SIPUserAgent(transport,null);agent=a;callButton.IsEnabled=false;endButton.IsEnabled=true;
 a.OnCallHungup+=_=>Dispatcher.UIThread.Post(()=>Finish(a));
 try{
 var audio=new AudioExtrasSource(new AudioEncoder());
 var media=new VoIPMediaSession(new MediaEndPoints{AudioSource=audio});
 status.Text="Calling "+number+" (no microphone)";
 if(await a.Call("sip:"+number+"@"+server,user,secret,media)){if(agent==a)status.Text="Connected — signaling test only";}else Finish(a);
 }catch(Exception e){Finish(a);status.Text="Call failed: "+e.Message;}
 }
 void Finish(SIPUserAgent a){if(agent!=a)return;agent=null;endButton.IsEnabled=false;callButton.IsEnabled=online;status.Text=online?"Extension "+user+" • Online":"Phone offline";}
}
