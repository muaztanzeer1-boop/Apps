using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using System.Diagnostics;
partial class Sideglass {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettingsW(string name,int index,[In,Out]byte[] mode);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int ChangeDisplaySettingsExW(string name,byte[] mode,IntPtr wnd,int flags,IntPtr param);
 static byte[] Mode(string name,int i){byte[] m=new byte[220];m[68]=220;return EnumDisplaySettingsW(name,i,m)?m:null;}
 static byte[] Choose(string name){
 byte[] best=null;double score=double.MaxValue;
 for(int i=0;i<2000;i++){byte[] m=Mode(name,i);if(m==null)break;
 int w=BitConverter.ToInt32(m,172),h=BitConverter.ToInt32(m,176);
 if(w<1024||w>1920||h<540||w<1.7*h||BitConverter.ToInt32(m,168)!=32)continue;
 double cost=Math.Abs(w-1280)+Math.Abs(h-720)+Math.Abs(BitConverter.ToInt32(m,184)-60);
 if(cost<score){score=cost;best=m;}}
 return best;}
 static int ApplyMode(string name,byte[] m,int flags){
 Array.Copy(BitConverter.GetBytes(0x180000),0,m,72,4);
 return ChangeDisplaySettingsExW(name,m,IntPtr.Zero,flags,IntPtr.Zero);}
 void Wide(Screen target){
 if(target.Primary||session!=null)return;
 string name=target.DeviceName;byte[] before=Mode(name,-1),after=Choose(name);
 if(before==null||after==null||ApplyMode(name,after,2)!=0){System.Windows.MessageBox.Show(win,"Select your extra display in Windows settings and choose a supported widescreen resolution.","Sideglass");Process.Start("ms-settings:display");return;}
 string title=BitConverter.ToInt32(after,172)+" × "+BitConverter.ToInt32(after,176);
 if(System.Windows.MessageBox.Show(win,"Try "+title+" on "+name.Substring(4)+"? The laptop display stays unchanged. Confirm within 15 seconds to keep it.","Widescreen",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 if(ApplyMode(name,after,0)!=0){System.Windows.MessageBox.Show(win,"Windows could not switch resolution.");return;}
 bool keep=false;
 try{
 var prompt=new Window{Owner=win,Title="Keep "+title+"?",Width=370,Height=140,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
 var button=new System.Windows.Controls.Button{Content="Keep this resolution (15)",Margin=new Thickness(22),FontSize=16};
 prompt.Content=button;button.Click+=delegate{keep=true;prompt.Close();};
 var clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};int time=15;
 clock.Tick+=delegate{button.Content="Keep this resolution ("+(--time)+")";if(time<=0)prompt.Close();};prompt.Closed+=delegate{clock.Stop();};clock.Start();prompt.ShowDialog();
 }finally{if(!keep)ApplyMode(name,before,0);Reload();}
 }
}
