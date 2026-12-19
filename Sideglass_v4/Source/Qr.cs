using System;
using System.Collections.Generic;
using System.Text;
// Fixed QR version 3, level L, byte mode, mask zero.
class Qr {
 bool[,] data=new bool[29,29],reserved=new bool[29,29];
 void Put(int x,int y,bool b){if(x>=0&&x<29&&y>=0&&y<29){data[x,y]=b;reserved[x,y]=true;}}
 void Square(int x,int y,int r){for(int i=-r-1;i<=r+1;i++)for(int j=-r-1;j<=r+1;j++){
 int k=Math.Max(Math.Abs(i),Math.Abs(j));if(k<=r||r==3)Put(x+i,y+j,k==r||k<r-1);}}
 static int Mul(int a,int b){int c=0;while(b!=0){if((b&1)!=0)c^=a;b>>=1;a<<=1;if(a>255)a^=285;}return c;}
 public bool[,] Encode(string url){
 byte[] payload=Encoding.ASCII.GetBytes(url);if(payload.Length>53)throw new ArgumentException();
 int[] words=new int[70];words[0]=64|(payload.Length>>4);words[1]=(payload.Length&15)<<4;
 for(int i=0;i<payload.Length;i++){words[i+1]|=payload[i]>>4;words[i+2]=(payload[i]&15)<<4;}
 for(int i=payload.Length+2;i<55;i++)words[i]=((i-payload.Length)%2==0)?236:17;
 int[] g=new int[16];g[0]=1;
 for(int i=0,a=1;i<15;i++,a=Mul(a,2))for(int j=i+1;j>0;j--)g[j]^=Mul(g[j-1],a);
 for(int i=0;i<55;i++){int f=words[i]^words[55];for(int j=55;j<70;j++)words[j]=(j==69?0:words[j+1])^Mul(f,g[j-54]);}
 for(int i=0;i<29;i++){Put(i,6,i%2==0);Put(6,i,i%2==0);}
 Square(3,3,3);Square(25,3,3);Square(3,25,3);Square(22,22,2);
 for(int i=0;i<15;i++){bool v=((0x77c4>>i)&1)!=0;
 if(i<8)Put(8,i<6?i:i+1,v);else Put(i==8?7:14-i,8,v);
 if(i<8)Put(28-i,8,v);else Put(8,14+i,v);}
 Put(8,21,true);int bit=0;bool up=true;
 for(int right=28;right>0;right-=2){if(right==6)right--;
 for(int j=0;j<29;j++)for(int t=0;t<2;t++){int x=right-t,y=up?28-j:j;if(reserved[x,y])continue;
 bool b=bit<560&&((words[bit/8]>>(7-bit%8))&1)!=0;data[x,y]=b^((x+y)%2==0);bit++;}up=!up;}
 return data;
 }
 public static byte[] Pixels(string url){bool[,] m=new Qr().Encode(url);byte[] px=new byte[222*222];
 for(int y=0;y<222;y++)for(int x=0;x<222;x++){int i=x/6-4,j=y/6-4;px[y*222+x]=(byte)(i>=0&&j>=0&&i<29&&j<29&&m[i,j]?15:255);}return px;}
}
