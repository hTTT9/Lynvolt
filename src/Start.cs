using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace Lynvolt {
class Start {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static void Main(string[] args){
        SetProcessDPIAware();
        int pid;
        if(args.Length==2&&args[0]=="--replace"&&int.TryParse(args[1],out pid)){Updates.Replace(pid);return;}
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if(Array.IndexOf(args,"--preview")>=0){
            var sim=new Hub(true);sim.Restore();
            var candidates=new System.Collections.Generic.List<Radio.Receiver>();
            var usb=new System.Collections.Generic.List<SystemBattery>();
            var paths=Radio.Paths(candidates);Radio.Collect(candidates,usb);
            for(int i=0;i<3;i++){
                bool power;int n=Radio.Sample(paths[i],i,out power);
                sim.Devices[i].Apply(paths[i]!=null,n,power,Hub.Now,0);
            }
            sim.Merge(SystemBattery.Scan(),Hub.Now,new System.Collections.Generic.List<string>(),usb);
            sim.Started=true;sim.LastPoll=Hub.Now;
            for(int j=0;j<7;j++){sim.Window.Tab=j;sim.Window.Render("panel"+j+".png");}
            int width=Math.Max(1,Math.Min(4,sim.Pins.Length))*new[]{66,54,39}[sim.Format];
            using(var bmp=new System.Drawing.Bitmap(width,34)){
                using(var canvas=System.Drawing.Graphics.FromImage(bmp))sim.Widget.PaintStrip(canvas,1,width);
                bmp.Save("widget.png",System.Drawing.Imaging.ImageFormat.Png);
            }
            return;
        }
        bool first;
        using(var mutex=new Mutex(true,@"Local\hTTT9.Lynvolt3",out first)){
            if(!first){
                var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lynvolt","3");
                Directory.CreateDirectory(path);File.WriteAllText(Path.Combine(path,"open"),"");return;
            }
            var hub=new Hub(false);
            if(Array.IndexOf(args,"--show")>=0)hub.Open(0);
            if(args.Length==2&&args[0]=="--updated")Updates.Ready(args[1]);
            Application.Run(hub);
        }
    }
}
}
