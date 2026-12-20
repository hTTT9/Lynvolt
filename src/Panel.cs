using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
namespace Lynvolt {
class Panel:Surface {
    public int Tab;
    int Hours=24,page;
    public Panel(Hub hub):base(hub,516,586){
        StartPosition=FormStartPosition.CenterScreen;
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
    }
    protected override int Hit(int x,int y){
        if(x<0||y<0||x>=W||y>=H)return 0;
        if(y<68&&x>=248&&x<410&&Tab==0)return 25;
        if(y<68)return x>=464?1:x>=418?2:0;
        if(y>=72&&y<116&&x>=22&&x<494)return x<179?3:x<336?4:5;
        if(Tab==0){
            if(h.Shown.Length==0)return y>=290&&y<338&&x>=99&&x<417?25:0;
            if(x>=22&&x<494&&y>=132&&y<378)return 10+(y-132)/82;
            if(h.Shown.Length>3&&y>=530&&x>=22&&x<330)return x<174?28:29;
            if(y>=390&&y<437&&x>=35&&x<330)return 24;
            if(y>=396&&y<436&&x>=339&&x<484)return x<410?21:22;
            if(y>=535&&x>=341)return 23;
        }
        if(Tab==1&&x>=22&&x<494){
            if(y>=134&&y<211)return 30;
            if(y>=211&&y<288)return 31;
            if(y>=365&&y<411&&x>=37&&x<477)return 40+(x-37)/88;
            if(y>=439&&y<513)return x<258?33:34;
            if(y>=526&&y<573)return 32;
        }
        if(Tab==3&&x>=22&&x<494){
            if(y>=215&&y<256)return 60+(x-22)/158;
            if(y>=292&&y<333)return 63+(x-22)/158;
            if(y>=369&&y<410)return 66+(x-22)/158;
            if(y>=445&&y<488)return 69+(x-22)/118;
            if(y>=521&&y<570)return x<258?73:74;
        }
        if(Tab==4&&x>=22&&x<494){
            if(y>=235&&y<303)return 80+(x-22)/118;
            if(y>=347&&y<390)return 84+(x-22)/158;
            if(y>=432&&y<482)return 87;
            if(y>=523&&y<572)return x<258?88:89;
        }
        if(Tab==5&&x>=22&&x<494){
            if(y>=132&&y<181)return 90+(x-22)/158;
            if(y>=523&&y<572)return 93;
        }
        if(Tab==6&&y>=188&&y<488&&x>=22&&x<494){
            int row=page*5+(y-188)/60;
            if(row<h.Listed.Count)return 100+row*5+(x<264?4:x<319?0:x<389?1:x<439?2:3);
        }
        if(Tab==6&&y>=520&&x>=22&&x<494)return x<153?26:x>360?27:93;
        if(Tab==2&&x>=40&&x<476){
            if(y>=317&&y<370)return 51;
            if(y>=415&&y<470)return 52;
            if(y>=482&&y<535)return 50;
        }
        return 0;
    }
    protected override void Clicked(int id){
        if(id>=100){
            int row=(id-100)/5,action=(id-100)%5;
            if(row>=h.Listed.Count)return;
            int k=h.Listed[row];
            if(action==4){
                if(!h.Devices[k].Visible)h.Arrange(row,0);
                h.Selected=k;Tab=0;
            }else{
                h.Arrange(row,action);
                page=h.Listed.IndexOf(k)/5;
            }
            h.RefreshTray();h.Bars.Layout();h.Bars.Refresh();h.Save();Invalidate();return;
        }
        if(id==1){Hide();return;}
        if(id==2){WindowState=FormWindowState.Minimized;return;}
        if(id>=3&&id<=5)Tab=id-3;
        if(id>=10&&id<=12){
            var slots=OverviewSlots();
            if(id-10<slots.Length)h.Selected=slots[id-10];
        }
        if(id==28||id==29){
            var shown=h.Shown;int pos=Array.IndexOf(shown,h.Selected)/3;
            int pages=(shown.Length+2)/3;
            h.Selected=shown[((pos+(id==28?-1:1)+pages)%pages)*3];
        }
        if(id==21||id==22)Hours=id==21?24:168;
        if(id==23)h.Poll(true);
        if(id==30)h.Toggle();
        if(id==33)Tab=3;
        if(id==34)Tab=4;
        if(id==24)Tab=5;
        if(id==25){Tab=6;page=0;h.Poll(true);}
        if(id==26&&page>0)page--;
        if(id==27&&(page+1)*5<h.Listed.Count)page++;
        if(id==51){h.CheckUpdates=!h.CheckUpdates;}
        if(id==52)h.Update.Check(true);
        if(id==90||id==92){
            var shown=h.Shown;
            h.Selected=shown[(Array.IndexOf(shown,h.Selected)+(id==90?-1:1)+shown.Length)%shown.Length];
        }
        if(id==91)Tab=6;
        if(id==93)Tab=0;
        if(id>=80&&id<=89){
            if(id<=83)h.Theme=id-80;
            else if(id<=86)h.Icons=id-84;
            else if(id==88)h.Theme=h.Icons=h.Transparency=0;
            else if(id==89)Tab=1;
            h.Bars.Layout();
        }
        if(id>=60&&id<=74){
            if(id<=62)h.ScreenMode=id-60;
            else if(id<=65)h.Format=id-63;
            else if(id<=68)h.Position=(id-66)*50;
            else if(id==69||id==70)h.Position=Math.Max(0,Math.Min(100,h.Position+(id==69?-5:5)));
            else if(id==71||id==72)h.Vertical=Math.Max(-8,Math.Min(8,h.Vertical+(id==71?-1:1)));
            else if(id==73){h.Position=100;h.Vertical=h.ScreenMode=h.Format=0;}
            else Tab=1;
            h.Bars.Layout();h.Bars.Scan();
        }
        if(id==31)h.Auto=!h.Auto;
        if(id==32){h.Quit();return;}
        if(id>=40&&id<=44)h.Threshold=new[]{0,5,10,15,20}[id-40];
        if(id==50)Process.Start(new ProcessStartInfo(Updates.Repo+"/releases"){UseShellExecute=true});
        h.Bars.Refresh();h.Save();Invalidate();
    }
    protected override void PaintContent(){
        g.DrawImage(logo,19,12,46,46);Txt("Lynvolt",71,33,150,25,White,true);
        if(Tab==0){
            Box(Hot==25?LineColor:Card,248,17,162,35,11);
            Txt("Мой список  ›",248,34,162,14,Mint,true,1);
        }
        if(h.Update.Available!=null)Box(Gold,473,81,8,8,4);
        if(Hot==1||Hot==2)Box(LineColor,Hot==1?464:418,15,36,36,10);
        Stroke(Soft,1.6f,430,34,442,34);Stroke(White,1.6f,477,28,488,39);Stroke(White,1.6f,488,28,477,39);
        Box(C(0x191d39),22,72,472,44,13);
        for(int i=0;i<3;i++){
            int x=25+i*156;
            if((Tab>=5?0:Tab>=3?1:Tab)==i||Hot==i+3)Box((Tab>=5?0:Tab>=3?1:Tab)==i?C(0x343960):C(0x242946),x,75,154,38,10);
            Txt(new[]{"Устройства","Настройки","О Lynvolt"}[i],x,93,154,15,(Tab>=5?0:Tab>=3?1:Tab)==i?White:Soft,true,1);
        }
        if(Tab==0)Overview();else if(Tab==1)Settings();else if(Tab==3)Placement();else if(Tab==4)StylePage();else if(Tab==5)Stats();else if(Tab==6)More();else About();
    }
    int[] OverviewSlots(){
        var shown=h.Shown;
        return shown.Skip(Array.IndexOf(shown,h.Selected)/3*3).Take(3).ToArray();
    }
    void Overview(){
        var slots=OverviewSlots();
        if(slots.Length==0){
            Txt(h.Listed.Count==0?"Поиск устройств…":"Устройства скрыты",22,255,472,22,White,true,1);
            Box(Mint,99,290,318,48,13);Txt("Выбрать устройства",99,313,318,16,Bg,true,1);return;
        }
        for(int i=0;i<slots.Length;i++){
            int k=slots[i],y=132+82*i;var d=h.Devices[k];Color c=Accent[k%3];
            Box(Hot==10+i?C(0x262b50):Card,22,y,472,74,16);
            if(h.Selected==k)using(var b=Round(22.7f,y+.7f,470.6f,72.6f,16))using(var p=new Pen(Color.FromArgb(179,c),1.4f))g.DrawPath(p,b);
            Box(Color.FromArgb(24,c),37,y+13,48,48,14); DeviceGlyph(k,46,y+22,30,c);
            Txt(d.Name,99,y+23,255,17,White,true);
            string state=h.Started?d.Status:"Поиск устройств";
            if(d.Live&&d.Power)state+="  ·  "+d.Age(Hub.Now).ToLowerInvariant();
            if(!d.Live && d.Time!=0)state+="  ·  "+d.Age(Hub.Now).ToLowerInvariant();
            Txt(state,99,y+47,266,13,d.Live?c:Soft);
            Txt(d.Percent,364,y+29,109,27,d.Live?(d.Level<=h.Threshold && !d.Power?Red:White):Soft,true,2);
            Box(LineColor,360,y+51,112,6,3);if(d.Level>=0)Box(d.Live?c:Soft,360,y+51,112*d.Level/100f,6,3);
        }
        var sel=h.Devices[h.Selected];
        Box(Card,22,389,472,133,16);
        DeviceGlyph(h.Selected,39,405,22,Accent[h.Selected%3]);
        Txt("История",71,416,100,17,White,true);Box(LineColor,169,402,149,28,8);Txt("Прогноз  ›",169,415,149,14,Mint,true,1);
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
            var col=Accent[h.Selected%3];float px=0,py=0;long prev=0;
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
        var shown=h.Shown;
        if(shown.Length>3){
            int p=Array.IndexOf(shown,h.Selected)/3;
            Box(Card,22,533,308,44,12);
            Txt("‹",22,553,60,24,Mint,true,1);
            Txt((p+1)+" / "+((shown.Length+2)/3)+"   ·   "+shown.Length+" устр.",76,554,200,14,White,true,1);
            Txt("›",269,553,60,24,Mint,true,1);
        }else{
            int count=shown.Count(k=>h.Devices[k].Live);
            Box(count==shown.Length?Mint:Gold,29,552,8,8,4);
            Txt(h.Started?"На связи "+count+" из "+shown.Length:"Поиск устройств",47,555,276,14,Soft);
        }
        Box(Hot==23?C(0x91f7ef):Mint,341,535,153,40,12);
        Txt(h.Busy?"Проверяем…":"Обновить",341,554,153,15,Bg,true,1);
    }
    void Settings(){
        Box(Card,22,134,472,154,16);
        for(int i=0;i<2;i++){
            int y=134+i*77;bool enabled=i==0?h.Compact:h.Auto;
            Txt(i==0?"Виджет на панели задач":"Запуск с Windows",40,y+25,335,17,White,true);
            Txt(i==0?(!h.Compact?"Выключен":h.Bars.Status):"При входе в систему запускать в трее",40,y+50,360,14,Soft);
            Box(enabled?Mint:LineColor,426,y+24,48,27,14);Box(enabled?Bg:Soft,enabled?450:429,y+27,21,21,11);
        }
        Stroke(LineColor,1,42,211,474,211);
        Box(Card,22,304,472,122,16);Txt("Предупреждать о низком заряде",40,334,432,17,White,true);
        for(int i=0;i<5;i++){
            int x=37+i*88;bool on=h.Threshold==i*5;Box(on?Lilac:Hot==40+i?LineColor:Bg,x,365,82,42,11);
            Txt(i==0?"Выкл":i*5+"%",x,385,82,15,on?Bg:White,true,1);
        }
        for(int i=0;i<2;i++){
            int x=22+239*i;
            Box(Hot==33+i?C(0x282e52):Card,x,440,233,72,16);
            Txt(i==0?"Положение  ›":"Оформление  ›",x+17,463,209,17,Mint,true);
            Txt(i==0?"Экран, размер, отступы":"Цвет, значки, прозрачность",x+17,488,212,14,Soft);
        }
        Box(Hot==32?C(0x43273d):Card,22,526,472,46,12);Txt("Завершить Lynvolt",22,548,472,15,Red,true,1);
    }
    void Placement(){
        Box(Card,22,130,472,52,14);
        Txt(h.Compact?"Предпросмотр":"Выключено",39,155,190,15,h.Compact?Mint:Soft,true);
        int width=h.Pins.Length==0?160:new[]{66,54,39}[h.Format]*Math.Min(4,h.Pins.Length);
        using(var b=new Bitmap(width,34)){
            using(var canvas=Graphics.FromImage(b))h.Widget.PaintStrip(canvas,1,width);
            var state=g.Save();
            using(var clip=Round(476-width,139,width,34,11)){
                g.SetClip(clip);g.DrawImage(b,476-width,139,width,34);
            }
            g.Restore(state);
        }
        string[] labels={"Панель задач","Формат","Место на свободном участке","Сдвиг по горизонтали  "+h.Position+"%     •     По вертикали  "+h.Vertical};
        string[] choices={"Основная","Вторая","Обе","С процентами","Сжато","Только числа","Слева","По центру","У часов","←  5%","5%  →","↑  1","↓  1"};
        for(int i=0;i<4;i++){
            int y=215+77*i;
            Txt(labels[i],26,y-17,467,14,Soft,true);
            int step=i==3?118:158;
            for(int j=0;j<(i==3?4:3);j++){
                int n=i*3+j,x=22+j*step;
                bool selected=i==0?h.ScreenMode==j:i==1?h.Format==j:i==2&&h.Position==50*j;
                Box(selected?Lilac:Hot==60+n?C(0x353b62):Card,x,y,step-4,40,11);
                Txt(choices[n],x,y+19,step-4,15,selected?Bg:White,true,1);
            }
        }
        Txt("При нехватке места виджет сжимается автоматически",22,504,472,13,Soft,false,1);
        Box(Card,22,525,230,44,12);Txt("Сбросить",22,546,230,16,White,true,1);
        Box(Mint,262,525,232,44,12);Txt("Готово",262,546,232,16,Bg,true,1);
    }
    bool sliding;
    void Slide(int x){
        h.Transparency=Math.Max(0,Math.Min(100,(int)Math.Round((x/scale-40)*100/436)));
        h.Bars.Layout();Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button==MouseButtons.Left&&At(e.X,e.Y)==87){
            sliding=true;Capture=true;Slide(e.X);return;
        }
        base.OnMouseDown(e);
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(sliding&&Capture){Slide(e.X);return;}
        sliding=false;base.OnMouseMove(e);
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(sliding){sliding=false;Capture=false;Slide(e.X);h.Save();return;}
        base.OnMouseUp(e);
    }
    void StylePage(){
        Box(Card,22,131,472,67,16);
        Txt("Виджет",40,164,130,17,White,true);
        int width=h.Pins.Length==0?160:new[]{66,54,39}[h.Format]*Math.Min(4,h.Pins.Length);
        using(var b=new Bitmap(width,34)){
            using(var canvas=Graphics.FromImage(b))h.Widget.PaintStrip(canvas,1,width);
            var state=g.Save();
            using(var clip=Round(476-width,147,width,34,11)){
                g.SetClip(clip);g.DrawImage(b,476-width,147,width,34);

            }
            g.Restore(state);
        }
        Txt("Палитра",26,217,450,15,Soft,true);
        for(int i=0;i<4;i++){
            int x=22+118*i;
            Box(h.Theme==i?Mint:LineColor,x,235,113,68,13);
            Box(Strip.Background(i),x+2,237,109,64,11);
            for(int j=0;j<3;j++)Box(Strip.Ink(i,j),x+30+20*j,249,13,13,6);
            Txt(new[]{"Lynvolt","Лёд","Закат","Графит"}[i],x,281,113,14,White,true,1);
        }
        Txt("Значки",26,328,450,15,Soft,true);
        for(int i=0;i<3;i++){
            int x=22+158*i;
            Box(h.Icons==i?Lilac:Card,x,347,154,42,12);
            Txt(new[]{"Устройства","Кольца","Буквы"}[i],x,367,154,15,h.Icons==i?Bg:White,true,1);
        }
        Txt("Прозрачность фона",26,418,345,16,White,true);
        Txt(h.Transparency+"%",380,418,108,16,Mint,true,2);
        int len=h.Transparency*436/100;
        Box(LineColor,40,453,436,6,3);
        if(len>5)Box(Mint,40,453,len,6,3);
        Box(Mint,30+len,446,20,20,10);
        Txt(h.Format==2?"В формате «Только числа» значки скрыты":"При 100% останутся только значки и заряд",22,494,472,14,Soft,false,1);
        Box(Card,22,525,230,44,12);Txt("Сбросить",22,546,230,16,White,true,1);
        Box(Mint,262,525,232,44,12);Txt("Готово",262,546,232,16,Bg,true,1);
    }
    void Stats(){
        Box(Card,22,132,472,46,12);
        Txt("‹",22,153,100,24,Mint,true,1);
        Txt("Мой список",180,154,156,15,White,true,1);
        Txt("›",394,153,100,24,Mint,true,1);
        var d=h.Devices[h.Selected];
        var up=new Trend(d,true);var down=new Trend(d,false);
        Box(Card,22,195,472,172,16);
        Txt(d.Name,40,220,325,17,White,true);
        Txt((d.Live?"":"~")+d.Percent,370,220,104,19,Accent[h.Selected%3],true,2);
        int limit=h.Threshold>0?h.Threshold:15;
        for(int i=0;i<3;i++){
            int y=262+i*39;
            string label=i==0?"До "+limit+"% при работе":i==1?"До разрядки при работе":"До 100% на зарядке";
            string value=i==2?up.Estimate(100-d.Level):down.Estimate(d.Level-(i==0?limit:0));
            Txt(label,40,y,246,15,Soft);
            Txt(d.Live?value:"Нет связи",275,y,199,15,i==2?Gold:Mint,true,2);
        }
        Txt("За последние 7 дней",28,394,450,16,White,true);
        for(int i=0;i<2;i++){
            Txt(i==0?"Разряд":"Заряд",28,426+29*i,100,14,Soft);
            Txt((i==0?down:up).Detail(),129,426+29*i,357,14,White,true,2);
        }
        Txt("Оценка по темпу изменения заряда без долгих пауз",22,495,472,14,Soft,false,1);
        Box(Mint,22,525,472,44,12);Txt("К устройствам",22,546,472,16,Bg,true,1);
    }
    void More(){
        Txt("Мой список",25,143,242,20,White,true);
        if(h.Listed.Count==0){
            Txt("Пока нет показаний",22,260,472,19,White,true,1);
            Txt("Подключите приёмник и разбудите устройство",22,304,472,15,Soft,false,1);
        }
        Txt("Окно",263,167,56,13,Soft,true,1);
        Txt("Виджет",319,167,70,13,Soft,true,1);
        Txt("Порядок",389,167,105,13,Soft,true,1);
        for(int i=0;i<5&&page*5+i<h.Listed.Count;i++){
            int row=page*5+i,k=h.Listed[row],y=188+i*60;
            var d=h.Devices[k];var c=Accent[k%3];
            Box(Card,22,y,472,55,13);
            DeviceGlyph(k,34,y+13,28,c);
            Txt(d.Name,72,y+17,189,15,White,true);
            Txt((d.Live||d.Level<0?"":"~")+d.Percent+"  ·  "+d.Status,72,y+38,187,12,Soft);
            for(int j=0;j<2;j++){
                int x=j==0?275:337;bool on=j==0?d.Visible:d.Pinned;
                Box(on?Mint:LineColor,x,y+12,32,31,9);
                if(on)Stroke(Bg,2.4f,x+8,y+27,x+14,y+33,x+24,y+22);
                else Stroke(Soft,2,x+10,y+27,x+22,y+27);
            }
            for(int j=0;j<2;j++){
                int x=391+j*49;
                bool ok=j==0?row>0:row<h.Listed.Count-1;
                if(ok)Box(Hot==100+row*5+2+j?LineColor:Bg,x,y+8,43,39,10);
                Txt(j==0?"↑":"↓",x,y+25,43,21,ok?White:LineColor,true,1);
            }
        }
        Txt(h.ScanFailed?"Не удалось прочитать данные Windows":"Нажмите на название, чтобы открыть историю",22,501,472,14,Soft,false,1);
        Txt("‹ Назад",22,548,131,15,page>0?Mint:Soft,true,1);
        Box(Mint,155,525,205,45,11);Txt("Готово   "+(page+1)+" / "+Math.Max(1,(h.Listed.Count+4)/5),155,547,205,15,Bg,true,1);
        Txt("Далее ›",360,548,134,15,(page+1)*5<h.Listed.Count?Mint:Soft,true,1);
    }
    void About(){
        Box(Card,22,134,472,419,21);
        g.DrawImage(logo,213,147,90,90);
        Txt("Lynvolt  "+Updates.Current,30,257,456,24,White,true,1);
        Txt("© 2026  hTTT9",32,293,452,14,Soft,true,1);
        Txt("Проверять обновления автоматически",45,343,366,16,White,true);
        Box(h.CheckUpdates?Mint:LineColor,422,330,48,27,14);
        Box(h.CheckUpdates?Bg:Soft,h.CheckUpdates?446:425,333,21,21,11);
        Txt(h.Update.Status,32,390,452,15,Lilac,true,1);
        Box(h.Update.Busy?Soft:Mint,46,417,424,50,14);
        Txt(h.Update.Busy?"Подождите…":h.Update.Available==null?"Проверить обновления":"Обновить до "+h.Update.Available.tag_name,46,441,424,16,Bg,true,1);
        Txt("Что нового на GitHub  ↗",46,506,424,16,White,true,1);
    }
}
}
