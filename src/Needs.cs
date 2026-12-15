using System;
using System.Windows;
partial class Pet {
    double energy=78, fatigue=0, mood=0;
    long lastPoke=-10000;
    int pokes;
    double Vigor=>Math.Clamp((energy-fatigue*.45)/100,0,1);
    bool Tired=>Vigor<.32;
    void Metabolism(string id,double seconds){
        // Rates are per second of active animation. Pausing freezes all three.
        (double gain,double strain)=id switch {
            "walk_left" or "walk_right" => (-1.35,2.5),
            "jump" or "stomp" or "joy" => (-1.1,1.7),
            "sleep" => (1.5,-3.0),
            "doze" => (.95,-2.1),
            "ledge_idle" or "hug_idle" => (.55,-1.4),
            "sway" => (.26,-.8),
            "idle" or "idle_left" or "idle_right" => (-.09,-.19),
            _ => (-.18,0.0)
        };
        energy=Math.Clamp(energy+gain*seconds,0,100);
        fatigue=Math.Clamp(fatigue+strain*seconds,0,100);
        mood*=Math.Exp(-seconds/78);
    }
    string React(double x,double y,long now){
        if(y>=61&&y<=78&&Math.Abs(x-48)>=9&&Math.Abs(x-48)<=25){
            pokes=now-lastPoke<=4500?Math.Min(3,pokes+1):1;
            lastPoke=now;
            mood=Math.Max(-1,mood-(pokes==1?.10:.38));
            return pokes switch {1=>"poke",2=>"pout",_=>"stomp"};
        }
        pokes=0;
        if(y<77){
            mood=Math.Min(1,Math.Max(0,mood)+.42);
            return "pet";
        }
        mood=Math.Min(1,mood+.12);
        return "wave";
    }
    void Touch(){
        if(Docked&&clips[current].from=="ledge"){
            Befriend(Environment.TickCount64);mood=Math.Min(1,mood+.25);Play("joy");return;
        }
        double y=down.Y/Unit;
        if(clips[current].from is "hug" or "sleep")y+=15;
        long now=Environment.TickCount64;
        string reaction=React(down.X/Unit,y,now);
        if(reaction=="pet")Befriend(now);
        Play(reaction);
    }
    string Status(){
        string body=current=="sleep"?"熟睡中":Tired?"有点困了":Vigor>.67?"精力充足":"悠闲自在";
        string feeling=mood>.24?"心情很好":mood<-.24?"有点闹别扭":"心情平静";
        return body+"  ·  "+feeling;
    }
}


