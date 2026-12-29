using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;
namespace TapCue;
sealed class Frame(Mat pixels,Geometry g,long tick):IDisposable{
    public Mat Pixels {get;}=pixels;
    public Geometry Geometry {get;}=g;
    public long Tick {get;}=tick;
    public long Age=>Environment.TickCount64-Tick;
    public void Dispose()=>Pixels.Dispose();
}
sealed class Capture(Target target,Profile profile):IDisposable {
    Wgc? capture;
    Geometry? last;
    public Frame Read(CancellationToken token){
        token.ThrowIfCancellationRequested();
        var g=Native.Measure(target,profile);
        if(last!=g){Reset();last=g;}
        if(profile.Capture==2&&!target.FullScreen){
            var r=g.Source;
            using var b=new System.Drawing.Bitmap(r.Width,r.Height,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            long when=Environment.TickCount64;
            using(var dc=System.Drawing.Graphics.FromImage(b))dc.CopyFromScreen(r.X,r.Y,0,0,b.Size);
            var data=b.LockBits(new(0,0,r.Width,r.Height),System.Drawing.Imaging.ImageLockMode.ReadOnly,b.PixelFormat);
            try{
                using var mapped=Mat.FromPixelData(r.Height,r.Width,MatType.CV_8UC4,data.Scan0,data.Stride);
                return new(mapped.Clone(),g,when);
            }finally{b.UnlockBits(data);}
        }
        bool monitor=target.FullScreen||profile.Capture==1;
        for(int i=0;i<2;i++){
            if(capture==null){
                capture=new Wgc();
                capture.Start(monitor?g.Monitor:target.Hwnd,monitor);
            }
            var f=capture.Next(g,monitor,profile.Age,token);
            if(f!=null)return f;
            Reset();
        }
        throw new InvalidOperationException(L.S("새 화면을 받지 못했습니다. 캡처 방식과 대상 창을 확인하세요."));
    }
    public void Reset(){capture?.Dispose();capture=null;}
    public void Dispose()=>Reset();
}
// D3D11 COM references stay on one capture worker. Staging texture is reused.
sealed unsafe class Wgc:IDisposable {
    [DllImport("d3d11")]static extern int D3D11CreateDevice(nint adapter,int driver,nint software,uint flags,nint levels,uint n,uint version,out nint device,out uint feature,out nint context);
    [DllImport("d3d11")]static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi,out nint device);
    [DllImport("combase",CharSet=CharSet.Unicode)]static extern int WindowsCreateString(string src,int len,out nint str);
    [DllImport("combase")]static extern int WindowsDeleteString(nint str);
    [DllImport("combase")]static extern int RoGetActivationFactory(nint name,ref Guid iid,out nint factory);
    [StructLayout(LayoutKind.Sequential)]struct Desc {public uint W,H,Levels,Array,Format,Samples,Quality,Usage,Bind,Access,Misc;}
    [StructLayout(LayoutKind.Sequential)]struct Map {public nint Data;public uint Pitch,Depth;}
    static nint Fn(nint obj,int index)=>(*(nint**)obj)[index];
    static void Check(int h){if(h<0)Marshal.ThrowExceptionForHR(h);}
    static void Release(ref nint v){if(v!=0){Marshal.Release(v);v=0;}}
    nint device,context,stage;
    IDirect3DDevice? win;
    GraphicsCaptureItem? item;
    Direct3D11CaptureFramePool? pool;
    GraphicsCaptureSession? session;
    int width,height;
    bool got;
    static GraphicsCaptureItem Item(nint handle,bool monitor){
        const string name="Windows.Graphics.Capture.GraphicsCaptureItem";
        Guid interop=new("3628e81b-3cac-4c60-b7f4-23ce0e0c3356"),iid=new("79c3f95b-31f7-4ec2-a464-632ef5d30760");
        Check(WindowsCreateString(name,name.Length,out var str));
        nint factory=0,result=0;
        try{
            Check(RoGetActivationFactory(str,ref interop,out factory));
            Check(((delegate* unmanaged[Stdcall]<nint,nint,Guid*,nint*,int>)Fn(factory,monitor?4:3))(factory,handle,&iid,&result));
            return MarshalInspectable<GraphicsCaptureItem>.FromAbi(result);
        }finally{Release(ref result);Release(ref factory);WindowsDeleteString(str);}
    }
    public void Start(nint handle,bool monitor){
        if(!GraphicsCaptureSession.IsSupported())throw new InvalidOperationException(L.S("Windows 캡처를 지원하지 않습니다."));
        item=Item(handle,monitor);
        width=item.Size.Width;height=item.Size.Height;
        Photo.Check(width,height);
        Check(D3D11CreateDevice(0,1,0,32,0,0,7,out device,out _,out context));
        Guid guid=new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
        Check(Marshal.QueryInterface(device,in guid,out var dxgi));
        nint ptr=0;
        try{Check(CreateDirect3D11DeviceFromDXGIDevice(dxgi,out ptr));win=MarshalInterface<IDirect3DDevice>.FromAbi(ptr);}
        finally{Release(ref ptr);Release(ref dxgi);}
        Desc desc=new(){W=(uint)width,H=(uint)height,Levels=1,Array=1,Format=87,Samples=1,Usage=3,Access=0x20000};
        nint tex=0;
        Check(((delegate* unmanaged[Stdcall]<nint,Desc*,nint,nint*,int>)Fn(device,5))(device,&desc,0,&tex));
        stage=tex;
        pool=Direct3D11CaptureFramePool.CreateFreeThreaded(win,DirectXPixelFormat.B8G8R8A8UIntNormalized,2,item.Size);
        session=pool.CreateCaptureSession(item);session.IsCursorCaptureEnabled=false;session.StartCapture();
    }
    public Frame? Next(Geometry g,bool monitor,int age,CancellationToken token){
        long until=Environment.TickCount64+(got?90:1200);
        do{
            token.ThrowIfCancellationRequested();
            var current=pool!.TryGetNextFrame();
            if(current!=null){
                var newer=pool.TryGetNextFrame();
                if(newer!=null){current.Dispose();current=newer;}
            }
            using var f=current;
            if(f==null){token.WaitHandle.WaitOne(5);continue;}
            if(f.ContentSize.Width!=width||f.ContentSize.Height!=height)return null;
            double elapsed=Stopwatch.GetTimestamp()*1000d/Stopwatch.Frequency-f.SystemRelativeTime.TotalMilliseconds;
            if(elapsed>age||elapsed< -50)continue;
            long tick=Environment.TickCount64-(long)Math.Max(0,elapsed);
            using var surface=f.Surface;
            var obj=((IWinRTObject)surface).NativeObject;
            Guid access=new("a9b3d012-3df2-4ee3-b8d1-8695f457d3c1"),tid=new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
            Check(Marshal.QueryInterface(obj.ThisPtr,in access,out var a));
            nint texture=0;
            try{
                Check(((delegate* unmanaged[Stdcall]<nint,Guid*,nint*,int>)Fn(a,3))(a,&tid,&texture));
                ((delegate* unmanaged[Stdcall]<nint,nint,nint,void>)Fn(context,47))(context,stage,texture);
            }finally{Release(ref texture);Release(ref a);}
            Map map=default;
            Check(((delegate* unmanaged[Stdcall]<nint,nint,uint,uint,uint,Map*,int>)Fn(context,14))(context,stage,0,1,0,&map));
            try{
                using var raw=Mat.FromPixelData(height,width,MatType.CV_8UC4,map.Data,map.Pitch);
                var r=new R(0,0,width,height);
                if(!monitor&&(width!=g.Client.Width||height!=g.Client.Height)){
                    if(g.Frame.Width!=width||g.Frame.Height!=height)throw new InvalidOperationException(L.S("창 테두리를 확인할 수 없습니다. 모니터 캡처를 사용하세요."));
                    r=new(g.Client.X-g.Frame.X,g.Client.Y-g.Frame.Y,g.Client.Width,g.Client.Height);
                }
                if(!Native.Inside(new(0,0,width,height),r)||r.Width!=g.Source.Width||r.Height!=g.Source.Height)return null;
                using var client=new Mat(raw,r);got=true;return new(client.Clone(),g,tick);
            }finally{((delegate* unmanaged[Stdcall]<nint,nint,uint,void>)Fn(context,15))(context,stage,0);}
        }while(Environment.TickCount64<until);
        return null;
    }
    public void Dispose(){
        session?.Dispose();pool?.Dispose();win?.Dispose();Release(ref stage);Release(ref context);Release(ref device);
        session=null;pool=null;win=null;item=null;
    }
}
