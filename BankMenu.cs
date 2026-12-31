using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace ValleyPhone;

internal sealed partial class PhoneMenu
{
    private BankService Bank=>mod.Bank;
    private static string When(int day)=>BankBook.Date(day);
    private static string State(BankBook b)=>b.Locked?$"封禁中 · {When(b.Unlock)}解封":
        b.Demand<0?"有欠款，收入优先补缴":"账户正常";

    private void Account()
    {
        if(!BankService.CanManage){
            Add("共享钱包","由房主管理存款和贷款",null,4);
            Add("查看收支","出货估值与累计收入",Shipping,8);
            return;
        }
        var b=Bank.Read();
        Add("钱包 "+Gold(Me.Money),State(b),Shipping,4,true,b.Locked);
        Add("活期 "+Gold(b.Demand),b.Demand<0?"后续收入优先抵扣":"日息 0.05%  ·  存取款",()=>Push("活期账户",4,DemandPage),4,false,b.Demand<0);
        Add($"定期存折   {b.Books.Count} / 3",b.Books.Count==0?"从活期转入，最高 6%":$"本金 {Gold(b.Fixed)}",()=>Push("定期存折",5,Certificates),5);
        bool dueToday=b.Due>0 && b.Bills[0].Due==b.Day;
        Add(b.Due==0?"贷款与还款":"贷款待还 "+Gold(b.Due),
            b.Due==0?(b.Demand<0?"逾期欠款 "+Gold(-b.Demand):"本息上限 100,000g"):
            dueToday?"今天到期，明早扣收":When(b.Bills[0].Due)+"到期",()=>Push("贷款与还款",4,Loans),10,false,dueToday);
        Add("银行流水",b.Journal.Count==0?"暂无交易":b.Journal[0].Split('|')[1],()=>Push("银行流水",10,History),10);
    }

    private void Shipping()=>Push("收支与出货",4,ShippingAccount);
    private void History()
    {
        foreach(var line in Bank.Read().Journal){
            var parts=line.Split('|');
            Add(parts[1],parts[0]);
        }
        if(rows.Count==0)Add("暂无流水","这里显示最近 24 笔记录");
    }
    private void DemandPage()
    {
        var b=Bank.Read();
        Add("活期 "+Gold(b.Demand),b.Demand<0?"欠款不另计罚息":"每日按余额计息 0.05%",null,4,true,b.Demand<0);
        Add("存入活期",b.Locked?State(b):"钱包 "+Gold(Me.Money),
            b.Locked?null:()=>InputAmount(BankAction.Deposit),4);
        Add("取到钱包","可取 "+Gold(b.Max(BankAction.Withdraw,Me.Money)),
            b.Demand<=0?null:()=>InputAmount(BankAction.Withdraw),4);
        Add("转为定期",b.Locked?State(b):$"可开 {3-b.Books.Count} 本存折",
            b.Locked?null:()=>Push("定期存折",5,Certificates),5);
        Add(b.Demand<0?"欠款 "+Gold(-b.Demand):"明早利息 "+Gold((Math.Max(0,b.Demand)+b.Fraction)/2000),
            b.Demand<0?"后续收入自动补缴，不再计息":"不足 1g 的利息留到下次累计");
    }

    private void Certificates()
    {
        var b=Bank.Read();
        Add("活期 "+Gold(b.Demand),$"已用 {b.Books.Count} / 3 本，到期自动转活期",null,4);
        foreach(var c in b.Books.OrderBy(x=>x.Slot)){
            Add($"{c.Slot}号   {Gold(c.Amount)}",$"{When(c.End)}到期  +{Gold(c.Interest)}",()=>Push($"{c.Slot}号存折",5,()=>CertificatePage(c.Slot)),5);
        }
        string reason=b.Locked?State(b):b.Books.Count>=3?"已达三本上限":b.Demand<=0?"请先往活期存款":"选择 7、14 或 28 天";
        Add("开立存折",reason,b.Max(BankAction.Fix,Me.Money)>0?()=>Push("选择存期",10,ChooseTerm):null,6);
    }
    private void ChooseTerm()
    {
        var b=Bank.Read();
        Add("可转入 "+Gold(b.Max(BankAction.Fix,Me.Money)),"下方为整个存期的利率");
        foreach(int days in new[]{7,14,28})
            Add($"{days} 天   {BankBook.ReturnRate(days)/10m:0.#}%",When(b.Day+days)+"到期",()=>InputAmount(BankAction.Fix,days),5);
        Add("到期自动转回活期","提前支取整本，只返还本金");
    }
    private void CertificatePage(int slot)
    {
        var b=Bank.Read();
        var c=b.Books.FirstOrDefault(x=>x.Slot==slot);
        if(c==null){Add("已结清","返回查看最新存折",Back);return;}
        Add("本金 "+Gold(c.Amount),$"{c.Days} 天 · 整期 {BankBook.ReturnRate(c.Days)/10m:0.#}%",null,5);
        Add("利息 +"+Gold(c.Interest),$"{When(c.End)}到期，还剩 {c.End-b.Day} 天");
        Add("本息 "+Gold((long)c.Amount+c.Interest),"到期自动转回活期",null,4,true);
        Add("提前支取","整本取回，放弃全部利息",()=>Review(BankAction.CancelTerm,c.Amount,c.Slot,b,Me.Money),10);
    }
    private void Loans()
    {
        var b=Bank.Read();
        var next=b.Bills.FirstOrDefault();
        Add("占用额度 "+Gold(BankBook.Cap-b.Left),next==null?
            (b.Demand<0?"欠款 "+Gold(-b.Demand):"上限 100,000g，包含利息"):$"{When(next.Due)}还 {Gold(next.Remaining)}",
            ()=>Push("还款计划",10,Plan),10,false,b.Demand<0 || next?.Due==b.Day);
        Add("申请贷款",b.Locked?State(b):"可借 "+Gold(b.Max(BankAction.Borrow,Me.Money)),
            b.Max(BankAction.Borrow,Me.Money)>0?()=>InputAmount(BankAction.Borrow):null,4);
        Add("偿还贷款","可还 "+Gold(b.Max(BankAction.Repay,Me.Money)),
            b.Max(BankAction.Repay,Me.Money)>0?()=>InputAmount(BankAction.Repay):null,4);
        Add("14 天 · 整期 6%","提前还款不减息，先还最早到期");
        Add("逾期扣款并封禁 7 天","先扣钱包，再扣活期，可为负数",()=>Push("银行规则",10,Rules),10);
    }
    private void Plan()
    {
        var b=Bank.Read();
        Add("本息上限 100,000g","剩余额度 "+Gold(b.Left));
        if(b.Demand<0)Add("逾期欠款 "+Gold(-b.Demand),"占用额度，后续收入自动补缴");
        foreach(var loan in b.Bills)
            Add(When(loan.Due)+"到期",Gold(loan.Remaining)+(loan.Due==b.Day?"   今天最后还款":"   剩 "+(loan.Due-b.Day)+" 天"));
        if(b.Bills.Count==0)Add("没有待还贷款","每笔贷款单独计算到期日");
    }
    private void Rules()
    {
        Add("最迟到期日当天还款","次日早晨自动扣收未还本息");
        Add("先扣钱包，后扣活期","不足部分记为负活期余额");
        Add("后续收入优先补欠款","逾期欠款占额度，不另计罚息");
        Add("封禁 7 个游戏日","暂停存入活期、开存折和借款");
        Add("仍可取款和还款","原存折照常到期，重复逾期重算");
    }

    private static string Label(BankAction action)=>action switch{
        BankAction.Deposit=>"存入活期",BankAction.Withdraw=>"提取活期",
        BankAction.Fix=>"开立存折",BankAction.Borrow=>"申请贷款",
        BankAction.Repay=>"偿还贷款",_=>"提前支取"};

    private void Review(BankAction action,int n,int arg,BankBook b,int wallet)
    {
        Push("核对交易",4,()=>{
            Add(Label(action),Gold(n),null,4,true);
            switch(action){
                case BankAction.Fix:
                    int gain=BankBook.Yield(n,arg);
                    Add($"{arg} 天 · {BankBook.ReturnRate(arg)/10m:0.#}%  +{Gold(gain)}",When(b.Day+arg)+"转回 "+Gold((long)n+gain));
                    Add("提前取出无利息","剩余活期 "+Gold(b.Demand-n));break;
                case BankAction.CancelTerm:
                    var c=b.Books.Single(x=>x.Slot==arg);
                    Add($"{arg}号存折将注销","放弃利息 "+Gold(c.Interest));
                    Add("本金转回活期","活期将为 "+Gold(b.Demand+n));break;
                case BankAction.Borrow:
                    int fee=BankBook.Fee(n);
                    Add($"14 天利息 6% · {Gold(fee)}",$"{When(b.Day+14)}还 {Gold(n+fee)}");
                    Add("逾期扣款并封禁 7 天",b.Demand<0?"借款先抵扣 "+Gold(Math.Min(n,-b.Demand)):"钱包不足，活期可扣至负数",alert:true);break;
                case BankAction.Repay:
                    Add("先还最早到期的贷款",$"钱包扣 {Gold(Math.Min(wallet,n))}   活期扣 {Gold(Math.Max(0,n-wallet))}");
                    Add("剩余本息 "+Gold(b.Due-n),"提前还款不减息");break;
                default:
                    int change=action==BankAction.Deposit?n:-n;
                    Add("钱包将为 "+Gold(wallet-change),"活期将为 "+Gold(b.Demand+change));
                    Add("日息 0.05%","每天早晨结算，可随时取出");break;
            }
            Add("确认"+Label(action),"确认后立即生效",()=>{
                string error=Bank.Execute(b,wallet,action,n,arg);
                Home();Open(4);
                if(error!=null)Push("交易未完成",4,()=>Add(error,"点按返回银行",Back));
                else {mod.Sound("coin");Game1.showGlobalMessage(Label(action)+"成功  "+Gold(n));}
            },4,true);
            Add("取消交易","不改变余额",Back,11);
        });
    }

    private sealed class EntryPad
    {
        internal Sale Offer;
        internal string Title=>Offer==null?Label(Action):"出售"+Offer.Name;
        internal string Display(int n)=>Offer==null?Gold(n):n+" 件";
        internal BankAction Action;
        internal int Arg, Number, Limit, Wallet;
        internal BankBook Quote;
        internal string Error;
    }
    private EntryPad pad;
    private static readonly string[] KeyLabels={"1","2","3","4","5","6","7","8","9","清零","0","退格","一半","全部","下一步"};
    private static Rectangle KeyBox(int i)=>new(14+i%3*34,80+i/3*20,32,18);
    private void InputAmount(BankAction action,int arg=0)
    {
        var b=Bank.Read();
        int limit=b.Max(action,Me.Money);
        if(limit<=0){
            Push("暂时无法办理",4,()=>Add(b.Blocked(action)?State(b):"余额或可用额度不足","点按返回",Back));return;
        }
        pad=new EntryPad{Action=action,Arg=arg,Limit=limit,Wallet=Me.Money,Quote=b};
        selected=-1;
    }
    private void PressPad(int key)
    {
        var p=pad;
        if(p==null || key<0 || key>=15)return;
        mod.Sound();
        p.Error=null;
        if(key==14){
            if(p.Number<=0){p.Error=p.Offer==null?"请输入大于零的金额":"请至少选择一件";return;}
            pad=null;selected=-1;
            if(p.Offer!=null)ReviewSale(p.Offer,p.Number);
            else Review(p.Action,p.Number,p.Arg,p.Quote,p.Wallet);
            return;
        }
        long amount=key switch {9=>0,11=>p.Number/10,12=>p.Limit/2,13=>p.Limit,_=>p.Number*10L+(key==10?0:key+1)};
        if(amount>p.Limit)p.Error="上限 "+p.Display(p.Limit);
        else p.Number=(int)amount;
    }
    private void KeyPad(Keys key)
    {
        int d=key>=Keys.D0 && key<=Keys.D9?key-Keys.D0:key>=Keys.NumPad0 && key<=Keys.NumPad9?key-Keys.NumPad0:-1;
        if(d>=0){PressPad(d==0?10:d-1);return;}
        if(key==Keys.Back)PressPad(11);
        else if(key==Keys.Delete)PressPad(9);
        else if(key==Keys.Enter)PressPad(14);
        else if(key==Keys.Space)PressPad(selected);
        else if(key is Keys.Up or Keys.Left or Keys.Down or Keys.Right)
            selected=selected<0?0:(selected+15+(key==Keys.Up?-3:key==Keys.Down?3:key==Keys.Left?-1:1))%15;
    }
    private void DrawPad(SpriteBatch b)
    {
        var p=pad;
        Text(b,p.Display(p.Number),64,60,96,10,Green);
        string hint=p.Offer==null?"最多 "+Gold(p.Limit):$"共 {p.Limit} 件   可得 {Gold((long)p.Number*p.Offer.Unit)}";
        Text(b,p.Error??hint,64,72,98,7,p.Error==null?Muted:new Color(178,42,28));
        for(int i=0;i<15;i++){
            var box=KeyBox(i);
            Panel(b,box,i==selected || i==14);
            Text(b,KeyLabels[i],box.X+16,box.Y+9,29,i<9||i==10?9:7.5f,i==14?Green:Brown);
        }
    }
}
