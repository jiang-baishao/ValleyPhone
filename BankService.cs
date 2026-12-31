using System;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace ValleyPhone;

// Each player owns their own ledger. Only the host can use the shared wallet.
// All edits happen on the game thread against a freshly decoded copy.
internal sealed class BankService
{
    internal const string Key="Local.ValleyPhone/Bank.v1";
    private readonly PerScreen<bool> collecting=new(()=>false);
    private readonly IMonitor monitor;
    private readonly Func<bool> enabled;
    private static int Today=>Game1.Date.TotalDays;
    internal static bool CanManage=>Game1.player.useSeparateWallets || Context.IsMainPlayer;

    internal BankService(IModHelper helper,IMonitor monitor,Func<bool> enabled)
    {
        this.monitor=monitor;
        this.enabled=enabled;
        helper.Events.GameLoop.DayStarted+=(_,_)=>Settle();
        helper.Events.GameLoop.ReturnedToTitle+=(_,_)=>collecting.ResetAllScreens();
        helper.Events.GameLoop.UpdateTicked+=(_,_)=>{
            if(enabled() && collecting.Value && Context.IsWorldReady && Game1.player.Money>0 && CanManage)
                Settle();
        };
    }

    internal void Settle()
    {
        collecting.Value=false;
        if(!Context.IsWorldReady || !CanManage)return;
        try{
            if(!Game1.player.modData.TryGetValue(Key,out string source))return;
            var book=BankBook.Decode(source,Today);
            if(!enabled()){
                if(book.Day<Today){
                    book.PauseUntil(Today);
                    Game1.player.modData[Key]=book.Encode();
                }
                return;
            }
            int wallet=Game1.player.Money;
            bool newDay=book.Day<Today;
            var notice=book.Advance(Today,ref wallet);
            if(newDay || wallet!=Game1.player.Money) Commit(book,wallet);
            collecting.Value=book.Demand<0;
            if(newDay && notice!=null)Game1.showGlobalMessage(notice);
        }catch(Exception ex){
            monitor.Log("银行结算失败，保留原账本。"+ex,LogLevel.Error);
            Game1.showGlobalMessage("银行结算失败，请查看 SMAPI 日志");
        }
    }

    internal BankBook Read()
    {
        if(!enabled())throw new InvalidOperationException("手机银行已关闭");
        if(!CanManage)throw new InvalidOperationException("共享钱包由房主管理");
        var player=Game1.player;
        string raw=player.modData.TryGetValue(Key,out string value)?value:null;
        var book=BankBook.Decode(raw,Today);
        if(book.Day<Today || (book.Demand<0 && player.Money>0)){
            int wallet=player.Money;
            book.Advance(Today,ref wallet);
            Commit(book,wallet);
        }
        return book;
    }

    internal string Execute(BankBook quote,int expectedWallet,BankAction action,int amount,int arg)
    {
        if(!enabled() || !Context.IsWorldReady || !CanManage)return "当前无法交易";
        var book=Read();
        int wallet=Game1.player.Money;
        if(quote.Encode()!=book.Encode() || expectedWallet!=wallet)return "余额或日期已变化，请重新确认";
        string error=book.Apply(action,amount,arg,ref wallet);
        if(error!=null)return error;
        Commit(book,wallet);
        return null;
    }

    private void Commit(BankBook book,int wallet)
    {
        var player=Game1.player;
        int before=player.Money;
        var json=book.Encode();
        try{
            // Principal and loan proceeds must not trigger lifetime earnings achievements.
            if(wallet!=before)player.addUnearnedMoney(checked(wallet-before));
            if(player.Money!=wallet)throw new InvalidOperationException("钱包未完成划转");
            player.modData[Key]=json;
        }catch{
            if(player.Money!=before)player.addUnearnedMoney(before-player.Money);
            throw;
        }
        collecting.Value=book.Demand<0;
    }
}
