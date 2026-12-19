using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using Screen=System.Windows.Forms.Screen;
partial class Sideglass {
 Window win; Session session; Screen[] screens; List<IPAddress> ips=new List<IPAddress>();
 ComboBox displays,networks,quality,input;DispatcherTimer timer;string layout;
 T Get<T>(string id) where T:class{return (T)win.FindName(id);}
 TextBlock T(string id){return Get<TextBlock>(id);}
 Button B(string id){return Get<Button>(id);}
 Brush ColorOf(string c){return (Brush)new BrushConverter().ConvertFromString(c);}
 void On(string id,Action action){B(id).Click+=delegate{try{action();}catch(Exception ex){MessageBox.Show(win,ex.Message,"Sideglass");}};}
 void Run(string[] args){
 bool preview=args.Contains("--preview");
 try{
 using(var f=typeof(Sideglass).Assembly.GetManifestResourceStream("window"))win=(Window)XamlReader.Load(f);
 displays=Get<ComboBox>("Displays");networks=Get<ComboBox>("Networks");quality=Get<ComboBox>("Quality");input=Get<ComboBox>("Input");
 quality.SelectionChanged+=delegate{Describe();};displays.SelectionChanged+=delegate{Describe();};networks.SelectionChanged+=delegate{Describe();};
 On("Refresh",Reload);On("Start",Toggle);On("Settings",delegate{Process.Start("ms-settings:display");});
 On("Extend",delegate{if(screens.Length>1){Wide(screens[displays.SelectedIndex]);return;}Process.Start(Path.Combine(Environment.SystemDirectory,"DisplaySwitch.exe"),"/extend");T("Hint").Text="Choose Extend in Windows. If no extra screen appears, open Setup guide.";});
 On("Address",delegate{Clipboard.SetText(session.url);T("Sub").Text="Address copied";});
 On("Help",Guide);
 Reload();timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(750)};timer.Tick+=delegate{Tick();};
 win.Closed+=delegate{timer.Stop();if(session!=null)session.Stop();};
 if(preview){Capture("idle.png");Pair("http://192.168.100.59:8765/","12345678");Capture("live.png");return;}
 timer.Start();win.ShowDialog();
 }catch(Exception ex){if(preview)File.WriteAllText("ui-error.txt",ex.ToString());else MessageBox.Show(ex.Message,"Sideglass");}
 }
 void Capture(string path){var root=Get<Grid>("Root");root.Measure(new Size(886,646));root.Arrange(new Rect(0,0,886,646));root.UpdateLayout();
 var bitmap=new RenderTargetBitmap(886,646,96,96,PixelFormats.Pbgra32);bitmap.Render(root);
 var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));using(var f=File.Create(path))enc.Save(f);}
 string Layout(){return string.Join(";",Screen.AllScreens.Select(s=>s.DeviceName+s.Primary+s.Bounds.ToString()));}
 void Reload(){
 screens=Screen.AllScreens;layout=Layout();displays.Items.Clear();
 foreach(var s in screens)displays.Items.Add((s.Primary?"Mirror laptop":"Extend desktop")+"    ·    Display "+s.DeviceName.Substring(11)+"    ·    "+s.Bounds.Width+" × "+s.Bounds.Height);
 displays.SelectedIndex=Math.Max(0,Array.FindIndex(screens,s=>!s.Primary));
 networks.Items.Clear();ips.Clear();int best=-1,score=0;
 foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces()){
 if(adapter.OperationalStatus!=OperationalStatus.Up)continue;
 foreach(var a in adapter.GetIPProperties().UnicastAddresses){var ip=a.Address;if(ip.AddressFamily!=AddressFamily.InterNetwork)continue;
 var b=ip.GetAddressBytes();if(!(b[0]==10||b[0]==127||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31||b[0]==169&&b[1]==254))continue;
 string desc=adapter.Description.ToLowerInvariant();bool usb=desc.Contains("rndis")||desc.Contains("usb")||desc.Contains("remote ndis");
 int rank=usb?5:adapter.NetworkInterfaceType==NetworkInterfaceType.Wireless80211?4:IPAddress.IsLoopback(ip)?1:desc.Contains("virtual")?2:3;
 if(rank>score){best=ips.Count;score=rank;}ips.Add(ip);networks.Items.Add((IPAddress.IsLoopback(ip)?"Local only (ADB)":(usb?"USB   ":"")+adapter.Name)+"   ·   "+ip);}}
 networks.SelectedIndex=best;Describe();}
 void Describe(){if(displays.SelectedIndex<0)return;
 bool primary=screens[displays.SelectedIndex].Primary;
 var selected=screens[displays.SelectedIndex];bool narrow=!primary&&selected.Bounds.Width*10<selected.Bounds.Height*16;
 B("Extend").Content=narrow?"Widescreen":"Enable Extend";
 B("Extend").Visibility=screens.Length==1||narrow?Visibility.Visible:Visibility.Collapsed;
 T("Hint").Text=narrow?"Try a wider resolution to reduce black bars on your phone.":screens.Length==1?"Only your laptop is active. Enable Extend for a separate desktop.":primary?"Your device will show the same content as your laptop.":"Separate desktop ready. Move a window here with Win + Shift + Arrow.";
 T("Note").Text=networks.SelectedIndex<0?"Connect to Wi-Fi or USB tethering and refresh.":IPAddress.IsLoopback(ips[networks.SelectedIndex])?"Advanced USB mode requires ADB reverse. Use Wi-Fi or USB tethering for normal camera pairing.":quality.SelectedIndex==3?"Native PNG at "+selected.Bounds.Width+" × "+selected.Bounds.Height+". Best for reading over USB. Tap Zoom on your device for larger text.":"Choose Touch & drag to control your laptop from your phone or tablet.";
 B("Start").IsEnabled=networks.SelectedIndex>=0;}
 void Pair(string url,string pin){
 Get<StackPanel>("Options").IsEnabled=B("Refresh").IsEnabled=false;
 Get<StackPanel>("Idle").Visibility=Visibility.Collapsed;Get<StackPanel>("Live").Visibility=Visibility.Visible;
 Get<Image>("QrImage").Source=BitmapSource.Create(222,222,96,96,PixelFormats.Gray8,null,Qr.Pixels(url+"#"+pin),222);
 B("Address").Content=url;T("Code").Text=pin.Substring(0,4)+" "+pin.Substring(4);
 B("Start").Content="Stop sharing";B("Start").Background=ColorOf("#AB4040");
 T("Heading").Text="Scan to connect";T("Sub").Text="Open the link from your camera.";T("Status").Text="Waiting for device";Get<System.Windows.Shapes.Ellipse>("Dot").Fill=ColorOf("#DA9429");
 T("Note").Text="Keep this code private. Stop sharing to disconnect all viewers and reset the code.";}
 void Toggle(){
 if(session==null){if(layout!=Layout()){Reload();return;}
 session=new Session(ips[networks.SelectedIndex],screens[displays.SelectedIndex].Bounds,input.SelectedIndex==1,quality.SelectedIndex);
 Pair(session.url,session.pin);return;}
 session.Stop();session=null;
 Get<StackPanel>("Options").IsEnabled=B("Refresh").IsEnabled=true;
 Get<StackPanel>("Idle").Visibility=Visibility.Visible;Get<StackPanel>("Live").Visibility=Visibility.Collapsed;
 Get<Image>("QrImage").Source=null;T("Code").Text="";B("Address").Content="";
 B("Start").Content="Start sharing";B("Start").Background=ColorOf("#08786C");T("Status").Text="Offline";Get<System.Windows.Shapes.Ellipse>("Dot").Fill=ColorOf("#8B9A9D");Describe();}
 void Tick(){
 if(layout!=Layout()){if(session!=null)Toggle();Reload();return;}
 if(session==null)return;session.Check();
 bool streaming=DateTime.UtcNow.Ticks-System.Threading.Interlocked.Read(ref session.lastFrame)<TimeSpan.TicksPerSecond*3;
 T("Status").Text=streaming?"Streaming":"Waiting for device";T("Heading").Text=streaming?"Screen connected":"Scan to connect";
 Get<System.Windows.Shapes.Ellipse>("Dot").Fill=ColorOf(streaming?"#079576":"#DA9429");}
 void Guide(){
 var pane=new StackPanel{Margin=new Thickness(26)};
 var dialog=new Window{Owner=win,Title="Sideglass   /   Setup guide",Width=495,Height=Math.Min(565,SystemParameters.WorkArea.Height-32),WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=ColorOf("#F1F5F5"),Foreground=ColorOf("#10333B"),Content=new ScrollViewer{Content=pane,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
 string[] steps={"1   Create a second desktop","Open Virtual Driver Control. On Dashboard, check that the driver is online and set the virtual display count to 1. Press Win + P and choose Extend. Windows display settings should now show two numbered screens. Keep the laptop as your main display.",
 "2   Pick the screen","In Sideglass, select Extend desktop for separate windows. Choose Mirror laptop to show the same screen on both devices. If only one screen appears, check the driver and click Refresh.",
 "3   Choose a connection","Use the same Wi-Fi on both devices. For USB, plug in a data cable, enable USB tethering on Android, click Refresh and choose the new USB or Ethernet connection.",
 "4   Pair and use","Select Touch & drag if you want control. Start sharing, then scan the QR code or type the address and eight digits. Move windows with Win + Shift + Left or Right. Tap to click, hold to right-click, drag with one finger and scroll with two. Tap Full screen, then tap Fit to cycle through Fill and Stretch. Tap Zoom for larger text. While zoomed, slide two fingers to move around the desktop."};
 for(int i=0;i<steps.Length;i++)pane.Children.Add(new TextBlock{Text=steps[i],TextWrapping=TextWrapping.Wrap,FontSize=i%2==0?18:14,FontWeight=i%2==0?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,0,0,i%2==0?6:17)});
 dialog.ShowDialog();}
}
