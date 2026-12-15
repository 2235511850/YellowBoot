using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Screen=System.Windows.Forms.Screen;

partial class Pet {
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int ReadStyle(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW",SetLastError=true)]static extern int SetStyle(IntPtr h,int index,int value);
    const int Tool=0x80,AppWindow=0x40000;
    record Display(string Id,Rect Bounds,Rect Work);
    Display[] displays=Array.Empty<Display>();
    Display active;
    Rect Area=>active?.Work??SystemParameters.WorkArea;
    bool HasBar=>active!=null&&active.Bounds.Bottom>Area.Bottom;
    void Setup(){
        var hwnd=new WindowInteropHelper(this).Handle;
        SetStyle(hwnd,-20,(ReadStyle(hwnd,-20)|Tool)&~AppWindow);
        RefreshScreens();
        if(!testing){
            SystemEvents.DisplaySettingsChanged+=DisplayChange;
            SystemParameters.StaticPropertyChanged+=WorkChange;
        }
    }
    void DisplayChange(object sender,EventArgs e)=>Dispatcher.InvokeAsync(RefreshScreens);
    void WorkChange(object sender,System.ComponentModel.PropertyChangedEventArgs e){
        if(e.PropertyName=="WorkArea")DisplayChange(sender,e);
    }
    void RefreshScreens(){
        var dpi=VisualTreeHelper.GetDpi(this);
        Rect Convert(System.Drawing.Rectangle r)=>new(r.X/dpi.DpiScaleX,r.Y/dpi.DpiScaleY,r.Width/dpi.DpiScaleX,r.Height/dpi.DpiScaleY);
        displays=Screen.AllScreens.OrderByDescending(s=>s.Primary).Select(s=>new Display(s.DeviceName,Convert(s.Bounds),Convert(s.WorkingArea))).ToArray();
        if(displays.Length==0)return;
        var target=displays.FirstOrDefault(s=>s.Id==active?.Id);
        if(target==null&&active!=null){Detach();gravity.Stop();CancelPlan();goal="idle";active=displays[0];Start("idle");}
        active=target??displays[0];
        if(!held)Position();
    }
    Display At(double x,double y)=>displays.FirstOrDefault(s=>s.Bounds.Contains(x,y))??active;
    void Transfer(Display screen){
        if(held)return;
        Detach();gravity.Stop();skipWindows=false;CancelPlan();active=screen;
        Left=Area.Left+(Area.Width-Width)/2;goal="idle";Start("idle");
    }
    void ScreenMenu(System.Windows.Controls.ContextMenu menu){
        if(displays.Length<2)return;
        var list=new System.Windows.Controls.MenuItem{Header="移到显示器"};
        int n=0;
        foreach(var s in displays){
            var item=Item($"显示器 {++n}   {s.Id}",()=>Transfer(s));
            item.IsChecked=s==active;list.Items.Add(item);
        }
        menu.Items.Add(list);
    }
    void DragAt(Point p){
        active=At(p.X,p.Y);
        Left=p.X-down.X;
        Top=Math.Clamp(p.Y-down.Y,Area.Top,Math.Max(Area.Top,Floor));
    }
    // Only join adjacent screens where the walking surfaces meet.
    (double l,double r) Span(){
        double l=Area.Left,r=Area.Right;
        if(!Docked)for(int i=0;i<displays.Length;i++)foreach(var s in displays){
            if(Math.Abs(s.Work.Bottom-Area.Bottom)>1||s.Work.Height<151*Unit)continue;
            if(Math.Abs(s.Work.Right-l)<1)l=s.Work.Left;
            if(Math.Abs(s.Work.Left-r)<1)r=s.Work.Right;
        }
        return (l,r);
    }
    double WalkX(double x){
        var (l,r)=Span();
        double next=Math.Clamp(x,l,Math.Max(l,r-Width));
        active=At(next+Width/2,Area.Bottom-2);
        return next;
    }
    void CheckDisplays(){
        var s=ReadStyle(new WindowInteropHelper(this).Handle,-20);
        if((s&Tool)==0||(s&AppWindow)!=0)throw new Exception("task switch style");
        var old=displays;var prior=active;
        Display Make(string id,int x,int y)=>new(id,new Rect(x,y,1200,900),new Rect(x,y,1200,860));
        displays=new[]{Make("A",0,0),Make("B",-1200,0),Make("C",0,-900),Make("D",1200,0)};
        Detach();active=displays[0];ScaleTo(1);down=new Point(20,20);
        if(WalkX(-Width/2-2)!=-Width/2-2||active.Id!="B")throw new Exception("left seam");
        active=displays[0];WalkX(1202-Width/2);
        if(active.Id!="D")throw new Exception("right seam");
        DragAt(new Point(240,-600));
        if(active.Id!="C"||Top!=-620)throw new Exception("vertical");
        snap=false;BeginFall();for(int i=0;i<150&&current=="fall";i++)Fall();
        if(Top!=Floor||Top>=0)throw new Exception("secondary floor");
        Transfer(displays[1]);if(Left>=0)throw new Exception("transfer");
        settings=System.IO.Path.GetTempFileName();
        try{
            Save();Transfer(displays[0]);Restore();
            if(active.Id!="B"||Left>=0)throw new Exception("restore screen");
            displays=new[]{displays[0]};Restore();Position();
            if(active.Id!="A"||Left<0)throw new Exception("unplug");
        }finally{System.IO.File.Delete(settings);}
        displays=old;Transfer(prior);
    }
}

