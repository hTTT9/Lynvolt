using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Lynvolt {
class Dock : NativeWindow {
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr w,IntPtr after,int x,int y,int width,int height,uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr w);
    [DllImport("user32.dll")] static extern bool ValidateRect(IntPtr w,IntPtr r);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(
        IntPtr window,IntPtr dest,IntPtr position,ref Size size,IntPtr source,ref Point origin,
        uint colorKey,ref Blend blend,uint flags);
    [StructLayout(LayoutKind.Sequential)]
    struct Blend {public byte Operation,Flags,Opacity,AlphaFormat;}
    Hub h;
    [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr w);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    bool down,drag;
    Point start;
    int startX,startY,room,alpha=-1;
    Rectangle last;
    int[] cells=new int[0];
    int offset;
    int[] previousPins=new int[0];
    long nextPage;
    public void ShowCells(int[] pins,int count){
        if(!previousPins.SequenceEqual(pins)||cells.Length!=count){
            previousPins=pins;offset=0;nextPage=Hub.Now+12;
        }else if(pins.Length<=count)offset=0;
        else if(Hub.Now>=nextPage&&!down&&!last.IsEmpty){
            offset=(offset+count)%pins.Length;nextPage=Hub.Now+12;
        }
        if(nextPage==0)nextPage=Hub.Now+12;
        var current=Enumerable.Range(0,count).Select(i=>pins[(offset+i)%pins.Length]).ToArray();
        if(!cells.SequenceEqual(current)){cells=current;alpha=-1;}
    }
    float scale;
    public Dock(Hub owner){h=owner;}
    public void Close(){if(Handle!=IntPtr.Zero)DestroyHandle();last=Rectangle.Empty;}
    public static Rectangle Place(Rectangle gap,int dpi,int position,int vertical,int mode,int count=3){
        double k=Math.Min(dpi/96.0,(gap.Height-2)/34.0);
        if(k<.65)return Rectangle.Empty;
        foreach(int cell in new[]{66,54,39}.Skip(mode)){
            int width=cell*count;
            int w=(int)Math.Round(width*k),height=(int)Math.Round(34*k),pad=(int)Math.Round(5*k);
            int room=gap.Width-w-pad*2;
            if(room<0)continue;
            int y=Math.Max(0,Math.Min(gap.Height-height,(gap.Height-height)/2+(int)Math.Round(vertical*k)));
            return new Rectangle(gap.X+pad+room*position/100,y,w,height);
        }
        return Rectangle.Empty;
    }
    public bool Attach(Bar bar,Rectangle rect,Rectangle gap){
        if(rect.IsEmpty){Close();return false;}
        if(Handle!=IntPtr.Zero&&GetParent(Handle)!=bar.Handle)Close();
        if(Handle==IntPtr.Zero){
            last=Rectangle.Empty;
            CreateHandle(new CreateParams{Parent=bar.Handle,Style=0x44000000,ExStyle=0x08080000,Caption="Lynvolt.Dock"});
        }
        if(GetParent(Handle)!=bar.Handle){Close();return false;}
        room=gap.Width-rect.Width-2*(int)Math.Round(5*Math.Min(bar.Dpi/96.0,(gap.Height-2)/34.0));
        if(alpha!=h.Transparency||last!=rect||!Bar.IsWindowVisible(Handle)){
            last=rect;scale=rect.Height/34f;
            alpha=h.Transparency;
            if(!SetWindowPos(Handle,IntPtr.Zero,rect.X,rect.Y,rect.Width,rect.Height,0x50)){Close();return false;}
            if(!Present()){Close();return false;}
        }
        return true;
    }
    public void Refresh(){if(Handle!=IntPtr.Zero&&!Present())Close();}
    bool Present(){
        // Premultiplied pixel alpha keeps text and icons independent of the backdrop.
        using(var bmp=new Bitmap(last.Width,last.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
            using(var canvas=Graphics.FromImage(bmp))h.Widget.PaintStrip(canvas,scale,last.Width,cells.Length==0?null:cells);
            var dc=CreateCompatibleDC(IntPtr.Zero);
            if(dc==IntPtr.Zero)return false;
            IntPtr bitmap=IntPtr.Zero,old=IntPtr.Zero;
            try{
                bitmap=bmp.GetHbitmap(Color.FromArgb(0));
                old=SelectObject(dc,bitmap);
                if(old==IntPtr.Zero)return false;
                var size=last.Size;var origin=Point.Empty;
                var blend=new Blend{Opacity=255,AlphaFormat=1};
                return UpdateLayeredWindow(Handle,IntPtr.Zero,IntPtr.Zero,ref size,dc,ref origin,0,ref blend,2);
            }finally{
                if(old!=IntPtr.Zero)SelectObject(dc,old);
                if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
                DeleteDC(dc);
            }
        }
    }
    public static Point Offset(int x,int y,int dx,int dy,int room,float scale){
        int next=room<=0?x:x+(int)Math.Round(dx*100.0/room);
        return new Point(Math.Max(0,Math.Min(100,next)),Math.Max(-8,Math.Min(8,y+(int)Math.Round(dy/scale))));
    }
    Point Pointer(IntPtr packed){
        long v=packed.ToInt64();
        return new Point(last.X+(short)v,last.Y+(short)(v>>16));
    }
    protected override void WndProc(ref Message m){
        switch(m.Msg){
            case 0x21:m.Result=(IntPtr)3;return;
            case 0x14:m.Result=(IntPtr)1;return;
            case 0x20:Cursor.Current=Cursors.Hand;m.Result=(IntPtr)1;return;
            case 15:
                ValidateRect(Handle,IntPtr.Zero);
                return;
            case 0x201:
                down=true;drag=false;start=Pointer(m.LParam);
                startX=h.Position;startY=h.Vertical;SetCapture(Handle);return;
            case 0x200:
                if(!down)return;
                Point current=Pointer(m.LParam);
                int dx=current.X-start.X,dy=current.Y-start.Y;
                if(!drag&&Math.Abs(dx)+Math.Abs(dy)<4)return;
                drag=true;
                var pos=Offset(startX,startY,dx,dy,room,scale);
                h.Position=pos.X;h.Vertical=pos.Y;
                h.Bars.Layout();h.Window.Invalidate();return;
            case 0x215:
                if(down&&drag)h.Save();
                down=false;return;
            case 0x202:
                if(!down)return;
                down=false;ReleaseCapture();
                if(drag){h.Save();return;}
                if(cells.Length>0){
                    int slot=Math.Min(cells.Length-1,((int)m.LParam&65535)*cells.Length/Math.Max(1,last.Width));
                    h.Selected=cells[slot];h.Open(0);
                }
                return;
            case 0x205:h.Open(3);return;
            case 0x208:h.Poll(true);return;
        }
        base.WndProc(ref m);
    }
}
class Docks {
    Hub h;
    Dictionary<IntPtr,Dock> children=new Dictionary<IntPtr,Dock>();
    List<Bar> bars=new List<Bar>();
    bool busy,closed;
    public string Status="Поиск панели задач…";
    public Docks(Hub owner){h=owner;}
    public void Close(){
        closed=true;foreach(var d in children.Values)d.Close();children.Clear();
    }
    public void Refresh(){foreach(var d in children.Values)d.Refresh();}
    public void Layout(){
        if(closed)return;
        var keep=new HashSet<IntPtr>();
        var pins=h.Pins;
        if(h.Compact&&pins.Length>0)foreach(var b in bars){
            if(h.ScreenMode!=2&&b.Primary!=(h.ScreenMode==0))continue;
            Dock d;
            if(!children.TryGetValue(b.Handle,out d))children[b.Handle]=d=new Dock(h);
            try{
                for(int n=Math.Min(pins.Length,Math.Max(1,b.Bounds.Width/24));n>0&&!keep.Contains(b.Handle);n--)
                foreach(var gap in b.Gaps){
                    var rect=Dock.Place(gap,b.Dpi,h.Position,h.Vertical,h.Format,n);
                    if(rect.IsEmpty)continue;
                    d.ShowCells(pins,n);
                    if(d.Attach(b,rect,gap))keep.Add(b.Handle);
                    break;
                }
            }catch(System.ComponentModel.Win32Exception){}
        }
        foreach(var key in children.Keys.Where(k=>!keep.Contains(k)).ToArray()){
            children[key].Close();children.Remove(key);
        }
        string status=!h.Compact?"Виджет выключен":pins.Length==0?"Выберите устройства для виджета":keep.Count==0?"Нет места или панель недоступна":keep.Count>1?"На обеих панелях задач":"На панели задач";
        if(status!=Status){Status=status;h.Window.Invalidate();}
    }
    public void Scan(){
        if(busy||closed||!h.Compact)return;
        busy=true;
        System.Threading.ThreadPool.QueueUserWorkItem(delegate{
            var found=new List<Bar>();
            try{
                foreach(var b in Bar.Find()){
                    try{b.Measure();found.Add(b);}catch(Exception){}
                }
            }catch(Exception){}
            try{h.Window.BeginInvoke((Action)delegate{busy=false;bars=found;Layout();});}
            catch(InvalidOperationException){}
        });
    }
}
}
