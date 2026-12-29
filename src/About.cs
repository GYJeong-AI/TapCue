using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
namespace TapCue;
partial class Editor {
    static (string label,string caption,string url,string icon)[] Support=>[
        (L.S("개발자 홈페이지"),"gyjeong-ai.github.io","https://gyjeong-ai.github.io/","\uE774"),
        (L.S("개발자 GitHub"),"@GYJeong-AI","https://github.com/GYJeong-AI","\uE77B"),
        (L.S("업데이트 확인"),"TapCue · GitHub Releases","https://github.com/GYJeong-AI/TapCue/releases","\uE895"),
        (L.S("버그 신고 및 기능 제안"),"TapCue · GitHub Issues","https://github.com/GYJeong-AI/TapCue/issues","\uE8F2")
    ];
    void BuildAbout(){
        ShowNotices.Content=L.S("라이선스 및 고지문 보기");
        VersionText.Text=L.S("앱 정보    ·    v")+typeof(Editor).Assembly.GetName().Version!.ToString(3)+"    ·    Windows x64";
        foreach(var link in Support){
            var label=new DockPanel{Width=395,LastChildFill=true};
            var sym=new Border{CornerRadius=new(12),Width=37,Height=37,Background=ColorOf("#4B426F"),Margin=new(0,0,13,0),
                Child=new TextBlock{Text=link.icon,FontSize=18,FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),Foreground=ColorOf("#D9D1FF"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
            var ext=new TextBlock{Text="↗",FontFamily=new FontFamily("Segoe UI Symbol"),FontSize=17,Foreground=ColorOf("#CFC5FF"),VerticalAlignment=VerticalAlignment.Center};
            DockPanel.SetDock(sym,Dock.Left);DockPanel.SetDock(ext,Dock.Right);label.Children.Add(sym);label.Children.Add(ext);
            var words=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            words.Children.Add(new TextBlock{Text=link.label,FontWeight=FontWeights.SemiBold,FontSize=14});
            words.Children.Add(new TextBlock{Text=link.caption,FontSize=12,Foreground=ColorOf("#CDCAE4"),Margin=new(0,3,0,0)});
            label.Children.Add(words);
            var button=new Button{Content=label,Tag=link.url,ToolTip=link.url,Padding=new(10,9,10,9),Margin=new(0,3,0,3)};
            AutomationProperties.SetName(button,link.label+L.S(" · 기본 브라우저에서 열기"));
            button.Click+=(_,_)=>{
                try{Process.Start(new ProcessStartInfo(link.url){UseShellExecute=true});}
                catch(Exception){MessageBox.Show(L.S("기본 브라우저를 열지 못했습니다.\n")+link.url,"TapCue");}
            };
            AboutLinks.Children.Add(button);
        }
    }
    void AboutClick(object sender,RoutedEventArgs e){
        Shell.IsEnabled=false;AboutLayer.Visibility=Visibility.Visible;AboutClose.Focus();
    }
    void CloseAbout(object sender,RoutedEventArgs e){
        AboutLayer.Visibility=Visibility.Collapsed;Shell.IsEnabled=true;Notices.Visibility=Visibility.Collapsed;
        ShowNotices.Content=L.S("라이선스 및 고지문 보기");GlobalTab.Focus();
    }
    void ToggleNotices(object sender,RoutedEventArgs e){
        if(Notices.Visibility==Visibility.Visible){Notices.Visibility=Visibility.Collapsed;ShowNotices.Content=L.S("라이선스 및 고지문 보기");return;}
        if(Notices.Text.Length==0){
            string Read(string file){
                var asm=typeof(Editor).Assembly;
                using var stream=asm.GetManifestResourceStream("TapCue.Notices."+file)!;
                using var reader=new StreamReader(stream);return reader.ReadToEnd();
            }
            Notices.Text=L.S("TapCue  ·  구성요소별 사용 고지\n\n")+
              ".NET 10 · Windows Desktop / WPF\n"+Read("MIT.txt")+
              "\nOpenCV "+Cv2.GetVersionString()+" · OpenCvSharp 4.14.0.20261127 (Windows x64 slim)\n"+
              "OpenCV contributors · OpenCvSharp © 2008–2026 shimat and contributors\n"+
              "https://github.com/opencv/opencv\nhttps://github.com/shimat/opencvsharp\n"+Read("Apache-2.0.txt")+
              "\nWindows SDK · Microsoft Corporation\nhttps://aka.ms/WinSDKLicenseURL\n\n"+Read("ThirdParty.txt");
        }
        Notices.Visibility=Visibility.Visible;ShowNotices.Content=L.S("고지문 접기");Notices.Focus();Notices.ScrollToHome();
        Dispatcher.InvokeAsync(()=>Notices.BringIntoView());
    }
}
