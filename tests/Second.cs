using System;
using System.Windows.Forms;
using Lynvolt;
class Second {
    [STAThread] static void Main(){
        var h=new Hub(true);h.Restore();h.Compact=true;h.ScreenMode=1;
        var handle=h.Window.Handle;
        int n=0;
        var timer=new Timer{Interval=1200};
        timer.Tick+=(s,e)=>{
            Console.WriteLine(h.Bars.Status);
            if(++n==3){h.Bars.Close();Application.ExitThread();return;}
            h.Position=0;h.Format=n;h.Vertical=-3;h.Bars.Layout();
        };
        timer.Start();h.Bars.Scan();Application.Run();
    }
}
