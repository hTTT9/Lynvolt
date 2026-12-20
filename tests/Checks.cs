using System;
using System.Text;
using System.Linq;
using Lynvolt;
class Checks {
    static int count;
    static void Check(bool ok,string label){
        if(!ok)throw new Exception(label);
        count++;Console.WriteLine("OK "+label);
    }
    [STAThread] static void Main(){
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
        var hub=new Hub(true);
        var alerts=new System.Collections.Generic.List<string>();
        long now=Hub.Now;
        hub.LoadRows(new[]{"15\t1\t0\t0\t2","P\t1\t"+(now-60)+"\t35"});
        Check(hub.Selected==2&&hub.Devices[1].Log.Count==1,"legacy data");
        var first=new SystemBattery{Id="a",Name="Same",Level=19};
        var second=new SystemBattery{Id="b",Name="Same",Level=50};
        for(int i=0;i<=7;i++){
            first.Level=19-i;second.Level=50+i;
            hub.Merge(i%2==0?new[]{first,second,first}:new[]{second,first},now-600+i*60,alerts);
        }
        Check(hub.Devices.Count==5&&hub.Devices[3].Level==12&&hub.Devices[4].Level==57,"same names and reordered discovery");
        Check(alerts.Count==1,"low charge alert once");
        Check(new Trend(hub.Devices[3],false).Points==7&&new Trend(hub.Devices[4],true).Points==7,"independent predictions");
        hub.Arrange(4,1);hub.Arrange(4,2);hub.Arrange(3,2);hub.Arrange(0,0);
        hub.Selected=4;
        Check(hub.Pins.SequenceEqual(new[]{1,4,2}),"widget order and hidden device");
        var copy=new Hub(true);copy.LoadRows(hub.Serialize());
        Check(copy.Selected==4&&copy.Pins.SequenceEqual(hub.Pins)&&copy.Shown.SequenceEqual(hub.Shown),"persist order");
        Check(copy.Devices[4].Log.SequenceEqual(hub.Devices[4].Log),"persist history");
        copy.Merge(new[]{first},now-30,alerts);
        Check(!copy.Devices[4].Live&&copy.Devices[4].Level==57,"offline cache");
        second.Name="Renamed";copy.Merge(new[]{second},now,alerts);
        Check(copy.Devices.Count==5&&copy.Devices[4].Name=="Renamed"&&copy.Devices[4].Log.Count==8,"reconnect renamed device");
        foreach(int k in copy.Shown)copy.Arrange(copy.Order.IndexOf(k),0);
        Check(copy.Shown.Length==0&&copy.Pins.Length==0,"empty selection");
        copy.Arrange(2,1);Check(copy.Selected==4&&copy.Pins.Single()==4,"restore single pin");
        Check(Dock.Place(gap,96,0,0,0,1).Width==66&&Dock.Place(gap,96,0,0,0,5).Width==330,"variable width");
        Check(Radio.Identify("046d:c548",new ushort[]{2,0xff00,20,20,0})==Radio.Family.Logitech,"Bolt HID++ long report");
        Check(Radio.Identify("046d:c548",new ushort[]{2,1,20,20,0})==Radio.Family.None,"ignore ordinary HID interfaces");
        Check(Radio.Identify("046d:ffff",new ushort[]{2,0xff00,20,20,0})==Radio.Family.None,"reject unknown PID");
        Check(Radio.Identify("37b0:000e",new ushort[]{0,65535,0,0,65})==Radio.Family.DriverCore,"Aurora interface");
        Check(Radio.Identify("0c45:fdfd",new ushort[]{1,0xff80,33,33,0})==Radio.Family.Sonix,"Sonix interface");
        Check(Radio.Identify("03f0:02cc",new ushort[]{1,0x1c0,65,65,0})==Radio.Family.Cloud,"Cloud III S interface");
        var cloud=new byte[]{12,2,3,1,0,6,87};
        Check(Radio.CloudLevel(cloud)==87,"Cloud wireless reply");
        cloud[6]=255;Check(Radio.CloudLevel(cloud)<0,"Cloud offline");
        cloud[6]=0;Check(Radio.CloudLevel(cloud)<0,"Cloud echo");
        cloud[6]=42;cloud[5]=13;Check(Radio.CloudLevel(cloud)<0,"ignore unrelated opcode");
        Check(Radio.CloudLevel(new byte[6])<0,"truncated headset report");
        var logi=Radio.Logitech(2,q=>{
            var r=new byte[20];Array.Copy(q,r,4);
            if(q[1]!=2||q[0]!=17)throw new Exception("bad slot or report");
            if(q[2]==0&&q[4]==16&&q[5]==4)r[4]=7;
            else if(q[2]==7&&q[3]<16)r[5]=2;
            else if(q[2]==7&&q[3]>>4==1){r[4]=73;r[6]=1;}
            else if(q[2]==0&&q[5]==5)r[4]=4;
            else if(q[2]==4&&q[3]<16)r[4]=5;
            else if(q[2]==4)Encoding.ASCII.GetBytes("Glide").CopyTo(r,4);
            return r;
        });
        Check(logi!=null&&logi.Level==73&&logi.Power&&logi.Name=="Glide","HID++ unified battery and device name");
        Check(Radio.Logitech(1,q=>null)==null,"no receiver reply");
        Check(Radio.Logitech(1,q=>{var r=(byte[])q.Clone();r[1]=2;return r;})==null,"wrong receiver slot");
        var legacy=Radio.Logitech(1,q=>{
            var r=new byte[20];Array.Copy(q,r,4);
            if(q[2]==0&&q[4]==16&&q[5]==0)r[4]=11;
            if(q[2]==11)r[4]=62;
            return r;
        });
        Check(legacy.Level==62&&!legacy.Power,"HID++ battery 1000 fallback");
        logi.Id="usb:Logitech:test";
        hub.Merge(null,now,alerts,new System.Collections.Generic.List<SystemBattery>{logi});
        Check(hub.Devices.Last().Power&&hub.Devices.Last().Level==73,"USB independent of system scan");
        hub.Devices[0].Pending=true;hub.Devices[0].Visible=false;
        var clean=new Hub(true);clean.LoadRows(hub.Serialize());
        Check(!clean.Listed.Contains(0)&&clean.Listed.Contains(5),"pending profiles stay hidden");
        Console.WriteLine("{0} passed",count);
    }
}
