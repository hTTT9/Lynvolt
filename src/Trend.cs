using System;
namespace Lynvolt {
class Trend {
    public int Runs,Points;
    public long Seconds;
    public Trend(Reading d,bool charging){
        // A reversal ends a run. Ignore sparse observations and isolated jumps.
        int sign=charging?1:-1,points=0;
        long duration=0,flat=0;
        for(int i=1;i<=d.Log.Count;i++){
            bool end=i==d.Log.Count;
            long dt=end?0:d.Log[i].Item1-d.Log[i-1].Item1;
            int delta=end?0:sign*(d.Log[i].Item2-d.Log[i-1].Item2);
            if(dt<=0||dt>750||delta<0||delta>10||(delta==0&&flat+dt>1800)){
                if(points>=3&&duration>=120){Runs++;Seconds+=duration;Points+=points;}
                points=0;duration=flat=0;
            }else if(delta==0){if(points>0)flat+=dt;}
            else{
                duration+=flat+dt;flat=0;points+=delta;
            }
        }
    }
    public string Estimate(int change){
        if(change<=0)return "Уже достигнуто";
        if(Points<5)return "Мало данных";
        long min=Math.Max(1,(long)Math.Round(change*(double)Seconds/Points/60));
        return "≈ "+(min>=60?min/60+" ч ":"")+(min%60)+" мин";
    }
    public string Detail(){
        return Points==0?"Пока нет устойчивой серии":Runs+" сер.  ·  "+Points+" п. п.  ·  "+(Points*3600.0/Seconds).ToString("0.#")+" %/ч";
    }
}
}
