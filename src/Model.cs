global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Diagnostics;
global using System.Threading;
global using System.Threading.Tasks;
global using System.Runtime.InteropServices;
global using OpenCvSharp;
global using R = OpenCvSharp.Rect;
global using Pt = OpenCvSharp.Point;
global using Sz = OpenCvSharp.Size;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
namespace TapCue;

public readonly record struct Box(double X, double Y, double W, double H) {
    public static Box Full => new(0,0,1,1);
    public bool Valid => W>0 && H>0 && X>=0 && Y>=0 && X+W<=1.000001 && Y+H<=1.000001;
    public R Pixels(int w,int h){
        int x=(int)Math.Round(X*w), y=(int)Math.Round(Y*h);
        return new(x,y,(int)Math.Round((X+W)*w)-x,(int)Math.Round((Y+H)*h)-y);
    }
    public static Box From(R r,int w,int h)=>new((double)r.X/w,(double)r.Y/h,(double)r.Width/w,(double)r.Height/h);
    public Box Move(double dx,double dy)=>new(Math.Clamp(X+dx,0,Math.Max(0,1-W)),Math.Clamp(Y+dy,0,Math.Max(0,1-H)),W,H);
    public Box Inside(Box outer)=>new(outer.X+X*outer.W,outer.Y+Y*outer.H,W*outer.W,H*outer.H);
}
public sealed class Layout {
    public Box Anchor {get;set;}
    public Box Click {get;set;}
    public Box Required {get;set;}
    public Box Exclude {get;set;}
    public Box Search {get;set;}=Box.Full;
    [JsonIgnore] public byte[] Image {get;set;}=[];
    public static Layout Copy(Scene a)=>new(){Anchor=a.Anchor,Click=a.Click,Required=a.Required,Exclude=a.Exclude,Search=a.Search,Image=a.Image};
    public void Apply(Scene a){a.Anchor=Anchor;a.Click=Click;a.Required=Required;a.Exclude=Exclude;a.Search=Search;a.Image=Image;}
}
public sealed class Scene {
    public Guid Id {get;set;}=Guid.NewGuid();
    public string Name {get;set;}=L.S("새 장면");
    public bool Enabled {get;set;}=true;
    public int Priority {get;set;}=10;
    public Box Anchor {get;set;}
    public Box Click {get;set;}
    public Box Required {get;set;}
    public Box Exclude {get;set;}
    public Box Search {get;set;}=Box.Full;
    public int SearchMode {get;set;}=0;
    public int Entry {get;set;} // independent, linked only, stop
    public List<Guid> Next {get;set;}=[];
    public int Count {get;set;}=1;
    public int Method {get;set;}
    public int Inset {get;set;}=10;
    public int Repeat {get;set;}
    public int Threshold {get;set;}=88;
    public int Gap {get;set;}=6;
    public int Idle {get;set;}=0;
    public int Delay {get;set;}
    public int Interval {get;set;}=180;
    public int Cooldown {get;set;}=1000;
    public int Follow {get;set;}=100;
    public int Timeout {get;set;}=3000;
    public bool PauseTimeout {get;set;}
    public int MaxRuns {get;set;}
    public List<Layout> Alternatives {get;set;}=[];
    [JsonIgnore] public byte[] Image {get;set;}=[];
    public Scene Clone(){
        var s=(Scene)MemberwiseClone();s.Next=[..Next];s.Alternatives=[..Alternatives];return s;
    }
    public override string ToString()=>Name;
    public string? Error(bool ready=true){
        if(string.IsNullOrWhiteSpace(Name)||Name.Length>100||Id==Guid.Empty||Image.Length==0)return L.S("이름과 사진을 확인하세요.");
        if(ready && (!Anchor.Valid || (Entry!=2&&!Click.Valid)))return L.S("찾을 곳과 누를 곳을 지정하세요.");
        if(new[]{Anchor,Click,Required,Exclude}.Any(x=>x!=default&&!x.Valid)||!Search.Valid)return L.S("영역 범위가 잘못되었습니다.");
        if(SearchMode is <0 or >2||Entry is <0 or >2||Method is <0 or >2||Repeat is <0 or >2||Next==null||Next.Contains(Id))return L.S("연결 또는 동작 설정을 확인하세요.");
        if(Count is <1 or >100||Inset is <0 or >45||Threshold is <50 or >100||Gap is <0 or >50||Priority is <0 or >999||MaxRuns is <0 or >99999)return L.S("횟수, 여백, 인식값 또는 우선순위를 확인하세요.");
        if(new[]{Idle,Delay,Interval,Cooldown,Follow,Timeout}.Any(t=>t<0||t>86400000)||Idle is >0 and <100||Interval<50||Cooldown<100||Follow<100||Timeout<100)return L.S("시간 범위를 확인하세요.");
        if(ready&&Method==2 && (Count!=2||Interval>=Native.GetDoubleClickTime()))return L.S("더블클릭 간격은 Windows 설정 시간보다 짧아야 합니다.");
        if(Alternatives.Count>8)return L.S("대체 사진은 최대 8장입니다.");
        foreach(var variant in Alternatives){
            var copy=Clone();copy.Alternatives.Clear();variant.Apply(copy);
            if(copy.Error(ready) is string problem)return L.S("대체 사진 · ")+problem;
        }
        return null;
    }
}
public sealed class Profile {
    public int Version {get;set;}=1;
    public int Scan {get;set;}=2000;
    public int Confirm {get;set;}=80;
    public int Stable {get;set;}=2;
    public int Absence {get;set;}=2;
    public int Countdown {get;set;}=3000;
    public int MaxMinute {get;set;}=30;
    public int MaxTime {get;set;}=3600000;
    public int MaxTotal {get;set;}
    public int Age {get;set;}=350;
    public int Guard {get;set;}
    public int StartMinute {get;set;}
    public int EndMinute {get;set;}
    public bool LogFile {get;set;}
    public bool Alert {get;set;}
    public bool ActiveAt(int now)=>StartMinute==EndMinute || (StartMinute<EndMinute
        ? now>=StartMinute&&now<EndMinute : now>=StartMinute||now<EndMinute);
    public int StopKey {get;set;}=8;
    public int Capture {get;set;}
    public bool PauseMouse {get;set;}=true;
    public bool Solid {get;set;}
    public bool ExtraScale {get;set;}=true;
    public Box View {get;set;}=Box.Full;
    public List<Scene> Scenes {get;set;}=[];
    public Profile Clone(){var p=(Profile)MemberwiseClone();p.Scenes=Scenes.Select(s=>s.Clone()).ToList();return p;}
    public void Validate(bool run){
        void Reject(bool no,string msg){if(no)throw new InvalidDataException(msg);}
        Reject(StartMinute is <0 or >=1440||EndMinute is <0 or >=1440,L.S("활성 시간대를 확인하세요."));
        Reject(Version!=1||Scenes==null||Scenes.Count>100||!View.Valid||Capture is <0 or >2||StopKey is <5 or >11||StopKey==9||StopKey==10,L.S("프로필 형식이나 설정을 확인하세요."));
        Reject(Scan is <100 or >86400000||Confirm is <10 or >10000||Stable is <1 or >5||Absence is <1 or >10||
          MaxMinute is <1 or >600||MaxTime is <1000 or >86400000||MaxTotal is <0 or >1000000||Countdown is <0 or >60000||Age is <50 or >3000||Guard is <0 or >86400000||Guard is >0 and <100,L.S("공통 설정의 시간 및 한도를 확인하세요."));
        var ids=Scenes!.Select(s=>s.Id).ToHashSet();
        Reject(ids.Count!=Scenes!.Count,L.S("중복된 장면 ID"));
        Reject(Scenes.Sum(s=>s.Image.LongLength+s.Alternatives.Sum(a=>a.Image.LongLength))>400_000_000,L.S("프로필은 최대 400MB입니다."));
        foreach(var s in Scenes){
            if(s.Error(run&&s.Enabled) is string e)throw new InvalidDataException(s.Name+" · "+e);
            Reject(s.Next.Any(x=>!ids.Contains(x)),L.S("존재하지 않는 다음 장면"));
            if(!run||!s.Enabled||s.Entry==2)continue;
            Reject(s.Next.Count>0 && (s.Follow+(long)Confirm*(Stable-1)>=s.Timeout || !Scenes.Any(a=>s.Next.Contains(a.Id)&&a.Enabled&&a.Entry!=2)),s.Name+L.S(" · 다음 장면과 제한 시간을 확인하세요."));
            Reject(s.Delay+(long)(s.Count-1)*s.Interval>=MaxTime||s.Count>MaxMinute&&(long)MaxMinute*s.Interval<60000||MaxTotal>0&&s.Count>MaxTotal,s.Name+L.S(" · 클릭 일정이 실행 한도를 초과합니다."));
        }
        if(run){
            var reachable=Scenes.Where(s=>s.Entry==0&&s.Enabled).Select(s=>s.Id).ToHashSet();
            Reject(reachable.Count==0,L.S("독립 실행 장면이 하나 이상 필요합니다."));
            int n;
            do {n=reachable.Count;foreach(var s in Scenes.Where(x=>x.Enabled&&reachable.Contains(x.Id)))reachable.UnionWith(s.Next);}while(reachable.Count!=n);
            Reject(Scenes.Any(x=>x.Entry==1&&x.Enabled&&!reachable.Contains(x.Id)),L.S("연결 전용 장면으로 들어오는 경로가 없습니다."));
        }
    }
}
internal static class Data {
    internal static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TapCue");
    internal static string Last=>Path.Combine(Folder,"최근.tapcue");
    public static int Time(string text,int min=0,int max=86400000){
        string t=text.Trim().ToLowerInvariant();
        if(Regex.IsMatch(t,@"^[0-9]+(\.[0-9]+)?$"))t+="초";
        decimal ms=0;int pos=0,prior=int.MaxValue;
        foreach(Match m in Regex.Matches(t,@"([0-9]+(?:\.[0-9]+)?)\s*(시간|분|초|ms|min|h|m|s|時間|小时|分钟|分|秒|毫秒|ミリ秒)\s*")){
            int mult=m.Groups[2].Value switch{"시간" or "h" or "時間" or "小时"=>3600000,"분" or "min" or "m" or "分" or "分钟"=>60000,"초" or "秒" or "s"=>1000,_=>1};
            if(pos!=m.Index||mult>=prior||m.Groups[1].Value.Length>14||m.Groups[1].Value.Contains('.')&&m.Index+m.Length<t.Length)throw new FormatException(L.S("시간은 큰 단위부터 입력하세요."));
            ms+=decimal.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture)*mult;prior=mult;pos+=m.Length;
        }
        if(pos==0||pos!=t.Length||ms<min||ms>max||ms!=decimal.Truncate(ms))throw new FormatException(L.F("시간 범위 {0} ~ {1} · 예) 1분 30초",Fmt(min),Fmt(max)));
        return (int)ms;
    }
    public static string Fmt(long t){
        var a=new List<string>();
        if(t>=3600000)a.Add(t/3600000+L.S("시간"));
        if(t%3600000>=60000)a.Add(t%3600000/60000+L.S("분"));
        if(t%60000!=0||t==0)a.Add((t%60000/1000d).ToString("0.###",CultureInfo.InvariantCulture)+L.S("초"));
        return string.Join(" ",a);
    }
    static byte[] Read(ZipArchive z,string key,long max){
        var e=z.GetEntry(key)??throw new InvalidDataException(L.S("누락된 파일 ")+key);
        if(e.Length>max)throw new InvalidDataException(L.S("파일이 너무 큽니다."));
        using var stream=e.Open();var b=new byte[e.Length];stream.ReadExactly(b);return b;
    }
    public static void Save(Profile p,string path){
        p.Validate(false);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp=path+"."+Guid.NewGuid()+".tmp";
        try{
            using(var z=ZipFile.Open(tmp,ZipArchiveMode.Create)){
                void Write(string key,byte[] bytes){
                    using var f=z.CreateEntry(key,CompressionLevel.NoCompression).Open();f.Write(bytes);
                }
                Write("profile.json",JsonSerializer.SerializeToUtf8Bytes(p));
                foreach(var s in p.Scenes){
                    Write(s.Id+".png",s.Image);
                    for(int i=0;i<s.Alternatives.Count;i++)Write($"{s.Id}.{i}.png",s.Alternatives[i].Image);
                }
            }
            if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    public static Profile Load(string path){
        using var z=ZipFile.OpenRead(path);
        var p=JsonSerializer.Deserialize<Profile>(Read(z,"profile.json",2_000_000))??throw new InvalidDataException();
        if(p.Scenes.Count>100)throw new InvalidDataException();
        long size=0;
        foreach(var s in p.Scenes){
            byte[] LoadImage(string entry){
                var data=Read(z,entry,40_000_000);size+=data.Length;
                if(size>400_000_000)throw new InvalidDataException(L.S("프로필 크기 초과"));
                using var decoded=Photo.Decode(data);
                return data;
            }
            s.Image=LoadImage(s.Id+".png");
            if(s.Alternatives.Count>8)throw new InvalidDataException();
            for(int i=0;i<s.Alternatives.Count;i++)s.Alternatives[i].Image=LoadImage($"{s.Id}.{i}.png");
        }
        p.Validate(false);return p;
    }
}

