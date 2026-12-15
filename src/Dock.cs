using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Text.Json;

partial class Pet {
    [StructLayout(LayoutKind.Sequential)] struct Box{public int l,t,r,b;}
    delegate bool Visit(IntPtr h,IntPtr unused);
    [DllImport("user32.dll")]static extern bool EnumWindows(Visit v,IntPtr p);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box b);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out Box b,int n);
    readonly DispatcherTimer follow=new(){Interval=TimeSpan.FromMilliseconds(40)};
    IntPtr host;
    bool bar,snap=true,testing;
    double edge,offset;
    bool Docked=>bar||host!=IntPtr.Zero;
    bool Bounds(IntPtr h,out Rect r){
        r=Rect.Empty;
        if(mock!=null){var item=mock.Find(w=>w.Id==h);if(item==null)return false;r=item.R;return true;}
        if(!IsWindowVisible(h)||IsIconic(h))return false;
        if(DwmGetWindowAttribute(h,14,out Box hidden,4)==0&&hidden.l!=0)return false;
        if(DwmGetWindowAttribute(h,9,out Box b,16)!=0&&!GetWindowRect(h,out b))return false;
        var d=VisualTreeHelper.GetDpi(this);
        if(b.r<=b.l||b.b<=b.t)return false;
        r=new Rect(b.l/d.DpiScaleX,b.t/d.DpiScaleY,(b.r-b.l)/d.DpiScaleX,(b.b-b.t)/d.DpiScaleY);
        return true;
    }
    record Surface(IntPtr Id,Rect R,bool CanLand);
    record Segment(IntPtr Id,double Origin,double Y,double L,double R);
    System.Collections.Generic.List<Surface> mock;
    System.Collections.Generic.List<Surface> Windows(){
        if(mock!=null)return mock;
        var list=new System.Collections.Generic.List<Surface>();
        var self=new WindowInteropHelper(this).Handle;
        EnumWindows((h,_)=>{
            if(h!=self&&Bounds(h,out var r)&&r.IntersectsWith(Area))
                list.Add(new(h,r,!IsZoomed(h)&&r.Height>55&&r.Width>=Width*.65));
            return true;
        },IntPtr.Zero);
        return list;
    }
    // Higher windows mask only the part of a lower edge that they cover.
    Segment Platform(double x,double low,double high,IntPtr target=default){
        var windows=Windows();
        Segment best=null;
        for(int i=0;i<windows.Count;i++){
            var w=windows[i];var r=w.R;double y=r.Top;
            if(!w.CanLand||target!=0&&target!=w.Id||y<low||y>high||
               y<Area.Top+151*Unit||y>Area.Bottom-27*Unit||best!=null&&y>=best.Y)continue;
            double l=Math.Max(Area.Left+Width/2,r.Left),right=Math.Min(Area.Right-Width/2,r.Right-1);
            foreach(var d in displays){
                if(d==active||y<d.Work.Top+151*Unit||y>d.Work.Bottom-27*Unit)continue;
                if(Math.Abs(d.Work.Right-Area.Left)<1)l=Math.Max(Area.Left,r.Left);
                if(Math.Abs(d.Work.Left-Area.Right)<1)right=Math.Min(Area.Right,r.Right-1);
            }
            for(int j=0;j<i;j++){
                var b=windows[j].R;
                if(b.Top>y||b.Bottom<=y)continue;
                if(b.Right<=x)l=Math.Max(l,b.Right);
                else right=Math.Min(right,b.Left-1);
            }
            if(x>=l&&x<=right)best=new(w.Id,r.Left,y,l,right);
        }
        return best;
    }
    bool FindEdge(double distance=1){
        double x=Left+Width/2,foot=Top+151*Unit;
        var hit=Platform(x,foot,foot+distance);
        if(hit==null)return false;
        Seat(hit.Id,hit.Y,x-hit.Origin);return true;
    }
    void Seat(IntPtr h,double y,double dx){
        CancelPlan();gravity.Stop();host=h;bar=h==IntPtr.Zero;edge=y;offset=dx;
        paused=false;cycles=0;wait=Random.Shared.Next(1,3);
        goal=bar?"ledge_idle":"idle";Start(bar?"stand_ledge":"land");follow.Start();Track();
    }
    double spaceLeft,spaceRight;
    int rests;
    void Detach(){watching=false;follow.Stop();host=IntPtr.Zero;bar=false;}
    void BeginFall(){
        if(host!=0)Top=edge-151*Unit;
        CancelPlan();Detach();paused=false;speed=0;goal="idle";Start("fall");gravity.Start();
    }
    void Track(){
        if(!Docked||pressed)return;
        if(bar)edge=Area.Bottom;
        else{
            if(!Bounds(host,out var r)){BeginFall();return;}
            double x=r.Left+offset;
            active=At(x,r.Top);
            var surface=Platform(x,Area.Top,Area.Bottom,host);
            if(surface==null){BeginFall();return;}
            edge=surface.Y;
            Left=x-Width/2;
            spaceLeft=x-surface.L;spaceRight=surface.R-x;
            NoticeWindow(new Point(r.Left,r.Top),Environment.TickCount64);
        }
        Position();
    }
    record Pref(double X,int Scale,bool Auto,bool Snap,bool Bar,double Y,bool? Awareness=null,int? Mode=null,int Bond=0,bool? Rhythm=null,bool? Pin=null,string Monitor=null,double? LocalX=null);
    string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YellowBootPet","settings.json");
    bool Save(){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(settings));
            File.WriteAllText(settings+".tmp",JsonSerializer.Serialize(new Pref(Left,scale,auto,snap,bar,host!=IntPtr.Zero?edge:0,aware,mode,bond,rhythm,Topmost,active?.Id,Left-Area.Left)));
            File.Move(settings+".tmp",settings,true);return true;
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    void Restore(){
        try{
            if(!File.Exists(settings))return;
            var p=JsonSerializer.Deserialize<Pref>(File.ReadAllText(settings));
            if(p==null||!double.IsFinite(p.X))return;
            var found=Array.Find(displays,d=>d.Id==p.Monitor);
            active=found??displays[0];
            ScaleTo(Math.Clamp(p.Scale,1,4));Left=ClampX(found!=null&&p.LocalX.HasValue?Area.Left+p.LocalX.Value:p.Monitor==null?p.X:Area.Left+(Area.Width-Width)/2);auto=p.Auto;snap=p.Snap;aware=p.Awareness??true;
            mode=Math.Clamp(p.Mode??1,0,2);bond=Math.Clamp(p.Bond,0,100);rhythm=p.Rhythm??true;Topmost=p.Pin??true;
            if(p.Monitor!=null&&found==null)return;
            if(p.Bar)Seat(IntPtr.Zero,Area.Bottom,0);
            else if(p.Y!=0&&snap){Top=p.Y-151*Unit;if(!FindEdge())Position();}
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(JsonException){}
    }
}











