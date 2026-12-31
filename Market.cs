using System.Linq;
using StardewModdingAPI;
using StardewValley;

namespace ValleyPhone;

internal sealed partial class PhoneMenu
{
    private sealed record Sale(Item Item,int Slot,string Id,string Name,int Quality,int Count,int Unit)
    {
        public long Total=>(long)Count*Unit;
        public string Grade=>Quality switch {1=>"银星",2=>"金星",4=>"铱星",_=>"普通"};
        public string Label=>Quality==0?Name:Grade+" "+Name;
    }

    private static Sale QuoteSale(Item item,int slot)
    {
        if(item==null || item.Stack<=0 || item.specialItem || item is StardewValley.Object obj && obj.questItem.Value ||
           !item.canBeShipped() || !item.canBeTrashed())return null;
        int price=item.sellToStorePrice(Me.UniqueMultiplayerID);
        return price<=0?null:new Sale(item,slot,item.QualifiedItemId,item.DisplayName,item.Quality,item.Stack,price);
    }

    private void Prices()
    {
        var goods=Me.Items.Select(QuoteSale).Where(s=>s!=null).OrderByDescending(s=>s.Total).ToList();
        Add("背包估值 "+Gold(goods.Sum(s=>s.Total)),goods.Count==0?"没有可出售的物品":"点选物品出售，金币即时到账",null,4,true);
        foreach(var offer in goods){
            Add(offer.Label+" × "+offer.Count,$"单价 {Gold(offer.Unit)}   共 {Gold(offer.Total)}",()=>{
                if(offer.Count==1)ReviewSale(offer,1);
                else {pad=new EntryPad{Offer=offer,Limit=offer.Count};selected=-1;}
            },8);
        }
    }

    private void ReviewSale(Sale offer,int amount)
    {
        long total=(long)offer.Unit*amount;
        Push("核对出售",8,()=>{
            Add(offer.Name,$"{offer.Grade}   背包第 {offer.Slot+1} 格",null,8,true);
            Add($"卖出 {amount} 件","单价 "+Gold(offer.Unit)+"   剩余 "+(offer.Count-amount)+" 件");
            Add("可得 "+Gold(total),"直接计入钱包，不放入出货箱",null,4,true);
            Add("确认出售","出售后无法撤销",()=>{
                string error=Sell(offer,amount);
                Back();
                if(error!=null)Push("未能出售",8,()=>Add(error,"返回市场重新选择",Back,11,false,true));
                else {mod.Sound("coin");Game1.showGlobalMessage($"已出售 {offer.Name} × {amount}   +{Gold(total)}");}
            },8,true);
            Add("取消出售","保留背包物品",Back,11);
        });
    }

    private string Sell(Sale offer,int amount)
    {
        if(!Context.IsWorldReady || Game1.activeClickableMenu!=this || Me.UsingTool ||
           amount<=0 || amount>offer.Count)return "当前无法出售";
        // Recheck the exact slot and stack. Another mod may have moved or repriced it.
        if(offer.Slot>=Me.Items.Count || !ReferenceEquals(Me.Items[offer.Slot],offer.Item) ||
           QuoteSale(offer.Item,offer.Slot)!=offer)return "背包或售价已变化";
        long total=(long)amount*offer.Unit;
        int wallet=Me.Money;
        if(total>int.MaxValue-wallet || total>uint.MaxValue-Me.totalMoneyEarned)return "金额超出上限";
        var item=offer.Item;
        if(amount==offer.Count)Me.removeItemFromInventory(item);
        else item.Stack-=amount;
        try{
            Me.Money=checked(wallet+(int)total);
        }catch{
            if(Me.Money==wallet){
                if(amount==offer.Count)Me.Items[offer.Slot]=item;
                else item.Stack=offer.Count;
            }
            throw;
        }
        return null;
    }
}
