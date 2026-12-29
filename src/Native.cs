using System.Text;
namespace TapCue;

record Target(nint Hwnd,uint Pid,long Start,string Title,nint Display=0){
    public bool FullScreen=>Display!=0;
    public override string ToString()=>Title;
    public bool Exists {
        get{
            if(FullScreen&&!Native.HasDisplay(Display))return false;
            if(FullScreen&&Hwnd==0)return true;
            if(!Native.IsWindow(Hwnd)||Native.GetWindowThreadProcessId(Hwnd,out uint p)==0||p!=Pid)return false;
            try{using var proc=Process.GetProcessById((int)p);return proc.StartTime.Ticks==Start;}catch{return false;}
        }
    }
}
record struct Geometry(R Client,R Frame,R Source,R View,nint Monitor);
static class Native {
    internal delegate bool WndEnum(nint hwnd,nint param);
    [DllImport("user32")]static extern bool EnumWindows(WndEnum fn,nint param);
    [DllImport("user32")]public static extern bool IsWindow(nint hwnd);
    [DllImport("user32")]static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32")]public static extern bool IsIconic(nint hwnd);
    [DllImport("user32")]public static extern nint GetForegroundWindow();
    [DllImport("user32")]public static extern uint GetWindowThreadProcessId(nint hwnd,out uint pid);
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetWindowText(nint hwnd,StringBuilder buf,int len);
    [DllImport("user32")]static extern bool GetClientRect(nint hwnd,out Edge rect);
    [DllImport("user32")]static extern bool ClientToScreen(nint hwnd,ref Pt p);
    [DllImport("user32")]static extern nint WindowFromPoint(Pt p);
    [DllImport("user32")]static extern nint GetAncestor(nint hwnd,uint cmd);
    [DllImport("user32")]static extern nint MonitorFromWindow(nint hwnd,uint flags);
    [DllImport("user32")]static extern nint MonitorFromPoint(Pt point,uint flags);
    [DllImport("user32")]static extern nint GetShellWindow();
    [DllImport("user32")]static extern bool GetMonitorInfoW(nint mon,ref Mon m);
    [DllImport("user32")]public static extern int GetSystemMetrics(int id);
    [DllImport("user32")]public static extern uint GetDoubleClickTime();
    [DllImport("user32")]public static extern bool GetCursorPos(out Pt p);
    [DllImport("user32")]public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32")]public static extern bool RegisterHotKey(nint h,int id,uint mod,uint key);
    [DllImport("user32")]public static extern bool UnregisterHotKey(nint h,int id);
    [DllImport("dwmapi")]static extern int DwmGetWindowAttribute(nint hwnd,int id,out Edge r,int cb);
    [DllImport("user32")]static extern uint SendInput(uint n,Input[] input,int cb);
    [StructLayout(LayoutKind.Sequential)]struct Edge {public int L,T,Rt,B;public R Rect=>new(L,T,Rt-L,B-T);}
    [StructLayout(LayoutKind.Sequential)]struct Mon {public int Count;public Edge Screen,Work;public uint Flags;}
    [StructLayout(LayoutKind.Sequential)]struct Input {public uint Type;public Mouse M;}
    [StructLayout(LayoutKind.Sequential)]struct Mouse {public int X,Y;public uint Data,Flags,Time;public nuint Extra;}
    public static Target? Get(nint h,bool own=false){
        GetWindowThreadProcessId(h,out uint id);
        if(!IsWindowVisible(h)||id==0||!own&&id==Environment.ProcessId)return null;
        try{
            using var p=Process.GetProcessById((int)id);
            StringBuilder s=new(400);if(GetWindowText(h,s,s.Capacity)==0)return null;
            GetClientRect(h,out var r);
            return new(h,id,p.StartTime.Ticks,$"{s}   ·   {p.ProcessName}  #{id}   {r.Rt}×{r.B}");
        }catch{return null;}
    }
    public static List<Target> Windows(){
        List<Target> a=[];EnumWindows((h,_)=>{var t=Get(h);if(t!=null)a.Add(t);return true;},0);return a;
    }
    public static bool HasDisplay(nint display){
        var info=new Mon{Count=Marshal.SizeOf<Mon>()};
        return GetMonitorInfoW(display,ref info);
    }
    public static List<Target> Displays(){
        var result=new List<Target>();
        foreach(var screen in System.Windows.Forms.Screen.AllScreens.OrderByDescending(m=>m.Primary)){
            var r=screen.Bounds;
            var id=MonitorFromPoint(new(r.Left+r.Width/2,r.Top+r.Height/2),0);
            if(id==0)continue;
            string number=System.Windows.Forms.Screen.AllScreens.Length==1?"":" "+(result.Count+1);
            result.Add(new(0,0,0,L.S("전체 화면")+number+"  ·  "+r.Width+" × "+r.Height,id));
        }
        return result;
    }
    internal static Target BindForeground(Target display){
        var h=GetForegroundWindow();
        var owner=Get(h);
        if(!display.FullScreen||h==GetShellWindow()||owner==null||MonitorFromWindow(h,0)!=display.Display)
            throw new InvalidOperationException(L.S("선택한 화면에서 사용할 창을 앞으로 가져오세요."));
        return owner with {Display=display.Display};
    }
    public static Geometry Measure(Target t,Profile p){
        var h=t.Hwnd;Pt orig=new();
        if(!t.Exists)throw new InvalidOperationException(L.S("대상 앱이 종료되었습니다. 창을 다시 선택하세요."));
        if(t.FullScreen){
            var info=new Mon{Count=Marshal.SizeOf<Mon>()};
            if(!GetMonitorInfoW(t.Display,ref info))throw new InvalidOperationException(L.S("모니터 확인 실패"));
            var rect=info.Screen.Rect;
            Photo.Check(rect.Width,rect.Height);
            var crop=p.View.Pixels(rect.Width,rect.Height);
            if(crop.Width<12||crop.Height<12)throw new InvalidOperationException(L.S("표시 영역을 다시 설정하세요."));
            return new(rect,rect,rect,crop,t.Display);
        }
        if(!IsWindowVisible(h)||IsIconic(h)||!GetClientRect(h,out var c)||!ClientToScreen(h,ref orig)||c.Rt<20||c.B<20)throw new InvalidOperationException(L.S("선택한 창을 복원하세요."));
        var client=new R(orig.X,orig.Y,c.Rt,c.B);
        var mon=MonitorFromWindow(h,2);var m=new Mon{Count=Marshal.SizeOf<Mon>()};
        if(!GetMonitorInfoW(mon,ref m))throw new InvalidOperationException(L.S("모니터 확인 실패"));
        var screen=m.Screen.Rect;
        var frame=DwmGetWindowAttribute(h,9,out var e,16)==0?e.Rect:client;
        if(p.Capture==1&&!Inside(screen,client))throw new InvalidOperationException(L.S("대상 앱을 한 모니터 안으로 옮기세요."));
        var source=p.Capture==1?screen:client;
        var view=p.View.Pixels(client.Width,client.Height);
        view.X+=client.X-source.X;view.Y+=client.Y-source.Y;
        if(view.Width<12||view.Height<12)throw new InvalidOperationException(L.S("표시 영역을 다시 설정하세요."));
        Photo.Check(source.Width,source.Height);
        return new(client,frame,source,view,mon);
    }
    internal static bool Inside(R outer,R r)=>r.Width>0&&r.Height>0&&r.X>=outer.X&&r.Y>=outer.Y&&r.Right<=outer.Right&&r.Bottom<=outer.Bottom;
    public static bool Owns(Target target,Pt p)=>GetAncestor(WindowFromPoint(p),2)==target.Hwnd;
    public static void Active(Target t){
        if(t.FullScreen&&t.Hwnd==0)return;
        if(IsIconic(t.Hwnd)||GetForegroundWindow()!=t.Hwnd)throw new InvalidOperationException(L.S("대상 창을 앞으로 가져온 뒤 재개하세요."));
    }
    // SendInput uses the entire virtual desktop, including monitors left of the primary.
    internal static int AbsoluteAxis(int pixel,int origin,int extent){
        if(extent<=0||pixel<origin||pixel-origin>=extent)return -1;
        int value=(int)Math.Floor((pixel-origin+.5)*65536/extent);
        return (long)value*extent/65536==pixel-origin?value:-1;
    }
    public static void Click(Target t,Profile p,Geometry g,Pt pt,CancellationToken ct){
        if(t.Hwnd==0)throw new InvalidOperationException(L.S("대상 창을 확인하지 못했습니다."));
        int left=GetSystemMetrics(76),top=GetSystemMetrics(77),width=GetSystemMetrics(78),height=GetSystemMetrics(79);
        int x=AbsoluteAxis(pt.X,left,width),y=AbsoluteAxis(pt.Y,top,height);
        if(x<0||x>65535||y<0||y>65535||!g.View.Contains(new Pt(pt.X-g.Source.X,pt.Y-g.Source.Y)))throw new InvalidOperationException(L.S("화면 경계 밖입니다."));
        if(GetAsyncKeyState(1)<0||GetAsyncKeyState(2)<0||GetAsyncKeyState(17)<0||GetAsyncKeyState(18)<0||GetAsyncKeyState(16)<0)throw new InvalidOperationException(L.S("사용자 입력이 감지되었습니다."));
        Input[] input=[new(){M=new(){X=x,Y=y,Flags=0xC001}},new(){M=new(){Flags=2}},new(){M=new(){Flags=4}}];
        int size=Marshal.SizeOf<Input>();
        if(Measure(t,p)!=g||!Owns(t,pt))throw new InvalidOperationException(L.S("창이 이동했거나 가려졌습니다."));
        Active(t);ct.ThrowIfCancellationRequested();
        uint sent=SendInput(3,input,size);
        if(sent==2)SendInput(1,[input[2]],size);
        if(sent!=3)throw new InvalidOperationException(L.S("입력 전송 실패 · 대상 권한과 호환성을 확인하세요."));
    }
}
