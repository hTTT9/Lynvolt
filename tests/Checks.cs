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
        var sample=new Reading("history");
        sample.Apply(true,1,false,10,0);
        sample.Apply(true,38,true,1200,0);
        Check(new Trend(sample,true).Points==0,"ignore offline jump");
        for(int i=1;i<=6;i++)sample.Apply(true,38+i,true,1200+60*i,0);
        for(int i=1;i<=5;i++)sample.Apply(true,44-i,false,1560+120*i,0);
        var up=new Trend(sample,true);var down=new Trend(sample,false);
        Check(up.Runs==1&&up.Points==6&&up.Seconds==360,"charge sample");
        Check(down.Runs==1&&down.Points==5&&down.Seconds==600,"discharge sample");
        Check(up.Estimate(30).Contains("30")&&down.Estimate(30).Contains("1 ч"),"estimate");
        Check(Dock.Offset(60,0,-20,4,100,2).Equals(new System.Drawing.Point(40,2)),"drag scale");
        Check(Dock.Offset(60,0,500,-30,100,1).Equals(new System.Drawing.Point(100,-8)),"drag limits");
        Check(Dock.Offset(60,0,10,0,0,1).X==60,"no room");
        Check(Radio.MouseValue(new byte[]{0,161,0,2,2,0,131,1,37})==37,"Maya X USB capture");
        Check(SystemBattery.Valid(3,1,0)&&SystemBattery.Valid(3,1,100),"system battery range");
        Check(!SystemBattery.Valid(3,1,255)&&!SystemBattery.Valid(4,2,70),"system battery sentinel");
        var release=new Updates.Release{tag_name="v3.10.0"};
        Check(Updates.Parse(release)>new Version(3,9,9),"numeric release order");
        foreach(string tag in new[]{"3.4.0","v3.4.0-beta","v3.4","v3.4.0.1"}){
            release.tag_name=tag;bool bad=false;
            try{Updates.Parse(release);}catch(System.IO.InvalidDataException){bad=true;}
            Check(bad,"reject "+tag);
        }
        var asset=new Updates.Asset{size=3,digest="sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"};
        Check(Updates.Matches(asset,Encoding.ASCII.GetBytes("abc")),"release digest");
        Check(!Updates.Matches(asset,Encoding.ASCII.GetBytes("abd")),"tampered download");
        Console.WriteLine("{0} passed",count);
    }
}
