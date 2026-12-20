using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Automation;
namespace Lynvolt {
class Bar {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr w,out Rect r);
    [DllImport("user32.dll")] internal static extern bool GetClientRect(IntPtr w,out Rect r);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr w);
    [StructLayout(LayoutKind.Sequential)] internal struct Rect {
        public int L,T,R,B;
        public Rectangle Bounds {get{return Rectangle.FromLTRB(L,T,R,B);}}
    }
    public IntPtr Handle;
    public Rectangle Bounds;
    public bool Primary;
    public int Dpi;
    public static IEnumerable<Bar> Find(){
        foreach(string cls in new[]{"Shell_TrayWnd","Shell_SecondaryTrayWnd"}){
            IntPtr last=IntPtr.Zero;
            while((last=FindWindowEx(IntPtr.Zero,last,cls,null))!=IntPtr.Zero){
                Rect r;
                if(GetWindowRect(last,out r) && r.R>r.L)
                    yield return new Bar{Handle=last,Primary=cls=="Shell_TrayWnd",Bounds=r.Bounds,Dpi=(int)GetDpiForWindow(last)};
            }
        }
    }
    public int Tray(){
        var w=FindWindowEx(Handle,IntPtr.Zero,"TrayNotifyWnd",null);
        Rect r;
        return w!=IntPtr.Zero&&GetWindowRect(w,out r)?r.L-Bounds.Left:Bounds.Width;
    }
    public List<Rectangle> Gaps=new List<Rectangle>();
    delegate bool VisitWindow(IntPtr w,IntPtr data);
    [DllImport("user32.dll")]static extern bool EnumWindows(VisitWindow visit,IntPtr data);
    public void Measure(){
        var buttons=new List<Rectangle>();
        int end=Tray();
        Scan((c,t,r)=>{
            if(c.StartsWith("SystemTray."))end=Math.Min(end,r.Left);
            else if(t=="ControlType.Button"||t=="ControlType.ListItem")buttons.Add(r);
        });
        if(buttons.Count==0||end>=Bounds.Width)return;
        // Respect other small desktop widgets in the taskbar band.
        EnumWindows((w,data)=>{
            Rect r;
            if(w!=Handle&&IsWindowVisible(w)&&GetWindowRect(w,out r)&&
                r.T>=Bounds.Top-2&&r.B<=Bounds.Bottom+2&&r.B-r.T>=Bounds.Height/3&&
                r.R-r.L>8&&r.R-r.L<Bounds.Width/2&&Bounds.IntersectsWith(r.Bounds)){
                buttons.Add(new Rectangle(r.L-Bounds.Left,0,r.R-r.L,Bounds.Height));
            }
            return true;
        },IntPtr.Zero);
        buttons.Sort((a,b)=>a.Left.CompareTo(b.Left));
        int left=0;
        foreach(var b in buttons){
            if(b.Left>=end)break;
            if(b.Left>left)Gaps.Insert(0,new Rectangle(left,0,b.Left-left,Bounds.Height));
            left=Math.Max(left,b.Right);
        }
        if(end>left)Gaps.Insert(0,new Rectangle(left,0,end-left,Bounds.Height));
    }
    public void Scan(Action<string,string,Rectangle> visitor){
        var root=AutomationElement.FromHandle(Handle);
        var cache=new CacheRequest();
        cache.Add(AutomationElement.BoundingRectangleProperty);
        cache.Add(AutomationElement.ClassNameProperty);
        cache.Add(AutomationElement.ControlTypeProperty);
        cache.AutomationElementMode=AutomationElementMode.None;
        using(cache.Activate()){
            foreach(AutomationElement item in root.FindAll(TreeScope.Descendants,Condition.TrueCondition)){
                var c=item.Cached;var r=c.BoundingRectangle;
                if(r.IsEmpty||r.Width<2||r.Height<2)continue;
                visitor(c.ClassName,c.ControlType.ProgrammaticName,Rectangle.FromLTRB((int)r.Left-Bounds.Left,(int)r.Top-Bounds.Top,(int)r.Right-Bounds.Left,(int)r.Bottom-Bounds.Top));
            }
        }
    }
}
}
