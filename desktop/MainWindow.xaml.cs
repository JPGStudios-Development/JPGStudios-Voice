using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace JPGStudios.Voice;
public partial class MainWindow : Window
{
    private string number = "", draft = "";
    private readonly string[] pages = ["Overview","Phone","Messages","Voicemail","Contacts","Call History","Settings","About"];
    public MainWindow(){ InitializeComponent(); foreach(var page in pages){var button=MakeButton(page,()=>ShowPage(page)); button.HorizontalContentAlignment=HorizontalAlignment.Left; Navigation.Children.Add(button);} ShowPage("Overview"); }
    private Button MakeButton(string label, Action action){var b=new Button{Content=label};b.Click+=(_,_)=>action();return b;}
    private void AddText(string value,int size=15){ContentArea.Children.Add(new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16)});}
    private void ShowPage(string page){
        PageTitle.Text=page; ContentArea.Children.Clear();
        foreach(Button b in Navigation.Children) b.Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString((string)b.Content==page?"#315789":"#263B56"));
        switch(page){
            case "Overview":
                AddText("Welcome to JPGStudios Voice",26);AddText("Your business communications, in one place.");AddText("This native desktop alpha is not connected to a phone account.");
                foreach(var p in new[]{"Phone","Messages","Voicemail","Contacts"}) ContentArea.Children.Add(MakeButton(p,()=>ShowPage(p)));break;
            case "Phone":
                AddText("Dial a number",22);
                var input=new TextBox{Text=number,FontSize=24,MaxWidth=360,HorizontalAlignment=HorizontalAlignment.Left,MinWidth=280};
                input.TextChanged+=(_,_)=>number=input.Text; ContentArea.Children.Add(input);
                var keys=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,MaxWidth=360,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,12,0,12)};
                foreach(char digit in "123456789*0#") keys.Children.Add(MakeButton(digit.ToString(),()=>input.Text+=digit));ContentArea.Children.Add(keys);
                ContentArea.Children.Add(MakeButton("Backspace",()=>{if(input.Text.Length>0)input.Text=input.Text[..^1];}));
                ContentArea.Children.Add(new Button{Content="Call — not connected",IsEnabled=false});break;
            case "Messages":
                AddText("No conversations available. SMS service is not connected.");
                var message=new TextBox{Text=draft,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=140};message.TextChanged+=(_,_)=>draft=message.Text;ContentArea.Children.Add(message);ContentArea.Children.Add(new Button{Content="Send message",IsEnabled=false});break;
            case "Settings":AddText("Connection settings",22);AddText("Company authentication, secure SIP provisioning and SMS integration are not configured yet.");break;
            case "About":AddText("JPGStudios Voice",26);AddText("Version 0.1.0 Alpha");AddText("Developed by JPGStudios Productions LLC.");AddText("Native Windows desktop application • C# / WPF / .NET 10");break;
            default:AddText("No synchronized data available. Connect a company account in a future build.");break;
        }
    }
}