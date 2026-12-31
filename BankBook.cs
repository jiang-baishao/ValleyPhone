using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ValleyPhone;

internal enum BankAction { Deposit, Withdraw, Fix, Borrow, Repay, CancelTerm }

internal sealed class Certificate
{
    public int Slot { get; set; }
    public int Amount { get; set; }
    public int Days { get; set; }
    public int End { get; set; }
    public int Interest { get; set; }
}

internal sealed class Bill
{
    public int Due { get; set; }
    public int Remaining { get; set; }
}

// Store integer gold and accumulate fractional daily interest in 1/2000 g units.
internal sealed class BankBook
{
    internal const int Cap=100000, LoanDays=14, BanDays=7;
    public int Version { get; set; }=1;
    public int Day { get; set; }
    public int Unlock { get; set; }
    public long Demand { get; set; }
    public int Fraction { get; set; }
    public List<Certificate> Books { get; set; }=new();
    public List<Bill> Bills { get; set; }=new();
    public List<string> Journal { get; set; }=new();

    internal bool Locked => Day<Unlock;
    internal int Due => Bills.Sum(b=>b.Remaining);
    internal int Left => (int)Math.Max(0,Cap-Due+Math.Min(0,Demand));
    internal long Fixed => Books.Sum(b=>(long)b.Amount);
    internal static int Fee(int n) => (int)((n*6L+99)/100);
    internal static int ReturnRate(int days) => days switch {7=>10,14=>25,28=>60,_=>0};
    internal static int Yield(int n,int days) => (int)(n*(long)ReturnRate(days)/1000);
    internal static string Date(int day) => $"{day/112+1}年{"春夏秋冬"[day/28%4]}{day%28+1}日";
    internal static string Money(long n) => $"{n:N0}g";
    internal string Encode() => JsonSerializer.Serialize(this);

    internal static BankBook Decode(string json,int today)
    {
        if(json==null)return new BankBook{Day=today};
        var b=JsonSerializer.Deserialize<BankBook>(json);
        if(b==null || b.Version!=1 || b.Day<0 || b.Day>today || b.Demand < -Cap ||
            b.Fraction is <0 or >=2000 || b.Journal==null || b.Bills==null || b.Books==null ||
            b.Books.Count>3 || b.Books.Select(c=>c.Slot).Distinct().Count()!=b.Books.Count ||
            b.Books.Any(c=>c.Slot is <1 or >3 || c.Amount<=0 || c.End<=b.Day ||
                ReturnRate(c.Days)==0 || c.Interest!=Yield(c.Amount,c.Days)) ||
            b.Bills.Any(l=>l.Remaining<=0 || l.Due<b.Day) || b.Due>Cap)
            throw new InvalidOperationException("银行数据异常，已保留原账本");
        return b;
    }

    private void Log(string what)
    {
        Journal.Insert(0,Date(Day)+"|"+what);
        if(Journal.Count>24) Journal.RemoveRange(24,Journal.Count-24);
    }

    // Preserve remaining durations, including a due-today loan and an active ban.
    // No interest, income collection, or wallet changes while banking is off.
    internal void PauseUntil(int today)
    {
        int skipped=today-Day;
        if(skipped<=0)return;
        foreach(var c in Books)c.End=checked(c.End+skipped);
        foreach(var bill in Bills)bill.Due=checked(bill.Due+skipped);
        if(Unlock>Day)Unlock=checked(Unlock+skipped);
        Day=today;
    }

    internal void Cover(ref int wallet)
    {
        if(Demand>=0 || wallet<=0)return;
        int paid=(int)Math.Min(-Demand,wallet);
        wallet-=paid;
        Demand+=paid;
        Log("补缴欠款 "+Money(paid));
    }

    // A bill stays payable throughout its due date. The next morning processes
    // its outstanding portion once, even after a reload or several skipped days.
    internal string Advance(int today,ref int wallet)
    {
        if(today<Day)throw new InvalidOperationException("游戏日期早于账本");
        int seized=0;
        long matured=0;
        while(Day<today)
        {
            Day++;
            if(Demand>0){
                long units=checked(Demand+Fraction);
                long earned=units/2000;
                Fraction=(int)(units%2000);
                Demand=checked(Demand+earned);
                if(earned>0)Log("活期利息 +"+Money(earned));
            }
            foreach(var c in Books.Where(c=>c.End<=Day).ToArray()){
                long sum=(long)c.Amount+c.Interest;
                Demand=checked(Demand+sum);
                matured+=sum;
                Books.Remove(c);
                Log($"存折{c.Slot}到期 +{Money(sum)}");
            }
            foreach(var b in Bills.Where(b=>b.Due<Day).ToArray()){
                int cash=Math.Min(b.Remaining,Math.Max(0,wallet));
                wallet-=cash;
                Demand-=b.Remaining-cash;
                seized+=b.Remaining;
                Bills.Remove(b);
                Unlock=Day+BanDays;
                Log("逾期扣收 "+Money(b.Remaining));
            }
            Cover(ref wallet);
        }
        Cover(ref wallet);
        if(seized>0)return $"贷款逾期扣收 {Money(seized)}，活期 {Money(Demand)}，{Date(Unlock)} 解封";
        if(Bills.Count>0 && Bills[0].Due==Day)return $"今天是还款日，请偿还 {Money(Bills[0].Remaining)}，明早逾期扣款";
        if(matured>0)return $"存折到期，转回活期 {Money(matured)}";
        if(Unlock>0 && Unlock==Day)return "银行已解封，可存款和贷款";
        if(Bills.Count>0 && Bills[0].Due==Day+1)return $"明天需还款 {Money(Bills[0].Remaining)}";
        return null;
    }

    internal bool Blocked(BankAction action) => Locked &&
        action is BankAction.Deposit or BankAction.Fix or BankAction.Borrow;

    internal int Max(BankAction action,int wallet)
    {
        if(Blocked(action))return 0;
        long room=(long)int.MaxValue-wallet;
        return (int)Math.Clamp(action switch {
            BankAction.Deposit=>Math.Min((long)wallet,long.MaxValue-Math.Max(0,Demand)),
            BankAction.Withdraw=>Math.Min(Demand,room),
            BankAction.Fix=>Books.Count>=3?0:Demand,
            BankAction.Borrow=>Math.Min(Left*100L/106,room),
            BankAction.Repay=>Math.Min((long)Due,Math.Max(0,wallet)+Math.Min(int.MaxValue,Math.Max(0,Demand))),
            _=>0L
        },0,int.MaxValue);
    }

    internal string Apply(BankAction action,int amount,int arg,ref int wallet)
    {
        if(Blocked(action))return "账户封禁至"+Date(Unlock);
        if(amount<=0)return "金额必须大于零";
        if(action!=BankAction.CancelTerm && amount>Max(action,wallet))return "余额、额度或存折名额不足";
        switch(action){
            case BankAction.Deposit:
                wallet-=amount;Demand+=amount;Log("存入活期 "+Money(amount));break;
            case BankAction.Withdraw:
                Demand-=amount;wallet+=amount;Log("取出活期 "+Money(amount));break;
            case BankAction.Fix:
                if(ReturnRate(arg)==0)return "存期无效";
                int slot=Enumerable.Range(1,3).First(i=>Books.All(c=>c.Slot!=i));
                Books.Add(new Certificate{Slot=slot,Amount=amount,Days=arg,End=Day+arg,Interest=Yield(amount,arg)});
                Demand-=amount;
                Log($"开立存折{slot} {Money(amount)}");break;
            case BankAction.CancelTerm:
                var term=Books.FirstOrDefault(c=>c.Slot==arg && c.Amount==amount);
                if(term==null)return "存折已变化";
                Demand=checked(Demand+amount);Books.Remove(term);
                Log($"提前支取{arg}号 {Money(amount)}");break;
            case BankAction.Borrow:
                int total=checked(amount+Fee(amount));
                if(total>Left)return "超过贷款上限";
                var bill=Bills.FirstOrDefault(b=>b.Due==Day+LoanDays);
                if(bill==null){bill=new Bill{Due=Day+LoanDays};Bills.Add(bill);}
                bill.Remaining+=total;
                wallet+=amount;
                Log("贷款到账 "+Money(amount));
                Cover(ref wallet);break;
            case BankAction.Repay:
                int cash=Math.Min(wallet,amount);
                wallet-=cash; Demand-=amount-cash;
                int remaining=amount;
                while(remaining>0){
                    int paid=Math.Min(remaining,Bills[0].Remaining);
                    remaining-=paid;Bills[0].Remaining-=paid;
                    if(Bills[0].Remaining==0)Bills.RemoveAt(0);
                }
                Log("主动还款 "+Money(amount));break;
            default:return "未知操作";
        }
        return null;
    }
}
