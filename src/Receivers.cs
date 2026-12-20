using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Security.Cryptography;

namespace Lynvolt {
internal sealed partial class Radio {
    internal enum Family { None, Logitech, Cloud, DriverCore, Sonix }
    internal class Receiver {
        public string Path,Name;
        public Family Kind;
        public int Input,Output,Slots;
    }
    // Require both an exact VID:PID and the vendor collection's report sizes.
    internal static Family Identify(string id,ushort[] caps){
        switch(id){
            case "046d:c52b":case "046d:c532":case "046d:c548":
            case "046d:c539":case "046d:c53a":case "046d:c53d":
            case "046d:c53f":case "046d:c541":case "046d:c545":case "046d:c547":
                if(caps[1]==0xff00&&caps[0]==2&&caps[2]==20&&caps[3]==20)return Family.Logitech;
                break;
            case "03f0:06be":case "03f0:02cc":case "03f0:03c6":
                if(caps[1]==0x01c0&&caps[0]==1&&caps[2]>=7&&caps[2]<=256
                    &&caps[3]>=6&&caps[3]<=256)return Family.Cloud;
                break;
            case "37b0:0001":case "37b0:0003":case "37b0:000e":case "37b0:0015":case "373e:0022":
                if(Match(1,caps))return Family.DriverCore;
                break;
            case "0c45:fefe":case "0c45:fdfd":
                if(Match(2,caps))return Family.Sonix;
                break;
        }
        return Family.None;
    }
    static string UsbId(string path){
        int i=path.IndexOf("vid_",StringComparison.OrdinalIgnoreCase);
        if(i<0||path.Length<i+17||!path.Substring(i+8,5).Equals("&pid_",StringComparison.OrdinalIgnoreCase))return "";
        return (path.Substring(i+4,4)+":"+path.Substring(i+13,4)).ToLowerInvariant();
    }
    static void Register(List<Receiver> list,string path,ushort[] caps){
        string id=UsbId(path);
        var family=Identify(id,caps);
        if(family==Family.None)return;
        string name;
        switch(id){
            case "03f0:03c6":name="HyperX Cloud Stinger 3 Wireless";break;
            case "03f0:06be":case "03f0:02cc":name="HyperX Cloud III S Wireless";break;
            case "0c45:fefe":name="SONiX · FEFE";break;
            case "0c45:fdfd":name="SONiX · FDFD";break;
            case "37b0:0003":name="LAMZU Aurora 1K";break;
            case "373e:0022":name="R6 Mouse 2.4G";break;
            default:name=family==Family.Logitech?"Logitech":"LAMZU 8K";break;
        }
        list.Add(new Receiver{Path=path,Name=name,Kind=family,Input=caps[2],Output=caps[3],
            Slots=id=="046d:c52b"||id=="046d:c532"||id=="046d:c548"?6:2});
    }
    public static int CloudLevel(byte[] reply){
        if(reply==null||reply.Length<7||reply.Length>256||reply[0]!=12||reply[1]!=2||
            reply[2]!=3||reply[3]!=1||reply[4]!=0||reply[5]!=6||reply[6]==0||reply[6]>100)return -1;
        return reply[6];
    }
    byte[] Query(byte[] request,int length,Predicate<byte[]> accept,int timeout){
        var watch=Stopwatch.StartNew();
        var ar=io.BeginWrite(request,0,request.Length,null,null);
        using(var done=ar.AsyncWaitHandle){
            if(!done.WaitOne(timeout)){
                CancelIoEx(handle,IntPtr.Zero);
                try{io.EndWrite(ar);}catch(IOException){}
                throw new IOException("HID timeout");
            }
            io.EndWrite(ar);
        }
        byte[] response;
        while((response=Read(length,timeout-(int)watch.ElapsedMilliseconds))!=null)
            if(accept(response))return response;
        return null;
    }
    static string Identity(Receiver r,int slot){
        using(var sha=SHA256.Create()){
            return "usb:"+r.Kind+":"+Convert.ToBase64String(sha.ComputeHash(
                Encoding.UTF8.GetBytes(r.Path.ToUpperInvariant()+"#"+slot)));
        }
    }
    internal static void Collect(List<Receiver> devices,List<SystemBattery> output){
        foreach(var r in devices){
            try{
                using(var connection=new Radio(r.Path)){
                    if(r.Kind==Family.Logitech){
                        for(int i=1;i<=r.Slots;i++){
                            int slot=i;
                            SystemBattery reading=Logitech(slot,q=>connection.Query(q,20,
                                b=>ReplyTo(q,b)||b[0]==17&&b[1]==slot&&b[2]==255&&b[3]==q[2]&&b[4]==q[3],240));
                            if(reading==null)continue;
                            reading.Id=Identity(r,slot);output.Add(reading);
                        }
                        continue;
                    }
                    int value=-1;bool power=false;
                    switch(r.Kind){
                        case Family.Cloud:
                            var q=new byte[r.Output];q[0]=12;q[1]=2;q[2]=3;q[3]=1;q[5]=6;
                            value=CloudLevel(connection.Query(q,r.Input,b=>CloudLevel(b)>=0,650));break;
                        case Family.DriverCore:value=connection.Mouse(out power);break;
                        case Family.Sonix:value=connection.Keyboard();break;
                    }
                    if(value>=0)output.Add(new SystemBattery{Id=Identity(r,0),Name=r.Name,Level=value,Power=power});
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(OperationCanceledException){}
        }
    }
    // HID++ 2.0 long reports. Match slot, feature index, function and software ID.
    internal static bool ReplyTo(byte[] q,byte[] b){
        return b!=null&&b.Length==20&&b[0]==17&&b[1]==q[1]&&b[2]==q[2]&&b[3]==q[3];
    }
    internal static SystemBattery Logitech(int slot,Func<byte[],byte[]> exchange){
        int software=8;
        Func<int,int,int,byte[]> call=(index,fn,arg)=>{
            byte[] q=new byte[20];q[0]=17;q[1]=(byte)slot;q[2]=(byte)index;
            q[3]=(byte)((fn<<4)|software);software=software==15?8:software+1;
            q[4]=(byte)(arg>>8);q[5]=(byte)arg;
            byte[] reply=exchange(q);
            return ReplyTo(q,reply)?reply:null;
        };
        var feature=call(0,0,0x1004);
        if(feature==null||feature[4]==255)return null;
        byte[] state=null;
        if(feature[4]!=0){
            var capabilities=call(feature[4],0,0);
            if(capabilities!=null&&(capabilities[5]&2)!=0)state=call(feature[4],1,0);
        }
        if(state==null){
            feature=call(0,0,0x1000);
            if(feature==null||feature[4]==0||feature[4]==255)return null;
            state=call(feature[4],0,0);
            if(state!=null&&state[4]==0)return null;
        }
        if(state==null||state[4]>100)return null;
        string name="Logitech · "+slot;
        var label=call(0,0,5);
        if(label!=null&&label[4]!=0&&label[4]!=255){
            var size=call(label[4],0,0);
            if(size!=null&&size[4]>0&&size[4]<=64){
                var data=new byte[size[4]];int n=0;
                while(n<data.Length){
                    var part=call(label[4],1,n<<8);
                    if(part==null)break;
                    int count=Math.Min(16,data.Length-n);
                    Array.Copy(part,4,data,n,count);n+=count;
                }
                if(n==data.Length){
                    string text=Encoding.UTF8.GetString(data).Trim('\0',' ');
                    if(text.Length>0&&!Array.Exists(text.ToCharArray(),char.IsControl))name=text;
                }
            }
        }
        return new SystemBattery{Name=name,Level=state[4],Power=state[6]==1||state[6]==2};
    }
}
}
