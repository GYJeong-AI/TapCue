using System.Windows;
using System.Windows.Interop;
namespace TapCue;
static class Tests {
    [DllImport("user32")]static extern bool GetWindowRect(nint h,out Bounds r);
    [DllImport("user32")]static extern bool SetWindowPos(nint h,nint after,int x,int y,int width,int height,uint flags);
    [StructLayout(LayoutKind.Sequential)]struct Bounds{public int X,Y,Right,Bottom;}
    static string LogPath(string name){Directory.CreateDirectory("QA");return Path.Combine("QA",name+".txt");}
    static void Must(bool v,string s){if(!v)throw new Exception("FAIL "+s);}
    public static int WindowCheck(Application app){
        string log=LogPath("windows");File.WriteAllText(log,"");
        void L(string s)=>File.AppendAllText(log,s+"\n");
        var win=new Demo{Topmost=true,ShowActivated=true,WindowStartupLocation=WindowStartupLocation.Manual,Left=48,Top=74};int result=1;bool captured=true;
        win.ContentRendered+=async (_,_)=>{
            try{
                await Task.Delay(450);
                var handle=new WindowInteropHelper(win).Handle;
                var target=Native.Get(handle,true)!;
                win.Activate();
                var focusBy=Environment.TickCount64+60000;
                while(Native.GetForegroundWindow()!=handle){
                    if(Environment.TickCount64>focusBy)throw new TimeoutException("Focus the practice window before capture");
                    await Task.Delay(100);
                }
                await Task.Delay(350);
                var g=Native.Measure(target,new Profile());
                // Use physical pixels so non-client margins and display scaling do not alter the ratio.
                if(GetWindowRect(handle,out var bounds)){

                    var scale=System.Windows.Media.VisualTreeHelper.GetDpi(win);
                    int width=Math.Min(2048,(int)((SystemParameters.WorkArea.Width-120)*scale.DpiScaleX)/32*32);
                    win.MinHeight=120;
                    if(width>=960){
                        Must(SetWindowPos(handle,0,0,0,width+bounds.Right-bounds.X-g.Client.Width,width/32*9+bounds.Bottom-bounds.Y-g.Client.Height,0x16),"resize");
                        await Task.Delay(500);
                        g=Native.Measure(target,new Profile());
                        Must(g.Client.Width*9==g.Client.Height*32,"32:9 client geometry");
                        L($"PASS real 32:9 window {g.Client.Width}x{g.Client.Height}");
                    }
                }
                L(target.Title+" "+g.ToString());
                var sample=Demo.Example(g.Client.Width,g.Client.Height);
                using var timeout=new CancellationTokenSource(30000);
                var ct=timeout.Token;
                await Task.Run(()=>{
                    foreach(int mode in new[]{0,1,2}){
                        try{
                            sample.Capture=mode;
                            using var cap=new Capture(target,sample);
                            using var temp=new Template(sample.Scenes[0]);
                            for(int i=0;i<2;i++){
                                using var f=cap.Read(ct);
                                using var gray=Photo.Gray(f.Pixels);
                                L($"mean {Cv2.Mean(gray).Val0}");var h=temp.Find(gray,f.Geometry.View,true);
                                L($"mode={mode} age={f.Age} score={h.Score:F4} {h.Reason} {h.Found}");
                                Must(h.Ok,"capture "+mode);
                                Thread.Sleep(90);
                            }
                        }catch(Exception e){captured=false;L(e.ToString());}
                    }
                });
                win.Activate();
                await Task.Delay(400);
                sample.Capture=0;
                var hist=new History();
                await Task.Run(()=>new Runner(target,sample,RunKind.Live,hist,L,ct).Run()).ContinueWith(a=>{
                    if(a.Exception!=null)L(a.Exception.GetBaseException().Message);
                });
                await Task.Delay(200);
                L("Delivered to own demo "+win.Hits+" / sent "+hist.Total);
                Must(win.Hits==2&&hist.Total==2&&captured,"demo");
                var monitor=target with {Display=g.Monitor};
                var fullProfile=sample.Clone();
                var monitorHistory=new History();
                using(var limit=new CancellationTokenSource(12000)){
                    try{await Task.Run(()=>new Runner(monitor,fullProfile,RunKind.Live,monitorHistory,L,limit.Token).Run());}
                    catch(InvalidOperationException ex){L(ex.Message);}
                }
                L($"Monitor delivered {win.Hits-2} / sent {monitorHistory.Total}");
                Must(win.Hits==4&&monitorHistory.Total==2,"monitor clicks");
                win.Hits=2;win.Paint();
                var cfg=sample.Clone();
                cfg.Scenes.RemoveAt(1);var a=cfg.Scenes[0];a.Next.Clear();a.Count=3;cfg.MaxTotal=3;
                cfg.Countdown=0;cfg.Scan=150;cfg.Stable=2;
                async Task<History> Dry(Profile config,int cancelAfter=3500,Action? afterFirst=null){
                    var h=new History();
                    using var stop=new CancellationTokenSource(cancelAfter);
                    bool triggered=false;
                    try{await Task.Run(()=>new Runner(target,config,RunKind.Preview,h,msg=>{
                        if(h.Total==1&&!triggered&&afterFirst!=null){
                            triggered=true;
                            win.Dispatcher.Invoke(afterFirst);
                        }
                    },stop.Token).Run());}
                    catch(OperationCanceledException){}
                    catch(InvalidOperationException ex){L("Dry end: "+ex.Message);}
                    return h;
                }
                var burst=await Dry(cfg);
                L("Preview consecutive "+burst.Total);Must(burst.Total==3&&win.Hits==2,"burst");
                var times=burst.Clicks.ToArray();
                Must(times[1]-times[0]>=180&&times[2]-times[1]>=180,"interval");
                a.Interval=300000;cfg.MaxTime=3600000;
                var stopped=await Dry(cfg,1500);
                L("Preview 5min wait cancelled: "+stopped.Total);Must(stopped.Total==1,"stop wait");
                a.Count=1;a.Repeat=0;a.Cooldown=150;
                var locked=await Dry(cfg,1400);L("No repeated clicks: "+locked.Total);Must(locked.Total==1,"lock");
                a.Count=3;a.Interval=550;
                var changed=await Dry(cfg,1900,()=>{win.Hits=3;win.Paint();});
                L("Screen changed: "+changed.Total);Must(changed.Total==1,"scene change");
                win.Hits=2;win.Paint();await Task.Delay(200);
                var paused=await Dry(cfg,2500,()=>win.WindowState=WindowState.Minimized);
                L("Minimized: "+paused.Total);Must(paused.Total==1&&win.WindowState==WindowState.Minimized,"minimize");
                L("WINDOW TESTS PASS");result=0;
            }catch(Exception e){L(e.ToString());}
            finally{win.Close();}
        };
        app.Run(win);return result;
    }
    public static int Verify(string[] args){
        using var f=new StreamWriter(LogPath("verify")){AutoFlush=true};
        try{
            f.WriteLine("OpenCV "+Cv2.GetVersionString());
            var p=Demo.Example(640,360);
            p.Validate(true);
            using var m=Photo.Decode(p.Scenes[0].Image);using var g=Photo.Gray(m);
            using var t=new Template(p.Scenes[0]);var h=t.Find(g,new(0,0,m.Width,m.Height),true);
            Must(h.Ok,"template "+h);
            Suite.Check(f,args);
            f.WriteLine("ALL PASS");return 0;
        }catch(Exception e){f.WriteLine(e);return 1;}
    }
}

