using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed class DailyWindow:Window {
    readonly DailyTasks tasks;
    readonly Action<string> play;
    readonly Grid root;
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly TextBox name,target;
    readonly ItemsControl rows;
    readonly string prompt="每天自动保留任务，点击打卡增加一次";
    bool mine;
    DateTime rewardUntil;
    string reward="";
    readonly bool testing;
    T Find<T>(string key) where T:FrameworkElement{return (T)root.FindName(key);}
    public bool Editing {get{return name.IsKeyboardFocusWithin||target.IsKeyboardFocusWithin;}}
    static readonly BitmapSource pair=Portrait.Sprite(Portrait.Load("relay-pair.png"),97,39,729,772);
    static readonly BitmapSource cookie=Portrait.Sprite(Portrait.Load("catch.png"),40,550,432,432);
    static BitmapSource TaskIcon(string id,int i){
        switch(id){
            case "pet":return PlushFaces.Art[0];
            case "cookie":return cookie;
            case "five":return PlushFaces.Art[4];
            case "relay":return pair;
            case "game":return PlushFaces.Art[2];
            default:return PlushFaces.Art[i%8];
        }
    }
    public DailyWindow(DailyTasks model,Action<string> action,Rect work,Rect pet,bool test){
        Title="噜噜和噜妹 · 每日任务";tasks=model;play=action;testing=test;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Daily.xaml"))
            root=(Grid)XamlReader.Load(stream);
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=null;ShowInTaskbar=false;Topmost=true;ShowActivated=!test;
        WindowStartupLocation=WindowStartupLocation.Manual;
        double scale=Math.Min(1,Math.Min(work.Width/(root.Width+12),work.Height/(root.Height+12)));
        Width=root.Width*scale;Height=root.Height*scale;
        Content=new Viewbox{Child=root};
        double side=pet.Left-Width>=work.Left?pet.Left-Width:pet.Right;
        Left=test?-10000:Math.Max(work.Left,Math.Min(work.Right-Width,side));
        Top=test?-10000:Math.Max(work.Top,Math.Min(work.Bottom-Height,pet.Bottom-Height));
        name=Find<TextBox>("TaskName");target=Find<TextBox>("Target");rows=Find<ItemsControl>("Rows");
        Find<Image>("Duo").Source=pair;
        Find<Image>("Mascot").Source=PlushFaces.Art[8];
        Find<Grid>("Head").MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
            if(e.LeftButton==MouseButtonState.Pressed)DragMove();
        };
        Find<Button>("CloseBtn").Click+=delegate{Close();};
        Find<Button>("PlayTab").Click+=delegate{Tab(false);};
        Find<Button>("MyTab").Click+=delegate{Tab(true);};
        Find<Button>("AddBtn").Click+=delegate{Add();};
        rows.AddHandler(Button.ClickEvent,new RoutedEventHandler(ClickRow));
        name.TextChanged+=delegate{Find<TextBlock>("Placeholder").Visibility=name.Text.Length==0?Visibility.Visible:Visibility.Collapsed;};
        KeyDown+=delegate(object o,KeyEventArgs e){
            if(e.Key==Key.Escape){Close();e.Handled=true;}
            else if(e.Key==Key.Enter&&Editing){Add();e.Handled=true;}
        };
        timer.Interval=TimeSpan.FromSeconds(1);
        timer.Tick+=delegate{
            tasks.Refresh();
            if(reward!=""&&DateTime.Now>=rewardUntil){reward="";ShowReward();}
        };
        IsVisibleChanged+=delegate{
            if(IsVisible){tasks.Refresh();Refresh("");timer.Start();}
            else timer.Stop();
        };
        Closed+=delegate{timer.Stop();tasks.Changed-=Refresh;};
        tasks.Changed+=Refresh;
        Tab(false);
    }
    void Tab(bool personal){
        mine=personal;
        Find<StackPanel>("Editor").Visibility=mine?Visibility.Visible:Visibility.Collapsed;
        Find<TextBlock>("Hint").Text=prompt;
        Find<ScrollViewer>("Scroll").ScrollToTop();
        Refresh("");
    }
    void Add(){
        int n;
        var hint=Find<TextBlock>("Hint");
        if(!int.TryParse(target.Text,out n)||n<1||n>99){hint.Text="每天的次数请填 1 到 99";target.Focus();return;}
        if(!tasks.Add(name.Text,n)){
            hint.Text=name.Text.Trim()==""?"先给任务起个名字吧":"已有这个任务了";name.Focus();return;
        }
        name.Clear();target.Text="1";hint.Text=prompt;
        Find<ScrollViewer>("Scroll").ScrollToEnd();
    }
    void ClickRow(object sender,RoutedEventArgs e){
        var b=e.OriginalSource as Button;
        if(b==null)return;
        var row=b.DataContext as Row;
        if(row==null)return;
        var g=row.Goal;
        string command=(string)b.Tag;
        if(command=="remove"){
            if(MessageBox.Show(this,"以后每天都移除「"+g.Name+"」吗？","移除打卡任务",
                MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
                tasks.Remove(g);
        }else if(g.Id=="")tasks.Mark(g,command=="undo"?-1:1);
        else if(!g.Done)play(g.Id);
    }
    sealed class Row {
        public DailyTasks.Goal Goal;
        public BitmapSource Icon {get;set;}
        public string Label {get{return Goal.Name;}}
        public string Count {get{return Goal.Count+" / "+Goal.Target;}}
        public string Verb {get{return Goal.Done?"✓ 已完成":Goal.Verb;}}
        public bool Active {get{return !Goal.Done;}}
        public bool Undo {get{return Goal.Count>0;}}
        public Visibility Custom {get{return Goal.Id==""?Visibility.Visible:Visibility.Collapsed;}}
        public GridLength Fill {get{return new GridLength(Goal.Count,GridUnitType.Star);}}
        public GridLength Rest {get{return new GridLength(Goal.Target-Goal.Count,GridUnitType.Star);}}
        public Brush Color {get{return Art.B(Goal.Done?"#50B99F":"#FFA640");}}
        public Brush Tint {get{return Art.B(Goal.Done?"#DAF5EA":"#FFEACB");}}
        public Brush Ink {get{return Art.B(Goal.Done?"#20735F":"#A04B16");}}
    }
    void ShowReward(){
        Find<TextBlock>("Reward").Text=reward!=""?reward:tasks.Done==tasks.Total?"全部完成啦！":"每项 +10";
    }
    void Refresh(string text){
        var daily=Find<Button>("PlayTab");var custom=Find<Button>("MyTab");
        daily.Content="宠物互动   "+tasks.Pets.FindAll(g=>g.Done).Count+"/"+tasks.Pets.Count;
        custom.Content="我的打卡"+(tasks.Mine.Count==0?"":"   "+tasks.Mine.FindAll(g=>g.Done).Count+"/"+tasks.Mine.Count);
        foreach(var b in new[]{daily,custom}){
            bool active=mine==(b==custom);
            b.Background=active?Brushes.White:Brushes.Transparent;
            b.Foreground=Art.B(active?"#A4450B":"#8D6641");
        }
        Find<TextBlock>("Date").Text=tasks.Day.ToString("M 月 d 日   ddd",CultureInfo.GetCultureInfo("zh-CN"));
        Find<TextBlock>("Summary").Text=Math.Floor(tasks.Progress*100+.0001)+"%";
        Find<TextBlock>("Completed").Text="已完成 "+tasks.Done+" / "+tasks.Total+" 项";
        Find<TextBlock>("Headline").Text=tasks.Done==tasks.Total?"今日全完成！":"今日进度";
        var bar=Find<Border>("Progress");
        double end=318*tasks.Progress,start=bar.Width;
        bar.BeginAnimation(WidthProperty,null);bar.Width=end;
        if(!testing&&IsVisible&&end>start)bar.BeginAnimation(WidthProperty,
            new DoubleAnimation(start,end,TimeSpan.FromMilliseconds(340)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
        Find<TextBlock>("Level").Text="Lv. "+tasks.Level;
        Find<TextBlock>("Bond").Text="亲密度   "+tasks.Bond%100+" / 100";
        if(text!=""||tasks.Done!=tasks.Total){reward=text;rewardUntil=DateTime.Now.AddSeconds(3);}
        ShowReward();
        Find<TextBlock>("Footer").Text=tasks.SaveError?"进度暂未保存，请检查本机存储权限":"每天 0 点刷新  ·  噜噜和噜妹共享亲密度";
        Find<StackPanel>("Empty").Visibility=mine&&tasks.Mine.Count==0?Visibility.Visible:Visibility.Collapsed;
        var list=new List<Row>();
        foreach(var g in mine?tasks.Mine:tasks.Pets)list.Add(new Row{Goal=g,Icon=TaskIcon(g.Id,list.Count)});
        rows.ItemsSource=list;
    }
    public void CheckWindow(){
        tasks.Record("pet");tasks.Record("cookie");tasks.Record("game",3);
        ClickFirst("go");
        Find<Button>("MyTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        name.Text="喝水";target.Text="8";
        Find<Button>("AddBtn").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        tasks.Add("背英语单词",20);tasks.Add("散步 20 分钟",1);
        tasks.Mark(tasks.Mine[0],5);tasks.Mark(tasks.Mine[1],8);tasks.Mark(tasks.Mine[2],1);
        if(rows.Items.Count!=3||tasks.Mine[0].Target!=8)throw new Exception("Daily UI");
        ClickFirst("go");
        if(tasks.Mine[0].Count!=6)throw new Exception("Mark button");
        ClickFirst("undo");
        if(tasks.Mine[0].Count!=5)throw new Exception("Undo button");
        // Capture both tabs from the same account, counts and date.
        reward="";ShowReward();
        var preview=new RenderTargetBitmap(808,619,96,96,PixelFormats.Pbgra32);
        Tab(false);Capture("daily",preview,8);
        Tab(true);Capture("habits",preview,408);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(preview));
        using(var f=File.Create("test/tasks-preview.png"))encoder.Save(f);
        Close();
    }
    void ClickFirst(string tag){
        root.UpdateLayout();
        var button=FindAction(rows.ItemContainerGenerator.ContainerFromIndex(0),tag);
        if(button==null)throw new Exception("Missing button "+tag);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static Button FindAction(DependencyObject parent,string tag){
        var b=parent as Button;
        if(b!=null&&(string)b.Tag==tag)return b;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
            var child=FindAction(VisualTreeHelper.GetChild(parent,i),tag);
            if(child!=null)return child;
        }
        return null;
    }
    void Capture(string file,RenderTargetBitmap preview,int left){
        root.UpdateLayout();
        var panel=new DrawingVisual();
        using(var dc=panel.RenderOpen())dc.DrawRectangle(new VisualBrush(root){ViewboxUnits=BrushMappingMode.Absolute,
            Viewbox=new Rect(0,0,392,603)},null,new Rect(left,8,392,603));
        preview.Render(panel);
        var bitmap=new RenderTargetBitmap(784,1206,192,192,PixelFormats.Pbgra32);
        bitmap.Render(root);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
        using(var f=File.Create("test/"+file+".png"))enc.Save(f);
    }
}
