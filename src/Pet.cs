using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

record Clip(int[] ms, string name,string from,string to,string group,int[] loop,int[] dx,int[][] anchors);
partial class Pet : Window {
    static Stream Read(string key) => typeof(Pet).Assembly.GetManifestResourceStream(key) ?? throw new IOException(key);
    readonly Dictionary<string, Clip> clips;
    readonly Dictionary<string, BitmapSource[]> cache = new();
    readonly Image sprite = new() { Stretch=Stretch.Fill, SnapsToDevicePixels=true };
    readonly DispatcherTimer timer = new();
    string current="idle";
    int frame,scale=2;
    bool paused;
    BitmapSource[] Load(string key) {
        if(cache.TryGetValue(key,out var frames)) return frames;
        using var stream=Read(key);
        var sheet=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        frames=new BitmapSource[clips[key].ms.Length];
        if(sheet.PixelWidth!=96*frames.Length || sheet.PixelHeight!=160)throw new InvalidDataException(key);
        for(int i=0;i<frames.Length;i++){
            var crop=new CroppedBitmap(sheet,new Int32Rect(i*96,0,96,160));
            crop.Freeze();frames[i]=crop;
        }
        return cache[key]=frames;
    }
    void Draw(){
        sprite.Source=Load(current)[frame];
        timer.Interval=TimeSpan.FromMilliseconds(clips[current].ms[frame]);
        if(!paused)timer.Start();
    }
    bool auto=true, held, pressed, menuOpen;
    string goal="idle";
    int cycles,wait=2;
    double speed; bool skipWindows;
    Point down,origin;
    readonly DispatcherTimer gravity=new(){Interval=TimeSpan.FromMilliseconds(16)};
    
    double Unit=>Width/96;
    double Floor=>Area.Bottom-151*Unit;
    double ClampX(double x){var (l,r)=Span();return Math.Clamp(x,l,Math.Max(l,r-Width));}
    void Position(){
        if(!held&&host==IntPtr.Zero)Left=ClampX(Left);
        if(!held && current!="fall")
            Top=Docked?edge-clips[current].anchors[frame][1]*Unit:Floor;
    }
    void Start(string key){
        timer.Stop();current=key;frame=0;Position();Draw();
    }
    string Step(string from,string to){
        if(from==to)return goal;
        if(from=="stand")return "stand_"+(to=="sleep"?"hug":to);
        if(from=="sleep")return "sleep_hug";
        if(from=="hug"&&to=="sleep")return "hug_sleep";
        return from+"_stand";
    }
    bool Transition=>clips[current].group=="过渡";
    void Play(string key){
        if(held||current=="fall")return;
        if(!continuing)CancelPlan();
        if(host!=IntPtr.Zero&&key=="joy")rests=Math.Max(rests,2);
        if(bar&&clips[key].from!="ledge"){BeginFall();goal=key;return;}
        if(!Docked&&!testing&&clips[key].from=="ledge"){Seat(IntPtr.Zero,Area.Bottom,0);goal=key;return;}
        paused=false;goal=key;cycles=0;wait=Delay();
        if(Transition||current=="land"){timer.Start();return;}
        Start(Step(clips[current].from,clips[goal].from));
    }
    void Next(){
        var c=clips[current];Metabolism(current,c.ms[frame]/1000.0);
        if(c.dx!=null){
            double x=Left+c.dx[frame]*Unit;
            if(host!=IntPtr.Zero){
                Track();if(!Docked)return;
                offset+=Math.Clamp(c.dx[frame]*Unit,-spaceLeft,spaceRight);Track();
                if(!Docked)return;
            }else Left=WalkX(x);
            if(Math.Abs(Left-x)>0.5){Play("idle");return;}
        }
        frame++;
        if(current=="fall"){
            frame=Floor-Top<speed*.13?Math.Min(Math.Max(frame,5),6):frame>4?2:frame;
        }
        if(frame<c.ms.Length){Position();Draw();return;}
        if(Transition){Start(Step(c.to,clips[goal].from));return;}
        if(current=="drag"){frame=2;Draw();return;}
        if(current=="land"){Start(Step("stand",clips[goal].from));return;}
        if(Think(c))return;
        if(c.dx!=null&&++cycles>=3){Play("idle");return;}
        if(c.loop==null){Play("idle");return;}
        frame=c.loop[0];Draw();
    }
    void Grab(){
        gravity.Stop();speed=0;skipWindows=false;
        CancelPlan();Detach();held=true;paused=false;Start("drag");
    }
    void Fall(){
        if(held||current!="fall")return;
        speed=Math.Min(1350,speed+1800*.016);
        if(snap&&!skipWindows&&FindEdge(speed*.016))return;
        Top=Math.Min(Floor,Top+speed*.016);
        if(Top>=Floor){gravity.Stop();skipWindows=false;Start("land");}
    }
    void Release(){
        if(!pressed)return;
        pressed=false;ReleaseMouseCapture();
        if(held){
            held=false;BeginFall();
        }else Touch();
    }
    void Bind(){
        follow.Tick+=(_,_)=>Track();
        gravity.Tick+=(_,_)=>Fall();
        MouseLeftButtonDown+=(_,e)=>{
            ResetSenses();cooldown=Environment.TickCount64+8000;down=e.GetPosition(sprite);origin=PointToScreen(down);pressed=CaptureMouse();
            if(pressed&&current=="fall")Grab();
        };
        MouseMove+=(_,e)=>{
            if(!pressed)return;
            var p=e.GetPosition(sprite);
            if(!held&&(PointToScreen(p)-origin).Length<5)return;
            if(!held)Grab();
            var pt=PointToScreen(p);var dpi=VisualTreeHelper.GetDpi(this);
            DragAt(new Point(pt.X/dpi.DpiScaleX,pt.Y/dpi.DpiScaleY));
        };
        MouseLeftButtonUp+=(_,_)=>Release();
        LostMouseCapture+=(_,_)=>Release();
        MouseRightButtonUp+=(_,_)=>{
            if(pressed||current=="fall")return;
            var menu=Menu();menuOpen=true;menu.Closed+=(_,_)=>menuOpen=false;
            menu.PlacementTarget=sprite;menu.IsOpen=true;
        };
    }

    void ScaleTo(int n){
        var dpi=VisualTreeHelper.GetDpi(this);
        double x=Left+Width/2,y=Top+Height*151/160;
        scale=n;Width=96*n/dpi.DpiScaleX;Height=160*n/dpi.DpiScaleY;
        Left=x-Width/2;Top=y-Height*151/160;Position();
    }
    static MenuItem Item(string label,Action run){
        var item=new MenuItem{Header=label};item.Click+=(_,_)=>run();return item;
    }
    ContextMenu Menu(){
        var menu=new ContextMenu();
        menu.Items.Add(new MenuItem{Header=Status(),IsEnabled=false});
        menu.Items.Add(new Separator());
        var actions=new MenuItem{Header="播放动作"};
        foreach(var id in new[]{"idle","wave","curious","jump","yawn","pet","poke","pout","stomp","shy","clap","surprise","proud","heart","cuddle"})
            actions.Items.Add(Item(clips[id].name,()=>{Play(id);}));
        menu.Items.Add(Item("桌宠设置…",Settings));menu.Items.Add(actions);
                var moves=new MenuItem{Header="走动与休息"};
        foreach(var id in new[]{"idle","walk_left","walk_right","idle_left","idle_right","hug_idle","doze","sleep","ledge_idle","sway","joy"})
            moves.Items.Add(Item(clips[id].name,()=>{auto=false;Play(id);}));
        menu.Items.Add(moves);Lifestyle(menu);
        menu.Items.Add(Item(aware?"关闭环境感知":"开启环境感知",()=>{aware=!aware;ResetSenses();}));
        menu.Items.Add(Item("坐到任务栏",()=>{rests=4;Seat(IntPtr.Zero,Area.Bottom,0);}));
        if(Docked)menu.Items.Add(Item("回到地面",()=>{BeginFall();skipWindows=true;}));
        menu.Items.Add(Item(snap?"关闭窗沿吸附":"开启窗沿吸附",()=>snap=!snap));
        menu.Items.Add(Item(auto?"关闭自主活动":"开启自主活动",()=>{auto=!auto;Play(bar?"ledge_idle":"idle");}));
var size=new MenuItem{Header="像素倍率"};
        foreach(int n in new[]{1,2,3,4}){
            var opt=Item(n+" ×",()=>ScaleTo(n));opt.IsChecked=n==scale;size.Items.Add(opt);
        }
        menu.Items.Add(size);ScreenMenu(menu);
        menu.Items.Add(Item(paused?"继续播放":"暂停播放",()=>{paused=!paused;if(paused)timer.Stop();else Draw();}));
        menu.Items.Add(Item(Topmost?"取消置顶":"窗口置顶",()=>Topmost=!Topmost));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("退出桌宠",Close));
        return menu;
    }
    public Pet(){
        using var stream=Read("manifest");
        using var json=JsonDocument.Parse(stream);
        clips=json.RootElement.GetProperty("actions").Deserialize<Dictionary<string,Clip>>();
        Title="像素桌宠 · 小黄靴";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;ShowInTaskbar=false;
        UseLayoutRounding=true;RenderOptions.SetBitmapScalingMode(sprite,BitmapScalingMode.NearestNeighbor);
        Content=sprite;Width=192;Height=320;
        var work=SystemParameters.WorkArea;Left=work.Right-Width-42;Top=work.Bottom-Height;
        SourceInitialized+=(_,_)=>{Setup();ScaleTo(scale);};
        DpiChanged+=(_,_)=>Dispatcher.InvokeAsync(()=>ScaleTo(scale));
        timer.Tick+=(_,_)=>Next();
        Bind();        KeyDown+=(_,e)=>{if(e.Key==Key.Escape)Close();};
        Loaded+=(_,_)=>{if(!testing&&!started){started=true;Restore();InitTray();wait=Delay();senses.Tick+=(_,_)=>Observe();senses.Start();}};
        Closed+=(_,_)=>{Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChange;SystemParameters.StaticPropertyChanged-=WorkChange;panel?.Close();if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Icon.Dispose();tray.Dispose();}senses.Stop();if(!testing)Save();Detach();timer.Stop();gravity.Stop();};
        Play("idle");
    }
    [STAThread] static int Main(string[] args){
        using var mutex=new System.Threading.Mutex(true,Array.IndexOf(args,"--test")>=0?null:@"Local\YellowBootPetV1",out bool first);if(!first)return 0;
        var app=new Application();
        var pet=new Pet();
        if(Array.IndexOf(args,"--test")>=0){
            pet.testing=true;pet.snap=false;pet.Opacity=0;pet.ShowActivated=false;pet.Show();
            pet.auto=false;
            int total=0;
            foreach(var key in pet.clips.Keys)total+=pet.Load(key).Length;
            if(total!=388)return 2;
            foreach(var k in new[]{"walk_left","idle_right","sleep","sway","hug_idle","joy","doze","shy","idle"}){
                pet.Play(k);
                for(int i=0;i<60&&pet.current!=k;i++)pet.Next();
                if(pet.current!=k)return 3;
            }
            pet.Left=pet.Area.Left+160;
            double x=pet.Left;
            pet.Play("walk_right");
            while(pet.Transition)pet.Next();
            for(int i=0;i<12;i++)pet.Next();
            if(Math.Abs(pet.Left-x-40*pet.Unit)>1)return 4;
            pet.held=pet.pressed=true;pet.Start("drag");pet.Top-=200;
            for(int i=0;i<20;i++)pet.Next();
            pet.Release();
            for(int i=0;i<100&&pet.current=="fall";i++){pet.Fall();if(i%5==0)pet.Next();}
            if(pet.current!="land")return 5;
            for(int i=0;i<8;i++)pet.Next();
            if(pet.current!="idle")return 6;
            foreach(int n in new[]{1,2,3,4})pet.ScaleTo(n);
            pet.Menu();
            pet.CheckDock();pet.CheckDisplays();pet.InitTray();pet.ToggleVisibility();if(pet.timer.IsEnabled||pet.senses.IsEnabled)return 10;pet.ToggleVisibility();if(!pet.timer.IsEnabled||!pet.senses.IsEnabled)return 11;pet.Settings();if(pet.panel!=null)return 9;pet.Close();return 0;
        }
        return app.Run(pet);
    }
}

















