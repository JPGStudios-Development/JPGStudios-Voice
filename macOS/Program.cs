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
 if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)desktop.MainWindow=new PortedWindow();
 base.OnFrameworkInitializationCompleted();
 }
}
public sealed partial class PortedWindow:Window {
 SIPTransport? transport;
 SIPRegistrationUserAgent? registration;
 SIPUserAgent? agent;
 bool online;
 string server="",user="",secret="";
 readonly TextBox hostBox=new(){Text="192.168.1.67:26026"};
 readonly TextBox userBox=new(){Watermark="Extension / authentication username"};
 readonly TextBox secretBox=new(){Watermark="SIP password",PasswordChar='●'};
 TextBox dial=>this.FindControl<TextBox>("DialInput")!;
 Button callButton=>this.FindControl<Button>("VoiceCallButton")!;
 TextBlock status=>this.FindControl<TextBlock>("SipStatusLabel")!;
 TextBlock caller=>this.FindControl<TextBlock>("CallerLabel")!;
 readonly Button endButton=new(){Content="End call",IsEnabled=false};
 StackPanel Body=>this.FindControl<StackPanel>("BodyPanel")!;
 StackPanel Activity=>this.FindControl<StackPanel>("ActivityList")!;
 public PortedWindow(){
 Avalonia.Markup.Xaml.AvaloniaXamlLoader.Load(this);
 var nav=this.FindControl<StackPanel>("Navigation")!;
 foreach(var p in new[]{("Calls","☎"),("Messages","✉"),("Voicemail","◎"),("Contacts","♙"),("Settings","⚙"),("About","ⓘ")}){var b=new Button{Content=p.Item2,FontSize=20,HorizontalAlignment=HorizontalAlignment.Stretch};ToolTip.SetTip(b,p.Item1);b.Click+=(_,_)=>Show(p.Item1);nav.Children.Add(b);}
 var keypad=this.FindControl<Avalonia.Controls.Primitives.UniformGrid>("Keypad")!;
 foreach(char digit in "123456789*0#"){var label=new StackPanel();label.Children.Add(new TextBlock{Text=digit.ToString(),FontSize=30,TextAlignment=TextAlignment.Center});label.Children.Add(new TextBlock{Text=digit switch{'2'=>"ABC",'3'=>"DEF",'4'=>"GHI",'5'=>"JKL",'6'=>"MNO",'7'=>"PQRS",'8'=>"TUV",'9'=>"WXYZ",_=>" "},FontSize=10,TextAlignment=TextAlignment.Center});var b=new Button{Content=label,HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Center,Margin=new Thickness(6),Background=new SolidColorBrush(Color.Parse("#F7F9FC"))};b.Click+=(_,_)=>dial.Text=(dial.Text??"")+digit;keypad.Children.Add(b);}
 var panel=this.FindControl<StackPanel>("KeypadPanel")!;foreach(var c in panel.Children)if(c is Button b)b.Click+=(_,_)=>{var t=dial.Text??"";if(t.Length>0)dial.Text=t[..^1];};
 var toggle=this.FindControl<Button>("KeypadToggle")!;toggle.Click+=(_,_)=>{panel.IsVisible=!panel.IsVisible;toggle.Content=panel.IsVisible?"⌄  Hide keypad":"⌃  Show keypad";};
 this.FindControl<Button>("AccountButton")!.Click+=(_,_)=>Show("Account");
 callButton.Click+=async (_,_)=>await Call();endButton.Click+=(_,_)=>{agent?.Hangup();agent?.Cancel();};Closed+=(_,_)=>Disconnect();Show("Calls");
 }
 void Show(string page){
 Body.Children.Clear();Activity.Children.Clear();this.FindControl<TextBlock>("ListTitle")!.Text=page;
 this.FindControl<Grid>("MessageWorkspace")!.IsVisible=page=="Messages";Body.IsVisible=page!="Messages";
 this.FindControl<Button>("NewMessageButton")!.IsVisible=page=="Messages";
 if(page=="Settings"){foreach(var name in new[]{"Account","Calling & Messaging","Audio","Appearance","About"}){var b=new Button{Content=name};b.Click+=(_,_)=>Show(name);Activity.Children.Add(b);}page="Calling & Messaging";}
 Body.Children.Add(new TextBlock{Text=page=="Calls"?"Welcome to JPGStudios Voice":page,FontSize=20,HorizontalAlignment=HorizontalAlignment.Center});
 if(page=="Calling & Messaging"){Body.Children.Add(hostBox);Body.Children.Add(userBox);Body.Children.Add(secretBox);var b=new Button{Content="Register extension"};b.Click+=async (_,_)=>await Connect();Body.Children.Add(b);Body.Children.Add(endButton);}
 else Body.Children.Add(new TextBlock{Text=page=="Calls"?"No recent calls":"Feature migration pending",HorizontalAlignment=HorizontalAlignment.Center});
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
