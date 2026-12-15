using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;
using Microsoft.Win32;

partial class Pet {
    Forms.NotifyIcon tray;
    Window panel;
    bool started,hidden;
    const string LoginKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string LoginName="YellowBootPet";
    static string Command=>"\""+Path.Combine(AppContext.BaseDirectory,"Pet.exe")+"\"";
    static string Startup(){using var k=Registry.CurrentUser.OpenSubKey(LoginKey);return k?.GetValue(LoginName) as string;}
    static void Login(bool enable){
        using var key=Registry.CurrentUser.CreateSubKey(LoginKey);
        if(enable)key.SetValue(LoginName,Command);
        else key.DeleteValue(LoginName,false);
    }
    void ToggleVisibility(){
        hidden=!hidden;
        if(hidden){Opacity=0;IsHitTestVisible=false;timer.Stop();gravity.Stop();follow.Stop();senses.Stop();}
        else{
            Opacity=1;IsHitTestVisible=!testing;
            if(Docked){Track();if(Docked)follow.Start();}
            else Position();
            if(current=="fall")gravity.Start();
            if(!paused)timer.Start();
            senses.Start();
        }
    }
    void InitTray(){
        var menu=new Forms.ContextMenuStrip();
        void AddItem(string title,Action callback)=>menu.Items.Add(title,null,(_,_)=>Dispatcher.InvokeAsync(callback));
        AddItem("桌宠设置",Settings);
        AddItem("隐藏桌宠",ToggleVisibility);
        AddItem("回到屏幕中央",()=>{
            if(hidden)ToggleVisibility();
            Detach();gravity.Stop();CancelPlan();paused=false;goal="idle";skipWindows=false;
            Transfer(displays[0]);
        });
        AddItem("退出小黄靴",Close);
        menu.Opening+=(_,_)=>menu.Items[1].Text=hidden?"显示桌宠":"隐藏桌宠";
        tray=new Forms.NotifyIcon{Text="小黄靴 · 双击打开设置",Icon=System.Drawing.Icon.ExtractAssociatedIcon(Path.Combine(AppContext.BaseDirectory,"Pet.exe")),ContextMenuStrip=menu,Visible=!testing};
        tray.DoubleClick+=(_,_)=>Dispatcher.InvokeAsync(Settings);
    }
    void Settings(){
        if(panel!=null){panel.WindowState=WindowState.Normal;panel.Activate();return;}
        var win=panel=new Window{Title="小黄靴 · 设置",Width=428,Height=Math.Min(630,Area.Height*.94),MinWidth=360,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=new SolidColorBrush(Color.FromRgb(252,247,240)),FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14,Foreground=new SolidColorBrush(Color.FromRgb(73,44,53)),Topmost=Topmost};
        var content=new StackPanel{Margin=new Thickness(24,18,24,18)};
        win.Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        void Label(string s,int size=14)=>content.Children.Add(new TextBlock{Text=s,FontSize=size,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,6)});
        var img=new Image{Source=Load("idle")[0],Width=60,Height=100,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,0,0,-100)};
        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);content.Children.Add(img);
        Label("小黄靴   1.1",24);Label(Status(),13);Label(Rhythm.name+"    ·    "+BondName+"   "+bond+"/100",13);
        var card=new StackPanel{Margin=new Thickness(16,10,16,12)};
        content.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(14),Child=card,Margin=new Thickness(0,14,0,4)});
        ComboBox Choice(string title,string[] items,int i){
            var row=new DockPanel{Margin=new Thickness(0,5,0,6)};
            row.Children.Add(new TextBlock{Text=title,Width=135,VerticalAlignment=VerticalAlignment.Center});
            var box=new ComboBox{ItemsSource=items,SelectedIndex=i,Padding=new Thickness(7,4,7,4)};
            row.Children.Add(box);card.Children.Add(row);return box;
        }
        CheckBox Flag(string title,bool value){
            var box=new CheckBox{Content=title,IsChecked=value,Margin=new Thickness(0,7,0,7),VerticalContentAlignment=VerticalAlignment.Center};
            card.Children.Add(box);return box;
        }
        var personality=Choice("行为模式",Modes,mode);
        var zoom=Choice("像素倍率",new[]{"1 ×","2 ×","3 ×","4 ×"},scale-1);
        var active=Flag("自主活动",auto);
        var sense=Flag("环境感知",aware);
        var time=Flag("跟随本地作息",rhythm);
        var attach=Flag("窗沿吸附",snap);
        var pin=Flag("保持置顶",Topmost);
        string old=null;bool readable=true;
        try{old=Startup();}catch{readable=false;}
        var login=Flag("登录 Windows 时启动",old!=null);login.IsEnabled=readable;
        var note=new TextBlock{Text="环境感知和作息随自主活动生效。",FontSize=12,Margin=new Thickness(0,10,0,14),TextWrapping=TextWrapping.Wrap};
        content.Children.Add(note);
        var save=new Button{Content="保存设置",Height=40,Background=new SolidColorBrush(Color.FromRgb(116,57,67)),Foreground=Brushes.White,BorderThickness=new Thickness(0),IsDefault=true};
        content.Children.Add(save);
        save.Click+=(_,_)=>{
            try{
                if(!testing&&readable&&(login.IsChecked==true?old==null:old!=null))Login(login.IsChecked==true);
                mode=personality.SelectedIndex;rhythm=time.IsChecked==true;aware=sense.IsChecked==true;
                snap=attach.IsChecked==true;Topmost=pin.IsChecked==true;
                ScaleTo(zoom.SelectedIndex+1);ResetSenses();wait=Delay();
                if(auto!=active.IsChecked){auto=active.IsChecked==true;CancelPlan();if(!paused&&!hidden)Play(bar?"ledge_idle":"idle");}
                if(!testing&&!Save()){note.Text="设置已应用，但无法写入本地配置。";return;}
                win.Close();
            }catch(Exception ex){note.Text="保存失败  "+ex.Message;}
        };
        win.Closed+=(_,_)=>panel=null;
        if(testing){win.Opacity=0;win.ShowActivated=false;}
        win.Show();
        if(testing){win.UpdateLayout();save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    }
}


