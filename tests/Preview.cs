using System;
using Lynvolt;
class Preview {
    [STAThread] static void Main(){
        var h=new Hub(true);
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
        h.Window.Tab=2;h.Window.Render("assets/updates.png");
        h.Window.Tab=4;h.Window.Render("assets/style.png");
    }
}
