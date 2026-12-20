using System;
using System.Text;
using Lynvolt;
class Checks {
    static int count;
    static void Check(bool ok,string label){
        if(!ok)throw new Exception(label);
        count++;Console.WriteLine("OK "+label);
    }
    static void Main(){
        var gap=new System.Drawing.Rectangle(1425,0,215,48);
        Check(Dock.Place(gap,96,100,0,0).Right==1635,"tray margin");
        Check(Dock.Place(gap,96,0,0,0).Left==1430,"left margin");
        Check(Dock.Place(gap,96,50,-8,0).Top==0,"top limit");
        Check(Dock.Place(gap,96,50,8,0).Bottom==48,"bottom limit");
        gap.Width=180;
        Check(Dock.Place(gap,96,100,0,0).Width==162,"shrink");
        gap.Width=130;
        Check(Dock.Place(gap,96,100,0,0).Width==117,"digits");
        gap.Width=120;
        Check(Dock.Place(gap,96,100,0,0).IsEmpty,"no overlap");
        gap.Width=440;gap.Height=96;
        Check(Dock.Place(gap,192,100,0,0).Width==396,"dpi");
        Check(Radio.Crc(Encoding.ASCII.GetBytes("123456789"))==0x31c3,"XMODEM");
        var b=new byte[33]; b[1]=85;b[2]=16;b[26]=26;
        Check(Radio.KeyboardValue(b)==26,"keyboard incremental");
        b[3]=24;Check(Radio.KeyboardValue(b)==26,"keyboard full");
        b[26]=0;Check(Radio.KeyboardValue(b)==-1,"zero sentinel");
        b[26]=255;Check(Radio.KeyboardValue(b)==-1,"invalid percent");
        b[26]=50;b[1]=170;Check(Radio.KeyboardValue(b)==-1,"echo");
        Check(Radio.KeyboardValue(new byte[0])==-1,"truncated");
        var m=new byte[]{0,160,0,2,2,0,131,0,0};
        Check(Radio.MouseValue(m)==-1,"sleep");
        m[1]=161;m[8]=15;Check(Radio.MouseValue(m)==15,"live");
        m[7]=1;m[8]=0;Check(Radio.MouseValue(m)==0,"flat on cable");
        var d=new Reading("test");
        Check(!d.Apply(true,-1,false,10,15)&&d.Level==-1,"initial wait");
        Check(d.Apply(true,15,false,100,15),"threshold");
        Check(!d.Apply(true,15,false,110,15)&&d.Log.Count==1,"repeat suppressed");
        Check(!d.Apply(true,-1,false,200,15)&&d.Level==15&&d.Time==110&&!d.Live,"sleep cache");
        Check(!d.Apply(false,20,false,210,15)&&!d.Present&&d.Level==15,"unplug");
        Check(!d.Apply(true,14,true,230,15)&&d.Power&&d.Live,"wake charging");
        Check(!d.Apply(true,2,false,240,0),"muted");
        d.Apply(true,50,false,700000,15);
        Check(d.Log.Count==1,"retention");
        Console.WriteLine("{0} passed",count);
    }
}
