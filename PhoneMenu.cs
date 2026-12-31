using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using StardewModdingAPI;

namespace ValleyPhone;

internal sealed partial class PhoneMenu : IClickableMenu
{
    private static readonly string[] Names = {"聊天","动态","地图","网购","银行","仓库","农场","钓鱼","市场","社交","日历","设置"};
    private string AppName(int index) => index==4 && !mod.BankActive ? "收支" : Names[index];
    private static readonly Color Brown=new(86,42,28), Muted=new(138,69,35), Green=new(32,105,61), Warning=new(168,45,30);
    private readonly ModEntry mod;
    private readonly List<Row> rows=new();
    private record Row(string Title,string Detail,Action Click,int Icon=-1,bool On=false,bool Alert=false);
    private sealed record Page(string Title,int Icon,Action Fill);
    private readonly Stack<(Page page,int offset)> history=new();
    private Page page;
    private int start, selected=-1, scale, px, py;
    private const int PerPage=5;
    private static Rectangle Symbol(int i) => new(132+i%5*24,32+i/5*24,20,20);
    private static Rectangle Tile(int i) => new(14+34*(i%3),57+31*(i/3),32,30);
    private static Rectangle Cell(int i) => new(13,53+i*23,102,22);
    private int Visible => page==null?12:Math.Min(PerPage,rows.Count-start);

    internal PhoneMenu(ModEntry owner):base(0,0,1,1,false)
    {
        mod=owner; Layout();
    }
    private void Layout()
    {
        int w=Game1.uiViewport.Width,h=Game1.uiViewport.Height;
        scale=Math.Clamp(Math.Min((w-8)/Art.W,(h-8)/Art.H),1,5);
        width=Art.W*scale; height=Art.H*scale;
        px=xPositionOnScreen=(w-width)/2;py=yPositionOnScreen=(h-height)/2;
    }
    public override void gameWindowSizeChanged(Rectangle oldBounds,Rectangle newBounds) => Layout();
    private Rectangle D(Rectangle r) => new(px+r.X*scale,py+r.Y*scale,r.Width*scale,r.Height*scale);
    private void Add(string title,string detail,Action click=null,int icon=-1,bool on=false,bool alert=false) =>
        rows.Add(new(title,detail,click,icon,on,alert));
    private void Refresh()
    {
        rows.Clear();
        if(page==null)return;
        try {page.Fill();}
        catch(Exception ex)
        {
            mod.Monitor.Log("手机页面加载失败 "+ex,LogLevel.Error);
            rows.Clear();Add("暂时无法读取","请返回主页后重试");
        }
        if(rows.Count==0)Add("还没有记录","稍后再来看吧");
        if(start>=rows.Count)start=(rows.Count-1)/PerPage*PerPage;
    }
    private void Push(string title,int icon,Action fill)
    {
        if(page!=null)history.Push((page,start));
        page=new Page(title,icon,fill);start=0;selected=-1;Refresh();
    }
    private void Home()
    {
        pad=null;history.Clear();page=null;selected=-1;start=0;rows.Clear();
    }
    private void Back()
    {
        if(pad!=null){pad=null;selected=-1;Refresh();return;}
        if(page==null){Close();return;}
        if(history.Count==0) Home();
        else { (page,start)=history.Pop();selected=-1;Refresh(); }
        mod.Sound("shwip");
    }
    internal void Close()
    {
        if(Game1.activeClickableMenu!=this)return;
        exitThisMenu(false);
        mod.Sound("bigDeSelect");
    }
    private void Turn(int direction)
    {
        if(page==null)return;
        if(pad!=null)return;
        int n=start+PerPage*direction;
        if(n<0||n>=rows.Count)return;
        start=n;selected=-1;mod.Sound("shwip");
    }
    private int Hit(int x,int y)
    {
        if(pad!=null){for(int k=0;k<15;k++)if(D(KeyBox(k)).Contains(x,y))return k;return -1;}
        for(int i=0;i<Visible;i++)
            if(D(page==null?Tile(i):Cell(i)).Contains(x,y))return i;
        return -1;
    }
    private int oldX=-1,oldY=-1;
    public override void performHoverAction(int x,int y)
    {
        if(x==oldX&&y==oldY)return;
        oldX=x;oldY=y;
        int hit=Hit(x,y);
        if(hit>=0 && hit!=selected && (pad!=null || page==null || rows[start+hit].Click!=null))
            mod.Sound("shiny4");
        selected=hit;
    }
    private void Activate(int i)
    {
        if(pad!=null){PressPad(i);return;}
        if(i<0||i>=Visible)return;
        try {
            if(page==null){mod.Sound();Open(i);}
            else if(rows[start+i].Click is Action action){mod.Sound();action();}
        } catch(Exception ex) {
            mod.Monitor.Log("手机操作失败 "+ex,LogLevel.Error);
            if(Game1.activeClickableMenu==this) Home();
            Game1.showGlobalMessage("暂时无法打开此应用");
        }
    }
    public override void receiveLeftClick(int x,int y,bool playSound=true)
    {
        if(!new Rectangle(px,py,width,height).Contains(x,y)){Back();return;}
        int X=(x-px)/scale,Y=(y-py)/scale;
        if(Y>=186){
            if(X<46)Back();
            else if(X>=82||page==null)Close();
            else {Home();mod.Sound();}
            return;
        }
        if(pad!=null && Y>=52){PressPad(Hit(x,y));return;}
        if(page!=null && Y>=168 && Y<=183){if(rows.Count<=PerPage)Back();else Turn(X<64?-1:1);return;}
        if(page!=null && Y>=29 && Y<52){Back();return;}
        Activate(Hit(x,y));
    }
    public override void receiveRightClick(int x,int y,bool playSound=true) => Back();
    public override void receiveScrollWheelAction(int direction) => Turn(direction>0?-1:1);
    public override void receiveKeyPress(Keys key)
    {
        if(pad!=null && key!=Keys.Escape){KeyPad(key);return;}
        if(key==Keys.Escape||key==Keys.Back){Back();return;}
        if(key==Keys.Enter||key==Keys.Space){Activate(selected<0?0:selected);return;}
        if(key==Keys.Home){Home();return;}
        if(key==Keys.PageDown||key==Keys.PageUp){Turn(key==Keys.PageDown?1:-1);return;}
        if(key is not(Keys.Up or Keys.Down or Keys.Left or Keys.Right))return;
        if(page!=null && (key==Keys.Left||key==Keys.Right)){Turn(key==Keys.Left?-1:1);return;}
        int step=key==Keys.Right?1:key==Keys.Left?-1:(key==Keys.Up?-1:1)*(page==null?3:1);
        selected=selected<0?0:(selected+step+Visible)%Visible;
    }
    public override void receiveGamePadButton(Buttons button)
    {
        switch(button){
            case Buttons.B:Back();break;
            case Buttons.A:Activate(selected<0?0:selected);break;
            case Buttons.DPadLeft:receiveKeyPress(Keys.Left);break;
            case Buttons.DPadRight:receiveKeyPress(Keys.Right);break;
            case Buttons.DPadUp:receiveKeyPress(Keys.Up);break;
            case Buttons.DPadDown:receiveKeyPress(Keys.Down);break;
        }
    }

    private void Blit(SpriteBatch b,Rectangle src,Rectangle dest) => b.Draw(mod.Texture,D(dest),src,Color.White);
    private void Fill(SpriteBatch b,int x,int y,int w,int h,Color c) =>
        b.Draw(Game1.staminaRect,D(new Rectangle(x,y,w,h)),c);
    private void Text(SpriteBatch b,string s,float x,float y,int maxWidth,float size,Color color,int align=0)
    {
        if(string.IsNullOrWhiteSpace(s))return;
        SpriteFont f=Game1.smallFont;
        s=s.Replace("\n"," ").Replace("\r"," ");
        var dim=f.MeasureString(s);
        float z=size*scale/Math.Max(1,f.MeasureString("田").Y);
        if(dim.X*z>maxWidth*scale){
            z=Math.Max(z*.80f,maxWidth*scale/dim.X);
            while(s.Length>1 && dim.X*z>maxWidth*scale){
                s=s.TrimEnd('…');
                if(s.Length<=1)break;
                int keep=s.Length-1;
                if(keep>0 && char.IsLowSurrogate(s[keep]))keep--;
                s=s.Substring(0,keep)+"…";dim=f.MeasureString(s);
            }
        }
        var pos=new Vector2((int)Math.Round(px+x*scale-(align+1)*.5f*dim.X*z),
            (int)Math.Round(py+y*scale-dim.Y*z/2));
        b.DrawString(f,s,pos,color,0,Vector2.Zero,z,SpriteEffects.None,1);
    }
    private void Panel(SpriteBatch b,Rectangle dest,bool focus)
    {
        int x=focus?132:200;
        // Keep corners the same size when a long row is stretched.
        Blit(b,new Rectangle(x,0,4,30),new Rectangle(dest.X,dest.Y,4,dest.Height));
        Blit(b,new Rectangle(x+4,0,24,30),new Rectangle(dest.X+4,dest.Y,dest.Width-8,dest.Height));
        Blit(b,new Rectangle(x+28,0,4,30),new Rectangle(dest.Right-4,dest.Y,4,dest.Height));
    }
    public override void draw(SpriteBatch b)
    {
        Layout();
        b.Draw(Game1.staminaRect,new Rectangle(0,0,Game1.uiViewport.Width,Game1.uiViewport.Height),Color.Black*.47f);
        b.Draw(mod.Texture,D(new Rectangle(2,3,128,206)),new Rectangle(0,0,128,206),Color.Black*.30f);
        Blit(b,new Rectangle(0,0,128,206),new Rectangle(0,0,128,206));
        Text(b,$"{SeasonName()} {Game1.dayOfMonth}日",14,22,34,7.6f,Brown,-1);
        Text(b,Weather(),64,22,28,7.2f,Green);
        int time=Game1.timeOfDay;
        Text(b,$"{(time/100)%24:00}:{time%100:00}",114,22,32,7.5f,Brown,1);
        if(page==null){
            Blit(b,new Rectangle(132,130+Math.Clamp(Game1.seasonIndex,0,3)*30,110,29),new Rectangle(9,27,110,29));
            for(int i=0;i<12;i++){
                Rectangle t=Tile(i);
                bool hover=i==selected;
                if(hover)Panel(b,t,true);
                Blit(b,Symbol(i),new Rectangle(t.X+6,t.Y+(hover?0:1),20,20));
                Text(b,AppName(i),t.X+16,t.Y+25,30,8,Brown);
                if(i==7 && mod.Fishing?.IsRunning()==true){
                    Fill(b,t.Right-7,t.Y+2,5,5,Brown);Fill(b,t.Right-6,t.Y+3,3,3,Color.LimeGreen);
                }
            }
        } else {
            Fill(b,9,27,110,1,new Color(184,103,45));
            Fill(b,9,28,110,22,new Color(254,209,124));
            Fill(b,9,50,110,1,new Color(194,113,52));
            Blit(b,Symbol(page.Icon),new Rectangle(16,30,18,18));
            Text(b,pad?.Title??page.Title,38,39,75,9,Brown,-1);
            if(pad!=null){DrawPad(b);drawMouse(b);return;}
            for(int i=0;i<Visible;i++){
                Row item=rows[start+i];Rectangle t=Cell(i);
                Panel(b,t,i==selected&&item.Click!=null);
                int left=t.Left+4;
                if(item.Icon>=0){
                    Blit(b,Symbol(item.Icon),new Rectangle(left,t.Top+4,14,14));left+=17;
                }
                int available=t.Right-left-(item.Click==null?5:11);
                Text(b,item.Title,left,t.Top+6.5f,available,7.6f,item.Alert?Warning:item.On?Green:Brown,-1);
                Text(b,item.Detail,left,t.Top+15.5f,available,6.5f,item.Alert?Warning:Muted,-1);
                if(item.Click!=null)Chevron(b,t.Right-8,t.Y+11,1);
            }
            if(start>0)Chevron(b,27,175,-1);
            if(start+PerPage<rows.Count)Chevron(b,101,175,1);
            string footer=rows.Count>5?$"{start/5+1} / {(rows.Count+4)/5}":"右键返回";
            Text(b,footer,64,175,58,7,Muted);
        }
        drawMouse(b);
    }
    private void Chevron(SpriteBatch b,int x,int y,int dir)
    {
        for(int i=-3;i<=3;i++)Fill(b,x+dir*(2-Math.Abs(i)),y+i,2,1,Muted);
    }
}
