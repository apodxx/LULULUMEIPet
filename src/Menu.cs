using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

// The window and the tray both rebuild this menu from the current pet and settings.
partial class DeskWindow {
    ContextMenu openedMenu;
    ResourceDictionary menuSkin;
    bool Browsing {get{return openedMenu!=null&&openedMenu.IsOpen;}}
    void MenuOpen(){
        if(gameWindow!=null){gameWindow.Activate();return;}
        if(Browsing)return;
        daily.Refresh();
        var menu=BuildMenu();
        menu.Closed+=delegate{if(openedMenu==menu)openedMenu=null;};
        openedMenu=menu;
        menu.IsOpen=true;
    }
    FrameworkElement Symbol(string path,string color){
        return new System.Windows.Shapes.Path{
            Data=Geometry.Parse(path),Stroke=Art.B(color),StrokeThickness=1.75,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            StrokeLineJoin=PenLineJoin.Round,Width=18,Height=18,Stretch=Stretch.Uniform,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center
        };
    }
    MenuItem Item(ItemsControl parent,string id,string title,Action click=null,string hint=""){
        var item=new MenuItem{Tag=id,Header=title,InputGestureText=hint};
        if(!SystemParameters.HighContrast)item.Style=(Style)menuSkin["Command"];
        if(parent is ContextMenu){
            item.MinWidth=221;
            item.MaxHeight=parent.MaxHeight;
        }
        if(click!=null)item.Click+=delegate{click();};
        parent.Items.Add(item);
        return item;
    }
    void Divide(ItemsControl parent){
        var line=new Separator();
        if(!SystemParameters.HighContrast)line.Style=(Style)menuSkin["Divider"];
        parent.Items.Add(line);
    }
    MenuItem Root(ContextMenu menu,string id,string title,string path,string color,Action click=null,string hint=""){
        var item=Item(menu,id,title,click,hint);
        if(!SystemParameters.HighContrast)item.Icon=Symbol(path,color);
        return item;
    }
    void MoveItem(MenuItem group,string id,string label){
        Item(group,id,label,delegate{
            if(change>=0||dragMode!=0||gameWindow!=null)return;
            if(!IsVisible)Show();
            scene.ClearKeys();Play(id);
        });
    }
    void Toggle(MenuItem group,string key,string label,bool on,Action click){
        var item=Item(group,key,label,click,on?"已开启":"已关闭");
        item.IsCheckable=true;item.IsChecked=on;
    }
    ContextMenu BuildMenu(){
        if(menuSkin==null){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Menu.xaml"))
                menuSkin=(ResourceDictionary)XamlReader.Load(stream);
        }
        var menu=new ContextMenu{Placement=PlacementMode.MousePoint,FontSize=14,
            MaxHeight=Math.Max(130,SystemParameters.WorkArea.Height-36)};
        if(!SystemParameters.HighContrast)menu.Style=(Style)menuSkin["Root"];
        bool girl=scene.who==1;
        Root(menu,"daily","每日任务","M4,2H16V18H2V2H4 M5,0V4 M13,0V4 M2,6H16 M5,12L8,15 13,9",
             "#B86023",OpenTasks,daily.Done+" / "+daily.Total+"   Lv."+daily.Level);
        var relay=Root(menu,"relay",change>=0?"正在换班…":girl?"叫噜噜来换班":"叫噜妹来换班",
            "M1,5H17L13,1 M17,13H1L5,17","#BF6126",Exchange);
        relay.IsEnabled=change<0;
        if(scene.duo!=null||scene.action=="sleep"||scene.action=="bubbles"){
            string end=scene.duo!=null?"结束双人互动":scene.action=="sleep"?"起床啦":"结束戳泡泡";
            Root(menu,"stop",end,"M8,2A8,8 0 1 0 8.1,2 M5,10H11","#B86023",()=>Play(""));
        }
        Divide(menu);
        var touch=Root(menu,"touch","亲密互动","M9,16 Q-4,7 2,2 Q6,-1 9,4 Q12,-1 16,2 Q22,7 9,16Z","#D65A6B",null,"摸头 · 击掌");
        MoveItem(touch,"pet","摸摸头");MoveItem(touch,"shy","害羞捧脸");
        MoveItem(touch,"love","送你一颗心");MoveItem(touch,"wave","招招手");
        Divide(touch);
        MoveItem(touch,"fiveL","左边击掌");MoveItem(touch,"fiveR","右边击掌");
        MoveItem(touch,"bubbles","戳泡泡");

        var routine=Root(menu,"routine","日常动作","M1,5H14V11Q14,16 8,16H7Q1,16 1,11Z M14,6Q21,6 16,11H14 M5,1V2 M10,0V2",
                         "#B96A1F",null,"吃喝 · 休息");
        MoveItem(routine,"cookie","喂小饼干");
        MoveItem(routine,"sip",girl?"喝草莓奶茶":"喝橘子汽水");
        Divide(routine);
        MoveItem(routine,"dance","戴耳机跳舞");MoveItem(routine,"stretch","伸个懒腰");
        if(scene.action!="sleep")MoveItem(routine,"sleep","打个盹");
        Divide(routine);
        if(girl)MoveItem(routine,"makeup","照镜子补妆");
        else{MoveItem(routine,"whistle","吹口哨");MoveItem(routine,"mischief","偷偷抠鼻子");}

        var pair=Root(menu,"pair","双人互动","M6,2A3,3 0 1 0 6.1,2 M13,2A3,3 0 0 1 13,8 M1,16V14Q1,10 6,10Q11,10 11,14V16Z M14,10Q18,10 18,14V16H14",
                      "#BB6079",null,"抱抱 · 追剧");
        foreach(string id in new[]{"hug","kiss","butterfly","tv","sofa"}){
            if(id=="tv")Divide(pair);
            MoveItem(pair,id,Duo.Labels[Array.IndexOf(Duo.Actions,id)]);
        }
        var games=Root(menu,"games","小游戏","M5,3H15Q18,3 19,11Q20,19 14,13L13,12H7L6,13Q0,19 1,11Q2,3 5,3Z M4,8H8 M6,6V10 M13,9H13.2 M16,7H16.2",
                       "#347C71",null,"打地鼠 · 合成");
        Item(games,"mole","打地鼠",()=>OpenGame(new MoleGame(random)));
        Item(games,"catch","接住小饼干",()=>OpenGame(new CatchGame(random)));
        Item(games,"hide","捉迷藏",()=>OpenGame(new HideGame(random)));
        Item(games,"merge","合成大噜噜",()=>OpenGame(new MergeGame(random)));
        touch.IsEnabled=routine.IsEnabled=pair.IsEnabled=games.IsEnabled=change<0;

        Divide(menu);
        var follow=Root(menu,"follow","跟随与隐私","M9,1L17,4V9Q17,15 9,19Q1,15 1,9V4Z M5,9L8,12 13,7",
                        "#52739A",null,"按键 · 音乐");
        Toggle(follow,"mouse","键鼠跟随",!paused,()=>{paused=!paused;Play("");SyncKeys();SavePrefs();});
        Toggle(follow,"keys","按键显示",showKeys,()=>{showKeys=!showKeys;SyncKeys();SavePrefs();});
        Toggle(follow,"audio","音乐跟随",followMusic,()=>{
            followMusic=!followMusic;
            if(!followMusic&&scene.action=="listen")Play("");
            SavePrefs();
        });
        Divide(follow);
        var through=Item(follow,"through","鼠标穿透",()=>SetPass(!pass),pass?"已开 · 点托盘恢复":"已关闭");
        through.IsCheckable=true;through.IsChecked=pass;
        through.ToolTip="开启后，单击托盘头像恢复鼠标操作";
        var display=Root(menu,"display","显示与位置","M1,1H19V14H1Z M10,14V18 M5,18H15",
                         "#52739A",null,(600*scale).ToString("0")+" 像素");
        double[] scales={.36,.5,.66,.85,1};
        string[] sizes={"迷你","标准","中号","大号","特大"};
        for(int i=0;i<scales.Length;i++){
            double size=scales[i];string px=(600*size).ToString("0");
            bool selected=Math.Abs(scale-size)<.001;
            var option=Item(display,"size"+px,sizes[i],()=>SetSize(size),(selected?"当前 · ":"")+px+" 像素");
            option.IsChecked=selected;
        }
        Divide(display);
        Toggle(display,"opacity","半透明显示",Opacity<1,()=>{Opacity=Opacity<1?1:.72;SavePrefs();});
        Item(display,"home","回到右下角",()=>{Show();SetPass(false);Home();SavePrefs();});
        Divide(menu);
        Root(menu,"visibility",IsVisible?"暂时隐藏":"显示桌宠","M0,9Q9,-4 18,9Q9,22 0,9Z M9,6A3,3 0 1 0 9.1,6",
             "#93694C",()=>{if(IsVisible)Hide();else Show();});
        Root(menu,"quit","退出桌宠","M9,0V8 M4,3A8,8 0 1 0 14,3","#93694C",()=>Close());
        return menu;
    }
    static MenuItem FindEntry(ItemsControl parent,string id){
        foreach(object obj in parent.Items){
            var item=obj as MenuItem;
            if(item!=null&&(string)item.Tag==id)return item;
        }
        throw new InvalidOperationException("Missing menu command "+id);
    }
    static void ExpectItems(ItemsControl group,string expected){
        var keys=new System.Collections.Generic.List<string>();
        foreach(object obj in group.Items){
            var item=obj as MenuItem;
            if(item!=null)keys.Add((string)item.Tag);
        }
        if(string.Join(" ",keys)!=expected)throw new InvalidOperationException("Menu grouping: "+expected);
    }
    void CheckMenu(){
        for(int i=0;i<2;i++){
            scene.who=i;
            var root=BuildMenu();
            ExpectItems(root,"daily relay touch routine pair games follow display visibility quit");
            ExpectItems(FindEntry(root,"touch"),"pet shy love wave fiveL fiveR bubbles");
            ExpectItems(FindEntry(root,"routine"),"cookie sip dance stretch sleep "+(i==0?"whistle mischief":"makeup"));
            ExpectItems(FindEntry(root,"pair"),"hug kiss butterfly tv sofa");
            ExpectItems(FindEntry(root,"games"),"mole catch hide merge");
            ExpectItems(FindEntry(root,"follow"),"mouse keys audio through");
            ExpectItems(FindEntry(root,"display"),"size216 size300 size396 size510 size600 opacity home");
            if(!FindEntry(FindEntry(root,"display"),"size300").IsChecked)throw new Exception("Size mark");
            var group=FindEntry(root,"routine");
            var act=FindEntry(group,i==0?"whistle":"makeup");
            act.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,act));
            if(scene.action!=(string)act.Tag)throw new Exception("Menu action");
        }
        scene.who=0;
        Play("sleep");
        var wake=FindEntry(BuildMenu(),"stop");
        wake.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,wake));
        if(scene.action!="")throw new Exception("Wake command");
        change=0;
        var locked=BuildMenu();
        foreach(string id in new[]{"touch","routine","pair","games","relay"})
            if(FindEntry(locked,id).IsEnabled)throw new Exception("Relay menu");
        change=-1;
        Play("sip");
    }
}
