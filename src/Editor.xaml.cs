using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.ComponentModel;
using System.Globalization;
using Microsoft.Win32;
using Brush=System.Windows.Media.Brush;
using Point=System.Windows.Point;
using RectShape=System.Windows.Shapes.Rectangle;
using Forms=System.Windows.Forms;
namespace TapCue;
partial class Editor:System.Windows.Window {
    Profile p=new();
    Scene? current;
    Demo? demo;
    Target? Target=>Targets.SelectedItem as Target;
    readonly DispatcherTimer saveTimer=new(){Interval=TimeSpan.FromMilliseconds(900)};
    readonly Forms.NotifyIcon tray=new(){Text="TapCue",Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!)??System.Drawing.SystemIcons.Application};
    readonly Dictionary<TextBox,string> errors=[];
    readonly List<string> messages=[];
    readonly Brush normal=new SolidColorBrush(Color.FromArgb(27,255,255,255));
    static Brush ColorOf(string color)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    int tab,tool,registeredStop;
    bool updating,busy,paused,closing,dirty,restoreFailed;
    RunKind runMode;History history=new();CancellationTokenSource? cancel;
    nint handle;
    Target? pausedTarget;
    int captureVersion;
    bool stopAvailable,shotAvailable,resumeAvailable;
    Profile? deleted;
    BitmapSource? lastPreview;
    readonly string[] colors=["#65D8FF","#FFC172","#7AE5B3","#FF7798","#C2A6FF"];
    public Editor(){
        InitializeComponent();
        L.Apply(this);FillLanguages(L.Preference);
        BuildAbout();
        var area=SystemParameters.WorkArea;
        Width=Math.Min(Width,area.Width-10);Height=Math.Min(Height,area.Height-10);
        if(area.Width<MinWidth||area.Height<MinHeight)WindowState=WindowState.Maximized;
        SizeChanged+=(_,_)=>{
            bool compact=ActualWidth<1100;
            LeftCol.Width=new(compact?186:224);
            RightCol.Width=new(compact?292:321);
            foreach(var b in Tools.Children.OfType<Button>()){
                b.Padding=compact?new(5,6,5,6):new(11,7,11,7);
                b.Margin=new(compact?1:2);
                b.FontSize=compact?12:13;
            }
        };
        saveTimer.Tick+=(_,_)=>SaveAuto();
        SourceInitialized+=(_,_)=>{
            handle=new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle)?.AddHook(Hook);
            try{
                var on=1;DwmSetWindowAttribute(handle,20,ref on,4);
            }catch{}
        };
        Loaded+=(_,_)=>{
            if(File.Exists(Data.Last)){
                try{p=Data.Load(Data.Last);}catch(Exception e){restoreFailed=true;Report(L.S("자동 복구 실패 · ")+e.Message+L.S(" · 기존 파일을 백업한 뒤 새 프로필을 만드세요."));}
            }
            SetupKeys();RefreshTargets();Rebuild(p.Scenes.FirstOrDefault());
            if(!restoreFailed)Report(L.S("대상을 고르면 캡처할 영역에 테두리가 표시됩니다."));
            if(!stopAvailable)Report(L.S("중지 키 사용 중 · 공통 설정에서 다른 키를 선택하세요."));
            if(!shotAvailable||!resumeAvailable)Report(L.S("일부 단축키가 사용 중입니다. 버튼으로도 조작할 수 있습니다."));
        };
        Closing+=OnClosing;
        SystemEvents.SessionSwitch+=Session;
        SystemEvents.PowerModeChanged+=Power;
        tray.DoubleClick+=(_,_)=>Dispatcher.Invoke(RestoreWindow);
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add(L.S("TapCue 열기"),null,(_,_)=>Dispatcher.Invoke(RestoreWindow));
        menu.Items.Add(L.S("중지"),null,(_,_)=>Dispatcher.Invoke(()=>Stop()));
        tray.ContextMenuStrip=menu;
        Targets.SelectionChanged+=(_,_)=>{
            if(updating||!IsLoaded)return;
            if(paused&&pausedTarget!=Target)Stop();
            UpdateCaptureOptions();
            if(Target!=null)HighlightTarget();
        };
        PreviewKeyDown+=(_,e)=>{
            if(AboutLayer.IsVisible){if(e.Key==Key.Escape){CloseAbout(this,new());e.Handled=true;}return;}
            if(e.Key==Key.Escape){Stop();e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.S&&!busy){SaveProfile();e.Handled=true;}
        };
    }
    [DllImport("dwmapi")]static extern int DwmSetWindowAttribute(nint hwnd,int attr,ref int value,int size);
    void Session(object sender,SessionSwitchEventArgs e){if(e.Reason==SessionSwitchReason.SessionLock)cancel?.Cancel();}
    void Power(object sender,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Suspend)cancel?.Cancel();}
    void RestoreWindow(){if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Activate();}
    void OnClosing(object? sender,CancelEventArgs e){
        if(busy){closing=true;cancel?.Cancel();e.Cancel=true;return;}
        closing=true;HideOutline();captureVersion++;SaveAuto();
        SystemEvents.SessionSwitch-=Session;SystemEvents.PowerModeChanged-=Power;
        foreach(int id in new[]{1,2,3})Native.UnregisterHotKey(handle,id);
        tray.Dispose();demo?.Close();
    }
    void SetupKeys(){
        if(handle==0)return;
        foreach(int id in new[]{1,2,3})Native.UnregisterHotKey(handle,id);
        registeredStop=p.StopKey;
        stopAvailable=Native.RegisterHotKey(handle,1,0x4003,(uint)(111+p.StopKey));
        shotAvailable=Native.RegisterHotKey(handle,2,0x4003,120);
        resumeAvailable=Native.RegisterHotKey(handle,3,0x4003,121);
        StopButton.Content=L.S("■  중지");
        StopButton.ToolTip="Ctrl + Alt + F"+registeredStop;
        Mode.Text=L.S("편집 중   ·   중지 Ctrl + Alt + F")+registeredStop;
    }
    void RememberPreview(Mat frame,R view,Pt pt){
        using var area=new Mat(frame,view);using var snap=area.Clone();
        Pt local=new(pt.X-view.X,pt.Y-view.Y);
        int r=Math.Max(10,Math.Max(view.Width,view.Height)/44);
        Cv2.Circle(snap,local,r,new Scalar(25,15,15,255),6,LineTypes.AntiAlias);
        Cv2.Circle(snap,local,r,new Scalar(70,187,255,255),3,LineTypes.AntiAlias);
        Cv2.DrawMarker(snap,local,Scalar.White,MarkerTypes.Cross,r,2);
        using var reduced=new Mat();var k=Math.Min(1,1500d/Math.Max(view.Width,view.Height));
        Cv2.Resize(snap,reduced,new Sz(Math.Max(1,(int)(snap.Width*k)),Math.Max(1,(int)(snap.Height*k))),0,0,InterpolationFlags.Area);
        lastPreview=Photo.Bitmap(Photo.Png(reduced));
    }
    void ShowPreview(){
        if(lastPreview==null)return;
        var im=new Image{Source=lastPreview,Stretch=Stretch.Uniform,Margin=new(12)};
        var d=new System.Windows.Window{Title=L.S("마지막 미리보기 · 주황색 원 안의 십자가가 예정 위치입니다"),Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=Math.Min(860,ActualWidth-30),Height=Math.Min(670,ActualHeight-30),Background=ColorOf("#16182D"),Content=im};
        d.ShowDialog();
    }
    nint Hook(nint h,int m,nint w,nint l,ref bool handled){
        if(m==0x0312){
            handled=true;
            if(w==1)Stop();
            if(AboutLayer.IsVisible)return 0;
            if(w==2&&!busy&&!paused)TakePhoto(false);
            if(w==3){if(busy)Pause(this,new());else if(paused)Start(runMode,true);}
        }
        return 0;
    }
    void Report(string msg,bool record=true){
        Status.Text=msg;Status.ToolTip=msg;
        if(tray.Visible){string text="TapCue · "+Mode.Text+" · "+msg;tray.Text=text[..Math.Min(62,text.Length)];}
        if(!record)return;
        if(p.LogFile){
            try{
                Directory.CreateDirectory(Data.Folder);
                var file=Path.Combine(Data.Folder,"events.log");
                if(File.Exists(file)&&new FileInfo(file).Length>1_000_000)File.Move(file,file+".old",true);
                if(!msg.Contains(@":\")&&!msg.Contains(@"\\"))File.AppendAllText(file,DateTime.Now.ToString("s")+"  "+msg+Environment.NewLine);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        messages.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"   "+msg);if(messages.Count>150)messages.RemoveAt(messages.Count-1);
        if(Log.IsVisible)Log.Text=string.Join(Environment.NewLine,messages);
    }
    void ShowLog(object s,RoutedEventArgs e){
        Log.Visibility=Log.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
        Log.Text=string.Join(Environment.NewLine,messages);
    }
    void Error(Exception ex){Report(ex.GetBaseException().Message);MessageBox.Show(this,ex.GetBaseException().Message,"TapCue",MessageBoxButton.OK,MessageBoxImage.Information);}
    bool Ask(string t)=>MessageBox.Show(this,t,"TapCue",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK;
    void Changed(){
        if(updating)return;
        dirty=true;saveTimer.Stop();saveTimer.Start();
        if(paused)Report(L.S("변경한 설정은 재개 시 적용됩니다."));
    }
    void SaveAuto(){
        saveTimer.Stop();if(!dirty||restoreFailed)return;
        try{Data.Save(p,Data.Last);dirty=false;}catch(Exception e){Report(L.S("자동 저장 실패 · ")+e.Message);}
    }
    void SaveProfile(object? sender=null,RoutedEventArgs? e=null){
        if(!Valid())return;
        var dialog=new SaveFileDialog{Filter=L.S("TapCue 프로필|*.tapcue"),FileName=L.S("내 장면.tapcue")};
        if(dialog.ShowDialog(this)==true)try{Data.Save(p,dialog.FileName);Report(L.S("저장됨 · ")+Path.GetFileName(dialog.FileName),false);}catch(Exception ex){Error(ex);}
    }
    bool ReplaceOk()=>p.Scenes.Count==0||Ask(L.S("현재 장면을 교체합니다. 필요한 경우 먼저 저장하세요.\n계속할까요?"));
    void Replace(Profile next){
        if(paused)Stop();
        p=next;deleted=null;restoreFailed=false;SetupKeys();Rebuild(p.Scenes.FirstOrDefault());Changed();SaveAuto();
    }
    void NewProfile(object s,RoutedEventArgs e){if(ReplaceOk()){Replace(new());SelectDisplay();Report(L.S("대상을 고르면 캡처할 영역에 테두리가 표시됩니다."));}}
    void LoadProfile(object s,RoutedEventArgs e){
        var d=new OpenFileDialog{Filter=L.S("TapCue 프로필|*.tapcue;*.bak")};
        if(d.ShowDialog(this)==true&&ReplaceOk())try{Replace(Data.Load(d.FileName));SelectDisplay();Report(L.S("대상을 고르면 캡처할 영역에 테두리가 표시됩니다."));}catch(Exception ex){Error(ex);}
    }
    void UpdateChoices(object sender,EventArgs e)=>RefreshTargets();
    void SelectDisplay(){
        RefreshTargets();
        Targets.SelectedItem=Targets.Items.OfType<Target>().FirstOrDefault(x=>x.FullScreen);
        UpdateCaptureOptions();
    }
    void RefreshTargets(){
        var last=Target;var list=Native.Displays();
        if(demo!=null&&Native.Get(new WindowInteropHelper(demo).Handle,true) is Target item)list.Add(item);
        list.AddRange(Native.Windows());
        updating=true;
        Targets.ItemsSource=list;
        Targets.SelectedItem=last==null?list.FirstOrDefault(x=>x.FullScreen):list.Find(x=>x.Hwnd==last.Hwnd&&x.Start==last.Start&&x.Display==last.Display);
        updating=false;
        if(last!=null&&Target==null){if(paused)Stop();Report(L.S("대상 창을 선택하세요."));}
        Targets.ToolTip=L.S("대상을 고르면 캡처할 영역에 테두리가 표시됩니다.");
        UpdateCaptureOptions();
    }
    async void OpenDemo(object sender,RoutedEventArgs e){
        if(!ReplaceOk())return;
        try{
            demo?.Close();demo=new Demo();demo.Closed+=(_,_)=>demo=null;
            demo.Show();
            await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
            if(demo==null)return;
            RefreshTargets();
            Targets.SelectedItem=Targets.Items.OfType<Target>().FirstOrDefault(x=>x.Hwnd==new WindowInteropHelper(demo).Handle);
            if(Target==null||Target.Hwnd!=new WindowInteropHelper(demo).Handle)throw new Exception(L.S("연습 창을 확인하세요."));
            var g=Native.Measure(Target,new());
            Replace(Demo.Example(g.Client.Width,g.Client.Height));
            Activate();Report(L.S("연습 모드 · 자동 실행을 누르면 연습 창에서 두 버튼을 클릭합니다."));
        }catch(Exception ex){Error(ex);}
    }
    void Rebuild(Scene? selected){
        updating=true;Scenes.Items.Clear();
        foreach(var a in p.Scenes){
            var panel=new DockPanel();
            var im=new Image{Width=39,Height=48,Source=Photo.Bitmap(a.Image,80),Stretch=Stretch.UniformToFill,Margin=new(0,0,9,0)};
            im.Clip=new RectangleGeometry(new(0,0,39,48),7,7);
            panel.Children.Add(im);
            var desc=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            desc.Children.Add(new TextBlock{Text=a.Name,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});
            desc.Children.Add(new TextBlock{Text=!a.Enabled?L.S("사용 안 함"):a.Entry==2?L.S("■  정지 조건"):(a.Entry==1?L.S("↳  연결"):L.S("독립"))+" · "+a.Count+L.S("회"),Foreground=ColorOf("#C8C6E6"),FontSize=12,Margin=new(0,4,0,0)});
            panel.Children.Add(desc);Scenes.Items.Add(new ListBoxItem{Content=panel,Tag=a,ToolTip=a.Name});
        }
        SceneCount.Text=p.Scenes.Count.ToString();Scenes.SelectedIndex=selected==null?-1:p.Scenes.IndexOf(selected);
        updating=false;Select(selected);
    }
    void SceneSelected(object sender,SelectionChangedEventArgs e){
        if(!updating&&Scenes.SelectedItem is ListBoxItem item)Select((Scene)item.Tag);
    }
    void Select(Scene? a){
        current=a;undo.Clear();zoom=1;tool=0;
        SceneActions.Visibility=LinkButton.Visibility=ZoomActions.Visibility=AreaTools.Visibility=a==null?Visibility.Collapsed:Visibility.Visible;
        MoveUp.IsEnabled=a!=null&&p.Scenes.IndexOf(a)>0;
        MoveDown.IsEnabled=a!=null&&p.Scenes.IndexOf(a)<p.Scenes.Count-1;
        Points.IsEnabled=Preview.IsEnabled=Once.IsEnabled=StartButton.IsEnabled=a!=null&&!busy;
        Empty.Visibility=a==null?Visibility.Visible:Visibility.Collapsed;
        RefImage.Source=a==null?null:Photo.Bitmap(a.Image);CanvasTitle.Text=a?.Name??L.S("장면 편집");
        Coords.Text="";Configure();RefreshView();
        if(a!=null)Scenes.ScrollIntoView(Scenes.SelectedItem);
    }
    void AddImage(object sender,RoutedEventArgs e)=>Import(false);
    void AddNext(object sender,RoutedEventArgs e)=>Import(true);
    void Import(bool link){
        var d=new OpenFileDialog{Filter=L.S("사진|*.png;*.jpg;*.jpeg;*.bmp"),Multiselect=true};
        if(d.ShowDialog(this)!=true)return;
        try{foreach(var path in d.FileNames)Add(Photo.Read(path),Path.GetFileNameWithoutExtension(path),link);}
        catch(Exception ex){Error(ex);}
    }
    void Add(byte[] bytes,string name,bool link){
        if(p.Scenes.Count>=100)throw new Exception(L.S("프로필당 최대 100개입니다."));
        Scene scene=new(){Image=bytes,Name=name[..Math.Min(name.Length,90)]};
        if(link&&current!=null){scene.Entry=1;current.Next.Add(scene.Id);}
        p.Scenes.Add(scene);Rebuild(scene);Changed();Report(L.S("글자·아이콘을 드래그해 찾을 곳을 정하세요. 누를 곳은 자동 제안됩니다."));
    }
    void Duplicate(object sender,RoutedEventArgs e){
        if(current==null||p.Scenes.Count>=100)return;
        var copy=current.Clone();copy.Name=copy.Name[..Math.Min(copy.Name.Length,92)]+L.S(" 복사");copy.Id=Guid.NewGuid();copy.Enabled=false;copy.Entry=0;
        p.Scenes.Insert(p.Scenes.IndexOf(current)+1,copy);Rebuild(copy);Changed();
    }
    void RemoveScene(object sender,RoutedEventArgs e){
        if(current==null||!Ask(current.Name+L.S(" 장면과 이 장면으로 향하는 연결을 삭제할까요?")))return;
        deleted=p.Clone();
        var old=current;int i=p.Scenes.IndexOf(old);p.Scenes.Remove(old);foreach(var a in p.Scenes)a.Next.Remove(old.Id);
        Rebuild(p.Scenes.ElementAtOrDefault(Math.Max(0,i-1)));Changed();
        Report(L.S("장면 삭제 · 공통 탭에서 삭제 직전 상태로 복원할 수 있습니다."));
    }
    void Shift(int delta){
        if(current==null)return;
        int i=p.Scenes.IndexOf(current);if(i+delta<0||i+delta>=p.Scenes.Count)return;
        p.Scenes.RemoveAt(i);p.Scenes.Insert(i+delta,current);Rebuild(current);Changed();
    }
    void Up(object sender,RoutedEventArgs e)=>Shift(-1);
    void Down(object sender,RoutedEventArgs e)=>Shift(1);
    void Shoot(object s,RoutedEventArgs e)=>TakePhoto(true);
    async void TakePhoto(bool wait){
        if(Target is not Target t){Report(L.S("먼저 상단에서 대상 창을 선택하세요."));return;}
        HideOutline();int v=++captureVersion;
        try{
            if(t.FullScreen){
                if(WindowState!=WindowState.Minimized)WindowState=WindowState.Minimized;
                await Task.Delay(wait?1200:300);
            }else if(wait){
                Report(L.S("10초 이내에 대상 창으로 전환하세요. 1초 후 촬영합니다."));
                WindowState=WindowState.Minimized;
                if(demo!=null&&new WindowInteropHelper(demo).Handle==t.Hwnd)demo.Activate();
                long until=Environment.TickCount64+10000;
                while(Native.GetForegroundWindow()!=t.Hwnd&&Environment.TickCount64<until&&v==captureVersion)await Task.Delay(100);
                await Task.Delay(1000);
            }
            if(busy||v!=captureVersion)return;
            Native.Active(t);var config=p.Clone();
            var data=await Task.Run(()=>{
                using var cap=new Capture(t,config);using var f=cap.Read(default);
                using var area=new Mat(f.Pixels,f.Geometry.View);
                if(Cv2.Mean(area).Val0<1)throw new Exception(L.S("검은 화면입니다. 공통 설정에서 캡처 방식을 확인하세요."));
                return Photo.Png(area);
            });
            if(!busy&&v==captureVersion)Add(data,L.S("캡처 ")+DateTime.Now.ToString("HH-mm-ss"),false);
        }catch(Exception ex){Report(L.S("촬영 실패 · ")+ex.Message);}
        finally{if(!closing&&v==captureVersion)RestoreWindow();}
    }
    void Tab(object sender,RoutedEventArgs e){tab=sender==SceneTab?0:sender==MoreTab?1:2;ShowTab();}
    void ShowTab(){
        var tabs=new[]{SceneTab,MoreTab,GlobalTab};var panels=new[]{SceneSettings,MoreSettings,GlobalSettings};
        for(int i=0;i<3;i++){
            tabs[i].Background=i==tab?ColorOf("#554882"):normal;
            panels[i].Visibility=i==tab?Visibility.Visible:Visibility.Collapsed;
        }
        Settings.ScrollToTop();
    }
    bool Valid(){
        if(errors.Count==0)return true;
        var item=errors.First();Report(item.Value);tab=MoreSettings.IsAncestorOf(item.Key)?1:GlobalSettings.IsAncestorOf(item.Key)?2:0;ShowTab();item.Key.Focus();item.Key.BringIntoView();return false;
    }
    TextBlock Text(StackPanel panel,string label,bool heading=false){
        var t=new TextBlock{Text=label,Style=(Style)FindResource(heading?"Heading":"Hint"),Margin=heading?new(1,10,0,6):new(2,4,0,7)};
        panel.Children.Add(t);return t;
    }
    DockPanel Row(StackPanel panel,string label){
        var row=new DockPanel{Margin=new(0,2,0,2)};
        var l=new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center,Width=104,TextWrapping=TextWrapping.Wrap};
        row.Children.Add(l);panel.Children.Add(row);return row;
    }
    TextBox Field(StackPanel panel,string label,string value,Action<string> set){
        var row=Row(panel,label);var b=new TextBox{Text=value,MaxLength=96,ToolTip=label};row.Children.Add(b);
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        b.TextChanged+=(_,_)=>{
            if(updating)return;
            try{set(b.Text);errors.Remove(b);b.ClearValue(BackgroundProperty);b.ToolTip=label;Changed();}
            catch(Exception ex){errors[b]=label+" · "+ex.Message;b.Background=ColorOf("#783747");Report(errors[b],false);b.ToolTip=errors[b];}
        };return b;
    }
    TextBox Num(StackPanel panel,string label,int val,int lo,int hi,Action<int> set)=>Field(panel,label,val.ToString(),v=>{
        if(!int.TryParse(v,out int i)||i<lo||i>hi)throw new FormatException(L.F("{0} ~ {1} 정수를 입력하세요.",lo,hi));set(i);
    });
    TextBox Time(StackPanel panel,string label,int val,Action<int> set,int min=0,int max=86400000)=>Field(panel,label,Data.Fmt(val),v=>set(Data.Time(v,min,max)));
    void Chips(StackPanel panel,TextBox box,params string[] names){
        var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
        foreach(var n in names){
            var b=new Button{Content=n,FontSize=12,Padding=new(8,4,8,4)};
            b.Click+=(_,_)=>box.Text=n;row.Children.Add(b);
        }
        panel.Children.Add(row);
    }
    ComboBox Choice(StackPanel panel,string label,int index,string[] values,Action<int> set){
        var c=new ComboBox{ItemsSource=values,SelectedIndex=index};Row(panel,label).Children.Add(c);
        c.SelectionChanged+=(_,_)=>{if(!updating&&c.SelectedIndex>=0){set(c.SelectedIndex);Changed();}};
        c.PreviewMouseWheel+=(_,e)=>{if(!c.IsDropDownOpen){e.Handled=true;Settings.ScrollToVerticalOffset(Settings.VerticalOffset-e.Delta*.45);}};
        return c;
    }
    CheckBox Toggle(StackPanel panel,string label,bool val,Action<bool> set){
        var t=new CheckBox{Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap},IsChecked=val};
        t.Click+=(_,_)=>{set(t.IsChecked==true);Changed();};panel.Children.Add(t);return t;
    }
    void ActionButton(StackPanel panel,string label,Action click){
        var b=new Button{Content=new TextBlock{Text=label,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap}};b.Click+=(_,_)=>click();panel.Children.Add(b);
    }
    void Configure(){
        updating=true;errors.Clear();
        var a=SceneSettings;var b=MoreSettings;var g=GlobalSettings;
        a.Children.Clear();b.Children.Clear();g.Children.Clear();
        if(current is Scene s){
            void Rename(){
                CanvasTitle.Text=s.Name;
                if(Scenes.SelectedItem is ListBoxItem it&&it.Content is DockPanel dp&&dp.Children[1] is StackPanel sp){
                    ((TextBlock)sp.Children[0]).Text=s.Name;
                    ((TextBlock)sp.Children[1]).Text=!s.Enabled?L.S("사용 안 함"):s.Entry==2?L.S("■ 정지 조건"):(s.Entry==1?L.S("↳ 연결"):L.S("독립"))+" · "+s.Count+L.S("회");
                }
            }
            Field(a,L.S("장면 이름"),s.Name,v=>{if(v.Trim()=="")throw new FormatException(L.S("이름을 입력하세요."));s.Name=v.Trim();Rename();});
            Toggle(a,L.S("이 장면 사용"),s.Enabled,v=>{s.Enabled=v;Rename();});
            Text(a,L.S("언제 찾을까요?"),true);
            var idle=Time(a,L.S("확인 주기"),s.Idle==0?p.Scan:s.Idle,v=>s.Idle=v,100);
            idle.IsEnabled=s.Idle!=0;
            Toggle(a,L.S("공통 주기 사용"),s.Idle==0,v=>{idle.IsEnabled=!v;if(v){idle.Text=Data.Fmt(p.Scan);s.Idle=0;}else s.Idle=p.Scan;});
            if(s.Entry==1)Text(a,L.S("연결 대기 중에는 이전 장면의 빠른 확인 주기가 적용됩니다."));
            Text(a,L.S("찾았을 때"),true);
            var kind=Choice(a,L.S("누르는 방식"),s.Method,[L.S("무작위 위치"),L.S("중앙"),L.S("더블클릭")],v=>s.Method=v);
            var count=Num(a,L.S("클릭 횟수"),s.Count,1,100,v=>{s.Count=v;Rename();});
            var delay=Time(a,L.S("첫 클릭 대기"),s.Delay,v=>s.Delay=v);
            var gap=Time(a,L.S("클릭 간격"),s.Interval,v=>s.Interval=v,50);
            Chips(a,gap,L.S("0.18초"),L.S("1초"),L.S("30초"),L.S("1분"));
            var chips=a.Children[a.Children.Count-1];
            var note=Text(a,"");
            void Summary(){
                count.IsEnabled=s.Method!=2;
                ((DockPanel)gap.Parent).Visibility=chips.Visibility=s.Count==1?Visibility.Collapsed:Visibility.Visible;
                long last=s.Delay+(s.Count-1L)*s.Interval;
                note.Text=s.Entry==2?L.S("발견하면 클릭 없이 일시정지합니다."):s.Count==1?(s.Delay==0?L.S("인식 즉시 한 번 클릭"):Data.Fmt(s.Delay)+L.S(" 뒤 한 번 클릭")):L.F("{0}회 · 마지막 클릭까지 최소 {1}",s.Count,Data.Fmt(last));
                if(s.Count>1&&s.Entry!=2)note.Text+="\n"+string.Join(" → ",Enumerable.Range(0,Math.Min(4,s.Count)).Select(n=>Data.Fmt(s.Delay+(long)n*s.Interval)))+(s.Count>4?" …":"");
                if(last>=p.MaxTime)note.Text+=L.S("  ·  세션 시간 초과");
            }
            foreach(var c in new[]{count,delay,gap})c.TextChanged+=(_,_)=>Summary();
            kind.SelectionChanged+=(_,_)=>{if(s.Method==2){count.Text="2";gap.Text=Data.Fmt(Math.Min(180,Math.Max(50,(int)Native.GetDoubleClickTime()/2)));}Summary();};
            Summary();
            Text(a,L.S("기본 단위는 초입니다. 예) 30초, 1분 30초"));
            Num(a,L.S("안쪽 여백 (%)"),s.Inset,0,45,v=>s.Inset=v);
            Text(a,L.S("재실행"),true);
            Choice(a,L.S("반복 조건"),s.Repeat,[L.S("재진입 시"),L.S("한 번만"),L.S("화면 유지 중")],v=>s.Repeat=v);
            Time(a,L.S("최소 대기"),s.Cooldown,v=>s.Cooldown=v,100);
            Num(a,L.S("최대 묶음 수"),s.MaxRuns,0,99999,v=>s.MaxRuns=v);
            Text(a,L.S("0은 묶음 수 제한 없음. 공통 안전 한도는 유지됩니다."));
            Text(b,L.S("검색 조건"),true);
            Choice(b,L.S("찾을 범위"),s.SearchMode,[L.S("우선 영역 → 전체"),L.S("지정 영역만"),L.S("전체 화면")],v=>s.SearchMode=v);
            Choice(b,L.S("실행 조건"),s.Entry,[L.S("독립 실행"),L.S("연결 전용"),L.S("정지 조건")],v=>{s.Entry=v;Rename();Summary();});
            Num(b,L.S("우선순위"),s.Priority,0,999,v=>s.Priority=v);
            Num(b,L.S("일치 기준 (%)"),s.Threshold,50,100,v=>s.Threshold=v);
            Num(b,L.S("후보 차이 (%p)"),s.Gap,0,50,v=>s.Gap=v);
            Text(b,L.S("높은 우선순위부터 검사합니다. 보조 조건은 같은 화면에서 반드시 찾아야 하는 두 번째 모양입니다."));
            Text(b,L.S("다음 장면"),true);
            foreach(var other in p.Scenes.Where(v=>v!=s&&v.Entry!=2)){
                Toggle(b,other.Name,s.Next.Contains(other.Id),v=>{if(v)s.Next.Add(other.Id);else s.Next.Remove(other.Id);});
            }
            if(p.Scenes.Count<2)Text(b,L.S("왼쪽의 ‘다음 장면 추가’로 연결할 수 있습니다."));
            Time(b,L.S("빠른 확인"),s.Follow,v=>s.Follow=v,100);
            Time(b,L.S("대기 만료"),s.Timeout,v=>s.Timeout=v,100);
            Toggle(b,L.S("연결 시간 초과 시 일시정지"),s.PauseTimeout,v=>s.PauseTimeout=v);
            Text(b,L.S("연결 전용 장면은 이전 장면이 실행된 뒤에만 찾습니다. 정지 조건 장면은 클릭하지 않습니다."));

            Text(b,L.S("배치별 대체 사진"),true);
            Text(b,L.S("동작은 공유하고 사진별로 위치를 지정합니다. 편집할 사진을 누르면 맨 앞으로 가져옵니다."));
            for(int i=0;i<s.Alternatives.Count;i++){
                int index=i;
                var layout=s.Alternatives[i];
                ActionButton(b,L.F("대체 사진 {0} 편집",i+1)+(layout.Anchor.Valid?"":L.S(" · 미지정")),()=>{
                    s.Alternatives[index]=Layout.Copy(s);layout.Apply(s);Rebuild(s);Changed();
                });
            }
            ActionButton(b,L.S("＋ 대체 사진 등록"),()=>ChangeImage(s,true));
            ActionButton(b,L.S("현재 사진 교체 · 기존 영역 유지"),()=>ChangeImage(s,false));
            if(s.Alternatives.Count>0)ActionButton(b,L.S("현재 사진 제거"),()=>{
                if(!Ask(L.S("현재 사진을 제거하고 첫 번째 대체 사진을 사용합니다.")))return;
                s.Alternatives[0].Apply(s);s.Alternatives.RemoveAt(0);Rebuild(s);Changed();
            });
            if(p.Scenes.Count>1)ActionButton(b,L.S("다른 장면에 동작 일괄 적용"),()=>Batch(s));
        }else{
            Text(a,L.S("사진을 등록하면 횟수와 간격을 설정할 수 있습니다."));Text(b,L.S("사진을 먼저 등록하세요."));
        }
        ActionButton(g,L.S("ⓘ   앱 정보"),()=>AboutClick(this,new()));
        Text(g,L.S("화면 캡처"),true);
        windowOptions=new StackPanel();g.Children.Add(windowOptions);
        Choice(windowOptions,L.S("방식"),p.Capture,[L.S("대상 창"),L.S("모니터 전체"),L.S("보이는 창 복사")],v=>{p.Capture=v;HighlightTarget();});
        Text(windowOptions,L.S("모니터 전체를 찾아도 선택한 창 안에서만 클릭합니다. 창 복사는 가려진 부분을 볼 수 없습니다."));
        monitorHint=Text(g,L.S("전체 화면을 확인하고 시작 시 맨 앞에 있는 창 안에서만 클릭합니다."));
        UpdateCaptureOptions();
        ActionButton(g,L.S("표시 영역 설정 · 검은 띠 보정"),SetView);
        ActionButton(g,L.S("전체 영역으로 복원"),()=>{p.View=Box.Full;Changed();HighlightTarget();Report(L.S("표시 영역 전체로 복원"));});
        Toggle(g,L.S("여러 배율에서 찾기"),p.ExtraScale,v=>p.ExtraScale=v);
        Toggle(g,L.S("단색 배경"),p.Solid,v=>{p.Solid=v;Theme();});
        Theme();
        Text(g,L.S("공통 시간"),true);
        var scan=Time(g,L.S("기본 확인 주기"),p.Scan,v=>p.Scan=v,100);
        Chips(g,scan,L.S("2초"),L.S("30초"),L.S("1분"),L.S("5분"));
        scan.TextChanged+=(_,_)=>{if(current?.Idle==0)Dispatcher.InvokeAsync(()=>{if(current?.Idle==0&&errors.Count==0&&tab==2)ConfigureRefreshIdle();});};
        Time(g,L.S("시작 전 대기"),p.Countdown,v=>p.Countdown=v,0,60000);
        Num(g,L.S("연속 확인 수"),p.Stable,1,5,v=>p.Stable=v);
        Time(g,L.S("재확인 간격"),p.Confirm,v=>p.Confirm=v,10,10000);
        Num(g,L.S("이탈 확인 수"),p.Absence,1,10,v=>p.Absence=v);
        Time(g,L.S("화면 유효 시간"),p.Age,v=>p.Age=v,50,3000);
        Time(g,L.S("대기 중 확인"),p.Guard,v=>{if(v is >0 and <100)throw new FormatException(L.S("0초 또는 0.1초 이상"));p.Guard=v;});
        Text(g,L.S("대기 중 확인이 0초면 기본 주기와 클릭 직전에 확인합니다."));
        Text(g,L.S("실행 보호"),true);
        Choice(g,L.S("중지 Ctrl+Alt"),Array.IndexOf(new[]{5,6,7,8,11},p.StopKey),["F5","F6","F7","F8","F11"],i=>{
            p.StopKey=new[]{5,6,7,8,11}[i];SetupKeys();if(!stopAvailable)Report(L.S("중지 키가 사용 중입니다."));
        });
        Toggle(g,L.S("마우스 이동 시 일시정지"),p.PauseMouse,v=>p.PauseMouse=v);
        Time(g,L.S("세션 시간"),p.MaxTime,v=>p.MaxTime=v,1000);
        Num(g,L.S("분당 클릭 한도"),p.MaxMinute,1,600,v=>p.MaxMinute=v);
        Num(g,L.S("총 클릭 한도"),p.MaxTotal,0,1000000,v=>p.MaxTotal=v);
        Text(g,L.S("총 클릭 0은 제한 없음입니다. Ctrl+Alt+F9로 촬영, Ctrl+Alt+F10으로 일시정지·재개합니다."));
        Text(g,L.S("활성 시간대"),true);
        static int Minutes(string text){
            if(!TimeOnly.TryParseExact(text,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var time))throw new FormatException(L.S("예) 09:30"));
            return time.Hour*60+time.Minute;
        }
        Field(g,L.S("허용 시작"),$"{p.StartMinute/60:00}:{p.StartMinute%60:00}",s=>p.StartMinute=Minutes(s));
        Field(g,L.S("허용 종료"),$"{p.EndMinute/60:00}:{p.EndMinute%60:00}",s=>p.EndMinute=Minutes(s));
        Text(g,L.S("시작과 종료가 같으면 항상 허용합니다. 종료 시간에 일시정지하며 자동 재개하지 않습니다."));
        Toggle(g,L.S("중단 알림음"),p.Alert,v=>p.Alert=v);
        Toggle(g,L.S("동작 기록을 파일로 보관"),p.LogFile,v=>p.LogFile=v);
        Text(g,L.S("기록은 %LOCALAPPDATA%\\TapCue에 저장됩니다. 사진은 기록하지 않습니다."));
        if(deleted!=null)ActionButton(g,L.S("삭제 직전 상태로 복원"),()=>{
            if(deleted!=null&&Ask(L.S("삭제 후 편집도 함께 되돌립니다. 복원할까요?")))Replace(deleted);
        });
        updating=false;ShowTab();
    }
    void ConfigureRefreshIdle(){
        foreach(var row in SceneSettings.Children.OfType<DockPanel>()){
            if(row.Children[0] is TextBlock l&&l.Text==L.S("확인 주기")&&row.Children[1] is TextBox b){updating=true;b.Text=Data.Fmt(p.Scan);updating=false;}
        }
    }
    void Theme(){
        Glow.Visibility=p.Solid||SystemParameters.HighContrast?Visibility.Collapsed:Visibility.Visible;
        Backdrop.Background=Glow.IsVisible||Glow.Visibility==Visibility.Visible?(Brush)FindResource("bg"):ColorOf("#191B2C");
    }
    void ChangeImage(Scene s,bool variant){
        if(variant&&s.Alternatives.Count>=8){Report(L.S("대체 사진은 최대 8장입니다."));return;}
        var d=new OpenFileDialog{Filter=L.S("사진|*.png;*.jpg;*.jpeg;*.bmp")};
        if(d.ShowDialog(this)!=true)return;
        try{
            var image=Photo.Read(d.FileName);
            if(variant){
                s.Alternatives.Add(Layout.Copy(s));s.Anchor=s.Click=s.Required=s.Exclude=default;s.Search=Box.Full;
            }
            s.Image=image;Rebuild(s);Changed();Report(L.S("현재 사진의 영역을 확인하세요."));
        }catch(Exception e){Error(e);}
    }
    void Batch(Scene s){
        var d=new System.Windows.Window{Title=L.S("시간 · 클릭 일괄 적용"),Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=400,Height=420,Background=ColorOf("#22233E"),Foreground=Brushes.White};
        var panel=new StackPanel{Margin=new(16)};
        d.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var picks=new List<Scene>();
        Text(panel,L.S("확인 주기, 첫 대기, 클릭 방식·횟수·간격, 여백을 복사합니다. 영역과 연결 조건은 유지됩니다."));
        foreach(var other in p.Scenes.Where(a=>a!=s&&a.Entry!=2)){
            var c=new CheckBox{Content=other.Name,Margin=new(4),Foreground=Brushes.White};
            c.Click+=(_,_)=>{if(c.IsChecked==true)picks.Add(other);else picks.Remove(other);};panel.Children.Add(c);
        }
        var apply=new Button{Content=L.S("선택 장면에 적용"),Padding=new(8)};panel.Children.Add(apply);
        apply.Click+=(_,_)=>d.DialogResult=true;
        if(d.ShowDialog()!=true||picks.Count==0)return;
        foreach(var other in picks){
            other.Idle=s.Idle;other.Delay=s.Delay;other.Method=s.Method;other.Count=s.Count;other.Interval=s.Interval;other.Inset=s.Inset;
        }
        Rebuild(s);Changed();Report(picks.Count+L.S("개 장면에 적용했습니다."));
    }
    double zoom=1;
    BitmapSource? PhotoSource=>RefImage.Source as BitmapSource;
    readonly Stack<Box[]> undo=[];
    Box[] Boxes()=>current is Scene a?[a.Anchor,a.Click,a.Required,a.Exclude,a.Search]:[];
    void Set(Box b){
        if(current==null)return;
        switch(tool){case 0:current.Anchor=b;break;case 1:current.Click=b;break;case 2:current.Required=b;break;case 3:current.Exclude=b;break;case 4:current.Search=b;break;}
    }
    void Tool(object s,RoutedEventArgs e){
        if(dragging)return;
        tool=int.Parse((string)((Button)s).Tag);Draw();
    }
    void ClearBox(object s,RoutedEventArgs e){if(current==null)return;undo.Push(Boxes());Set(tool==4?Box.Full:default);Draw();Changed();}
    void Undo(object s,RoutedEventArgs e){
        if(current==null||!undo.TryPop(out var old))return;
        (current.Anchor,current.Click,current.Required,current.Exclude,current.Search)=(old[0],old[1],old[2],old[3],old[4]);Draw();Changed();
    }
    void Fit(object s,RoutedEventArgs e){zoom=1;RefreshView();}
    void Bottom(object s,RoutedEventArgs e){
        if(PhotoSource==null)return;
        zoom=Math.Clamp((Scroll.ActualWidth-28)*PhotoSource.PixelHeight/(PhotoSource.PixelWidth*(Scroll.ActualHeight-24)),1,15);RefreshView();
        Dispatcher.InvokeAsync(()=>Scroll.ScrollToBottom(),DispatcherPriority.Loaded);
    }
    void ZoomOut(object s,RoutedEventArgs e){zoom=Math.Max(1,zoom/1.4);RefreshView();}
    void ZoomIn(object s,RoutedEventArgs e){zoom=Math.Min(15,zoom*1.4);RefreshView();}
    void Resized(object s,SizeChangedEventArgs e){if(IsLoaded)RefreshView();}
    void RefreshView(){
        var im=PhotoSource;if(im==null){Surface.Visibility=Visibility.Collapsed;return;}
        Surface.Visibility=Visibility.Visible;
        double scale=Math.Min(Math.Max(20,Scroll.ActualWidth-24)/im.PixelWidth,Math.Max(20,Scroll.ActualHeight-24)/im.PixelHeight)*zoom;
        Surface.Width=RefImage.Width=scale*im.PixelWidth;Surface.Height=RefImage.Height=scale*im.PixelHeight;Draw();
    }
    void Draw(){
        if(current==null||PhotoSource==null)return;
        if(Surface.Children.Count>1)Surface.Children.RemoveRange(1,Surface.Children.Count-1);
        var list=Boxes();
        foreach(var b in Tools.Children.OfType<Button>()){
            int i=int.Parse((string)b.Tag);
            b.BorderBrush=i==tool?ColorOf(colors[i]):Brushes.Transparent;
            b.Foreground=ColorOf(colors[i]);b.Background=i==tool?ColorOf("#34334D"):normal;
        }
        foreach(int i in Enumerable.Range(0,5).OrderBy(i=>i==tool?1:0)){
            var b=list[i];if(!b.Valid||i==4&&b==Box.Full&&i!=tool)continue;
            var shape=new RectShape{Width=b.W*Surface.Width,Height=b.H*Surface.Height,Stroke=ColorOf(colors[i]),StrokeThickness=i==tool?2:1.5,Fill=i==tool?ColorOf("#25"+colors[i][1..]):Brushes.Transparent,IsHitTestVisible=false};
            if(i!=0)shape.StrokeDashArray=new DoubleCollection{(double)i+2,2};
            Canvas.SetLeft(shape,b.X*Surface.Width);Canvas.SetTop(shape,b.Y*Surface.Height);Surface.Children.Add(shape);
            if(i==tool){
                foreach(double x in new[]{b.X,b.X+b.W/2,b.X+b.W})
                foreach(double y in new[]{b.Y,b.Y+b.H/2,b.Y+b.H}){
                    if(x==b.X+b.W/2&&y==b.Y+b.H/2)continue;
                    var handle=new RectShape{Width=6,Height=6,Fill=ColorOf(colors[i]),IsHitTestVisible=false};
                    Canvas.SetLeft(handle,x*Surface.Width-3);Canvas.SetTop(handle,y*Surface.Height-3);Surface.Children.Add(handle);
                }
            }
        }
        var r=list[tool].Pixels(PhotoSource.PixelWidth,PhotoSource.PixelHeight);
        Coords.Text=list[tool].Valid?$"{r.X}, {r.Y}  ·  {r.Width} × {r.Height} px":L.S("드래그하여 지정");Coords.ToolTip=Coords.Text;
    }
    Point origin;Box old;int xEdge,yEdge;bool moving,dragging;
    Point Normal(MouseEventArgs e){
        var p=e.GetPosition(Surface);return new(Math.Clamp(p.X/Surface.Width,0,1),Math.Clamp(p.Y/Surface.Height,0,1));
    }
    void Begin(object sender,MouseButtonEventArgs e){
        if(current==null)return;
        Surface.Focus();origin=Normal(e);old=Boxes()[tool];moving=false;xEdge=yEdge=0;
        double dx=6/Surface.Width,dy=6/Surface.Height;
        if(old.Valid&&Keyboard.Modifiers!=ModifierKeys.Shift&&origin.X>=old.X-dx&&origin.X<=old.X+old.W+dx&&origin.Y>=old.Y-dy&&origin.Y<=old.Y+old.H+dy){
            xEdge=Math.Abs(old.X-origin.X)<dx?-1:Math.Abs(old.X+old.W-origin.X)<dx?1:0;
            yEdge=Math.Abs(old.Y-origin.Y)<dy?-1:Math.Abs(old.Y+old.H-origin.Y)<dy?1:0;
            moving=xEdge==0&&yEdge==0&&old!=Box.Full;
        }
        dragging=Surface.CaptureMouse();if(dragging)undo.Push(Boxes());
    }
    void Drag(object sender,MouseEventArgs e){
        if(!dragging||e.LeftButton!=MouseButtonState.Pressed)return;
        var pos=Normal(e);
        if(moving)Set(old.Move(pos.X-origin.X,pos.Y-origin.Y));
        else{
            double x=origin.X,y=origin.Y,u=pos.X,v=pos.Y;
            if(xEdge!=0||yEdge!=0){
                x=xEdge<0?old.X+old.W:old.X;y=yEdge<0?old.Y+old.H:old.Y;
                if(xEdge==0)u=old.X+old.W;if(yEdge==0)v=old.Y+old.H;
            }
            var b=new Box(Math.Min(x,u),Math.Min(y,v),Math.Abs(x-u),Math.Abs(y-v));
            if(b.Valid)Set(b);
        }
        Draw();
    }
    void End(object sender,MouseButtonEventArgs e){
        if(!dragging||current==null)return;
        dragging=false;Surface.ReleaseMouseCapture();
        var b=Boxes()[tool];
        if(tool==0&&b.Valid&&!current.Click.Valid){current.Click=b;tool=1;Report(L.S("누를 곳을 제안했습니다. 이동하거나 Shift+드래그로 다시 그리세요."));}
        else if(tool==1&&b.Valid&&!current.Anchor.Valid){
            double x=Math.Max(0,b.X-b.W*.12),y=Math.Max(0,b.Y-b.H*.12);
            current.Anchor=new(x,y,Math.Min(1,b.X+b.W*1.12)-x,Math.Min(1,b.Y+b.H*1.12)-y);
            Report(L.S("누를 곳 주변으로 인식 영역을 제안했습니다. 글자가 포함되는지 확인하세요."));
        }
        Draw();Changed();
    }
    void Arrow(object sender,KeyEventArgs e){
        if(current==null||PhotoSource==null||!Boxes()[tool].Valid)return;
        int dx=e.Key==Key.Left?-1:e.Key==Key.Right?1:0,dy=e.Key==Key.Up?-1:e.Key==Key.Down?1:0;
        if(dx==0&&dy==0)return;
        e.Handled=true;undo.Push(Boxes());Set(Boxes()[tool].Move(dx/(double)PhotoSource.PixelWidth,dy/(double)PhotoSource.PixelHeight));Draw();Changed();
    }
    Box? EditBox(Box box,int width,int height,string title,BitmapSource? preview=null){
        var d=new System.Windows.Window{Title=title,Width=445,SizeToContent=SizeToContent.Height,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=ColorOf("#22233E"),Foreground=Brushes.White,ResizeMode=ResizeMode.NoResize};
        var panel=new StackPanel{Margin=new(20)};d.Content=panel;
        var r=box.Pixels(width,height);
        if(preview!=null){
            var im=new Image{Source=preview,MaxHeight=255,Stretch=Stretch.Uniform};panel.Children.Add(im);
        }
        panel.Children.Add(new TextBlock{Text=L.F("기준 사진  {0} × {1} px   ·   왼쪽, 위, 너비, 높이",width,height),Margin=new(0,5,0,10)});
        TextBox[] fields=new[]{r.X,r.Y,r.Width,r.Height}.Select(v=>new TextBox{Text=v.ToString(),Margin=new(2),Padding=new(5),Width=88}).ToArray();
        var row=new WrapPanel();foreach(var f in fields)row.Children.Add(f);panel.Children.Add(row);
        var ok=new Button{Content=L.S("적용"),IsDefault=true,Margin=new(0,12,0,0),Padding=new(10)};panel.Children.Add(ok);
        Box? result=null;
        ok.Click+=(_,_)=>{
            var a=fields.Select(c=>int.TryParse(c.Text,out var n)?n:-1).ToArray();
            var b=Box.From(new(a[0],a[1],a[2],a[3]),width,height);
            if(!b.Valid){MessageBox.Show(d,L.S("사진 안의 영역을 입력하세요."));return;}
            result=b;d.DialogResult=true;
        };
        d.ShowDialog();return result;
    }
    void Numbers(object s,RoutedEventArgs e){
        if(PhotoSource==null)return;
        var b=EditBox(Boxes()[tool],PhotoSource.PixelWidth,PhotoSource.PixelHeight,L.S("영역 좌표"));
        if(b!=null){undo.Push(Boxes());Set(b.Value);Draw();Changed();}
    }
    async void SetView(){
        if(Target is not Target t){Report(L.S("대상 창을 먼저 선택하세요."));return;}
        HideOutline();var config=p.Clone();config.View=Box.Full;
        try{
            if(t.FullScreen){WindowState=WindowState.Minimized;await Task.Delay(450);}
            if(closing||busy||Target!=t)return;
            var data=await Task.Run(()=>{
                using var cap=new Capture(t,config);using var frame=cap.Read(default);using var m=new Mat(frame.Pixels,frame.Geometry.View);
                return (Photo.Png(m),Photo.Bars(m),m.Width,m.Height);
            });
            if(Target!=t||busy||closing)return;
            if(t.FullScreen)RestoreWindow();
            var box=EditBox(data.Item2,data.Width,data.Height,L.S("표시 영역 · 검은 띠 자동 제안"),Photo.Bitmap(data.Item1,700));
            if(box!=null){p.View=box.Value;Changed();HighlightTarget();Report(L.S("표시 영역 적용 · 캡처한 새 사진에서 확인하세요."));}
        }catch(Exception ex){if(!closing){RestoreWindow();Error(ex);}}
    }
    void TestPoints(object? sender=null,RoutedEventArgs? e=null){
        if(current==null||!Valid())return;
        try{
            var singleScene=current.Clone();singleScene.Alternatives.Clear();
            if(singleScene.Error() is string error)throw new Exception(error);
            using var t=new Template(singleScene);using var m=Photo.Decode(current.Image);using var g=Photo.Gray(m);
            Draw();var hit=t.Find(g,new(0,0,g.Width,g.Height),p.ExtraScale);
            if(!hit.Ok){Report(hit.Reason+" · "+hit.Score.ToString("0.00"));return;}
            if(current.Entry==2){Report(L.S("정지 조건 일치 · 입력 없음"));return;}
            var single=hit.Pick(current.Method==1);
            for(int i=0;i<current.Count;i++){
                var pos=current.Method==0?hit.Pick():single;
                var dot=new System.Windows.Shapes.Ellipse{Width=8,Height=8,Stroke=Brushes.White,Fill=Brushes.OrangeRed,IsHitTestVisible=false};
                Canvas.SetLeft(dot,(pos.X+.5)/g.Width*Surface.Width-4);Canvas.SetTop(dot,(pos.Y+.5)/g.Height*Surface.Height-4);Surface.Children.Add(dot);
            }
            Report(L.F("사진 검사 {0:F2} · 예정 위치 {1}개 · 실제 입력 없음",hit.Score,current.Count));
        }catch(Exception ex){Error(ex);}
    }
    void StartPreview(object s,RoutedEventArgs e)=>Start(RunKind.Preview);
    void StartOnce(object s,RoutedEventArgs e)=>Start(RunKind.Once);
    void StartLive(object s,RoutedEventArgs e)=>Start(paused?runMode:RunKind.Live,paused);
    void Pause(object s,RoutedEventArgs e){if(!busy)return;paused=true;cancel?.Cancel();}
    void Stop(object? s=null,RoutedEventArgs? e=null){
        captureVersion++;paused=false;
        if(busy)cancel?.Cancel();
        else{history=new();Mode.Text=L.S("편집 중   ·   중지 Ctrl + Alt + F")+p.StopKey;StartButton.Content=L.S("자동 실행");Report(L.S("중지됨 · 예약 없음"));}
    }
    void Enable(bool run){
        Header.IsEnabled=Body.IsEnabled=Points.IsEnabled=Preview.IsEnabled=Once.IsEnabled=StartButton.IsEnabled=!run;
        PauseButton.IsEnabled=run;
        if(!run&&current==null)Points.IsEnabled=Preview.IsEnabled=Once.IsEnabled=StartButton.IsEnabled=false;
        tray.Visible=run;
    }
    async void Start(RunKind kind,bool resume=false){
        if(busy||!Valid())return;
        HideOutline();
        if(Target is not Target target){Report(L.S("대상 창을 선택하세요."));return;}
        if(!stopAvailable){Report(L.S("중지 단축키가 사용 중입니다. 공통 탭에서 키를 변경하세요."));return;}
        var config=p.Clone();
        if(kind==RunKind.Once){
            if(current==null||current.Entry==2||!current.Enabled){Report(L.S("사용 중인 클릭 장면을 선택하세요."));return;}
            config.Scenes.RemoveAll(a=>a.Id!=current.Id&&a.Entry!=2);
            foreach(var a in config.Scenes){a.Next.Clear();if(a.Id==current.Id){a.Entry=0;a.Method=a.Method==2?0:a.Method;a.Count=1;}}
        }
        try{config.Validate(true);Native.Measure(target,config);}
        catch(Exception ex){Error(ex);return;}
        if(resume&&(target.Hwnd!=pausedTarget?.Hwnd||target.Start!=pausedTarget.Start||target.Display!=pausedTarget.Display)){Stop();return;}
        if((!resume||target.FullScreen)&&kind!=RunKind.Preview){
            string what=kind==RunKind.Once?L.S("선택한 장면만 실제 1회 클릭합니다."):L.F("자동 실행 · 사용 장면 {0}개",config.Scenes.Count(a=>a.Enabled));
            if(target.FullScreen){
                config.Countdown=Math.Max(config.Countdown,500);
                what+="\n"+L.S("전체 화면을 확인하고 시작 시 맨 앞에 있는 창 안에서만 클릭합니다.");
            }
            if(!Ask(L.F(target.FullScreen?"{0}\n\n{1}\n마우스가 실제로 움직입니다. 허용된 앱에서만 사용하세요.\n{2} 안에 대상 창으로 전환하세요.\n\n중지   Ctrl + Alt + F{3}":"{0}\n\n{1}\n마우스가 실제로 움직입니다. 허용된 앱에서만 사용하세요.\n대상 창 활성화 후 {2} 뒤 시작합니다.\n\n중지   Ctrl + Alt + F{3}",target.Title,what,Data.Fmt(config.Countdown),p.StopKey)))return;
        }
        SaveAuto();captureVersion++;runMode=kind;paused=false;pausedTarget=target;
        if(!resume)history=new();
        cancel=new();var token=cancel.Token;busy=true;Enable(true);
        Mode.Text=(kind==RunKind.Preview?L.S("미리보기 · 입력 없음"):kind==RunKind.Once?L.S("실제 1회"):L.S("자동 실행"))+L.S("  ·  중지 Ctrl + Alt + F")+p.StopKey;
        lastPreview=null;
        WindowState=WindowState.Minimized;
        if(demo!=null&&new WindowInteropHelper(demo).Handle==target.Hwnd)demo.Activate();
        string reason=L.S("중지됨");
        try{
            var task=new Runner(target,config,kind,history,msg=>Dispatcher.BeginInvoke(()=>{
                if(!token.IsCancellationRequested&&busy)Report(msg,!msg.Contains(L.S(" 후"))||msg.Contains(L.S("총 ")));
            }),token,RememberPreview);
            await Task.Run(task.Run);
            reason=L.S("실제 클릭 1회 완료");
        }catch(OperationCanceledException){reason=paused?L.S("일시정지"):L.S("중지됨");}
        catch(Exception ex){
            reason=ex.GetBaseException().Message;
            if(config.Alert)System.Media.SystemSounds.Exclamation.Play();
            paused=target.Exists&&kind!=RunKind.Once&&history.Elapsed<config.MaxTime&&(config.MaxTotal==0||history.Total<config.MaxTotal);
        }finally{
            busy=false;cancel.Dispose();cancel=null;Enable(false);StartButton.Content=paused?L.S("재개"):L.S("자동 실행");
            Mode.Text=(paused?L.S("일시정지"):L.S("편집 중"))+L.S("   ·   중지 Ctrl + Alt + F")+p.StopKey;
            Report(reason+" · "+(kind==RunKind.Preview?L.S("모의 "):L.S("실제 "))+history.Total+L.S("회"));
            if(closing)Close();else{
                if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
                if(kind==RunKind.Preview&&lastPreview!=null){ShowPreview();lastPreview=null;}
            }
        }
    }
}
