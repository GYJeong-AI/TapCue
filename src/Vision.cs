using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace TapCue;

static class Photo {
    public static void Check(int w,int h){
        if(w<8||h<8||w>10000||h>10000||(long)w*h>40_000_000)throw new InvalidDataException(L.S("그림 크기는 8~10000px, 최대 4천만 화소입니다."));
    }
    public static Mat Decode(byte[] data){
        using var ms=new MemoryStream(data);
        var decoder=BitmapDecoder.Create(ms,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
        var f=decoder.Frames[0];Check(f.PixelWidth,f.PixelHeight);
        var m=Cv2.ImDecode(data,ImreadModes.Color);
        if(m.Empty()){m.Dispose();throw new InvalidDataException(L.S("지원하지 않는 이미지입니다."));}
        return m;
    }
    public static byte[] Read(string path){
        if(new FileInfo(path).Length>40_000_000)throw new InvalidDataException(L.S("이미지는 40MB 이내로 선택하세요."));
        using var m=Decode(File.ReadAllBytes(path));return Png(m);
    }
    public static byte[] Png(Mat m){
        Cv2.ImEncode(".png",m,out byte[] bytes,new int[]{(int)ImwriteFlags.PngCompression,2});
        if(bytes.Length>40_000_000)throw new InvalidDataException(L.S("참조 이미지가 너무 큽니다."));
        return bytes;
    }
    public static BitmapSource Bitmap(byte[] data,int width=0){
        var im=new BitmapImage();using var ms=new MemoryStream(data);
        im.BeginInit();im.CacheOption=BitmapCacheOption.OnLoad;im.StreamSource=ms;if(width>0)im.DecodePixelWidth=width;
        im.EndInit();im.Freeze();return im;
    }
    public static Mat Gray(Mat m){
        if(m.Channels()==1)return m.Clone();
        var r=new Mat();Cv2.CvtColor(m,r,m.Channels()==4?ColorConversionCodes.BGRA2GRAY:ColorConversionCodes.BGR2GRAY);return r;
    }
    public static Box Bars(Mat src){
        using var g=Gray(src);
        using var sm=new Mat();Cv2.Resize(g,sm,new Sz(300,300),0,0,InterpolationFlags.Area);
        int Edges(bool row,int step){
            for(int i=0;i<120;i++){
                int k=step>0?i:299-i;
                int min=255,max=0;
                for(int z=0;z<300;z++){int v=row?sm.At<byte>(k,z):sm.At<byte>(z,k);min=Math.Min(min,v);max=Math.Max(max,v);}
                if(max>14||max-min>7)return i;
            }
            return 0;
        }
        int l=Edges(false,1),r=Edges(false,-1),t=Edges(true,1),b=Edges(true,-1);
        if(l<2||r<2||Math.Abs(l-r)>3)l=r=0;
        if(t<2||b<2||Math.Abs(t-b)>3)t=b=0;
        return new(l/300d,t/300d,(300-l-r)/300d,(300-t-b)/300d);
    }
}
record Hit(bool Ok,double Score,R Found,R Click,R Avoid,string Reason){
    internal static Hit No(string why,double score=0)=>new(false,score,default,default,default,why);
    public Pt Pick(bool center=false){
        if(!Ok||Click.Width<1||Click.Height<1)throw new InvalidOperationException(L.S("클릭 영역 없음"));
        if(center){
            var p=new Pt(Click.X+Click.Width/2,Click.Y+Click.Height/2);
            if(Avoid.Contains(p))throw new InvalidOperationException(L.S("중앙점이 제외 영역에 있습니다."));
            return p;
        }
        var a=Click.Intersect(Avoid);
        if(a.Width<=0||a.Height<=0)return new(Random.Shared.Next(Click.Left,Click.Right),Random.Shared.Next(Click.Top,Click.Bottom));
        int area=Click.Width*Click.Height-a.Width*a.Height;
        if(area<=0)throw new InvalidOperationException(L.S("클릭 영역이 제외 구역 안에 있습니다."));
        int n=Random.Shared.Next(area);
        int upper=Click.Width*(a.Top-Click.Top),middle=(Click.Width-a.Width)*a.Height;
        if(n<upper)return new(Click.Left+n%Click.Width,Click.Top+n/Click.Width);
        n-=upper;
        if(n<middle){
            int w=Click.Width-a.Width,x=Click.Left+n%w;
            return new(x>=a.Left?x+a.Width:x,a.Top+n/w);
        }
        n-=middle;return new(Click.Left+n%Click.Width,a.Bottom+n/Click.Width);
    }
}
sealed class Template:IDisposable {
    readonly List<Template> variants=[];
    public readonly Scene Scene;
    readonly int w,h;
    readonly Mat anchor;
    readonly Mat? required;
    readonly Dictionary<(bool,int,int),Mat> scaled=[];
    public Template(Scene s){
        Scene=s;
        using var m=Photo.Decode(s.Image);using var g=Photo.Gray(m);
        w=g.Width;h=g.Height;
        Mat Crop(Box box){
            var r=box.Pixels(w,h);
            if(r.Width<8||r.Height<8)throw new InvalidDataException(s.Name+L.S(" · 찾을 곳은 가로·세로 8px 이상이어야 합니다."));
            using var area=new Mat(g,r);
            Cv2.MeanStdDev(area,out _,out Scalar d);
            if(d.Val0<6)throw new InvalidDataException(s.Name+L.S(" · 단색 영역입니다. 글자나 윤곽을 포함하세요."));
            return area.Clone();
        }
        anchor=Crop(s.Anchor);
        if(s.Required.Valid)required=Crop(s.Required);
        try{
            foreach(var layout in s.Alternatives){
                var alternate=s.Clone();alternate.Alternatives.Clear();layout.Apply(alternate);
                variants.Add(new Template(alternate));
            }
        }catch{Dispose();throw;}
    }
    Mat Scale(bool extra,int tw,int th,Mat? protect=null){
        var k=(extra,tw,th);
        if(scaled.TryGetValue(k,out var cached))return cached;
        while(scaled.Count>=32 || scaled.Count>1 && scaled.Values.Sum(m=>m.Total())+(long)tw*th>12_000_000){
            var key=scaled.First(pair=>!ReferenceEquals(pair.Value,protect)).Key;
            scaled[key].Dispose();scaled.Remove(key);
        }
        var t=extra?required!:anchor;var dst=new Mat();
        Cv2.Resize(t,dst,new Sz(tw,th),0,0,tw<t.Width?InterpolationFlags.Area:InterpolationFlags.Linear);
        return scaled[k]=dst;
    }
    readonly record struct Candidate(R Rect,double Score,double ScaleX,double ScaleY);
    static double Distance(R a,R b)=>Math.Max(Math.Abs(a.X+a.Width*.5-b.X-b.Width*.5)/Math.Max(1,Math.Min(a.Width,b.Width)),Math.Abs(a.Y+a.Height*.5-b.Y-b.Height*.5)/Math.Max(1,Math.Min(a.Height,b.Height)));
    static R Expand(R a,int d)=>new(a.X-d,a.Y-d,a.Width+d*2,a.Height+d*2);
    static R Shift(R a,int x,int y)=>new(a.X+x,a.Y+y,a.Width,a.Height);
    public Hit Find(Mat gray,R view,bool wide,CancellationToken token=default,R? recent=null,R? allowed=null){
        var top=Single(gray,view,wide,token,recent,allowed);
        foreach(var variant in variants){
            var b=variant.Single(gray,view,wide,token,recent,allowed);
            if(top.Ok&&b.Ok&&Distance(top.Found,b.Found)>.4)return Hit.No(L.S("대체 사진 위치 충돌"),top.Score);
            if(b.Ok&&!top.Ok||b.Ok==top.Ok&&b.Score>top.Score)top=b;
        }
        return top;
    }
    Hit Single(Mat gray,R view,bool wide,CancellationToken token,R? recent,R? allowed){
        var s=Scene;
        var full=new R(0,0,gray.Width,gray.Height);
        var boundary=allowed??view;
        if(view.Width<10||view.Height<10||!Native.Inside(full,view))return Hit.No(L.S("표시 영역 확인 필요"));
        var roi=Shift(s.Search.Pixels(view.Width,view.Height),view.X,view.Y);
        var target=s.SearchMode==1?roi:full;
        if(recent!=null)target=target.Intersect(Expand(recent.Value,Math.Max(12,recent.Value.Width/6)));
        double threshold=s.Threshold/100d,gap=s.Gap/100d;
        var source=s.Anchor.Pixels(w,h);
        double sx=(double)view.Width/w,sy=(double)view.Height/h;
        var scales=new List<(double X,double Y)>();
        double fit=Math.Min(sx,sy);
        scales.Add((fit,fit));
        if(wide){
            if(Math.Abs(sx-sy)>.002 && Math.Max(sx,sy)/fit<=1.22)scales.Add((sx,sy));
            if(Math.Abs(sx-sy)>.015)scales.Add((Math.Max(sx,sy),Math.Max(sx,sy)));
            if(sx>=.75&&sy>=.75&&Math.Abs(fit-1)>.1)scales.Add((1,1));
            foreach(var basis in scales.Where(v=>v.X==v.Y).ToArray())
                foreach(var k in new[]{.95,1.05,.90,1.10})scales.Add((basis.X*k,basis.Y*k));
        }
        if(recent is R last)scales=[((double)last.Width/source.Width,(double)last.Height/source.Height)];
        (Candidate best,double next) Search(bool aux,R limit,List<(double X,double Y)> factors){
            Mat original=aux?required!:anchor;
            var found=new List<Candidate>();
            using var res=new Mat();
            using var reduced=new Mat();
            using var local=new Mat();
            using var refined=new Mat();
            int div=limit.Width*limit.Height>700000?Math.Clamp((int)(Math.Min(original.Width,original.Height)*Math.Min(factors[0].X,factors[0].Y)/16),1,4):1;
            using var region=new Mat(gray,limit);
            if(div>1)Cv2.Resize(region,reduced,new Sz(limit.Width/div,limit.Height/div),0,0,InterpolationFlags.Area);
            HashSet<(int,int)> done=[];bool stretched=false;
            for(int fi=0;fi<factors.Count;fi++){
                var factor=factors[fi];
                token.ThrowIfCancellationRequested();
                int tw=(int)Math.Round(original.Width*factor.X),th=(int)Math.Round(original.Height*factor.Y);
                if(tw<6||th<6||limit.Width<tw||limit.Height<th||!done.Add((tw,th)))continue;
                var temp=Scale(aux,tw,th);
                if(!aux&&s.SearchMode==0&&s.Search!=Box.Full&&recent==null&&Native.Inside(limit,roi)&&roi.Width>=tw&&roi.Height>=th){
                    using var first=new Mat(gray,roi);
                    Cv2.MatchTemplate(first,temp,local,TemplateMatchModes.CCoeffNormed);
                    Cv2.MinMaxLoc(local,out _,out double firstScore,out _,out Pt firstAt);
                    found.Add(new(new R(roi.X+firstAt.X,roi.Y+firstAt.Y,tw,th),firstScore,factor.X,factor.Y));
                }
                int sw=tw/div,sh=th/div;
                var small=div==1?temp:Scale(aux,sw,sh,temp);
                Cv2.MatchTemplate(div==1?region:reduced,small,res,TemplateMatchModes.CCoeffNormed);
                for(int n=0;n<(div==1?2:4);n++){
                    Cv2.MinMaxLoc(res,out _,out double value,out _,out Pt pos);
                    if(!double.IsFinite(value)||value<0)break;
                    Cv2.Rectangle(res,new R(pos.X-sw/2,pos.Y-sh/2,sw+1,sh+1),Scalar.All(-1),-1);
                    var rect=new R(limit.X+pos.X*div,limit.Y+pos.Y*div,tw,th);
                    if(div>1){
                        if(n>0&&value<.42)break;
                        var nearby=Expand(rect,div*3).Intersect(limit);
                        if(nearby.Width<tw||nearby.Height<th)continue;
                        using var piece=new Mat(gray,nearby);
                        Cv2.MatchTemplate(piece,temp,refined,TemplateMatchModes.CCoeffNormed);
                        Cv2.MinMaxLoc(refined,out _,out value,out _,out Pt peak);
                        rect=new R(nearby.X+peak.X,nearby.Y+peak.Y,tw,th);
                    }
                    found.Add(new(rect,value,factor.X,factor.Y));
                }
                if(found.Count==0)continue;
                var leader=found.MaxBy(c=>c.Score);
                // Keep the normal fast path. Only try UI-local stretches for a plausible near miss.
                if(leader.Score>=Math.Max(.95,threshold)&&(fi!=0||factors.Count<2||factors[1].X==factors[1].Y))break;
                if(wide&&!aux&&!recent.HasValue&&fi==factors.Count-1&&!stretched&&leader.Score>=.52&&leader.Score<threshold){
                    foreach(double k in new[]{.94,1.06}){
                        factors.Add((leader.ScaleX*k,leader.ScaleY));
                        factors.Add((leader.ScaleX,leader.ScaleY*k));
                    }
                    stretched=true;
                }
            }
            var top=found.MaxBy(c=>c.Score);
            var other=found.Where(c=>Distance(c.Rect,top.Rect)>.5).Select(c=>c.Score).DefaultIfEmpty(-1).Max();
            return (top,other);
        }
        if(target.Width<6||target.Height<6)return Hit.No(L.S("검색 범위가 작습니다"));
        var (best,next)=Search(false,target,scales);
        if(best.Score<threshold)return Hit.No(L.S("기준 미달"),best.Score);
        if(best.Score-next<gap||next>=threshold)return Hit.No(L.S("유사한 위치가 여러 곳입니다"),best.Score);
        if(!Native.Inside(boundary,best.Rect))return Hit.No(L.S("앱 밖의 후보"),best.Score);
        if(required!=null){
            var (b,other)=Search(true,view,[(best.ScaleX,best.ScaleY),(best.ScaleX*.95,best.ScaleY*.95),(best.ScaleX*1.05,best.ScaleY*1.05)]);
            if(b.Score<threshold||b.Score-other<gap||other>=threshold)return Hit.No(L.S("보조 조건 미확인"),best.Score);
        }
        if(s.Entry==2)return new(true,best.Score,best.Rect,default,default,L.S("정지 조건"));
        R Transform(Box box){
            var b=box.Pixels(w,h);
            return new(best.Rect.X+(int)Math.Round((b.X-source.X)*best.ScaleX),best.Rect.Y+(int)Math.Round((b.Y-source.Y)*best.ScaleY),(int)Math.Round(b.Width*best.ScaleX),(int)Math.Round(b.Height*best.ScaleY));
        }
        var click=Transform(s.Click);
        if(!Native.Inside(boundary,click))return Hit.No(L.S("클릭 영역이 대상 앱을 벗어납니다"),best.Score);
        int ix=(int)Math.Ceiling(click.Width*s.Inset/100d),iy=(int)Math.Ceiling(click.Height*s.Inset/100d);
        click=new(click.X+ix,click.Y+iy,click.Width-2*ix,click.Height-2*iy);
        var exclude=s.Exclude.Valid?Transform(s.Exclude):default;
        if(click.Width<1||click.Height<1||Native.Inside(exclude,click))return Hit.No(L.S("클릭 가능한 픽셀 없음"),best.Score);
        return new(true,best.Score,best.Rect,click,exclude,L.S("일치"));
    }
    public void Dispose(){anchor.Dispose();required?.Dispose();foreach(var m in scaled.Values)m.Dispose();foreach(var t in variants)t.Dispose();}
}
