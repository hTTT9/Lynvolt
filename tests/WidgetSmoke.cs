using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Lynvolt;
class WidgetSmoke {
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
    [STAThread] static int Main(string[] args){
        var h=new Hub(true);for(int k=0;k<3;k++)h.Devices[k].Apply(true,65-k*11,false,Hub.Now,15);h.Position=50;h.Vertical=0;h.Format=0;
        var b=Bar.Find().First(x=>!x.Primary);b.Measure();
        var gap=b.Gaps.Last(x=>x.Width>240);
        var d=new Dock(h);
        try{
            for(int i=0;i<4;i++){
                h.Theme=0;h.Icons=0;h.Transparency=new[]{0,50,90,100}[i];
                if(!d.Attach(b,Dock.Place(gap,b.Dpi,50,0,0),gap))return 1;
                d.Refresh();Application.DoEvents();
                using(var bmp=new Bitmap(198,34)){
                    using(var g=Graphics.FromImage(bmp))h.Widget.PaintStrip(g,1,198);
                    int a=bmp.GetPixel(44,4).A;
                    if(a!=255*(100-h.Transparency)/100)return 2;
                    if(i==3){
                        int icon=0,text=0;
                        for(int x=0;x<66;x++)for(int y=0;y<34;y++)
                            if(x<23)icon=Math.Max(icon,bmp.GetPixel(x,y).A);else text=Math.Max(text,bmp.GetPixel(x,y).A);
                        Console.WriteLine("icon {0} text {1} divider {2}",icon,text,bmp.GetPixel(66,16).A);if(icon<200||text!=255||bmp.GetPixel(66,16).A!=0)return 4;
                    }
                    Console.WriteLine("background alpha {0}",a);
                    if(args.Length>0){
                        System.Threading.Thread.Sleep(120);
                        Bar.Rect r;Bar.GetWindowRect(d.Handle,out r);
                        using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(r.L,r.T,0,0,bmp.Size);
                        bmp.Save("dist/smoke"+i+".png");
                    }
                }
            }
            SendMessage(d.Handle,513,(IntPtr)1,(IntPtr)(16*65536+60));
            SendMessage(d.Handle,512,(IntPtr)1,(IntPtr)(19*65536+85));
            SendMessage(d.Handle,514,IntPtr.Zero,(IntPtr)(19*65536+85));
            Console.WriteLine("drag 50,0 -> {0},{1}",h.Position,h.Vertical);
            if(h.Position<=50||h.Vertical!=3)return 3;
            h.Transparency=0;
            h.Merge(new[]{new SystemBattery{Id="sample",Name="Sample",Level=81}},Hub.Now,new System.Collections.Generic.List<string>());
            h.Arrange(3,1);h.Arrange(3,2);
            foreach(int n in new[]{4,2,1}){
                d.ShowCells(h.Pins,n);
                if(!d.Attach(b,Dock.Place(gap,b.Dpi,50,0,0,n),gap))return 5;
                Application.DoEvents();System.Threading.Thread.Sleep(180);
                Bar.Rect r;Bar.GetWindowRect(d.Handle,out r);
                Console.WriteLine("{0} cells, width {1}",n,r.R-r.L);
                if(args.Length>0)using(var bmp=new Bitmap(r.R-r.L,r.B-r.T)){
                    using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(r.L,r.T,0,0,bmp.Size);
                    bmp.Save("dist/cells"+n+".png");
                }
            }
            return 0;
        }finally{d.Close();}
    }
}
