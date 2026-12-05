using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace JPGStudios.Voice;
public partial class MainWindow : Window {
 private string number="", draft="";
 private readonly string[] pages=["Overview","Phone","Messages","Voicemail","Contacts","Call History","Settings","About"];
 public MainWindow(){InitializeComponent();foreach(var page in pages) Navigation.Children.Add(ButtonFor(page,()=>Show(page)));Show("Overview");}
 private Button ButtonFor(string label,Action action){var b=new Button{Content=label};b.Click+=(_,_)=>action();return b;}
 private void Text(string value,int size=16){BodyPanel.Children.Add(new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16)});}
 private TextBox Field(string value){return new TextBox{Text=value,Background=new SolidColorBrush(Color.FromRgb(30,45,65)),Foreground=Brushes.White,Padding=new Thickness(12),Margin=new Thickness(0,8,0,8)};}
 private void Show(string page){PageTitle.Text=page;BodyPanel.Children.Clear();switch(page){
 case "Overview":Text("Welcome to JPGStudios Voice",26);Text("Your company communications workspace.");Text("Connect your company account in a future release.");foreach(var p in new[]{"Phone","Messages","Voicemail","Contacts"})BodyPanel.Children.Add(ButtonFor(p,()=>Show(p)));break;
 case "Phone":Text("Dial a number",22);var input=Field(number);input.FontSize=24;input.TextChanged+=(_,_)=>number=input.Text;BodyPanel.Children.Add(input);var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,MaxWidth=400,HorizontalAlignment=HorizontalAlignment.Left};foreach(var digit in "123456789*0#")grid.Children.Add(ButtonFor(digit.ToString(),()=>input.Text+=digit));BodyPanel.Children.Add(grid);BodyPanel.Children.Add(ButtonFor("Backspace",()=>{if(input.Text.Length>0)input.Text=input.Text[..^1];}));BodyPanel.Children.Add(new Button{Content="Call — not connected",IsEnabled=false});break;
 case "Messages":Text("SMS service is not connected.");var message=Field(draft);message.AcceptsReturn=true;message.MinHeight=120;message.TextWrapping=TextWrapping.Wrap;message.TextChanged+=(_,_)=>draft=message.Text;BodyPanel.Children.Add(message);BodyPanel.Children.Add(new Button{Content="Send",IsEnabled=false});break;
 case "Settings":Text("Connection settings",22);Text("FreePBX, SMS and company authentication are not configured.");break;
 case "About":Text("JPGStudios Voice",26);Text("Version 0.1.0 Alpha");Text("Developed by JPGStudios Productions LLC.");Text("Native Windows application — C# / WPF / .NET 10");break;
 default:Text("No synchronized data available. Account connection required.");break;}}
}