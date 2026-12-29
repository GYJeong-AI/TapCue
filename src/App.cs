using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
namespace TapCue;
static class App {
    [STAThread] public static int Main(string[] args){
        try{
            L.Load();
            Cv2.SetNumThreads(Math.Clamp(Environment.ProcessorCount/2,1,6));
#if TAPCUE_QA
            L.Current=0;
            if(args.Length>0 && args[0]=="--verify")return Tests.Verify(args);
#endif
            var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
#if TAPCUE_QA
            if(args.Length==1&&args[0]=="--test-window")return Tests.WindowCheck(app);
            if(args.Length==1&&args[0]=="--ui-check")return Editor.CheckUI(app);
#endif
            using var mutex=new Mutex(true,@"Local\TapCue.Run.10",out var first);
            if(!first){MessageBox.Show(L.S("TapCue가 이미 실행 중입니다. 작업 표시줄에서 기존 창을 확인하세요."));return 0;}
            return app.Run(new Editor());
        }catch(Exception e){
            try{Directory.CreateDirectory(Data.Folder);File.WriteAllText(Path.Combine(Data.Folder,"오류.txt"),e.ToString());}catch{}
            if(args.Length==0)MessageBox.Show(L.S("TapCue 시작 오류\n")+e.GetBaseException().Message+L.S("\n실행 파일과 Visual C++ 2015–2022 x64 런타임을 확인하세요."));
            return 1;
        }
    }
}
sealed class Demo:System.Windows.Window {
    public static Mat Picture(int w,int h,bool second=false){
        var m=new Mat(h,w,MatType.CV_8UC3,new Scalar(49,30,32));
        Cv2.Rectangle(m,new R(20,20,w-40,h-40),new Scalar(110,80,91),2);
        Cv2.PutText(m,"TAPCUE  /  TEST",new Pt(40,65),HersheyFonts.HersheySimplex,0.75,new Scalar(224,201,193),2,LineTypes.AntiAlias);
        var r=Button(w,h);
        Cv2.Rectangle(m,r,second?new Scalar(133,183,53):new Scalar(230,138,117),-1);
        Cv2.PutText(m,second?"FINISH":"START",new Pt(r.X+24,r.Y+51),HersheyFonts.HersheyDuplex,1.15,Scalar.White,2,LineTypes.AntiAlias);
        return m;
    }
    public static R Button(int w,int h)=>new(w/2-84,h/2-40,168,80);
    public int Hits;
    readonly Image display=new(){Stretch=Stretch.Fill};
    public Demo(){
        Title=L.S("TapCue · 연습 창");Background=Brushes.Black;Width=680;Height=440;MinWidth=390;MinHeight=280;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Content=new Grid{Children={display}};Loaded+=(_,_)=>Paint();((Grid)Content).SizeChanged+=(_,_)=>Paint();
        display.MouseLeftButtonUp+=(_,e)=>{
            var pt=e.GetPosition(display);
            var dpi=VisualTreeHelper.GetDpi(this);
            if(Button(display.Source is BitmapSource b?b.PixelWidth:0,display.Source is BitmapSource c?c.PixelHeight:0).Contains(new Pt((int)(pt.X*dpi.DpiScaleX),(int)(pt.Y*dpi.DpiScaleY)))){
                Hits++;Title=L.S("TapCue · 연습 창 · 성공 ")+Hits+L.S("회");Paint();
            }
        };
    }
    public void Paint(){
        if(!IsLoaded)return;
        var dpi=VisualTreeHelper.GetDpi(this);int w=(int)Math.Round(((Grid)Content).ActualWidth*dpi.DpiScaleX),h=(int)Math.Round(((Grid)Content).ActualHeight*dpi.DpiScaleY);
        if(w<220||h<140)return;
        using var m=Picture(w,h,Hits%2==1);
        display.Source=Photo.Bitmap(Photo.Png(m));
    }
    public static Profile Example(int w,int h){
        var p=new Profile{Scan=1000,Countdown=1000,MaxTotal=2};
        for(int i=0;i<2;i++){
            using var im=Picture(w,h,i==1);
            var box=Box.From(Button(w,h),w,h);
            p.Scenes.Add(new(){Name=i==0?L.S("시작 · START"):L.S("완료 · FINISH"),Entry=i,Image=Photo.Png(im),Anchor=box,Click=box,Repeat=1,Inset=20});
        }
        p.Scenes[0].Next.Add(p.Scenes[1].Id);return p;
    }
}


