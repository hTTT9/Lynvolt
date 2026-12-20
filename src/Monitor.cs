using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Reflection;

[assembly: AssemblyCompany("hTTT9")]
[assembly: AssemblyProduct("Lynvolt")]
[assembly: AssemblyTitle("Lynvolt")]
[assembly: AssemblyVersion("3.4.0.0")]
[assembly: AssemblyFileVersion("3.4.0.0")]
namespace Lynvolt {
class Reading {
    public readonly string Name;
    public bool Present, Live, Power, Alerted;
    public int Level=-1;
    public long Time;
    public List<Tuple<long,int>> Log=new List<Tuple<long,int>>();
    public Reading(string name){Name=name;}
    public bool Apply(bool present,int level,bool charging,long now,int threshold){
        Present=present;Live=present && level>=0 && level<=100;
        Power=Live && charging;
        if(!Live)return false;
        Level=level;Time=now;
        if(Log.Count==0 || Log.Last().Item2!=level || now-Log.Last().Item1>=300)
            Log.Add(Tuple.Create(now,level));
        Log.RemoveAll(x=>x.Item1<now-604800);
        if(Power || level>=threshold+5)Alerted=false;
        if(threshold==0 || Power || Alerted || level>threshold)return false;
        Alerted=true;return true;
    }
    public string Percent {get{return Level<0?"—":Level+"%";}}
    public string Status {get{
        if(!Present)return "Нет приёмника";
        if(!Live)return "Ожидание ответа";
        return Power?"Заряжается":"На связи";
    }}
    public string Age(long now){
        if(Time==0)return "Нет измерений";
        long sec=Math.Max(0,now-Time);
        return sec<60?"Только что":sec<3600?sec/60+" мин назад":sec<86400?sec/3600+" ч назад":sec/86400+" дн назад";
    }
}
class Hub : ApplicationContext {
    public readonly Reading[] Devices={new Reading("Razer Barracuda X"),new Reading("LAMZU Maya X"),new Reading("AJAZZ AK820 MAX")};
    public static long Now {get{return DateTime.UtcNow.Ticks/TimeSpan.TicksPerSecond;}}
    public int Threshold=15;
    public bool Compact=true,Busy,Started;
    public int Theme,Icons,Transparency;
    public int Position=100,Vertical,ScreenMode,Format;
    public Docks Bars;
    public int Selected;
    public bool Demo;
    public long LastPoll;
    const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
    public bool Auto {
        get{using(var r=Registry.CurrentUser.OpenSubKey(Run))return r!=null && (string)r.GetValue("Lynvolt 3","")=="\""+Application.ExecutablePath+"\"";}
        set{using(var r=Registry.CurrentUser.CreateSubKey(Run)){if(value)r.SetValue("Lynvolt 3","\""+Application.ExecutablePath+"\"");else r.DeleteValue("Lynvolt 3",false);}}
    }
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lynvolt","3");
    public Panel Window;
    public Strip Widget;
    NotifyIcon tray;
    System.Windows.Forms.Timer tick;
    bool closing;
    public Updates Update;
    public bool CheckUpdates=true;
    public string[] Extra=new string[0];
    long nextCheck,nextScan;
    public void NotifyUpdate(){
        tray.ShowBalloonTip(7000,"Lynvolt",Update.Status+". Нажмите для установки.",ToolTipIcon.Info);
    }
    public Hub(bool demo){
        Demo=demo;
        if(!demo){
            Directory.CreateDirectory(folder);
            try{Restore();}catch(IOException){}catch(FormatException){}catch(OverflowException){}
        }
        Update=new Updates(this);Window=new Panel(this);Widget=new Strip(this);Bars=new Docks(this);
        if(demo)return;
        var _=Window.Handle;
        tray=new NotifyIcon{Icon=Window.Icon,Visible=true,Text="Lynvolt"};
        tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Open(0);else if(e.Button==MouseButtons.Right)Open(1);};
        tray.BalloonTipClicked+=(s,e)=>Open(Update.Available==null?0:2);
        tick=new System.Windows.Forms.Timer{Interval=1000};
        tick.Tick+=(s,e)=>{
            Bars.Scan();
            if(CheckUpdates&&Now>=nextCheck){nextCheck=Now+86400;Update.Check(false);}
            if(File.Exists(Path.Combine(folder,"open"))){try{File.Delete(Path.Combine(folder,"open"));Open(0);}catch(IOException){}}
            if(!Busy && Devices.Any(d=>Due(d)))Poll(false);
            if(Window.Visible)Window.Invalidate();
        };
        tick.Start();
        Bars.Scan();
        Poll(true);
    }
    public void Open(int tab){
        Window.Tab=tab;
        if(!Window.Visible)Window.Show();
        Window.WindowState=FormWindowState.Normal;Window.Activate();Window.Invalidate();
    }
    public void Toggle(){
        Compact=!Compact;
        Bars.Layout();Bars.Scan();
        Save();
    }
    public void Quit(){
        closing=true;Save();tick.Stop();tray.Visible=false;tray.Dispose();Bars.Close();Widget.Dispose();Window.Dispose();ExitThread();
    }
    string Data {get{return Path.Combine(folder,"readings.tsv");}}
    public void Save(){
        if(Demo)return;
        try{
            var lines=new List<string>();
            lines.Add(String.Join("\t",new object[]{Threshold,Compact?1:0,0,0,Selected,Position,Vertical,ScreenMode,Format,Theme,Icons,Transparency,CheckUpdates?1:0}));
            for(int i=0;i<3;i++){
                var d=Devices[i];
                lines.Add("S\t"+i+"\t"+d.Time+"\t"+d.Level+"\t"+(d.Alerted?1:0));
                foreach(var p in d.Log)lines.Add("P\t"+i+"\t"+p.Item1+"\t"+p.Item2);
            }
            File.WriteAllLines(Data+".new",lines);
            if(File.Exists(Data))File.Replace(Data+".new",Data,null);else File.Move(Data+".new",Data);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public void Restore(){
        if(!File.Exists(Data))return;
        int line=0;
        foreach(string row in File.ReadLines(Data)){
            string[] a=row.Split('\t');
            if(line++==0){
                if(a.Length>=5){
                    Threshold=Math.Max(0,Math.Min(100,int.Parse(a[0])));Compact=a[1]=="1";
                    if(a.Length>=13)CheckUpdates=a[12]=="1";
                    if(a.Length>=12){
                        Theme=Math.Max(0,Math.Min(3,int.Parse(a[9])));
                        Icons=Math.Max(0,Math.Min(2,int.Parse(a[10])));
                        Transparency=Math.Max(0,Math.Min(100,int.Parse(a[11])));
                    }
                    if(a.Length>=9){
                        Position=Math.Max(0,Math.Min(100,int.Parse(a[5])));
                        Vertical=Math.Max(-8,Math.Min(8,int.Parse(a[6])));
                        ScreenMode=Math.Max(0,Math.Min(2,int.Parse(a[7])));
                        Format=Math.Max(0,Math.Min(2,int.Parse(a[8])));
                    }
                    Selected=Math.Max(0,Math.Min(2,int.Parse(a[4])));
                }
                continue;
            }
            if(a.Length<4)continue;
            int k=int.Parse(a[1]),level=int.Parse(a[3]); long t=long.Parse(a[2]);
            if(k<0||k>2||level<0||level>100||t<Now-604800||t>Now+60)continue;
            var d=Devices[k];
            if(a[0]=="S"){d.Time=t;d.Level=level;d.Alerted=a.Length>4 && a[4]=="1";}
            if(a[0]=="P")d.Log.Add(Tuple.Create(t,level));
        }
    }
    bool Due(Reading d){return d.Live?Now-d.Time>=(d.Power?15:60):Now-LastPoll>=10;}
    public void Poll(bool force){
        if(Busy||Demo||closing)return;
        Busy=true; Window.Invalidate();
        bool[] ask=Devices.Select(d=>force || Due(d)).ToArray();
        ThreadPool.QueueUserWorkItem(delegate{
            bool scan=force||Now>=nextScan;
            string[] extra=null;
            string[] paths=new string[3]; int[] values={-1,-1,-1};bool[] power=new bool[3];
            try{
                if(scan){try{extra=SystemBattery.Scan();}catch(Exception ex){Trace.WriteLine(ex.Message);}}
                paths=Radio.Paths();
                for(int i=0;i<3;i++)if(ask[i]){
                    try{values[i]=Radio.Sample(paths[i],i,out power[i]);}
                    catch(Exception ex){Trace.WriteLine(ex.Message);}
                }
            }catch(Exception e){Trace.WriteLine(e.Message);}
            if(closing)return;
            try{Window.BeginInvoke((Action)delegate{
                if(closing)return;
                LastPoll=Now;
                if(scan){Extra=extra;nextScan=Now+60;}
                var alerts=new List<string>();
                for(int i=0;i<3;i++){
                    var d=Devices[i];
                    if((ask[i]||paths[i]==null)&&d.Apply(paths[i]!=null,values[i],power[i],LastPoll,Threshold))alerts.Add(d.Name+"   "+d.Percent);
                }
                Started=true;Busy=false;
                tray.Text="Lynvolt  •  "+String.Join("  /  ",Devices.Select(d=>(d.Live?"":"~")+d.Percent));
                if(alerts.Count>0)tray.ShowBalloonTip(5000,"Lynvolt  ·  Низкий заряд",String.Join("\n",alerts),ToolTipIcon.Warning);
                Save();Window.Invalidate();Bars.Refresh();
            });}catch(InvalidOperationException){}
        });
    }
}
}
