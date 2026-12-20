using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace Lynvolt {
class Updates {
    public class Asset {public string name{get;set;}public string digest{get;set;}public long size{get;set;}}
    public class Release {public string tag_name{get;set;}public bool draft{get;set;}public bool prerelease{get;set;}public Asset[] assets{get;set;}}
    public const string Repo="https://github.com/hTTT9/Lynvolt";
    public static readonly Version Current=new Version(typeof(Updates).Assembly.GetName().Version.ToString(3));
    readonly Hub h;
    public string Status="Проверка по запросу";
    public bool Busy;
    public Release Available;
    public Updates(Hub hub){h=hub;}
    static byte[] Get(string url,int limit){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.UserAgent="Lynvolt/"+Current;req.Timeout=45000;req.ReadWriteTimeout=45000;
        using(var response=req.GetResponse())
        using(var stream=response.GetResponseStream())
        using(var output=new MemoryStream()){
            if(response.ResponseUri.Scheme!="https")throw new InvalidDataException();
            byte[] buf=new byte[16384];int n;
            while((n=stream.Read(buf,0,buf.Length))>0){
                if(output.Length+n>limit)throw new InvalidDataException();
                output.Write(buf,0,n);
            }
            return output.ToArray();
        }
    }
    public static Version Parse(Release r){
        Version v;
        if(r==null||r.draft||r.prerelease||String.IsNullOrEmpty(r.tag_name)||
           !Version.TryParse(r.tag_name.Substring(1),out v)||v.Build<0||v.Revision>=0||
           r.tag_name!="v"+v)throw new InvalidDataException();
        return v;
    }
    public static Release Latest(){
        string api="https://api.github.com/repos/hTTT9/Lynvolt/releases/latest?check="+Hub.Now;
        var json=Encoding.UTF8.GetString(Get(api,2000000));
        var r=new JavaScriptSerializer().Deserialize<Release>(json);
        return Parse(r)>Current?r:null;
    }
    public static bool Matches(Asset a,byte[] bytes){
        using(var sha=SHA256.Create()){
            string hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            return a.size==bytes.Length&&String.Equals(a.digest,"sha256:"+hash,StringComparison.OrdinalIgnoreCase);
        }
    }
    public static string Download(Release r){
        var v=Parse(r);
        if(v<=Current)throw new InvalidDataException();
        var a=r.assets.Single(x=>x.name=="Lynvolt.exe");
        var data=Get(Repo+"/releases/download/"+r.tag_name+"/Lynvolt.exe",32*1024*1024);
        if(!Matches(a,data))throw new InvalidDataException();
        string file=Application.ExecutablePath+"."+Guid.NewGuid().ToString("N")+".exe";
        using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(data,0,data.Length);
        var info=FileVersionInfo.GetVersionInfo(file);
        if(info.ProductName!="Lynvolt"||info.FileVersion!=v+".0"){
            File.Delete(file);throw new InvalidDataException();
        }
        return file;
    }
    static Process Run(string path,string args){
        return Process.Start(new ProcessStartInfo(path,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)});
    }
    public static void Launch(string file){
        Run(file,"--replace "+Process.GetCurrentProcess().Id);
    }
    // Only replace the running Lynvolt beside this verified helper.
    public static void Replace(int pid){
        string self=Application.ExecutablePath;
        Guid token;
        if(self.Length<41||!Guid.TryParseExact(self.Substring(self.Length-36,32),"N",out token))return;
        string target=self.Substring(0,self.Length-37);
        if(!target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(target))return;
        string backup=target+".previous",stage=self+".new";
        bool changed=false;
        try{
            Process parent=null;
            try{parent=Process.GetProcessById(pid);}catch(ArgumentException){}
            if(parent!=null&&!parent.WaitForExit(30000))return;
            var old=FileVersionInfo.GetVersionInfo(target);
            if(old.ProductName!="Lynvolt"||new Version(old.FileVersion)>=new Version(Current+".0"))return;
            File.Copy(self,stage);
            File.Replace(stage,target,backup);changed=true;
            using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Lynvolt-"+token.ToString("N"))){
                var child=Run(target,"--updated "+token.ToString("N"));
                for(int i=0;i<60;i++){
                    if(ready.WaitOne(500))return;
                    if(child.HasExited)break;
                }
                if(!child.HasExited)return;
                throw new IOException();
            }
        }catch(Exception){
            try{
                if(changed)File.Replace(backup,target,null);
                Run(target,"--show");
            }catch(Exception){}
            MessageBox.Show("Не удалось установить обновление. Проверьте права на папку Lynvolt.","Lynvolt");
        }
    }
    public static void Ready(string id){
        Guid token;
        if(!Guid.TryParseExact(id,"N",out token))return;
        try{using(var evt=EventWaitHandle.OpenExisting(@"Local\Lynvolt-"+id))evt.Set();}
        catch(WaitHandleCannotBeOpenedException){return;}
        string helper=Application.ExecutablePath+"."+id+".exe";
        ThreadPool.QueueUserWorkItem(delegate{
            for(int i=0;i<20;i++){
                Thread.Sleep(500);
                try{File.Delete(helper);return;}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        });
    }
    public void Check(bool manual){
        if(Busy||h.Demo)return;
        bool install=manual&&Available!=null;
        if(install&&MessageBox.Show(h.Window,"Установить Lynvolt "+Available.tag_name+" и перезапустить виджет? Настройки и история сохранятся.",
            "Обновление Lynvolt",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        Busy=true;Status=install?"Загрузка и проверка файла…":"Проверяем GitHub…";h.Window.Invalidate();
        ThreadPool.QueueUserWorkItem(delegate{
            Release release=null;string file=null,error=null;
            try{
                release=install?Available:Latest();
                if(install)file=Download(release);
            }catch(InvalidDataException){error="Проверка обновления не пройдена";}
            catch(UnauthorizedAccessException){error="Нет прав на запись в папку";}
            catch(Exception){error="Ошибка обновления. Повторите позже";}
            try{h.Window.BeginInvoke((Action)delegate{
                Busy=false;
                if(file!=null){
                    try{Launch(file);h.Quit();return;}catch(Exception){error="Не удалось запустить обновление";}
                }
                Available=error==null?release:null;
                Status=error??(release==null?"Установлена последняя версия":"Доступна версия "+release.tag_name);
                if(!manual&&Available!=null&&h.CheckUpdates)h.NotifyUpdate();
                h.Window.Invalidate();
            });}catch(InvalidOperationException){}
        });
    }
}
}
