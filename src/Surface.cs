using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Linq;
using System.Reflection;

namespace Lynvolt {
abstract class Surface : Form {
    protected Hub h;
    protected float scale;
    protected Graphics g;
    protected int W,H;
    protected static readonly Color Bg=C(0x10132a),Card=C(0x1b2040),LineColor=C(0x303657),White=C(0xf6f7ff),Soft=C(0xa6b1d1),
         Mint=C(0x67e4da),Lilac=C(0xaaa6ff),Gold=C(0xffda77),Red=C(0xff958b);
    protected static Color[] Accent={Mint,Lilac,Gold};
    protected static Color C(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
    protected Point hover=new Point(-1,-1);
    Point dragFrom,origin;
    bool moving;
    int pressed;
    protected static Image logo=Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("mark.png"));
    protected Surface(Hub hub,int width,int height){
        h=hub;W=width;H=height;
        using(var gx=Graphics.FromHwnd(IntPtr.Zero))scale=gx.DpiX/96f;
        scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-20f)/H,(Screen.PrimaryScreen.WorkingArea.Width-16f)/W));
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text="Lynvolt";BackColor=Bg;DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;
        ClientSize=new Size((int)Math.Round(W*scale),(int)Math.Round(H*scale));
        using(var shape=Round(0,0,Width,Height,scale*(height>100?22:14)))Region=new Region(shape);
        KeyPreview=true;
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Hide();if(e.KeyCode==Keys.F5)h.Poll(true);};
    }
    protected abstract void PaintContent();
    protected abstract int Hit(int x,int y);
    protected abstract void Clicked(int id);
    protected virtual void DragEnd(){}
    protected int At(int x,int y){return Hit((int)(x/scale),(int)(y/scale));}
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        pressed=At(e.X,e.Y);dragFrom=MousePosition;origin=Location;Capture=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        var pos=MousePosition;int dx=pos.X-dragFrom.X,dy=pos.Y-dragFrom.Y;
        if(Capture && e.Button==MouseButtons.Left && (pressed==0 || H<100) && (moving||Math.Abs(dx)+Math.Abs(dy)>5)){
            moving=true;var a=Screen.FromPoint(pos).WorkingArea;
            Location=new Point(Math.Max(a.Left,Math.Min(origin.X+dx,a.Right-Width)),Math.Max(a.Top,Math.Min(origin.Y+dy,a.Bottom-Height)));return;
        }
        hover=new Point((int)(e.X/scale),(int)(e.Y/scale));
        Cursor=At(e.X,e.Y)>0?Cursors.Hand:Cursors.SizeAll;Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        Capture=false;
        if(moving){moving=false;DragEnd();return;}
        if(e.Button==MouseButtons.Right){h.Open(1);return;}
        if(e.Button==MouseButtons.Left && pressed>0 && At(e.X,e.Y)==pressed)Clicked(pressed);
    }
    protected override void OnMouseLeave(EventArgs e){hover=new Point(-1,-1);Invalidate();}
    protected int Hot {get{return Hit(hover.X,hover.Y);}}
    protected override void OnPaint(PaintEventArgs e){Draw(e.Graphics,scale);}
    public void Render(string path){
        using(var b=new Bitmap(W,H))using(var canvas=Graphics.FromImage(b)){Draw(canvas,1);b.Save(path,System.Drawing.Imaging.ImageFormat.Png);}
    }
    protected void Draw(Graphics graphics,float k){
        g=graphics;g.ScaleTransform(k,k);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        int opacity=H<100?255*(100-h.Transparency)/100:255;
        if(opacity>0)Box(H<100?Color.FromArgb(opacity,Strip.Background(h.Theme)):Bg,0,0,W,H,H<100?11:22);
        PaintContent();
        if(opacity>0)using(var shape=Round(.5f,.5f,W-1,H-1,H<100?11:22))using(var p=new Pen(Color.FromArgb(opacity,C(0x393e60))))g.DrawPath(p,shape);
    }
    protected static GraphicsPath Round(float x,float y,float w,float h,float r){
        var p=new GraphicsPath(); float d=Math.Min(Math.Min(w,h),2*r);
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    protected void Box(Color c,float x,float y,float w,float height,float r){
        if(w<=0||height<=0)return;
        using(var b=new SolidBrush(c))using(var shape=Round(x,y,w,height,r))g.FillPath(b,shape);
    }
    protected void Stroke(Color c,float width,params float[] coords){
        using(var p=new Pen(c,width)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            var pts=new PointF[coords.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=new PointF(coords[i*2],coords[i*2+1]);g.DrawLines(p,pts);}
    }
    protected void Txt(string text,float x,float y,float width,float size,Color color,bool bold=false,int align=0){
        using(var font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(color))
        using(var f=new StringFormat(StringFormat.GenericTypographic)){
            f.Alignment=(StringAlignment)align;f.LineAlignment=StringAlignment.Center;f.FormatFlags=StringFormatFlags.NoWrap;f.Trimming=StringTrimming.EllipsisCharacter;
            g.DrawString(text,font,brush,new RectangleF(x,y-size,width,size*2),f);
        }
    }
    protected string Badge(int i){
        var key=h.Devices[i].Key;
        return (key!=null&&key.StartsWith("usb:")?"U":"W")+(i-2);
    }
    protected void DeviceGlyph(int i,float x,float y,float size,Color c){
        if(i>=3){Txt(Badge(i),x,y+size/2,size,size*.53f,c,true,1);return;}
        var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/32,size/32);
        using(var p=new Pen(c,2.2f)){
            if(i==0){
                g.DrawArc(p,4,4,24,24,180,180);
                foreach(int u in new[]{4,22})using(var b=Round(u,15,6,12,2))g.DrawPath(p,b);
            } else if(i==1){
                using(var b=Round(7,2,18,28,9))g.DrawPath(p,b);Stroke(c,2.4f,16,8,16,13);
            } else {
                using(var b=Round(1,6,30,20,3))g.DrawPath(p,b);
                for(int u=6;u<28;u+=5)for(int v=11;v<=16;v+=5)Box(c,u-1,v-1,2.5f,2.5f,1);
                Stroke(c,2.2f,10,21,22,21);
            }
        }g.Restore(st);
    }
}
class Strip:Surface {
    static readonly Color[][] Colors={Accent,new[]{C(0x71dfff),C(0x89acff),C(0xacfffc)},new[]{C(0xff9a87),C(0xffb7e5),C(0xffdc87)},new[]{White,White,White}};
    public static Color Background(int n){return new[]{Bg,C(0x082b40),C(0x392136),C(0x17181c)}[n];}
    public static Color Ink(int n,int i){return Colors[n][i];}
    public Strip(Hub hub):base(hub,198,34){}
    int[] cells;
    public void PaintStrip(Graphics canvas,float factor,int width,int[] slots=null){
        cells=slots??h.Pins.Take(4).ToArray();
        W=(int)Math.Round(width/factor);
        canvas.Clear(Color.Transparent);Draw(canvas,factor);
    }
    protected override int Hit(int x,int y){return 0;}
    protected override void Clicked(int id){}
    protected override void PaintContent(){
        var ids=cells??h.Pins;
        if(ids.Length==0){Txt("Нет устройств",0,16,W,14,Soft,true,1);return;}
        int cell=W/ids.Length;
        bool small=cell<48,full=cell>60;
        for(int i=0;i<ids.Length;i++){
            int k=ids[i],x=cell*i;
            var d=h.Devices[k];var c=d.Live?Ink(h.Theme,k%3):Soft;
            if(i>0)Stroke(Color.FromArgb(255*(100-h.Transparency)/100,LineColor),1,x,9,x,25);
            int start=small?0:full?23:21;
            if(!small){
                if(h.Icons==0)DeviceGlyph(k,x+5,8,18,c);
                else if(h.Icons==1){
                    using(var pen=new Pen(LineColor,3))g.DrawEllipse(pen,x+6,10,14,14);
                    using(var pen=new Pen(c,3))g.DrawArc(pen,x+6,10,14,14,-90,Math.Max(1,d.Level*3.6f));
                }else Txt(k<3?new[]{"Н","М","К"}[k]:Badge(k),x+3,16,20,13,c,true,1);
            }
            string value=d.Level<0?"–":(d.Live?"":"~")+d.Level+(full?"%":"");
            Txt(value,x+start,16,cell-start,value.Length>4?11:value.Length==4?12:14,d.Live&&!d.Power&&d.Level<=h.Threshold?Red:small?c:White,true,1);
            if(d.Power)Stroke(Gold,2,x+cell/2-5,29,x+cell/2+5,29);
        }
    }
}
}
