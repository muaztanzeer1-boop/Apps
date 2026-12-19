using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Net.Sockets;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
partial class Session {
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
 [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr h,int[] info,uint use,out IntPtr bits,IntPtr file,uint off);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr bmp);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern bool GdiFlush();
 [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int w,int h,uint i,IntPtr brush,uint flags);
 [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr h,IntPtr name);
 static bool Ready(Stream s){
 // The viewer sends a masked one-byte request only after painting its last frame.
 int type=s.ReadByte();if(type!=130||s.ReadByte()!=129)return false;
 int key=s.ReadByte();for(int i=0;i<3;i++)if(s.ReadByte()<0)return false;
 int v=s.ReadByte();return v>=0&&(key^v)==1;
 }
 static void SendFrame(Stream s,MemoryStream body,int w,int h,int x,int y){
 int n=(int)body.Length+8;
 byte[] head=new byte[18];int pos=2;head[0]=130;
 if(n<=125)head[1]=(byte)n;
 else if(n<65536){head[1]=126;head[2]=(byte)(n>>8);head[3]=(byte)n;pos=4;}
 else{head[1]=127;for(int j=0;j<4;j++)head[9-j]=(byte)(n>>(8*j));pos=10;}
 foreach(int p in new int[]{w,h,x,y}){head[pos++]=(byte)(p>>8);head[pos++]=(byte)p;}
 s.Write(head,0,pos);if(body.Length>0)s.Write(body.GetBuffer(),0,(int)body.Length);
 }
 static unsafe Rectangle Delta(IntPtr pixels,int[] previous,int w,int h,bool first){
 int* p=(int*)pixels;int l=w,r=-1,t=h,b=-1;
 fixed(int* old=previous){
 for(int y=0;y<h;y++){
 int row=y*w;int a=0,z=w-1;
 if(!first){while(a<w&&old[row+a]==p[row+a])a++;if(a==w)continue;
 while(z>a&&old[row+z]==p[row+z])z--;}
 if(a<l)l=a;if(z>r)r=z;if(y<t)t=y;b=y;
 for(int j=a;j<=z;j++)old[row+j]=p[row+j];
 }}
 if(r<0)return Rectangle.Empty;
 return Rectangle.FromLTRB(l&~15,t&~15,Math.Min(w,(r+16)&~15),Math.Min(h,(b+16)&~15));
 }
 void Fast(NetworkStream s,string key){
 if(Convert.FromBase64String(key).Length!=16)return;
 string accept;using(var hash=SHA1.Create())accept=Convert.ToBase64String(hash.ComputeHash(Encoding.ASCII.GetBytes(key+"258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
 Write(s,"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: "+accept+"\r\n\r\n");
 s.ReadTimeout=6000;
 int w=width,h=Math.Max(1,(int)((long)width*rect.Height/rect.Width));
 if(w*h>20000000)return;
 int[] info=new int[11];info[0]=40;info[1]=w;info[2]=-h;info[3]=0x200001;
 IntPtr screen=GetDC(IntPtr.Zero),dc=CreateCompatibleDC(screen),bits;
 IntPtr bmp=CreateDIBSection(screen,info,0,out bits,IntPtr.Zero,0),old=SelectObject(dc,bmp);
 try{
 if(bmp==IntPtr.Zero||bits==IntPtr.Zero||dc==IntPtr.Zero)return;
 SetStretchBltMode(dc,3);
 int[] prev=new int[w*h];IntPtr arrow=LoadCursor(IntPtr.Zero,new IntPtr(32512));
 var codec=ImageCodecInfo.GetImageEncoders().First(x=>x.MimeType=="image/jpeg");
 using(var mem=new MemoryStream())using(var image=new Bitmap(w,h,w*4,PixelFormat.Format32bppRgb,bits)){
 var clock=Stopwatch.StartNew();long last=-100,send=0,ql=quality;bool first=true;
 while(active&&Ready(s)){
 long lag=clock.ElapsedMilliseconds-send;
 if(!first&&!lossless){if(lag>95)ql=Math.Max(32,ql-8);else if(lag<45)ql=Math.Min(quality,ql+2);}
 long wait=delay-(clock.ElapsedMilliseconds-last);if(wait>0)Thread.Sleep((int)wait);
 last=clock.ElapsedMilliseconds;
 if(!active||!StretchBlt(dc,0,0,w,h,screen,rect.X,rect.Y,rect.Width,rect.Height,0x00CC0020))return;
 Point p=System.Windows.Forms.Cursor.Position;
 if(rect.Contains(p))DrawIconEx(dc,(p.X-rect.X)*w/rect.Width,(p.Y-rect.Y)*h/rect.Height,arrow,23,23,0,IntPtr.Zero,3);
 GdiFlush();Rectangle region=Delta(bits,prev,w,h,first);
 mem.SetLength(0);
 if(!region.IsEmpty){
 using(var param=new EncoderParameters(1)){
 param.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,ql);
 if(region.Width*region.Height>w*h*0.76){region=new Rectangle(0,0,w,h);if(lossless)image.Save(mem,ImageFormat.Png);else image.Save(mem,codec,param);}
 else using(var patch=image.Clone(region,PixelFormat.Format32bppRgb)){if(lossless)patch.Save(mem,ImageFormat.Png);else patch.Save(mem,codec,param);}
 }}
 if(!active)return;first=false;send=clock.ElapsedMilliseconds;
 SendFrame(s,mem,w,h,region.X,region.Y);Interlocked.Exchange(ref lastFrame,DateTime.UtcNow.Ticks);
 }}
 }finally{SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);ReleaseDC(IntPtr.Zero,screen);}
 }
}
