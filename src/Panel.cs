using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
namespace Lynvolt {
class Panel:Surface {
    public int Tab;
    int Hours=24;
    public Panel(Hub hub):base(hub,516,586){
        StartPosition=FormStartPosition.CenterScreen;
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
    }
    protected override int Hit(int x,int y){
        if(x<0||y<0||x>=W||y>=H)return 0;
        if(y<68)return x>=464?1:x>=418?2:0;
        if(y>=72&&y<116&&x>=22&&x<494)return x<179?3:x<336?4:5;
        if(Tab==0){
            if(x>=22&&x<494&&y>=132&&y<378)return 10+(y-132)/82;
            if(y>=396&&y<436&&x>=339&&x<484)return x<410?21:22;
            if(y>=535&&x>=341)return 23;
        }
        if(Tab==1&&x>=22&&x<494){
            if(y>=134&&y<211)return 30;
            if(y>=211&&y<288)return 31;
            if(y>=365&&y<411&&x>=37&&x<477)return 40+(x-37)/88;
            if(y>=526&&y<573)return 32;
        }
        if(Tab==2&&x>=66&&x<450&&y>=425&&y<484)return 50;
        return 0;
    }
    protected override void Clicked(int id){
        if(id==1){Hide();return;}
        if(id==2){WindowState=FormWindowState.Minimized;return;}
        if(id>=3&&id<=5)Tab=id-3;
        if(id>=10&&id<=12)h.Selected=id-10;
        if(id==21||id==22)Hours=id==21?24:168;
        if(id==23)h.Poll(true);
        if(id==30)h.Toggle();
        if(id==31)h.Auto=!h.Auto;
        if(id==32){h.Quit();return;}
        if(id>=40&&id<=44)h.Threshold=new[]{0,5,10,15,20}[id-40];
        if(id==50)Process.Start(new ProcessStartInfo("https://github.com/hTTT9"){UseShellExecute=true});
        h.Save();Invalidate();
    }
    protected override void PaintContent(){
        g.DrawImage(logo,19,12,46,46);Txt("Lynvolt",71,33,150,25,White,true);
        if(Hot==1||Hot==2)Box(LineColor,Hot==1?464:418,15,36,36,10);
        Stroke(Soft,1.6f,430,34,442,34);Stroke(White,1.6f,477,28,488,39);Stroke(White,1.6f,488,28,477,39);
        Box(C(0x191d39),22,72,472,44,13);
        for(int i=0;i<3;i++){
            int x=25+i*156;
            if(Tab==i||Hot==i+3)Box(Tab==i?C(0x343960):C(0x242946),x,75,154,38,10);
            Txt(new[]{"Устройства","Настройки","О Lynvolt"}[i],x,93,154,15,Tab==i?White:Soft,true,1);
        }
        if(Tab==0)Overview();else if(Tab==1)Settings();else About();
    }
    void Overview(){
        for(int i=0;i<3;i++){
            int y=132+82*i;var d=h.Devices[i];Color c=Accent[i];
            Box(Hot==10+i?C(0x262b50):Card,22,y,472,74,16);
            if(h.Selected==i)using(var b=Round(22.7f,y+.7f,470.6f,72.6f,16))using(var p=new Pen(Color.FromArgb(179,c),1.4f))g.DrawPath(p,b);
            Box(Color.FromArgb(24,c),37,y+13,48,48,14); DeviceGlyph(i,46,y+22,30,c);
            Txt(d.Name,99,y+23,278,17,White,true);
            string state=h.Started?d.Status:"Поиск устройств";
            if(!d.Live && d.Time!=0)state+="  ·  "+d.Age(Hub.Now).ToLowerInvariant();
            Txt(state,99,y+47,266,13,d.Live?c:Soft);
            Txt(d.Percent,364,y+29,109,27,d.Live?(d.Level<=h.Threshold && !d.Power?Red:White):Soft,true,2);
            Box(LineColor,360,y+51,112,6,3);if(d.Level>=0)Box(d.Live?c:Soft,360,y+51,112*d.Level/100f,6,3);
        }
        var sel=h.Devices[h.Selected];
        Box(Card,22,389,472,133,16);
        DeviceGlyph(h.Selected,39,405,22,Accent[h.Selected]);
        Txt("История заряда",71,416,255,17,White,true);
        for(int i=0;i<2;i++){
            int x=342+i*69;bool active=Hours==(i==0?24:168);
            if(active||Hot==21+i)Box(active?C(0x393d67):LineColor,x,402,65,28,8);
            Txt(i==0?"24 ч":"7 дн",x,415,65,13,active?White:Soft,true,1);
        }
        var start=Hub.Now-Hours*3600;var log=sel.Log.Where(a=>a.Item1>=start).ToList();
        if(log.Count<2){
            Txt("График появится после второго замера",37,468,442,15,Soft,false,1);
        }else{
            for(int j=0;j<=2;j++){
                Stroke(LineColor,1,72,443+j*23,472,443+j*23);
                Txt((100-50*j)+"%",32,442+j*23,34,11,Soft,false,2);
            }
            var col=Accent[h.Selected];float px=0,py=0;long prev=0;
            foreach(var m in log){
                float x=72+400f*(m.Item1-start)/(Hours*3600),y=489-.46f*m.Item2;
                if(prev>0 && m.Item1-prev<=750)Stroke(col,2.4f,px,py,x,py,x,y);
                else Box(col,x-2,y-2,4,4,2);
                px=x;py=y;prev=m.Item1;
            }
            Box(col,px-3,py-3,6,6,3);
            Txt(Hours==24?"Сутки назад":"Неделю назад",72,503,140,12,Soft);
            Txt("Сейчас",354,503,118,12,Soft,false,2);
        }
        int count=h.Devices.Count(d=>d.Live);
        Box(count==3?Mint:Gold,29,552,8,8,4);
        Txt(h.Started?("На связи "+count+" из 3  ·  "+new DateTime(h.LastPoll*TimeSpan.TicksPerSecond,DateTimeKind.Utc).ToLocalTime().ToString("HH:mm:ss")):"Проверяем приёмники",47,555,276,14,Soft);
        Box(Hot==23?C(0x91f7ef):Mint,341,535,153,40,12);
        Txt(h.Busy?"Проверяем…":"Обновить",341,554,153,15,Bg,true,1);
    }
    void Settings(){
        Box(Card,22,134,472,154,16);
        for(int i=0;i<2;i++){
            int y=134+i*77;bool enabled=i==0?h.Compact:h.Auto;
            Txt(i==0?"Компактный виджет":"Запуск с Windows",40,y+25,335,17,White,true);
            Txt(i==0?"Перетащите полоску в удобное место":"При входе в систему запускать в трее",40,y+50,360,14,Soft);
            Box(enabled?Mint:LineColor,426,y+24,48,27,14);Box(enabled?Bg:Soft,enabled?450:429,y+27,21,21,11);
        }
        Stroke(LineColor,1,42,211,474,211);
        Box(Card,22,304,472,122,16);Txt("Предупреждать о низком заряде",40,334,432,17,White,true);
        for(int i=0;i<5;i++){
            int x=37+i*88;bool on=h.Threshold==i*5;Box(on?Lilac:Hot==40+i?LineColor:Bg,x,365,82,42,11);
            Txt(i==0?"Выкл":i*5+"%",x,385,82,15,on?Bg:White,true,1);
        }
        Txt("Опрос каждую минуту. Пока устройство спит,",35,460,446,15,Soft);
        Txt("проверяем приёмник каждые 10 секунд.",35,484,446,15,Soft);
        Box(Hot==32?C(0x43273d):Card,22,526,472,46,12);Txt("Завершить Lynvolt",22,548,472,15,Red,true,1);
    }
    void About(){
        Box(Card,22,134,472,420,21);
        using(var clip=Round(22,134,472,420,21)){
            var saved=g.Save();g.SetClip(clip);
            for(int j=0;j<7;j++){
                using(var p=new Pen(Color.FromArgb(48-j*5,j%2==0?Lilac:Mint),1.4f))
                    g.DrawEllipse(p,158-24*j,167-15*j,200+48*j,124+30*j);
            }
            g.Restore(saved);
        }
        g.DrawImage(logo,196,165,124,124);
        Txt("Lynvolt",34,324,448,34,White,true,1);
        Txt("Версия 3.0.0",34,360,448,15,Lilac,true,1);
        Txt("Монитор заряда беспроводных устройств",28,396,460,16,Soft,false,1);
        Box(Hot==50?C(0x91f7ef):Mint,66,425,384,56,15);
        Txt("github.com/hTTT9   ↗",66,452,384,18,Bg,true,1);
        Txt("© 2026  hTTT9",34,519,448,14,Soft,true,1);
    }
}
}
