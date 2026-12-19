using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Threading;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Collections.Generic;
partial class Session {
 [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
 [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
 [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr dc,int mode);
 [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,int sw,int sh,uint op);
 static int Map(int v,int size){return (int)(Math.Min(10000,Math.Max(0,v))*(size-1L)/10000);}
 [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] static extern void mouse_event(uint f,int x,int y,int d,UIntPtr z);
 readonly Rectangle rect; readonly bool touch,lossless; readonly int width,delay; readonly long quality;
 readonly TcpListener listener; readonly string token; public readonly string pin,url;
 volatile bool active=true; public int viewers;public long lastFrame; int clients; readonly object gate=new object();
 bool held; DateTime moved; readonly Queue<DateTime> tries=new Queue<DateTime>();
 readonly byte[] html;
 public Session(IPAddress ip, Rectangle r,bool input,int mode){
 rect=r;touch=input;lossless=mode==3;width=lossless?r.Width:Math.Min(r.Width,new[]{960,1366,2560}[mode]);quality=new long[]{43,60,93,100}[mode];delay=new[]{22,27,35,30}[mode];
 byte[] secret=new byte[24];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(secret);
 pin=(BitConverter.ToUInt32(secret,0)%100000000).ToString("D8");token=BitConverter.ToString(secret,4).Replace("-","");
 using(var f=typeof(Session).Assembly.GetManifestResourceStream("viewer")){html=new byte[f.Length];f.Read(html,0,html.Length);}
 int port=8765;for(;;port++){listener=new TcpListener(ip,port);listener.ExclusiveAddressUse=true;try{listener.Start(12);break;}catch(SocketException e){if(e.SocketErrorCode!=SocketError.AddressAlreadyInUse||port>=8785)throw;}}
 url="http://"+ip+":"+port+"/";
 new Thread(Accept){IsBackground=true}.Start();
 }
 void Accept(){while(active){try{TcpClient c=listener.AcceptTcpClient();if(Interlocked.Increment(ref clients)>18){Interlocked.Decrement(ref clients);c.Close();continue;}
 ThreadPool.QueueUserWorkItem(delegate{try{using(c){c.NoDelay=true;c.ReceiveTimeout=3500;c.SendTimeout=2500;Serve(c.GetStream());}}catch(Exception){}finally{Interlocked.Decrement(ref clients);}});
 }catch(SocketException){if(!active)return;}catch(ObjectDisposedException){return;}}}
 static void Write(Stream s,string v){byte[] b=Encoding.ASCII.GetBytes(v);s.Write(b,0,b.Length);}
 static void Reply(Stream s,int code,byte[] bytes,string type){Write(s,"HTTP/1.1 "+code+(code==200?" OK":" Error")+"\r\nCache-Control: no-store\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\nContent-Type: "+type+"\r\nContent-Length: "+bytes.Length+"\r\n\r\n");s.Write(bytes,0,bytes.Length);}
 static void Answer(Stream s,int code,string msg){Reply(s,code,Encoding.ASCII.GetBytes(msg),"text/plain");}
 void Serve(NetworkStream s){
 var buf=new byte[8192];int n=0,end=-1;
 while(end<0&&n<buf.Length){int k=s.Read(buf,n,buf.Length-n);if(k==0)return;n+=k;end=Encoding.ASCII.GetString(buf,0,n).IndexOf("\r\n\r\n",StringComparison.Ordinal);}
 if(end<0)return;
 string[] lines=Encoding.ASCII.GetString(buf,0,end).Split(new[]{"\r\n"},StringSplitOptions.None);
 var first=lines[0].Split(' ');string path=first[1].Split('?')[0];bool post=first[0]=="POST";int len=0;bool custom=false,host=false,upgrade=false,origin=false;string wskey="";
 foreach(string l in lines.Skip(1)){int i=l.IndexOf(':');if(i<0)continue;string key=l.Substring(0,i).ToLowerInvariant(),v=l.Substring(i+1).Trim();
 if(key=="origin")origin=v+"/"==url;
 if(key=="upgrade")upgrade=v.Equals("websocket",StringComparison.OrdinalIgnoreCase);
 if(key=="sec-websocket-key")wskey=v;
 if(key=="host")host="http://"+v+"/"==url;
 if(key=="x-sideglass")custom=v=="1";
 if(key=="content-length")len=int.Parse(v);}
 if(!host||len<0||len>80||end+4+len>buf.Length||!active){Answer(s,403,"");return;}
 while(n<end+4+len){int k=s.Read(buf,n,buf.Length-n);if(k==0)return;n+=k;}
 string data=Encoding.ASCII.GetString(buf,end+4,len);
 if(path=="/"){Reply(s,200,html,"text/html; charset=utf-8");return;}
 if(post&&custom&&path=="/join"){
 int status=200;lock(gate){DateTime now=DateTime.UtcNow;while(tries.Count>0&&(now-tries.Peek()).TotalSeconds>60)tries.Dequeue();
 if(tries.Count>=8)status=429;else if(data!=pin){tries.Enqueue(now);status=403;}}
 Answer(s,status,status==200?token+" "+rect.Width+" "+rect.Height+" "+(touch?"1":"0")+" "+(lossless?"png":"jpeg")+" "+width:"");return;}
 string root="/"+token+"/";
 if(post&&custom&&touch&&path==root+"input"){Input(data);Answer(s,200,"");return;}
 if(first[0]=="GET"&&path==root+"fast"&&origin&&upgrade&&wskey.Length==24){
 if(Interlocked.Increment(ref viewers)>3){Interlocked.Decrement(ref viewers);Answer(s,429,"");return;}
 try{Fast(s,wskey);}finally{Interlocked.Decrement(ref viewers);}return;}
 if(first[0]!="GET"||(path!=root+"live"&&path!=root+"still")){Answer(s,403,"");return;}
 if(Interlocked.Increment(ref viewers)>3){Interlocked.Decrement(ref viewers);Answer(s,429,"");return;}
 try{bool live=path==root+"live";
 if(live)Write(s,"HTTP/1.1 200 OK\r\nConnection: close\r\nCache-Control: no-store\r\nContent-Type: multipart/x-mixed-replace; boundary=frame\r\n\r\n");
 
 using(var dst=new Bitmap(width,Math.Max(1,width*rect.Height/rect.Width),PixelFormat.Format24bppRgb))
 using(var d=Graphics.FromImage(dst))
 using(var param=new EncoderParameters(1))using(var mem=new MemoryStream()){
 var codec=ImageCodecInfo.GetImageEncoders().First(x=>x.MimeType=="image/jpeg");param.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,quality);
 while(active){var sw=Stopwatch.StartNew();IntPtr screen=GetDC(IntPtr.Zero),dc=d.GetHdc();
 try{SetStretchBltMode(dc,3);if(!StretchBlt(dc,0,0,width,dst.Height,screen,rect.X,rect.Y,rect.Width,rect.Height,0x00CC0020))return;}
 finally{d.ReleaseHdc(dc);ReleaseDC(IntPtr.Zero,screen);}
 Point p=Cursor.Position;if(rect.Contains(p))Cursors.Arrow.Draw(d,new Rectangle((p.X-rect.X)*width/rect.Width,(p.Y-rect.Y)*dst.Height/rect.Height,24,24));
 mem.SetLength(0);if(lossless)dst.Save(mem,ImageFormat.Png);else dst.Save(mem,codec,param);
 if(!active)return;Interlocked.Exchange(ref lastFrame,DateTime.UtcNow.Ticks);if(!live){Reply(s,200,mem.ToArray(),lossless?"image/png":"image/jpeg");return;}
 Write(s,"--frame\r\nContent-Type: "+(lossless?"image/png":"image/jpeg")+"\r\nContent-Length: "+mem.Length+"\r\n\r\n");s.Write(mem.GetBuffer(),0,(int)mem.Length);Write(s,"\r\n");
 Thread.Sleep(Math.Max(1,delay-(int)sw.ElapsedMilliseconds));}}
 }finally{Interlocked.Decrement(ref viewers);}
 }
 static void Mouse(uint f,int delta=0){mouse_event(f,0,0,delta,UIntPtr.Zero);}
 void Release(){if(held)Mouse(4);held=false;}
 public void Check(){lock(gate){if(held&&(DateTime.UtcNow-moved).TotalSeconds>4)Release();}}
 public void Stop(){lock(gate){active=false;Release();}listener.Stop();}
 void Input(string data){var a=data.Split(' ');int x=int.Parse(a[1]),y=int.Parse(a[2]);
 lock(gate){if(!active)return;
 SetCursorPos(rect.Left+Map(x,rect.Width),rect.Top+Map(y,rect.Height));
  moved=DateTime.UtcNow;
 switch(a[0]){case "c":Release();Mouse(2);Mouse(4);break;case "r":Mouse(8);Mouse(16);break;case "d":Release();Mouse(2);held=true;break;case "u":Release();break;case "a":Mouse(2048,120);break;case "b":Mouse(2048,-120);break;}}}
}
partial class Sideglass {
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [STAThread] static void Main(string[] args){
 try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{SetProcessDPIAware();}
 Application.EnableVisualStyles();
 if(args.Length>0&&args[0]=="--test"){Test(args.Length>1?3:0);return;}
 new Sideglass().Run(args);}
 static void Test(int mode){
 try{var s=new Session(IPAddress.Loopback,Screen.AllScreens.FirstOrDefault(d=>!d.Primary)==null?Screen.PrimaryScreen.Bounds:Screen.AllScreens.First(d=>!d.Primary).Bounds,false,mode);
 File.WriteAllBytes("qr.raw",Qr.Pixels(s.url+"#"+s.pin));File.WriteAllText("local-test",s.url+" "+s.pin);for(int i=0;i<300&&!File.Exists("end-test");i++)Thread.Sleep(100);s.Stop();}
 catch(Exception e){File.WriteAllText("local-error",e.ToString());}}
}
