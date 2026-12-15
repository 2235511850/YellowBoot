using System;
using System.Windows.Controls;
partial class Pet {
    int mode=1,bond;
    bool rhythm=true;
    long lastBond=-60000;
    static readonly string[] Modes={"安静","自然","活泼"};
    string BondName=>bond<10?"初识":bond<35?"熟悉":bond<70?"亲近":"默契";
    static (string name,double activity) Period(int hour)=>hour switch{
        <6=>("深夜",.16),
        <9=>("清晨",.72),
        <12=>("上午",1.1),
        <14=>("午休",.48),
        <18=>("下午",1),
        <22=>("傍晚",1.15),
        _=>("夜晚",.35)
    };
    (string name,double activity) Rhythm=>rhythm?Period(testing?15:DateTime.Now.Hour):("自由作息",1);
    double Activity=>(mode switch{0=>.34,2=>1.65,_=>1.0})*Rhythm.activity;
    int Delay()=>Math.Clamp((int)Math.Round(rng.Next(3,9)/Math.Sqrt(Activity)),2,28);
    int Cooldown(int normal)=>(int)(normal/Math.Clamp(Activity,.4,1.35));
    void Befriend(long now){
        if(now-lastBond<60000||bond>=100)return;
        lastBond=now;bond++;
    }
    void Lifestyle(ContextMenu m){
        var list=new MenuItem{Header="行为模式 · "+Modes[mode]};
        for(int i=0;i<Modes.Length;i++){
            int k=i;
            var b=Item(Modes[k],()=>{mode=k;wait=Delay();});
            b.IsChecked=k==mode;list.Items.Add(b);
        }
        m.Items.Add(list);
        m.Items.Add(Item(rhythm?"关闭本地作息":"开启本地作息",()=>{rhythm=!rhythm;wait=Delay();}));
        m.Items.Add(new MenuItem{Header=Rhythm.name+"  ·  "+BondName+"  "+bond+"/100",IsEnabled=false});
    }
}
