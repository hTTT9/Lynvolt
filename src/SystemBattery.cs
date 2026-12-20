using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
namespace Lynvolt {
class SystemBattery {
    [StructLayout(LayoutKind.Sequential)] struct Key {public Guid fmt;public uint id;}
    [StructLayout(LayoutKind.Sequential)] struct Device {public int size;public Guid cls;public int index;public IntPtr reserved;}
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(IntPtr cls,string filter,IntPtr parent,uint flags);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInfo(IntPtr set,uint i,ref Device dev);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDevicePropertyW(IntPtr set,ref Device dev,ref Key key,out uint type,byte[] buf,int length,out uint size,uint flags);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceRegistryProperty(IntPtr set,ref Device dev,uint prop,out uint type,byte[] buf,int length,out uint size);
    public static bool Valid(uint type,uint size,byte level){return type==3&&size==1&&level<=100;}
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceInstanceId(IntPtr set,ref Device dev,StringBuilder id,int length,out uint size);
    public string Id,Name;
    public int Level;
    public bool Power;
    public static SystemBattery[] Scan(){
        var result=new List<SystemBattery>();
        var key=new Key{fmt=new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"),id=2};
        var set=SetupDiGetClassDevs(IntPtr.Zero,null,IntPtr.Zero,6);
        if(set==new IntPtr(-1))return null;
        try{
            var dev=new Device{size=Marshal.SizeOf(typeof(Device))};
            byte[] data=new byte[1024];uint type,size;
            for(uint i=0;SetupDiEnumDeviceInfo(set,i,ref dev);i++){
                if(!SetupDiGetDevicePropertyW(set,ref dev,ref key,out type,data,data.Length,out size,0)||!Valid(type,size,data[0]))continue;
                int level=data[0];string name="Bluetooth";
                if(SetupDiGetDeviceRegistryProperty(set,ref dev,12,out type,data,data.Length,out size)||
                   SetupDiGetDeviceRegistryProperty(set,ref dev,0,out type,data,data.Length,out size))
                    name=Encoding.Unicode.GetString(data,0,(int)size).TrimEnd('\0');
                var id=new StringBuilder(512);
                if(!SetupDiGetDeviceInstanceId(set,ref dev,id,id.Capacity,out size))continue;
                using(var hash=System.Security.Cryptography.SHA256.Create()){
                    string keyId=Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(id.ToString().ToUpperInvariant())));
                    result.Add(new SystemBattery{Id=keyId,Name=name,Level=level});
                }
            }
        }finally{SetupDiDestroyDeviceInfoList(set);}
        return result.ToArray();
    }
}
}
