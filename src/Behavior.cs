using System;
using System.Collections.Generic;
partial class Pet {
    readonly Queue<(string id,int count)> plan=new();
    int remaining;
    string previous="";
    bool continuing;
    readonly Random rng=new();
    void CancelPlan(){plan.Clear();remaining=0;}
    void Add(string id,int count=1)=>plan.Enqueue((id,count));
    void Advance(){
        var step=plan.Dequeue();
        continuing=true;
        try{Play(step.id);remaining=step.count;}
        finally{continuing=false;}
    }
    void Decide(){
        var (l,r)=Span(); double left=Docked?spaceLeft:Left-l;
        double right=Docked?spaceRight:r-Left-Width;
        double activity=Activity;
        bool night=Rhythm.activity<.25;
        var choices=new List<(string id,double score)>();
        void Offer(string id,double weight){
            if(Vigor<.20&&previous!="rest"&&id!="rest")return;
            if(previous!=id&&weight>0)choices.Add((id,weight));
        }
        Offer("watch",Tired?3:(16+6*Vigor)*Math.Sqrt(activity));
        Offer("rest",Tired?420:(host!=0?12:4)+48*Math.Pow(1-Vigor,2)+40*Math.Max(0,1-Rhythm.activity));
        Offer("stroll",Math.Max(left,right)>=40*Unit&&!Tired?44*Vigor*activity:0);
        Offer("play",Tired?0:Math.Max(0,7+22*mood+bond*.12)*Vigor*activity);
        if(!Tired&&!Docked&&snap&&HasBar)Offer("bar",10);
        Offer("quiet",Tired?2:16/Math.Max(.32,activity)+Math.Max(0,-mood)*45);
        double total=0;
        foreach(var c in choices)total+=c.score;
        double roll=rng.NextDouble()*total;
        foreach(var c in choices)if((roll-=c.score)<=0){previous=c.id;break;}
        switch(previous){
            case "bar":
                rests=rng.Next(3,6);Seat(IntPtr.Zero,Area.Bottom,0);return;
            case "watch": Add("curious");break;
            case "play": Add(bond>=35&&mood>=0&&rng.Next(3)==0?(rng.Next(2)==0?"cuddle":"heart"):mood>.25?(rng.Next(2)==0?"heart":"clap"):(rng.Next(2)==0?"jump":"wave"));break;
            case "quiet": Add("idle",rng.Next(5,12));break;
            case "rest":
                if(host!=0){
                    Add("ledge_idle",Tired?9:rng.Next(2,5));Add(!Tired&&mood>.2?"joy":"sway",2);
                    Add("ledge_idle",rng.Next(1,4));
                }else{
                    Add("yawn");Add("hug_idle",rng.Next(2,5));
                    if(night||Tired||rng.Next(3)!=0){
                        Add("doze",rng.Next(2,4));
                        if(night||Tired)Add("sleep",night?rng.Next(14,26):rng.Next(5,10));
                        Add("hug_idle");
                    }
                }
                break;
            case "stroll":
                bool goLeft= Math.Min(left,right)>=80*Unit?rng.Next(2)==0:left>right;
                var side=goLeft?"left":"right";
                int max=Math.Min(mode==0?1:3,(int)((goLeft?left:right)/(40*Unit)));
                Add("idle_"+side);Add("walk_"+side,rng.Next(1,max+1));Add("idle_"+side,rng.Next(1,3));
                break;
        }
        Add("idle");Advance();
    }
    bool Think(Clip c){
        if(!auto)return false;
        if(aware&&away&&current is "hug_idle" or "ledge_idle" or "doze" or "sleep"){
            frame=0;Draw();return true;
        }
        if(remaining>0){
            if(--remaining>0){frame=0;Draw();return true;}
            if(plan.Count>0){Advance();return true;}
        }
        if(menuOpen||pressed)return false;
        if(current=="idle"&&(--wait<=0||Tired)){Decide();return true;}
        if(Docked&&c.from=="ledge"){
            if(--rests<=0)Play("idle");
            else Play(current=="ledge_idle"?"sway":"ledge_idle");
            return true;
        }
        return false;
    }
}








