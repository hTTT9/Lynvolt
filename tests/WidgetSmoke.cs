using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Lynvolt;
class WidgetSmoke {
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")]static extern bool GetLayeredWindowAttributes(IntPtr w,out uint key,out byte alpha,out uint flags);
    [STAThread] static int Main(){
        var h=new Hub(true);h.Restore();h.Position=50;h.Vertical=0;h.Format=0;
        var b=Bar.Find().First(x=>!x.Primary);b.Measure();
        var gap=b.Gaps.Last(x=>x.Width>240);
        var d=new Dock(h);
        try{
            for(int i=0;i<4;i++){
                h.Theme=i;h.Icons=i%3;h.Transparency=i*20;
                if(!d.Attach(b,Dock.Place(gap,b.Dpi,50,0,0),gap))return 1;
                d.Refresh();Application.DoEvents();
                uint key,flags;byte a;
                if(!GetLayeredWindowAttributes(d.Handle,out key,out a,out flags)||a!=255*(100-i*20)/100)return 2;
                Console.WriteLine("theme {0} alpha {1}",i,a);
            }
            SendMessage(d.Handle,513,(IntPtr)1,(IntPtr)(16*65536+60));
            SendMessage(d.Handle,512,(IntPtr)1,(IntPtr)(19*65536+85));
            SendMessage(d.Handle,514,IntPtr.Zero,(IntPtr)(19*65536+85));
            Console.WriteLine("drag 50,0 -> {0},{1}",h.Position,h.Vertical);
            return h.Position>50&&h.Vertical==3?0:3;
        }finally{d.Close();}
    }
}
