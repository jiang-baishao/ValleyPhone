using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace ValleyPhone;

internal sealed partial class PhoneMenu
{
    private static Farmer Me => Game1.player;
    private static string SeasonName() => Season(Game1.currentSeason);
    private static string Season(string name) => name switch {
        "spring"=>"春","summer"=>"夏","fall"=>"秋","winter"=>"冬",_=>"未知"};
    private static string Weather()
    {
        GameLocation farm=Game1.getFarm();
        if(farm.IsGreenRainingHere())return "绿雨";
        if(farm.IsLightningHere())return "雷雨";
        if(farm.IsRainingHere())return "雨天";
        if(farm.IsSnowingHere())return "下雪";
        if(farm.IsDebrisWeatherHere())return "有风";
        return Game1.timeOfDay>=1900?"晴夜":"晴天";
    }
    private static string Gold(long n) => $"{n:N0}g";
    private void Open(int index)
    {
        if(index==2){OpenNative(new PhoneGameMenu(GameMenu.mapTab));return;}
        if(index==10){OpenNative(new PhoneCalendar());return;}
        Action fill=index switch {
            0=>Contacts,1=>Feed,3=>Stores,4=>mod.BankActive ? Account : ShippingAccount,5=>Storage,6=>FarmReport,
            7=>Fishing,8=>Prices,9=>Social,11=>Preferences,_=>null};
        if(fill!=null) Push(AppName(index),index,fill);
    }
    private static IEnumerable<NPC> People() =>
        Utility.getAllVillagers().Where(n=>n.CanSocialize && !string.IsNullOrEmpty(n.Name))
            .OrderByDescending(n=>n.isBirthday()).ThenByDescending(n=>Me.getFriendshipLevelForNPC(n.Name))
            .ThenBy(n=>n.displayName);
    private void Contacts()
    {
        foreach(var n in People())
            Add(n.displayName, n.isBirthday()?"今天是我的生日！":Place(n.currentLocation),
                ()=>Chat(n),0,n.isBirthday());
    }
    private void Feed()
    {
        Add($"{SeasonName()}季 {Game1.dayOfMonth} 日 · {Weather()}","查看当天日历",()=>Open(10),10);
        foreach(var person in People().Where(n=>n.isBirthday()))
            Add($"{person.displayName} 今天过生日","点这里发个问候",()=>Chat(person),9,true);
        if(Utility.isFestivalDay()) Add("今天有节日","点此查看日历",()=>Open(10),10);
        var friends=People().OrderBy(n=>n.Name,StringComparer.Ordinal).ToArray();
        int today=Game1.Date.TotalDays;
        for(int j=0;j<Math.Min(4,friends.Length);j++)
        {
            NPC n=friends[(today*4+j)%friends.Length];
            string text=PostText(n,today+j);
            bool liked=mod.Likes.Value.Contains(n.Name);
            Add(n.displayName+(liked?"  · 已赞":""),text,()=>Push(n.displayName,1,()=>Post(n,text)),liked?9:1,liked);
        }
        Add("占卜频道" ,Me.DailyLuck switch {>=.07=>"精灵们今天非常开心。",>=.02=>"今天的运气不错。",<=-.07=>"精灵们今天很不高兴。",<=-.02=>"今天的运气有点差。",_=>"今天的运气很平常。"},null,1);
        Add("农场快报",$"今天已装箱 {Shipped().Sum(x=>(long)x.Stack)} 件",()=>Open(6),6);
        foreach(var group in People().Where(n=>n.currentLocation!=null)
            .GroupBy(n=>n.currentLocation).OrderByDescending(g=>g.Count()).Take(8))
        {
            var location=group.Key;
            Add(Place(location),$"{group.First().displayName}等 {group.Count()} 人在这里",
                ()=>Push(Place(location),9,()=>{foreach(var n in group)
                    Add(n.displayName,"打开聊天",()=>Chat(n),0);}),2);
        }
    }
    private static string PostText(NPC n,int seed)
    {
        if(n.isBirthday())return "今天又长大一岁啦！";
        return n.Name switch {
            "Willy"=>seed%2==0?"旧鱼竿上也有好故事。":"今天码头的风正好。",
            "Abigail"=>"带了笛子，想找个安静的角落。",
            "Sebastian"=>"想骑摩托去吹吹风。",
            "Leah"=>"刚削完木头，满屋都是香味。",
            "Penny"=>"今天读到一个很棒的故事。",
            "Robin"=>"图纸画好了，就差木头啦。",
            "Haley"=>"相机里又多了几张照片。",
            "Emily"=>"剩下的布料刚好够缝个小包。",
            "Gus"=>"厨房里飘满了黄油的香气。",
            "Sam"=>"练了好久，终于弹顺了！",
            "Elliott"=>"写了三页，又删掉了两页。",
            "Linus"=>"一只松鼠跟我分享了早饭。",
            "Maru"=>"新做的小发明终于能转了！",
            "George"=>"今天的电视节目还不错。",
            "Shane"=>"小鸡们又跟着我跑了一圈。",
            "Marnie"=>"刚出生的小家伙真可爱。",
            "Harvey"=>"忙里偷闲，喝杯咖啡。",
            _=>(seed%8) switch {
                0=>"今天在"+Place(n.currentLocation)+"。",
                1=>"路边发现了一块心形的小石头。",
                2=>"谁有好吃的汤谱？想试试。",
                3=>"想找个好地方看星星。",
                4=>"有点想念刚出炉的面包。",
                5=>"猜猜我今天遇见了谁？",
                6=>"路过小镇时，记得打个招呼。",
                _=>SeasonName()+"季的山谷真美。"}
        };
    }
    private void Post(NPC n,string text)
    {
        bool liked=mod.Likes.Value.Contains(n.Name);
        Add(n.displayName,text,null,1);
        Add(liked?"已点赞":"点个赞",liked?"再点一次取消":"送上一颗爱心",()=>{
            if(!mod.Likes.Value.Add(n.Name))mod.Likes.Value.Remove(n.Name);
            Refresh();
        },9,liked);
        string response=mod.Replies.Value.TryGetValue(n.Name,out string message)?message:"选择一句话";
        Add("我的回复",response,()=>Push("回复动态",0,()=>{
            foreach(string line in new[]{"真好呀！","有空一起出门吧。","改天讲给我听！","祝你今天开心！"})
                Add(line,"点按回复",()=>{mod.Replies.Value[n.Name]=line;Back();},0);
            if(mod.Replies.Value.ContainsKey(n.Name))
                Add("撤回回复","清除这条留言",()=>{mod.Replies.Value.Remove(n.Name);Back();},11);
        }),0);
        Add("去聊天","和"+n.displayName+"聊一聊",()=>Chat(n),0);
    }
    private void Social()
    {
        Add("村民档案","打开原版社交界面",()=>OpenNative(new PhoneGameMenu(GameMenu.socialTab)),9);
        foreach(var n in People()){
            Me.friendshipData.TryGetValue(n.Name,out var f);
            Add($"{n.displayName}   {Me.getFriendshipHeartLevelForNPC(n.Name)} 心",
                (f?.TalkedToToday==true?"今日已聊":"今日未聊")+$"   本周送礼 {f?.GiftsThisWeek??0}",
                ()=>Chat(n),9,n.isBirthday());
        }
    }
    private void Stores()
    {
        void Shop(string id,string who){
            if(!Utility.TryOpenShopMenu(id,who,true)){
                Game1.showGlobalMessage("这家店暂时无法接单");
            }
            else if(Game1.activeClickableMenu is ShopMenu shop)shop.exitFunction+=ResumePhone;
        }
        Add("皮埃尔的杂货店","种子与农用物资",()=>Shop("SeedShop","Pierre"),6);
        Add("威利的鱼店","鱼竿、鱼饵与渔具",()=>Shop("FishShop","Willy"),7);
        Add("星之果实餐吧","格斯的餐点和食谱",()=>Shop("Saloon","Gus"),8);
        Add("随身钱包",Gold(Me.Money),()=>Open(4),4);
        Add("下单须知","按原店价结算，直接放入背包");
    }
    private static IEnumerable<Item> Shipped() => Game1.getFarm().getShippingBin(Me).Where(i=>i!=null);
    private static long Value(Item item) => (long)Math.Max(0,item.sellToStorePrice(Me.UniqueMultiplayerID))*item.Stack;
    private void ShippingAccount()
    {
        var items=Shipped().ToList();
        long pending=items.Sum(Value);
        Add("可用余额",Gold(Me.Money),null,4,true);
        Add("今日出货估值",Gold(pending),()=>Push("出货明细",4,()=>{
            foreach(var i in items) Add(i.DisplayName+" × "+i.Stack,Gold(Value(i)));
        }),5);
        Add("预计结算后余额",Gold(Me.Money+pending),null,8);
        Add("累计收入",Gold(Me.totalMoneyEarned),null,4);
        Add("背包可出货物品","查看估价或出售物品",()=>Open(8),8);
    }
    private void Storage()
    {
        var places=new List<GameLocation>{Game1.getFarm(),Utility.getHomeOfFarmer(Me),Game1.currentLocation};
        places.AddRange(Game1.getFarm().GetInstancedBuildingInteriors());
        foreach(var l in places.Where(l=>l!=null).Distinct())
        foreach(var pair in l.objects.Pairs){
            if(pair.Value is not Chest chest || !chest.playerChest.Value) continue;
            string label=$"{Place(l)} ({(int)pair.Key.X}, {(int)pair.Key.Y})";
            var items=chest.GetItemsForPlayer(Me.UniqueMultiplayerID).Where(i=>i!=null).ToList();
            Add(label,$"{items.Count} 格物品   共 {items.Sum(x=>(long)x.Stack)} 件",()=>Push(label,5,()=>{
                foreach(var i in items)Add(i.DisplayName,$"数量 {i.Stack}    品质 {i.Quality}",null,5);
            }),5);
        }
        if(rows.Count==0)Add("还没找到储物箱","查看农场、家中和当前地图");
    }
    private void FarmReport()
    {
        var farm=Game1.getFarm();
        var plots=farm.terrainFeatures.Pairs.Select(x=>x.Value).OfType<HoeDirt>().Where(d=>d.crop!=null&&!d.crop.dead.Value).ToList();
        Add(Me.farmName.Value+"农场",$"动物 {farm.getAllFarmAnimals().Count} 只   露天作物 {plots.Count} 株",null,6);
        Add("可以收获",$"{plots.Count(x=>x.readyForHarvest())} 株",null,8,true);
        Add("还需浇水",$"{plots.Count(x=>!x.readyForHarvest()&&!x.isWatered()&&x.needsWatering())} 株",null,6);
        Add("出货箱",Gold(Shipped().Sum(Value)),()=>Open(4),4);
        Add("储物箱","查看箱子位置和物品",()=>Open(5),5);
    }
    private static int Cycle(int value, params int[] list) => list[(Array.IndexOf(list,value)+1)%list.Length];
    private void Fishing()
    {
        var api=mod.Fishing;
        if(api==null){Add("需要连续完美钓鱼","请安装或更新到 1.2.0 版");return;}
        if(!api.IsEnabled()){Add("自动钓鱼已关闭","返回标题页，在模组设置里开启",null,7);return;}
        bool running=api.IsRunning();
        int reserve=api.GetReserve(),time=api.GetLastCast(),power=api.GetPower();
        void Change(int r,int t,int p){api.Configure(r,t,p);Refresh();}
        Add(running?"停止连续钓鱼":"开始连续钓鱼",running?"已开启，点此交还控制":"拿好鱼竿面向水面，或按 F6",()=>{
            if(api.IsRunning()!=running){Refresh();return;}
            Close();api.Toggle();
        },7,true);
        Add($"抛竿力量   {power}%","点按切换远近",()=>Change(reserve,time,Cycle(power,100,75,50,25)),7);
        Add($"预留体力   {reserve}","剩余体力达到此值时停竿",()=>Change(Cycle(reserve,10,20,30,40,60),time,power),9);
        Add($"停止抛竿   {time/100%24:00}:00","点按切换晚上或凌晨时段",()=>Change(reserve,Cycle(time,2000,2200,2300,2400,2500),power),10);
        Add($"钓鱼等级 {Me.FishingLevel}   空位 {Me.freeSpotsInInventory()}",$"当前体力 {(int)Me.Stamina} / {Me.MaxStamina}",null,5);
    }
    private void Preferences()
    {
        var p=mod.Prefs;
        Add("手机按键   "+p.OpenKey,"Tab 会占用工具栏切换键",()=>{
            p.OpenKey=p.OpenKey switch {SButton.F5=>SButton.F8,SButton.F8=>SButton.P,SButton.P=>SButton.Tab,_=>SButton.F5};
            mod.Save();Refresh();
        },11);
        Add("外壳   "+new[]{"蜂蜜木","松林绿","桃花粉"}[p.Frame],"点按更换外壳",()=>{
            p.Frame=(p.Frame+1)%3;mod.Save(true);Refresh();
        },1);
        Add("按键声音   "+(p.Sounds?"开":"关"),"切换手机音效",()=>{
            p.Sounds=!p.Sounds;mod.Save();Refresh();
        },11,p.Sounds);
        Add("连续钓鱼","设置力度、体力和时间",()=>Open(7),7);
        Add("返回主页","右键返回，按 Esc 逐层退出",Home,6);
    }
}
