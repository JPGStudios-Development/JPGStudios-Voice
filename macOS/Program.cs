using Avalonia;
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
 phone.Children.Add(new Button{Content="Call — not yet available",IsEnabled=false});
 var footer=new TextBlock{Text="© 2026 JPGStudios Productions LLC • macOS development preview",Margin=new Thickness(8)};Grid.SetRow(footer,2);root.Children.Add(footer);Content=root;
 }
 void ShowPage(string name){details.Children.Clear();heading.Text=name=="Calls"?"Welcome to JPGStudios Voice":name;details.Children.Add(heading);details.Children.Add(new TextBlock{Text=name=="About"?"Native Avalonia desktop preview.": "This feature is not connected in the macOS preview.",TextWrapping=TextWrapping.Wrap});}
}
