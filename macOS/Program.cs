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
 public VoiceWindow(){
 Title="JPGStudios Voice — macOS Alpha";Width=1200;Height=760;MinWidth=850;MinHeight=560;
 var root=new Grid{RowDefinitions=new RowDefinitions("Auto,*,Auto"),Margin=new Thickness(16)};
 var header=new TextBlock{Text="JPGStudios Voice",FontSize=24,FontWeight=FontWeight.SemiBold,Margin=new Thickness(8,8,8,20)};root.Children.Add(header);
 var columns=new Grid{ColumnDefinitions=new ColumnDefinitions("220,*,300")};Grid.SetRow(columns,1);root.Children.Add(columns);
 var nav=new StackPanel{Spacing=8,Margin=new Thickness(8)};
 foreach(var name in new[]{"Calls","Messages","Voicemail","Contacts","Settings","About"}){var b=new Button{Content=name,HorizontalAlignment=HorizontalAlignment.Stretch};b.Click+=(_,_)=>ShowPage(name);nav.Children.Add(b);}columns.Children.Add(nav);
 Grid.SetColumn(details,1);columns.Children.Add(details);ShowPage("Calls");
 var phone=new StackPanel{Spacing=12,Margin=new Thickness(12)};Grid.SetColumn(phone,2);columns.Children.Add(phone);
 phone.Children.Add(status);phone.Children.Add(dial);
 var keypad=new Grid{ColumnDefinitions=new ColumnDefinitions("*,*,*"),RowDefinitions=new RowDefinitions("Auto,Auto,Auto,Auto")};
 for(int i=0;i<12;i++){char digit="123456789*0#"[i];var b=new Button{Content=digit.ToString(),FontSize=24,HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Center,Margin=new Thickness(4),Padding=new Thickness(12)};b.Click+=(_,_)=>dial.Text=(dial.Text??"")+digit;Grid.SetRow(b,i/3);Grid.SetColumn(b,i%3);keypad.Children.Add(b);}phone.Children.Add(keypad);
 var erase=new Button{Content="Backspace"};erase.Click+=(_,_)=>{var value=dial.Text??"";if(value.Length>0)dial.Text=value[..^1];};phone.Children.Add(erase);
 phone.Children.Add(callButton);phone.Children.Add(endButton);
 callButton.Click+=async (_,_)=>await Call();
 endButton.Click+=(_,_)=>{agent?.Hangup();agent?.Cancel();};
 Closed+=(_,_)=>Disconnect();
 var footer=new TextBlock{Text="© 2026 JPGStudios Productions LLC • macOS development preview",Margin=new Thickness(8)};Grid.SetRow(footer,2);root.Children.Add(footer);Content=root;
 }
 void ShowPage(string name){details.Children.Clear();heading.Text=name=="Calls"?"Welcome to JPGStudios Voice":name;details.Children.Add(heading);if(name=="Settings"){details.Children.Add(new TextBlock{Text="FreePBX test connection (UDP)"});details.Children.Add(hostBox);details.Children.Add(userBox);details.Children.Add(secretBox);var connect=new Button{Content="Register extension"};connect.Click+=async (_,_)=>await Connect();details.Children.Add(connect);var disconnect=new Button{Content="Disconnect"};disconnect.Click+=(_,_)=>Disconnect();details.Children.Add(disconnect);return;}details.Children.Add(new TextBlock{Text=name=="About"?"Native Avalonia desktop preview.": "This feature is not connected in the macOS preview.",TextWrapping=TextWrapping.Wrap});}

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
 reg.RegistrationSuccessful+=(u,r)=>Dispatcher.UIThread.Post(()=>{if(registration!=reg)return;online=true;status.Text="Extension "+user+" • Online";callButton.IsEnabled=true;});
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
