using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Lynvolt {
internal sealed partial class Radio : IDisposable {
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid guid,string enumerator,IntPtr parent,uint flags);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr list,IntPtr device,ref Guid guid,uint index,IntPtr data);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr list,IntPtr data,IntPtr detail,int size,out int required,IntPtr device);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr list);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint mode,uint attrs,IntPtr template);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h,IntPtr o);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p,[Out] ushort[] caps);
    [DllImport("hid.dll")] static extern bool HidD_GetFeature(SafeFileHandle h,[In,Out] byte[] b,int length);
    [DllImport("hid.dll")] static extern bool HidD_SetFeature(SafeFileHandle h,byte[] b,int length);
    [DllImport("hid.dll")] static extern bool HidD_GetInputReport(SafeFileHandle h,[In,Out] byte[] b,int length);
    [DllImport("hid.dll")] static extern bool HidD_FlushQueue(SafeFileHandle h);
    [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h,[Out] byte[] s,int length);

    static readonly string[] ids={"vid_1532&pid_0550","vid_373e&pid_001e","vid_0c45&pid_fefc"};
    static bool Match(int i, ushort[] c) {
        if(i==0)return c[1]==0xff00 && c[0]==1 && c[2]==64 && c[3]==64;
        if(i==1)return c[1]==0xffff && c[0]==0 && c[4]==65;
        return c[1]==0xff80 && c[0]==1 && c[2]==33 && c[3]==33;
    }
    public static string[] Paths(List<Receiver> candidates=null){
        string[] paths=new string[3];
        Guid g; HidD_GetHidGuid(out g);
        IntPtr set=SetupDiGetClassDevs(ref g,null,IntPtr.Zero,18);
        if(set==new IntPtr(-1))return paths;
        IntPtr item=Marshal.AllocHGlobal(32), buf=Marshal.AllocHGlobal(4096);
        try{
            Marshal.WriteInt32(item,32); Marshal.WriteInt32(buf,8);
            for(uint j=0;SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref g,j,item);j++){
                int required;
                if(!SetupDiGetDeviceInterfaceDetail(set,item,buf,4096,out required,IntPtr.Zero))continue;
                string path=Marshal.PtrToStringUni(IntPtr.Add(buf,4));
                int i=Array.FindIndex(ids,x=>path.IndexOf(x,StringComparison.OrdinalIgnoreCase)>=0);
                bool cable=path.IndexOf("vid_373e&pid_001c",StringComparison.OrdinalIgnoreCase)>=0;
                if(cable)i=1;
                if(i<0){
                    if(candidates==null)continue;
                    string id=UsbId(path);
                    if(!(id.StartsWith("046d:")||id.StartsWith("03f0:")||id.StartsWith("37b0:")||
                        id=="373e:0022"||id=="0c45:fefe"||id=="0c45:fdfd"))continue;
                }
                using(var f=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
                    IntPtr p;
                    if(f.IsInvalid||!HidD_GetPreparsedData(f,out p))continue;
                    try{
                        ushort[] caps=new ushort[32];
                        if(HidP_GetCaps(p,caps)!=0x110000)continue;
                        if(i<0){Register(candidates,path,caps);continue;}
                        if(!Match(i,caps))continue;
                        if(i==2||cable){
                            byte[] name=new byte[256];
                            if(!HidD_GetProductString(f,name,name.Length)||!System.Text.Encoding.Unicode.GetString(name).TrimEnd('\0').Replace(" ","").Equals(cable?"LAMZUMAYAX":"AJAZZAK820MAX",StringComparison.OrdinalIgnoreCase))continue;
                        }
                        if(paths[i]==null||cable)paths[i]=path;
                    } finally { HidD_FreePreparsedData(p); }
                }
            }
        }finally{Marshal.FreeHGlobal(item);Marshal.FreeHGlobal(buf);SetupDiDestroyDeviceInfoList(set);}
        return paths;
    }
    SafeFileHandle handle;
    FileStream io;
    Radio(string path){
        handle=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
        if(handle.IsInvalid)throw new IOException("HID busy");
        io=new FileStream(handle,FileAccess.ReadWrite,1,true);
        HidD_FlushQueue(handle);
    }
    public void Dispose(){io.Dispose();handle.Dispose();}
    byte[] Read(int size,int ms){
        if(ms<=0)return null;
        var b=new byte[size];
        var ar=io.BeginRead(b,0,size,null,null);
        using(var done=ar.AsyncWaitHandle){
            if(!done.WaitOne(ms)){
                CancelIoEx(handle,IntPtr.Zero);
                try{io.EndRead(ar);}catch(IOException){}catch(OperationCanceledException){}
                return null;
            }
            return io.EndRead(ar)==size?b:null;
        }
    }
    public static int KeyboardValue(byte[] b){
        return b.Length==33 && b[0]==0 && b[1]==85 && b[2]==16 && b[26]>0 && b[26]<=100 ? b[26] : -1;
    }
    int Keyboard(){
        var q=new byte[33];q[1]=170;q[2]=16;
        var reply=Query(q,33,b=>KeyboardValue(b)>=0,750);
        return reply==null?-1:KeyboardValue(reply);
    }
    public static int MouseValue(byte[] data){
        if(data.Length<9 || data[0]!=0 || (data[1]!=161 && data[1]!=162) || data[4]!=2 || data[6]!=131 || data[8]>100)return -1;
        return data[8]==0 && data[7]!=1 ? -1 : data[8];
    }
    int Mouse(out bool charging){
        charging=false;
        var q=new byte[65];q[3]=q[4]=2;q[6]=131;
        if(!HidD_SetFeature(handle,q,65))return -1;
        for(int i=0;i<5;i++){
            Thread.Sleep(55);
            var b=new byte[65];
            if(!HidD_GetFeature(handle,b,65))continue;
            int n=MouseValue(b);
            if(n>=0){charging=b[7]==1;return n;}
        }
        return -1;
    }
    public static ushort Crc(byte[] bytes){
        ushort n=0;
        foreach(byte x in bytes){
            n^=(ushort)(x<<8);
            for(int bit=0;bit<8;bit++)n=(ushort)((n<<1)^((n&32768)!=0?0x1021:0));
        }
        return n;
    }
    static int sequence;
    int Command(int id,bool route){
        byte token=(byte)(Interlocked.Increment(ref sequence)%127+1);
        bool control=id==14;
        byte[] report=new byte[64];
        report[0]=2;report[1]=128;report[2]=(byte)(control?7:8);
        report[5]=80;report[6]=65;report[7]=(byte)(control?14:8);report[8]=token;
        report[9]=(byte)(control?2:3);report[10]=(byte)(control?225:id);report[11]=(byte)(route?1:0);
        ushort sum=Crc(report);report[3]=(byte)sum;report[4]=(byte)(sum>>8);
        for(int i=0;i<3;i++){
            io.Write(report,0,64);
            var ack=new byte[64];ack[0]=2;
            if(!HidD_GetInputReport(handle,ack,64)||ack[1]!=70)break;
            Thread.Sleep(25);
        }
        var clock=Stopwatch.StartNew();
        var rx=new List<byte>();byte[] block;
        while((block=Read(64,850-(int)clock.ElapsedMilliseconds))!=null){
            if(block[0]!=2||block[1]>62)continue;
            for(int j=0;j<block[1];j++)rx.Add(block[j+2]);
            while(rx.Count>=10){
                int len=10+rx[8]+256*rx[9];
                if(rx[0]!=80||rx[1]!=73||len>1024){rx.RemoveAt(0);continue;}
                if(rx.Count<len)break;
                if(len>=13 && rx[10]==id){
                    if(control && rx[11]==(128|token))return rx[12];
                    if(!control && len>=14 && rx[2]==8 && rx[11]==1 && rx[12]>0)return rx[13];
                }
                rx.RemoveRange(0,len);
            }
        }
        return -1;
    }
    public static int Sample(string path,int i,out bool charging){
        charging=false;
        if(path==null)return -1;
        try{
            using(var radio=new Radio(path)){
                if(i==2)return radio.Keyboard();
                if(i==1)return radio.Mouse(out charging);
                try{
                    if(radio.Command(14,true)!=0)return -1;
                    int level=radio.Command(33,false);
                    if(level<0||level>100)return -1;
                    charging=radio.Command(42,false)==1;
                    return level;
                }finally{radio.Command(14,false);}
            }
        }catch(IOException){return -1;}catch(UnauthorizedAccessException){return -1;}catch(OperationCanceledException){return -1;}
    }
}
}
