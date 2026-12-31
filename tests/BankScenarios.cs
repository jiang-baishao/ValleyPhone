using System;
using System.Linq;
using static ValleyPhone.BankAction;
namespace ValleyPhone;

public static class BankScenarios
{
    private static int checks;
    private static void Check(bool ok,string message)
    {
        if(!ok)throw new Exception(message);
        checks++;
    }
    public static string Run()
    {
        checks=0;
        var b=new BankBook{Day=106};
        int wallet=100000;
        void Ok(BankAction kind,int n,int arg=0)
        {
            string msg=b.Apply(kind,n,arg,ref wallet);
            Check(msg==null,$"{kind} rejected: {msg}");
        }
        void Deny(BankAction kind,int n,int arg=0)
        {
            int cash=wallet;string raw=b.Encode();
            string err=b.Apply(kind,n,arg,ref wallet);
            Check(err!=null && cash==wallet && raw==b.Encode(),$"bad rejection: {kind}");
        }
        void Next(int day){
            b=BankBook.Decode(b.Encode(),day);
            b.Advance(day,ref wallet);
            int cash=wallet;string raw=b.Encode();
            b=BankBook.Decode(raw,day);
            b.Advance(day,ref wallet);
            Check(cash==wallet && b.Encode()==raw,"repeat settlement");
        }
        Check(BankBook.Date(111)=="1年冬28日" && BankBook.Date(112)=="2年春1日","dates");
        Deny(Deposit,0);Deny(Borrow,-5);Deny(Deposit,100001);Deny(Withdraw,1);Deny(Fix,5,7);
        Ok(Deposit,50000);Ok(Withdraw,10000);
        Deny(Fix,1,3);
        Ok(Fix,10000,7);Ok(Fix,10000,14);Ok(Fix,10000,28);Deny(Fix,1000,7);
        Check(b.Fixed==30000 && b.Demand==10000 && wallet==60000,"term principal");
        Check(b.Books.Select(x=>x.Interest).SequenceEqual(new[]{100,250,600}),"term interest");
        Next(107);Check(b.Demand==10005 && b.Fraction==0,"daily");
        Next(113);Check(b.Demand==20135 && b.Books.Count==2,"term maturity");
        Ok(Fix,10000,28);Check(b.Books[2].Slot==1,"slot reuse");
        Ok(CancelTerm,10000,1);Deny(CancelTerm,10000,1);
        Check(b.Demand==20135,"no early interest");
        var copy=BankBook.Decode(b.Encode(),113);int saved=wallet;
        Next(134);
        for(int i=114;i<=134;i++)copy.Advance(i,ref saved);
        Check(b.Encode()==copy.Encode() && saved==wallet && b.Books.Count==0,"catch up");
        b=new BankBook();wallet=500;Ok(Deposit,500);Next(4);Check(b.Demand==501,"carry");
        b=new BankBook();wallet=0;
        Check(b.Max(Borrow,wallet)==94339,"max allowed");
        Deny(Borrow,94340);Ok(Borrow,94339);
        Check(b.Due==100000 && b.Left==0,"credit ceiling");
        Deny(Borrow,1);Ok(Repay,5000);Deny(Borrow,4717);Ok(Borrow,4716);
        Check(b.Bills.Count==1 && b.Due==99999,"merge");
        b=new BankBook();wallet=0;
        Ok(Borrow,10000);Next(2);Ok(Borrow,20000);Ok(Repay,600);
        Check(b.Bills.Count==2 && b.Bills[0].Remaining==10000,"oldest bill");
        wallet=1000;
        Next(14);Check(!b.Locked && b.Due==31200,"due day");
        Next(15);Check(wallet==0 && b.Demand==-9000 && b.Locked && b.Unlock==22 && b.Due==21200,"negative overdraft");
        Check(b.Left==69800,"count shortfall");
        Deny(Deposit,1);Deny(Borrow,1);Deny(Fix,1,7);
        wallet=3000;Next(16);Check(wallet==0 && b.Demand==-6000,"income garnished");
        Next(17);Check(b.Unlock==24 && b.Demand==-27200 && b.Due==0,"renew freeze");
        Next(23);Deny(Borrow,50);Next(24);Check(!b.Locked,"release");
        Ok(Borrow,1000);Check(wallet==0 && b.Demand==-26200,"new proceeds pay negative first");
        wallet=30000;Next(25);Check(wallet==3800 && b.Demand==0,"income recovery");
        Ok(Deposit,3000);Ok(Repay,1060);Check(wallet==0 && b.Demand==2740 && b.Due==0,"repay wallet then deposit");
        b=new BankBook();wallet=50000;Ok(Deposit,50000);Ok(Fix,10000,28);Ok(Borrow,10000);
        Next(1);Ok(Borrow,1000);wallet=0;Next(15);
        Check(b.Locked && b.Demand>29000 && b.Fixed==10000,"freeze when solvent");
        Ok(Withdraw,2500);Deny(Deposit,1);Deny(Borrow,1);Deny(Fix,500,7);
        Ok(Repay,1060);Next(21);Deny(Deposit,1);Next(22);Ok(Deposit,500);Ok(Fix,1000,7);Ok(Borrow,500);
        b=new BankBook();wallet=10000;Ok(Deposit,10000);Ok(Fix,10000,7);
        Ok(Borrow,5000);Next(14);Ok(Repay,5300);Next(15);
        Check(!b.Locked && b.Due==0,"paid in time");
        b=new BankBook();wallet=int.MaxValue;Deny(Borrow,1);Ok(Deposit,int.MaxValue);
        Ok(Fix,int.MaxValue,28);Next(28);
        Check(b.Demand>int.MaxValue,"wide accounting");Ok(Withdraw,int.MaxValue);Deny(Withdraw,1);
        bool invalid=false;
        try{BankBook.Decode("{\"Version\":77}",10);}catch(InvalidOperationException){invalid=true;}
        Check(invalid,"do not wipe unknown data");
        b=new BankBook{Day=109}; wallet=30000;
        Ok(Deposit,20000); Ok(Fix,10000,28); Ok(Borrow,10000);
        Next(123);
        b.Unlock=126;
        long savings=b.Demand;
        b.PauseUntil(179); b.PauseUntil(179);
        Check(b.Bills[0].Due==179 && b.Unlock==182 && b.Books[0].End==193,"freeze timeline");
        Check(b.Demand==savings && b.Due==10600,"no interest or debit");
        wallet=0; Next(180);
        Check(b.Unlock==187 && b.Demand<0,"advance after pause");
        wallet=700; long debt=b.Demand; b.PauseUntil(184);
        Check(wallet==700 && b.Demand==debt && b.Unlock==191,"no collection during pause");
        Next(185); Check(b.Demand==0 && wallet==700+debt,"resume collection");
        var random=new Random(193);
        for(int i=0;i<3000;i++){
            wallet=random.Next(0,1000000);
            b=new BankBook{Demand=random.Next(0,200000),Day=i};
            long start=wallet+b.Demand;
            int amount=random.Next(1,94340);
            Ok(Borrow,amount);
            Check(b.Due<=BankBook.Cap && b.Due==amount+BankBook.Fee(amount),"random cap");
            Ok(Repay,b.Due);
            Check(b.Due==0 && wallet+b.Demand==start-BankBook.Fee(amount),"one fee only");
        }
        return $"PASS: {checks} bank assertions, including save round trips, deadlines, locks and balance conservation";
    }
}
