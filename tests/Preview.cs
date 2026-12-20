using System;
using Lynvolt;
class Preview {
    [STAThread] static void Main(){
        var h=new Hub(true);
        h.Devices[0].Name="Orbit Headset";
        h.Devices[1].Name="Glide Mouse";
        h.Devices[2].Name="Pulse Keyboard";
        long now=Hub.Now;
        for(int i=0;i<3;i++){
            int final=new[]{76,54,23}[i];
            for(int j=0;j<=288;j++){
                int level=j<100?65-j/2:j<137?15+2*(j-100):89-(89-final)*(j-137)/151;
                h.Devices[i].Apply(true,level,false,now-300*(288-j),15);
            }
        }
        h.Selected=1;h.Started=true;h.LastPoll=now;h.Update.Status="Установлена последняя версия";
        h.Window.Render("assets/dashboard.png");
        var alerts=new System.Collections.Generic.List<string>();
        for(int i=0;i<31;i++){
            h.Merge(new[]{new SystemBattery{Id="sample1",Name="Echo Buds",Level=84-i},
                new SystemBattery{Id="usb:demo",Name="Nova Mouse",Level=62+i}},now-(30-i)*300,alerts);
        }
        h.Arrange(3,1);h.Arrange(3,2);h.Arrange(3,1);
        h.Selected=3;
        h.Window.Tab=6;h.Window.Render("assets/list.png");
        h.Window.Tab=5;h.Window.Render("dist/forecast.png");
        h.Window.Tab=0;h.Window.Render("dist/extra.png");
        h.Window.Tab=2;h.Window.Render("assets/updates.png");
        h.Window.Tab=4;h.Window.Render("assets/style.png");
    }
}
