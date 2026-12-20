using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Lynvolt;
class BarProbe{
    [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr w,int index);
    [DllImport("user32.dll")]static extern int GetClassName(IntPtr w,System.Text.StringBuilder s,int n);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr w,int command);
    [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr w,out int pid);
    static string Class(IntPtr w){var s=new System.Text.StringBuilder(256);GetClassName(w,s,256);int pid;GetWindowThreadProcessId(w,out pid);Bar.Rect r;Bar.GetWindowRect(w,out r);return s.ToString()+" "+pid+" "+r.Bounds;}
    static void Main(string[] args){
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        foreach(var b in Bar.Find()){
            b.Measure();
            Console.WriteLine("{0} {1} {2} {3}",b.Handle,b.Dpi,b.Bounds,b.Tray());
            foreach(var r in b.Gaps)if(r.Width>110)Console.WriteLine("gap "+r);
            var child=Bar.FindWindowEx(b.Handle,IntPtr.Zero,null,"Lynvolt.Dock");
            Bar.Rect a;
            if(child!=IntPtr.Zero&&Bar.GetWindowRect(child,out a)){
                if(args.Length>0&&!b.Primary&&WindowFromPoint(new Point((a.L+a.R)/2,(a.T+a.B)/2))==child){
                    using(var bmp=new Bitmap(a.R-a.L,a.B-a.T)){
                        using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(a.L,a.T,0,0,bmp.Size);
                        bmp.Save("dist/second.png");
                    }
                }
                Console.WriteLine("above "+Class(WindowFromPoint(new Point((a.L+a.R)/2,(a.T+a.B)/2)))+" sibling "+Class(GetWindow(child,3)));
                Console.WriteLine("child {0} bounds {1} visible {2} topmost {3} hit {4}",child,a.Bounds,Bar.IsWindowVisible(child),
                    (GetWindowLong(child,-20)&8)!=0,WindowFromPoint(new Point((a.L+a.R)/2,(a.T+a.B)/2))==child);
            }
        }
    }
}
