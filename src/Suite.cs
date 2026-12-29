using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace TapCue;
static partial class Suite {
    static void Assert(bool b,string message){if(!b)throw new Exception("FAIL "+message);}
    static void Bad(Action fn){try{fn();}catch{return;}throw new Exception("expected rejection");}
    public static void Check(TextWriter f,string[] args){
        foreach(var (origin,extent) in new[]{(0,3840),(0,1080),(0,5120),(0,1440),(-5120,8000),(-1440,3240)}){
            for(int px=origin;px<origin+extent;px++){
                int normalized=Native.AbsoluteAxis(px,origin,extent);
                Assert(normalized>=0&&normalized<65536&&origin+(long)normalized*extent/65536==px,"coordinate round trip");
            }
            Assert(Native.AbsoluteAxis(origin-1,origin,extent)<0&&Native.AbsoluteAxis(origin+extent,origin,extent)<0,"bounds");
        }
        f.WriteLine("PASS 32:9 absolute input mapping, including negative virtual desktop origins");
        var culture=System.Globalization.CultureInfo.CurrentUICulture;
        try{
            foreach(var (name,expected) in new[]{("ko-KR",0),("en-US",1),("ja-JP",2),("zh-TW",3),("fr-FR",1)}){
                System.Globalization.CultureInfo.CurrentUICulture=new(name);
                Assert(L.Resolve(L.SystemIndex)==expected&&L.Resolve(2)==2,"UI language "+name);
            }
        }finally{System.Globalization.CultureInfo.CurrentUICulture=culture;}
        f.WriteLine("PASS system language detection, fallback, manual override");
        foreach(var ix in Enumerable.Range(0,4)){
            L.Current=ix;
            foreach(int n in new[]{0,1,180,1000,90000,3701000,86400000})Assert(Data.Time(Data.Fmt(n))==n,"unit "+ix);
            foreach(var entry in L.Translations){
                var formatted=string.Format(L.S(entry.Key),0,1,2,3,4,5,6);
                Assert(formatted.Length>0,"string "+entry.Key);
            }
        }
        L.Current=0;
        foreach(var input in new[]{"1min 30s","1分30秒","1分钟30秒","1분 30초"})Assert(Data.Time(input)==90000,input);
        f.WriteLine("PASS language resources and duration round trips in 4 languages");
        foreach(int n in new[]{0,1,50,180,999,1000,1001,30000,90000,3600000,86400000})Assert(Data.Time(Data.Fmt(n))==n,"time "+n);
        foreach(string t in new[]{"90","90초","1분 30초","1.5분","90000ms"})Assert(Data.Time(t)==90000,t);
        foreach(string t in new[]{"","1:30","1분 30","-1","0.1ms","25시간","1초 1분","1.2분 10초"})Bad(()=>Data.Time(t));
        var p=Demo.Example(640,360);
        var schedule=new Profile{StartMinute=1380,EndMinute=90};
        Assert(schedule.ActiveAt(1439)&&schedule.ActiveAt(0)&&!schedule.ActiveAt(90)&&!schedule.ActiveAt(1200),"overnight");
        string path=Log("roundtrip.tapcue");Data.Save(p,path);Data.Save(p,path);
        var q=Data.Load(path);q.Validate(true);Assert(q.Scenes[0].Next.Single()==q.Scenes[1].Id&&q.Scenes[1].Image.SequenceEqual(p.Scenes[1].Image),"restore");
        q.Scenes[0].Next.Clear();Bad(()=>q.Validate(true));q=p.Clone();q.Scenes[0].Count=31;q.MaxTotal=0;Bad(()=>q.Validate(true));
        q.Scenes[0].Interval=30000;q.Validate(true);q.Scenes[0].Delay=3600000;Bad(()=>q.Validate(true));
        var hist=new History();var s=p.Scenes[0].Clone();s.Repeat=0;
        hist.Mark(s,0,true);Assert(!hist.Eligible(s,10000),"repeat block");
        hist.Absent(s,true,2);Assert(!hist.Eligible(s,2000),"single missing");hist.Absent(s,false,2);hist.Absent(s,true,2);hist.Absent(s,true,2);
        Assert(!hist.Eligible(s,999)&&hist.Eligible(s,1000),"reentry");
        p.MaxMinute=1;Bad(()=>hist.Limit(p,59999));hist.Limit(p,60000);
        f.WriteLine("PASS duration, invalid inputs, limits, links, retrigger, profile & backup");
        var alternate=p.Clone();
        alternate.Scenes[0].Alternatives.Add(Layout.Copy(alternate.Scenes[1]));
        var altFile=Log("alternates.tapcue");Data.Save(alternate,altFile);
        using(var varied=new Template(Data.Load(altFile).Scenes[0]))
        using(var m2=Photo.Decode(p.Scenes[1].Image))
        using(var g2=Photo.Gray(m2))Assert(varied.Find(g2,new(0,0,640,360),true).Ok,"alternate");
        f.WriteLine("PASS alternate layout");
        using var img=Photo.Decode(s.Image);using var g=Photo.Gray(img);using var temp=new Template(s);
        var letters=s.Clone();letters.Anchor=Box.From(new R(32,39,218,36),640,360);
        letters.Required=s.Anchor;
        using(var textTemplate=new Template(letters)){
            foreach(var (x,y) in new[]{(608,360),(684,360),(640,334),(640,390),(705,330),(916,567),(1280,675),(1056,540)}){
                using var warped=new Mat();
                Cv2.Resize(g,warped,new Sz(x,y),0,0,InterpolationFlags.Linear);
                var bounds=new R(0,0,x,y);
                foreach(var test in new[]{temp,textTemplate}){
                    var probe=test.Find(warped,bounds,true);
                    Assert(probe.Ok,$"warp {x}x{y} {probe.Reason} {probe.Score}");
                    var again=test.Find(warped,bounds,true,default,probe.Found);
                    Assert(again.Ok&&Native.Inside(s.Click.Pixels(x,y),again.Click),$"repeat/offset {x}x{y} {again.Reason}");
                }
                f.WriteLine($"PASS stretch + text + click offset {x}x{y}");
            }
        }
        using(var duplicate=g.Clone()){
            using var button=new Mat(g,Demo.Button(640,360));
            using var dest=new Mat(duplicate,new R(10,220,168,80));button.CopyTo(dest);
            Assert(!temp.Find(duplicate,new(0,0,640,360),true).Ok,"duplicates");
        }
        using(var empty=Mat.Zeros(g.Rows,g.Cols,MatType.CV_8UC1).ToMat()){
            Assert(!temp.Find(empty,new(0,0,640,360),true).Ok,"blank");
        }
        var hit=new Hit(true,1,default,new(0,0,200,180),new(15,10,175,155),"");
        for(int i=0;i<100000;i++){var pt=hit.Pick();Assert(hit.Click.Contains(pt)&&!hit.Avoid.Contains(pt),"excluded");}
        f.WriteLine("PASS blank, duplicate, 100000 exclusion samples");
        var sizes=new (int w,int h)[]{(640,360),(960,540),(1280,720),(1366,768),(1920,1080),(2560,1440),(3840,2160),(2560,1080),(1024,768),(1280,1024),(1440,900),(800,1280),(720,1560),(1080,2400),(3840,1080),(5120,1440)};
        foreach(var z in sizes){
            double k=Math.Min(z.w/640d,z.h/360d);
            var v=new R(0,0,(int)Math.Round(640*k),(int)Math.Round(360*k));v.X=(z.w-v.Width)/2;v.Y=(z.h-v.Height)/2;
            using var screen=new Mat(z.h,z.w,MatType.CV_8UC1,Scalar.Black);
            using var area=new Mat(screen,v);Cv2.Resize(g,area,v.Size,0,0,InterpolationFlags.Linear);
            var watch=Stopwatch.StartNew();
            var r=temp.Find(screen,v,true);watch.Stop();
            f.WriteLine($"{z.w}x{z.h} content={v.Width}x{v.Height} score={r.Score:F3} search={watch.ElapsedMilliseconds}ms {r.Reason}");
            Assert(r.Ok,z.ToString());
            var trueButton=s.Anchor.Pixels(v.Width,v.Height);trueButton.X+=v.X;trueButton.Y+=v.Y;
            for(int i=0;i<10000;i++)Assert(trueButton.Contains(r.Pick()),"outside button "+z);
            if(z.w*9==z.h*32){
                foreach(var fraction in new[]{0.025,0.5,0.975}){
                    using var native=new Mat(z.h,z.w,MatType.CV_8UC1,Scalar.All(32));
                    var src=s.Anchor.Pixels(g.Width,g.Height);
                    var actual=new R((int)((z.w-src.Width)*fraction),z.h-124,src.Width,src.Height);
                    using var tile=new Mat(g,src);using var dest=new Mat(native,actual);tile.CopyTo(dest);
                    var full=new R(0,0,z.w,z.h);
                    var wideHit=temp.Find(native,full,true);
                    Assert(wideHit.Ok&&Native.Inside(actual,wideHit.Click),"32:9 edge "+fraction+" "+wideHit.Reason);
                    for(int i=0;i<10000;i++)Assert(actual.Contains(wideHit.Pick()),"ultrawide click");
                    f.WriteLine($"PASS full 32:9 {z.w}x{z.h} at {actual.X} score {wideHit.Score:F3}");
                }
            }
        }
        foreach(bool second in new[]{false,true}){
            var sample=Demo.Example(2048,576);
            using var desktop=new Mat(1800,2880,MatType.CV_8UC1,Scalar.All(50));
            using var window=new Mat(desktop,new R(112,205,2048,576));
            using var color=Demo.Picture(2048,576,second);
            using var gray=Photo.Gray(color);gray.CopyTo(window);
            using var demo=new Template(sample.Scenes[second?1:0]);
            var screenHit=demo.Find(desktop,new(0,0,2880,1800),true);
            Assert(screenHit.Ok&&Native.Inside(new R(112+1024-84,205+288-40,168,80),screenHit.Click),"monitor scene");
        }
        f.WriteLine("PASS two 32:9 practice scenes inside a larger synthetic desktop");
        foreach(var (width,height) in new[]{(3840,1080),(5120,1440)}){
            var profile=Demo.Example(width,height);
            profile.Scan=90000;profile.Countdown=0;
            profile.Scenes[0].Count=2;profile.MaxTotal=3;
            var recorded=new History();
            var button=Demo.Button(width,height);
            using var first=Demo.Picture(width,height);
            using var second=Demo.Picture(width,height,true);
            var virtualScreen=new R(-width,0,width,height);
            var geometry=new Geometry(virtualScreen,virtualScreen,virtualScreen,new(0,0,width,height),1);
            using var limit=new CancellationTokenSource(12000);
            var runner=new Runner(new Target(0,0,0,"Test",1),profile,RunKind.Preview,recorded,_=>{},limit.Token,
                (_,_,point)=>Assert(button.Contains(point),"preview point")){
                PreviewSource=()=>new Frame((recorded.Total<2?first:second).Clone(),geometry,Environment.TickCount64)
            };
            try{runner.Run();}catch(InvalidOperationException e)when(e.Message==L.S("총 클릭 한도 도달")){}
            var clicks=recorded.Clicks.ToArray();
            Assert(clicks.Length==3&&clicks[1]-clicks[0]>=180&&clicks[2]-clicks[1]>=100&&recorded.Runs.Count==2,"linked preview");
            f.WriteLine($"PASS synthetic preview {width}x{height}, 90s scan, 2 + 1 actions after {clicks[1]-clicks[0]}ms and {clicks[2]-clicks[1]}ms");
        }
        foreach(int count in new[]{1,10,30}){
            var watch=Stopwatch.StartNew();
            using var dark=new Mat(360,640,MatType.CV_8UC1,Scalar.All(50));
            for(int i=0;i<count;i++){
                using var tmp=new Template(s);
                Assert(!tmp.Find(dark,new(0,0,640,360),true).Ok,"blank match");
            }
            f.WriteLine($"Negative synthetic 640x360 x {count} incl template build: {watch.ElapsedMilliseconds}ms");
        }
    }
    static string Log(string n)=>Path.Combine("QA",n);
}

partial class Editor {
    internal static int CheckUI(Application app){
        Directory.CreateDirectory("QA");Data.Folder=Path.GetFullPath("QA/test-profile");
        L.Save(L.SystemIndex);L.Load();
        if(L.Preference!=L.SystemIndex||L.Current!=L.Resolve(L.SystemIndex))throw new Exception("system selection");
        var editor=new Editor();int code=1;
        var log=Path.Combine("QA","editor.txt");File.WriteAllText(log,"");
        void Note(string txt)=>File.AppendAllText(log,txt+"\n");
        editor.ContentRendered+=async (s,e)=>{
            try{
                await Task.Delay(150);
                if(editor.Target is not {FullScreen:true} display)throw new Exception("default monitor");
                editor.Targets.IsDropDownOpen=true;
                await Task.Delay(100);
                editor.Targets.IsDropDownOpen=false;
                if(editor.Target!=display)throw new Exception("monitor changed on refresh");
                editor.Languages.SelectedIndex=2;
                if(L.Current!=2)throw new Exception("manual language");
                editor.Languages.SelectedIndex=L.SystemIndex;
                if(L.Current!=L.Resolve(L.SystemIndex)||L.Preference!=L.SystemIndex)throw new Exception("language restore");
                Note("PASS display refresh and language switching");
                editor.HighlightTarget();await Task.Delay(300);
                if(editor.outline==null||editor.outline.IsActive)throw new Exception("overlay focus");
                var border=Native.Measure(display,new Profile());
                var overlay=Native.Get(new System.Windows.Interop.WindowInteropHelper(editor.outline).Handle,true)!;
                var rendered=Native.Measure(overlay,new Profile()).Client;
                if(rendered!=ScreenBounds(border))throw new Exception("outline "+rendered);
                editor.HideOutline();
                Note($"PASS display highlight {rendered.Width}x{rendered.Height}");
                var p=Demo.Example(640,360);
                editor.Replace(p);editor.Scenes.SelectedIndex=1;
                await editor.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
                void Snap(string name){
                    editor.UpdateLayout();var v=editor.Backdrop;
                    var b=new RenderTargetBitmap((int)v.ActualWidth,(int)v.ActualHeight,96,96,PixelFormats.Pbgra32);b.Render(v);
                    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));using var stream=File.Create(Path.Combine("QA",name+".png"));png.Save(stream);
                }
                void VerifyButtons(){
                    IEnumerable<DependencyObject> Children(DependencyObject node){
                        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){
                            var c=VisualTreeHelper.GetChild(node,i);yield return c;
                            foreach(var descendant in Children(c))yield return descendant;
                        }
                    }
                    int count=0;
                    foreach(var button in Children(editor.Header).OfType<System.Windows.Controls.Button>()){
                        var label=Children(button).OfType<System.Windows.Controls.ContentPresenter>().First();
                        var origin=label.TranslatePoint(new System.Windows.Point(),button);
                        if(Math.Abs(button.ActualHeight-30)>1||Math.Abs(2*origin.X+label.ActualWidth-button.ActualWidth)>1.1||
                           Math.Abs(2*origin.Y+label.ActualHeight-button.ActualHeight)>1.1||origin.Y<1||origin.X<2)
                            throw new Exception("header "+button.Content);
                        count++;
                    }
                    if(count!=6||editor.Targets.ActualWidth<70)throw new Exception("toolbar layout");
                    var language=Children(editor.Languages).OfType<System.Windows.Controls.StackPanel>().First();
                    var offset=language.TranslatePoint(new System.Windows.Point(),editor.Languages);
                    if(Math.Abs(2*offset.X+language.ActualWidth-editor.Languages.ActualWidth)>1.1||
                       Math.Abs(2*offset.Y+language.ActualHeight-editor.Languages.ActualHeight)>1.1||
                       Math.Abs(offset.X-11)>1)throw new Exception("language padding "+offset);
                    if(editor.InfoButton.ActualWidth!=editor.InfoButton.ActualHeight)throw new Exception("info square");
                    Note($"PASS {L.Codes[L.Current]} {editor.ActualWidth} header x{count} centered 30 DIP");
                }
                void InspectControls(){
                    editor.UpdateLayout();
                    int count=0;
                    void Inspect(DependencyObject obj){
                        if(obj is UIElement { IsVisible:false })return;
                        if(obj is System.Windows.Controls.Button button&&button.ActualWidth>0){
                            var b=(System.Windows.Controls.Border)VisualTreeHelper.GetChild(button,0);
                            var c=(FrameworkElement)b.Child;
                            var o=c.TranslatePoint(new System.Windows.Point(),button);
                            if(Math.Abs(2*o.X+c.ActualWidth-button.ActualWidth)>1.1||Math.Abs(2*o.Y+c.ActualHeight-button.ActualHeight)>1.1||
                               c.DesiredSize.Width>button.ActualWidth-1||c.DesiredSize.Height>button.ActualHeight-1)
                                throw new Exception("alignment "+button.Content+" "+o);
                            if(button.Content is string label){
                                var test=new System.Windows.Controls.TextBlock{Text=label,FontFamily=button.FontFamily,FontSize=button.FontSize,FontWeight=button.FontWeight};
                                test.Measure(new System.Windows.Size(double.PositiveInfinity,double.PositiveInfinity));
                                if(test.DesiredSize.Width>c.ActualWidth+3)throw new Exception("Overflow "+label+" "+test.DesiredSize.Width+"/"+c.ActualWidth);
                            }
                            count++;
                        }
                        for(int i=0;i<VisualTreeHelper.GetChildrenCount(obj);i++)Inspect(VisualTreeHelper.GetChild(obj,i));
                    }
                    Inspect(editor.Backdrop);
                    Note($"PASS layout {L.Codes[L.Current]} {editor.ActualWidth} tab={editor.tab} buttons={count}");
                }
                var initialWidth=editor.Width;var initialHeight=editor.Height;
                foreach(var index in new[]{1,2,3,0}){
                    editor.SwitchLanguage(index);
                    editor.Replace(Demo.Example(640,360));editor.Scenes.SelectedIndex=1;
                    await Task.Delay(100);editor.Fit(editor,new());editor.TestPoints();
                    editor.UpdateLayout();VerifyButtons();InspectControls();
                    Snap("editor-"+L.Codes[index]);
                    editor.AboutClick(editor,new());await Task.Delay(75);
                    if(!Equals(editor.ShowNotices.Content,L.S("라이선스 및 고지문 보기")))throw new Exception("stale translation");
                    InspectControls();Snap("about-"+L.Codes[index]);
                    editor.CloseAbout(editor,new());
                    editor.Width=910;editor.Height=590;await Task.Delay(110);editor.UpdateLayout();VerifyButtons();
                    InspectControls();Snap("small-"+L.Codes[index]);
                    editor.Tab(editor.MoreTab,new());InspectControls();
                    editor.Tab(editor.GlobalTab,new());InspectControls();
                    editor.Tab(editor.SceneTab,new());
                    editor.Width=initialWidth;editor.Height=initialHeight;await Task.Delay(90);
                }
                editor.Fit(editor,new());await Task.Delay(150);editor.TestPoints();Snap("editor");
                Note(editor.Status.Text);if(!editor.Status.Text.Contains("예정 위치"))throw new Exception("preview");
                editor.AboutClick(editor,new());await Task.Delay(100);Snap("about");
                editor.ToggleNotices(editor,new());
                if(editor.AboutLinks.Children.Count!=4||!editor.Notices.Text.Contains("Apache License")||!editor.Notices.Text.Contains("The MIT License"))throw new Exception("Notices");
                Note(editor.VersionText.Text+" · 4 links, Apache, MIT, notices PASS");
                editor.CloseAbout(editor,new());
                editor.Duplicate(editor,new());if(editor.p.Scenes.Count!=3)throw new Exception("duplicate");
                editor.Up(editor,new());editor.Down(editor,new());
                editor.Scenes.SelectedIndex=0;editor.Tab(editor.MoreTab,new());editor.Fit(editor,new());
                editor.Width=940;editor.Height=620;await Task.Delay(160);Snap("small");
                editor.Tab(editor.GlobalTab,new());editor.SaveAuto();
                Note("PASS settings, point preview, duplicate, reorder, small window, save");
                code=0;
            }catch(Exception ex){Note(ex.ToString());}
            finally{editor.Close();}
        };
        app.Run(editor);return code;
    }
}
