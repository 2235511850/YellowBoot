using System.Linq;using System;
using System.Windows;
using System.Windows.Interop;
partial class Pet{
    void CheckDock(){
        ScaleTo(1);
        var w=new Window{ShowActivated=false,ShowInTaskbar=false,Opacity=0,Width=400,Height=180,Left=100,Top=300,WindowStyle=WindowStyle.None,Topmost=true};
        w.Show();
        var h=new WindowInteropHelper(w).Handle;
        if(!Bounds(h,out var r))throw new Exception("bounds");
        Left=r.Left+100;Top=r.Top-151*Unit;
        if(!FindEdge()||host!=h)throw new Exception("snap");
        for(int i=0;i<8;i++)Next();
        var old=Left;w.Left+=40;Track();
        if(Left<=old||current!="idle")throw new Exception("follow");
        Play("walk_right");
        while(Transition)Next();
        old=Left;
        for(int i=0;i<12;i++){Next();Track();}
        if(Math.Abs(Left-old-40*Unit)>1)throw new Exception("walk");
        for(int i=0;i<50;i++)Next();
        Play("ledge_idle");for(int i=0;i<20;i++)Next();
        if(current!="ledge_idle"||!Docked)throw new Exception("rest");
        Play("idle");for(int i=0;i<20;i++)Next();
        if(current!="idle"||!Docked)throw new Exception("stand");
        auto=true;
        for(int i=0;i<1200;i++){Next();Track();if(host!=h||spaceLeft<-.1||spaceRight<-.1)throw new Exception("bounds");}
        auto=false;
        w.WindowState=WindowState.Minimized;Track();
        if(current!="fall")throw new Exception("minimize");
        w.WindowState=WindowState.Normal;Seat(h,300,100);w.Close();Track();
        if(current!="fall")throw new Exception("close");
        Seat(IntPtr.Zero,Area.Bottom,0);
        settings=System.IO.Path.GetTempFileName();
        try{Save();Detach();Restore();if(!bar)throw new Exception("restore");}
        finally{System.IO.File.Delete(settings);}
        Play("wave");
        Fall();
        for(int i=0;i<8;i++)Next();
        if(current!="wave")throw new Exception("queued action");
        snap=true;auto=false;Detach();ScaleTo(1);
        Surface high=new(11,new Rect(200,270,250,130),true);
        Surface low=new(12,new Rect(100,360,420,130),true);
        Surface bottom=new(13,new Rect(90,520,500,100),true);
        mock=new(){high,low,bottom};
        void AssertEdge(int x,int id){
            if((Platform(x,160,Area.Bottom)?.Id??0)!=id)throw new Exception("edge "+x);
        }
        AssertEdge(150,12);AssertEdge(300,11);AssertEdge(490,12);AssertEdge(620,0);
        if(Platform(300,300,Area.Bottom)?.Id!=13)throw new Exception("hidden");
        mock.Reverse();AssertEdge(300,11);
        mock=new(){high,low,bottom};
        Left=150-Width/2;Top=10;BeginFall();
        for(int i=0;i<100&&current=="fall";i++)Fall();
        auto=true;previous="watch";for(int k=0;k<100;k++){CancelPlan();Start("idle");Decide();if(previous=="rest")break;}if(!plan.ToArray().Any(a=>a.id=="sway"||a.id=="joy"))throw new Exception("window rest");CancelPlan();auto=false;Start("idle");
        if(host!=12||Left+Width/2!=150)throw new Exception("vertical");
        Play("walk_right");for(int i=0;i<50;i++)Next();
        if(Left+Width/2>=200||host!=12)throw new Exception("masked walk");
        mock.Insert(0,new(14,new Rect(110,310,250,90),true));Track();
        if(current!="fall")throw new Exception("covered");
        for(int i=0;i<100&&current=="fall";i++)Fall();
        if(host!=13)throw new Exception("second platform");
        Detach();mock=new(){bottom};
        Left=300-Width/2;Top=10;BeginFall();
        for(int i=0;i<8;i++)Fall();
        mock.Insert(0,high);
        for(int i=0;i<100&&current=="fall";i++)Fall();
        if(host!=11)throw new Exception("appearing platform");
        mock.Clear();Track();
        for(int i=0;i<150&&current=="fall";i++)Fall();
        if(Docked||Top!=Floor)throw new Exception("floor");
        Detach();mock=null;
        auto=true;snap=false;Play("idle");Left=Area.Left+100;
        var seen=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<20000;i++){
            Next();seen.Add(current);
            if(Left<Span().l-1||Left+Width>Span().r+1)throw new Exception("roam");
        }
        if(!seen.Contains("walk_left")&&!seen.Contains("walk_right")||!seen.Contains("hug_idle")||!seen.Contains("curious"))throw new Exception("choices");
        Play("pet");
        if(plan.Count!=0||remaining!=0)throw new Exception("interrupt");
        for(int i=0;i<100;i++){Play("idle");string prior=previous;Decide();if(previous==prior)throw new Exception("repeat");}
        if(SystemParameters.PrimaryScreenHeight>Area.Bottom){
            snap=true;energy=80;fatigue=0;for(int i=0;i<500&&!bar;i++){Play("idle");Decide();}
            if(!bar)throw new Exception("bar");
        }
        mock=new(){new Surface(22,new Rect(100,340,400,120),true)};
        Left=180;Top=10;snap=true;BeginFall();skipWindows=true;
        for(int k=0;k<3;k++){
            for(int i=0;i<8;i++)Fall();
            double y=Top;
            pressed=true;Grab();Fall();
            for(int i=0;i<15;i++)Next();
            if(!held||gravity.IsEnabled||speed!=0||skipWindows||Top!=y||current!="drag")throw new Exception("catch");
            Left+=10;Release();
            if(held||!gravity.IsEnabled||speed!=0||current!="fall")throw new Exception("release");
        }
        for(int i=0;i<100&&current=="fall";i++)Fall();
        if(host!=22||Left!=210)throw new Exception("catch landing");
        Detach();mock=null;
        auto=true;snap=false;Start("idle");CancelPlan();previous="";
        energy=70;fatigue=0;mood=0;
        Metabolism("walk_left",30);
        if(!Tired||Vigor>=.2)throw new Exception("fatigue");
        Decide();
        if(current!="yawn")throw new Exception("rest");
        bool slept=false;
        for(int i=0;i<350;i++){
            Next();if(current=="sleep")slept=true;
            if(slept&&current=="idle")break;
        }
        if(!slept||current!="idle"||Tired||energy<70)throw new Exception("wake");
        if(React(66,69,10000)!="poke"||React(66,69,11000)!="pout"||
           React(66,69,12000)!="stomp"||mood>=0)throw new Exception("poke");
        if(React(48,36,13000)!="pet"||mood<=0||pokes!=0)throw new Exception("comfort");
        Metabolism("idle",300);
        if(mood>.02)throw new Exception("decay");
        ResetSenses();auto=aware=true;paused=false;energy=85;fatigue=0;cooldown=0;
        Play("idle");Start("idle");
        Sense(1000,0,8,60,true);Sense(1400,0,8,60,false);
        if(current!="idle")throw new Exception("quick pass");
        Sense(1600,0,8,60,false);
        if(current!="curious")throw new Exception("near");
        Play("idle");Sense(2000,0,-90,0,true);Sense(2600,0,48,30,true);Sense(4600,0,48,30,false);
        if(current!="idle")throw new Exception("cooldown");
        Sense(29000,0,-90,0,true);Sense(30000,0,48,30,true);Sense(31400,0,48,30,false);
        if(current!="shy")throw new Exception("hover");
        Play("idle");Sense(65000,0,48,30,false);
        if(current!="idle")throw new Exception("repeat");
        NoticeWindow(new Point(0,0),70000);NoticeWindow(new Point(100,0),70300);
        if(current!="surprise")throw new Exception("move");
        Play("idle");Sense(300000,180001,0,0,false);
        for(int i=0;i<100;i++)Next();
        if(current!="hug_idle")throw new Exception("away");
        Sense(300400,10,0,0,true);
        for(int i=0;i<20&&current!="wave";i++)Next();
        if(current!="wave")throw new Exception("return");
        Play("idle");auto=false;Sense(600000,200000,0,0,false);
        auto=true;paused=true;Sense(600100,200100,0,0,false);
        paused=false;aware=false;Sense(600200,200200,0,0,false);
        if(current!="idle")throw new Exception("off");
        aware=true;Observe();
        settings=System.IO.Path.GetTempFileName();
        try{
            System.IO.File.WriteAllText(settings,"{\"X\":145,\"Scale\":2,\"Auto\":false,\"Snap\":true,\"Bar\":false,\"Y\":0,\"Awareness\":false}");
            Restore();
            if(auto||aware||mode!=1||!rhythm||bond!=0)throw new Exception("legacy preferences");
            Befriend(500);Befriend(59999);Befriend(60500);
            if(bond!=2)throw new Exception("cooldown");
            mode=0;double calm=Activity;mode=1;double normal=Activity;mode=2;
            if(!(calm<normal&&normal<Activity&&Period(1).activity<Period(13).activity&&Period(13).activity<Period(17).activity))throw new Exception("rhythm");
            rhythm=false;bond=42;Save();
            mode=0;bond=0;rhythm=true;Restore();
            if(mode!=2||bond!=42||rhythm||aware||auto)throw new Exception("reload");
            for(int i=0;i<200;i++)Befriend(120500+i*60000);
            if(bond!=100)throw new Exception("bond");
        }finally{System.IO.File.Delete(settings);}
    }
}













