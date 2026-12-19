using System;
using System.Reflection;
using System.Drawing;
using System.Runtime.InteropServices;
class Check {
 static void Main(){
 var method=Assembly.LoadFrom("Sideglass.exe").GetType("Session").GetMethod("Delta",BindingFlags.NonPublic|BindingFlags.Static);
 int w=800,h=600;
 int[] src=new int[w*h],previous=new int[w*h];
 var handle=GCHandle.Alloc(src,GCHandleType.Pinned);
 try{Func<bool,Rectangle> call=first=>(Rectangle)method.Invoke(null,new object[]{handle.AddrOfPinnedObject(),previous,w,h,first});
 if(call(true)!=new Rectangle(0,0,w,h)||!call(false).IsEmpty)throw new Exception();
 src[100*w+300]=32;var r=call(false);
 if(!r.Contains(300,100)||r.Width!=16||r.Height!=16||!call(false).IsEmpty)throw new Exception();
 src[0]=1;src[w*h-1]=1;
 if(call(false)!=new Rectangle(0,0,w,h))throw new Exception();
 Console.WriteLine("800 x 600 unchanged, 16 x 16 patch and opposite corners passed");
 }finally{handle.Free();}
 }
}
