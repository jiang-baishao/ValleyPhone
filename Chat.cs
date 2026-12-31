using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;

namespace ValleyPhone;

internal sealed partial class PhoneMenu
{
    private void Chat(NPC n)
    {
        string reply=null;
        void Answer(string text){reply=text;Refresh();}
        Push(n.displayName,0,()=>{
            Add(n.displayName,reply??"想聊点什么？",null,0,true);
            Add("你在哪儿？","询问现在的位置",()=>Answer(LocationReply(n)));
            string birthday=Season(n.Birthday_Season);
            Add("生日是哪天？","打听生日",()=>Answer(n.isBirthday()?"就是今天呀！":
                birthday=="未知"?"让我先保密吧。":$"{birthday}季 {n.Birthday_Day} 日，别忘啦！"));
            Add("喜欢什么礼物？","打听送礼喜好",()=>Answer(GiftAnswer(n)));
        });
    }

    private static string GiftAnswer(NPC n)
    {
        var gifts=new List<(string name,bool loved)>();
        var seen=new HashSet<string>();
        void Read(string values){
            // Gift data can contain categories and context tags as well as object IDs.
            foreach(string token in values.Split(' ',StringSplitOptions.RemoveEmptyEntries)){
                var id=token.StartsWith("(O)",StringComparison.Ordinal)?token.Substring(3):token;
                if(!Game1.objectData.ContainsKey(id) || !seen.Add(id))continue;
                var item=ItemRegistry.Create("(O)"+id);
                if(!item.canBeGivenAsGift())continue;
                int taste=n.getGiftTasteForThisItem(item);
                if(taste is 0 or 2)gifts.Add((item.DisplayName,taste==0));
            }
        }
        if(Game1.NPCGiftTastes.TryGetValue(n.Name,out string data)){
            var fields=data.Split('/');
            if(fields.Length>1)Read(fields[1]);
            if(fields.Length>3)Read(fields[3]);
        }
        if(!gifts.Any(g=>g.loved) && Game1.NPCGiftTastes.TryGetValue("Universal_Love",out var common))Read(common);
        if(gifts.Count==0)Read("72 60 66 128 194 220 221 348 446 797 StardropTea");
        if(gifts.Count==0)return "我还没想好呢。";
        bool loved=gifts.Any(g=>g.loved);
        string list="";
        foreach(var gift in gifts.Distinct().Where(g=>g.loved==loved)){
            if(list.Length==0)list=gift.name;
            else if(list.Length+1+gift.name.Length<=8)list+="、"+gift.name;
        }
        return (loved?"我最爱":"我喜欢")+list+"！";
    }

    private static string LocationReply(NPC npc)
    {
        var here=npc.currentLocation;
        if(here==null)return "现在说不准，稍后再问吧。";
        return (here.Name,npc.Name) switch {
            ("SebastianRoom","Sebastian")=>"我在木匠商店的地下室。",
            ("HarveyRoom","Harvey")=>"我在诊所楼上的房间。",
            ("ElliottHouse","Elliott")=>"我在海边的小屋里。",
            ("LeahHouse","Leah")=>"我在森林里的小屋。",
            ("Tent","Linus")=>"我在山上的帐篷里。",
            ("SamHouse","Sam")=>"我在镇子西南边的家里。",
            ("JoshHouse","Alex")=>"我在爷爷奶奶家。",
            ("HaleyHouse","Haley" or "Emily")=>"我在镇子西南边的家里。",
            ("Trailer" or "Trailer_Big","Pam" or "Penny")=>"我在河边的家里。",
            _=>$"我在{Place(here)}。"
        };
    }

    private static string Place(GameLocation location)
    {
        if(location==null)return "位置未知";
        // Some native display names refer to the shopkeeper or an untranslated map ID.
        string name=location.Name;
        if(name?.StartsWith("UndergroundMine",StringComparison.Ordinal)==true)return "矿井里";
        return name switch {
            "Town"=>"鹈鹕镇","Mountain"=>"山区","Beach" or "BeachNightMarket"=>"海滩",
            "Forest"=>"煤矿森林","Backwoods"=>"农场后山","Woods"=>"秘密森林",
            "BusStop"=>"巴士站","Railroad"=>"铁路旁","Summit"=>"山顶","Tunnel"=>"隧道里",
            "Farm"=>"农场","FarmHouse"=>"农舍","Cabin"=>"小屋里","FarmCave"=>"农场山洞",
            "Greenhouse"=>"温室","Cellar"=>"地窖","Shed" or "BigShed"=>"棚屋",
            "Barn"=>"畜棚","Coop"=>"鸡舍","SlimeHutch"=>"史莱姆小屋",
            "Blacksmith"=>"铁匠铺","ScienceHouse"=>"木匠商店","SebastianRoom"=>"塞巴斯蒂安的房间",
            "MaruBasement"=>"玛鲁的地下实验室","Hospital"=>"哈维的诊所","HarveyRoom"=>"哈维的房间",
            "SeedShop"=>"皮埃尔的杂货店","Sunroom"=>"卡洛琳的茶室","Saloon"=>"星之果实餐吧",
            "FishShop"=>"威利的鱼店","BoatTunnel"=>"鱼店后屋","AnimalShop"=>"玛妮的牧场",
            "JojaMart"=>"Joja超市","AbandonedJojaMart"=>"废弃的Joja超市",
            "ArchaeologyHouse"=>"博物馆","ManorHouse"=>"镇长家","LewisBasement"=>"镇长家的地下室",
            "CommunityCenter"=>"社区中心","MovieTheater"=>"电影院","AdventureGuild"=>"冒险家公会",
            "ElliottHouse"=>"艾利欧特的小屋","LeahHouse"=>"莉亚的小屋","SamHouse"=>"山姆家",
            "JoshHouse"=>"亚历克斯家","HaleyHouse"=>"海莉和艾米丽家","Tent"=>"莱纳斯的帐篷",
            "Trailer" or "Trailer_Big"=>"潘姆和潘妮家","LeoTreeHouse"=>"雷欧的树屋",
            "WizardHouse"=>"法师塔","WizardHouseBasement"=>"法师塔地下室",
            "BathHouse_Entry"=>"温泉入口","BathHouse_Pool"=>"温泉池",
            "BathHouse_MensLocker" or "BathHouse_WomensLocker"=>"温泉更衣室",
            "Sewer"=>"下水道","Mine"=>"矿井入口","SkullCave"=>"骷髅洞穴入口",
            "Desert"=>"沙漠","SandyHouse"=>"绿洲商店","Club"=>"赌场",
            "IslandSouth"=>"姜岛南部","IslandNorth"=>"姜岛北部","IslandEast"=>"姜岛东部",
            "IslandWest"=>"姜岛西部","IslandSouthEast"=>"姜岛东南部","IslandHut"=>"雷欧的小屋",
            "IslandFarmHouse"=>"姜岛农舍","IslandFieldOffice"=>"岛屿办事处",
            "IslandSouthEastCave"=>"海盗湾","QiNutRoom"=>"齐先生的核桃房",
            "Caldera"=>"火山口","WitchHut"=>"女巫小屋","WitchSwamp"=>"女巫沼泽",
            "BugLand"=>"突变虫穴","WitchWarpCave"=>"女巫沼泽入口","MermaidHouse"=>"美人鱼船",
            "Submarine"=>"夜市潜艇","CaptainRoom"=>"船长室","IslandShrine"=>"姜岛神龛",
            "IslandWestCave1"=>"姜岛西部山洞","IslandNorthCave1"=>"姜岛北部山洞",
            "IslandFarmCave"=>"姜岛农场山洞","MasteryCave"=>"精通山洞","DesertFestival"=>"沙漠节会场",
            _=>LocalizedPlace(location)
        };
    }

    private static string LocalizedPlace(GameLocation location)
    {
        string label=location.GetDisplayName();
        if(label?.Any(c=>c>='一' && c<='鿿')==true)return label;
        return location.IsOutdoors?"外面":"屋里";
    }
}
