using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using UiWindow=System.Windows.Window;
namespace TapCue;

partial class Editor {
    StackPanel? windowOptions;
    TextBlock? monitorHint;
    UiWindow? outline;
    readonly DispatcherTimer outlineTimer=new(){Interval=TimeSpan.FromMilliseconds(1800)};

    [DllImport("user32",EntryPoint="GetWindowLongPtrW")]
    static extern nint ReadStyles(nint h,int index);
    [DllImport("user32",EntryPoint="SetWindowLongPtrW")]
    static extern nint WriteStyles(nint h,int index,nint value);
    [DllImport("user32",SetLastError=true)]
    static extern bool SetWindowPos(nint h,nint after,int x,int y,int width,int height,uint flags);

    void UpdateCaptureOptions(){
        if(windowOptions==null||monitorHint==null)return;
        bool full=Target?.FullScreen==true;
        windowOptions.Visibility=full?Visibility.Collapsed:Visibility.Visible;
        monitorHint.Visibility=full?Visibility.Visible:Visibility.Collapsed;
    }
    void HideOutline(){
        outlineTimer.Stop();outlineTimer.Tick-=OutlineExpired;
        var window=outline;outline=null;window?.Close();
    }
    void OutlineExpired(object? sender,EventArgs e)=>HideOutline();
    void Locate(object sender,RoutedEventArgs e)=>HighlightTarget();
    internal static R ScreenBounds(Geometry g)=>new(g.Source.X+g.View.X,g.Source.Y+g.View.Y,g.View.Width,g.View.Height);
    void HighlightTarget(){
        HideOutline();
        if(busy||closing)return;
        if(Target is not Target t){Report(L.S("대상 창을 선택하세요."));return;}
        try{
            var g=Native.Measure(t,p);
            var rect=ScreenBounds(g);
            string label=(t.FullScreen?L.S("전체 화면"):L.S("대상 창"))+"   ·   "+rect.Width+" × "+rect.Height+" px   ·   X "+rect.X+"   Y "+rect.Y;
            var tag=new Border{
                Background=ColorOf("#181632"),BorderBrush=ColorOf("#AA9CFF"),BorderThickness=new(1),
                CornerRadius=new(10),Padding=new(13,6,13,6),Margin=new(5,8,5,0),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,
                Child=new TextBlock{Text=label,Foreground=Brushes.White,FontSize=13,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis}
            };
            var window=new UiWindow{
                Title="TapCue",AllowsTransparency=true,Background=Brushes.Transparent,WindowStyle=WindowStyle.None,
                ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Focusable=false,
                IsHitTestVisible=false,Topmost=true,WindowStartupLocation=WindowStartupLocation.Manual,Width=1,Height=1,
                Content=new Border{
                    BorderThickness=new(3),BorderBrush=ColorOf("#72EDDA"),
                    Child=new Border{BorderThickness=new(1),BorderBrush=ColorOf("#261955"),Child=tag}
                }
            };
            outline=window;
            window.SourceInitialized+=(_,_)=>{
                var h=new WindowInteropHelper(window).Handle;
                const int style=-20;
                WriteStyles(h,style,ReadStyles(h,style)|0x080000A0); // no activation, tool window, input passes through
            };
            window.Show();
            if(!SetWindowPos(new WindowInteropHelper(window).Handle,-1,rect.X,rect.Y,rect.Width,rect.Height,0x0010))
                throw new InvalidOperationException(L.S("표시 영역 확인 필요"));
            outlineTimer.Tick+=OutlineExpired;outlineTimer.Start();
            Report(label,false);
        }catch(Exception ex){HideOutline();Report(ex.Message,false);}
    }
}
