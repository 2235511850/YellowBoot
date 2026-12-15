using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;

partial class Pet {
    [StructLayout(LayoutKind.Sequential)] struct InputAge { public uint size,tick; }
    [StructLayout(LayoutKind.Sequential)] struct XY { public int x,y; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref InputAge info);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out XY point);
    readonly DispatcherTimer senses=new(){Interval=TimeSpan.FromMilliseconds(200)};
    bool aware=true,away,visited,near,hasPoint;
    long entered,hover=-1,cooldown,windowTime;
    Point lastPoint,windowOrigin;
    bool watching;
    bool Listening=>aware&&auto&&!paused&&!pressed&&!held&&!menuOpen&&!bar&&current!="fall"&&current!="land";
    void ResetSenses(){
        away=near=visited=hasPoint=watching=false;
        hover=-1;
    }
    void Observe(){
        if(!Listening){senses.Interval=TimeSpan.FromSeconds(1);ResetSenses();return;}
        senses.Interval=TimeSpan.FromMilliseconds(away?700:200);
        InputAge info=new(){size=8};
        if(!GetLastInputInfo(ref info)||!GetCursorPos(out XY p))return;
        var screen=new Point(p.x,p.y);
        var local=sprite.PointFromScreen(screen);
        bool moved=hasPoint&&(screen-lastPoint).Length>=2;
        lastPoint=screen;hasPoint=true;
        Sense(Environment.TickCount64,unchecked((uint)Environment.TickCount-info.tick),local.X/Unit,local.Y/Unit,moved);
    }
    void Sense(long now,uint inactivity,double x,double y,bool moved){
        if(!Listening)return;
        if(inactivity>=180000){
            away=true;
            if(current=="idle"&&remaining==0)Play(host!=0?"ledge_idle":"hug_idle");
            return;
        }
        if(away){
            away=false;
            if(inactivity<2000&&current is "idle" or "hug_idle" or "doze" or "sleep" or "ledge_idle"){
                Play(current=="ledge_idle"?"joy":"wave");
                cooldown=now+Cooldown(30000);
            }
            return;
        }
        if(x< -35||x>131||y< -30||y>180){near=visited=false;hover=-1;return;}
        if(!near){
            if(!moved)return;
            near=true;entered=now;
        }
        if(visited||current!="idle"||remaining!=0||now<cooldown||Tired){visited=true;return;}
        bool head=x>=19&&x<=77&&y>=21&&y<=75;
        if(!head)hover=-1;
        else if(hover<0)hover=now;
        if(head?now-hover<1400:now-entered<600)return;
        visited=true;cooldown=now+Cooldown(25000);
        Play(head?"shy":"curious");
    }
    void NoticeWindow(Point pos,long now){
        if(!watching||now-windowTime>450){
            windowOrigin=pos;windowTime=now;watching=true;return;
        }
        if((pos-windowOrigin).Length<95)return;
        windowOrigin=pos;windowTime=now;
        if(Listening&&!away&&now>=cooldown&&current=="idle"&&remaining==0){
            cooldown=now+Cooldown(30000);Play("surprise");
        }
    }
}


