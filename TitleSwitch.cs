using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace ValleyPhone;

// Keep the title entry live even when all gameplay features are disabled.
internal sealed class TitleSwitch
{
    private readonly ModEntry owner;
    internal TitleSwitch(ModEntry owner) => this.owner=owner;

    internal void Register(IModHelper helper)
    {
        helper.Events.Display.RenderedActiveMenu+=DrawEntry;
        helper.Events.Input.ButtonPressed+=Input;
    }

    internal static bool Ready(TitleMenu title) =>
        !Context.IsWorldReady && Game1.activeClickableMenu==title && TitleMenu.subMenu==null &&
        title.titleInPosition && !title.isTransitioningButtons && title.buttonsToShow>=1 &&
        !title.transitioningCharacterCreationMenu && title.globalXOffset==0;

    internal static Rectangle EntryBounds(TitleMenu title)
    {
        int u=Game1.uiViewport.Height>=1000?4:Game1.uiViewport.Height>=640?3:2;
        int y=5*u;
        if(title.muteMusicButton is { } mute && mute.bounds.X<80*u && mute.bounds.Top<24*u)
            y=Math.Max(y,mute.bounds.Bottom+3*u);
        return new Rectangle(5*u,y,73*u,21*u);
    }

    private void DrawEntry(object sender,RenderedActiveMenuEventArgs e)
    {
        if(Game1.activeClickableMenu is not TitleMenu title || !Ready(title))return;
        var area=EntryBounds(title);
        bool hover=area.Contains(Game1.getMouseX(true),Game1.getMouseY(true));
        SwitchMenu.Entry(e.SpriteBatch,owner,area,hover);
        if(hover)title.drawMouse(e.SpriteBatch);
    }

    private void Input(object sender,ButtonPressedEventArgs e)
    {
        if(Game1.activeClickableMenu is not TitleMenu title)return;
        if(TitleMenu.subMenu is SwitchMenu panel){
            // The game's own Escape handler normally transitions back from full-screen menus.
            if(e.Button is SButton.Escape or SButton.F2 or SButton.MouseRight){
                owner.Helper.Input.Suppress(e.Button);
                panel.Cancel();
            }
            return;
        }
        if(!Ready(title))return;
        if(e.Button!=SButton.F2 && (e.Button!=SButton.MouseLeft ||
            !EntryBounds(title).Contains(Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels).ToPoint())))return;
        owner.Helper.Input.Suppress(e.Button);
        Open(title);
    }

    internal void Open(TitleMenu title)
    {
        if(!Ready(title))return;
        TitleMenu.subMenu=new SwitchMenu(owner);
        owner.Sound("bigSelect");
    }
}

internal sealed class SwitchMenu : IClickableMenu
{
    private static readonly Color Ink=new(84,40,29), Detail=new(129,65,33), Cream=new(255,234,180),
        Honey=new(255,208,110), Sky=new(255,242,206), Green=new(29,100,61), Red=new(157,55,32);
    private readonly ModEntry owner;
    private bool phone,bank,fish,failed;
    private const int PanelHeight=179, ControlCount=6;
    private int focus=-1,oldX=-1,oldY=-1,unit;
    private bool HasFish=>owner.Fishing!=null;
    private bool All=>phone && bank && (!HasFish || fish);

    internal SwitchMenu(ModEntry owner):base(0,0,1,1,false)
    {
        this.owner=owner;
        phone=owner.Prefs.Enabled;
        bank=owner.Prefs.BankEnabled;
        fish=owner.Fishing?.IsEnabled()==true;
        Layout();
    }

    private void Layout()
    {
        int w=Game1.uiViewport.Width,h=Game1.uiViewport.Height;
        unit=Math.Clamp(Math.Min((w-12)/176,(h-4)/PanelHeight),1,5);
        width=176*unit;height=PanelHeight*unit;
        xPositionOnScreen=(w-width)/2;yPositionOnScreen=(h-height)/2;
    }
    private Rectangle Rect(int x,int y,int w,int h)=>new(xPositionOnScreen+x*unit,yPositionOnScreen+y*unit,w*unit,h*unit);
    internal Rectangle Area(int i)=>i switch {
        0=>Rect(8,29,160,22),
        1=>Rect(8,54,160,27),
        2=>Rect(8,84,160,27),
        3=>Rect(8,114,160,27),
        4=>Rect(8,153,62,19),
        _=>Rect(74,153,94,19)
    };
    private static void Bar(SpriteBatch b,Rectangle r,Color color)=>b.Draw(Game1.staminaRect,r,color);
    private static void Block(SpriteBatch b,Rectangle r,int u,Color c){
        Bar(b,new Rectangle(r.X+u,r.Y,r.Width-2*u,r.Height),c);
        Bar(b,new Rectangle(r.X,r.Y+u,r.Width,r.Height-2*u),c);
    }
    private static void Frame(SpriteBatch b,Rectangle r,int u,Color fill,bool outer=false)
    {
        Block(b,r,2*u,Ink);
        r.Inflate(-u,-u);Block(b,r,u,new Color(167,77,31));
        r.Inflate(-u,-u);Block(b,r,u,new Color(253,170,62));
        if(outer){
            r.Inflate(-2*u,-2*u);Block(b,r,u,Detail);
            r.Inflate(-u,-u);Block(b,r,u,new Color(236,150,56));
        }
        r.Inflate(-u,-u);Block(b,r,u,fill);
        Bar(b,new Rectangle(r.Left+u,r.Top,r.Width-2*u,u),new Color(255,248,205));
    }
    private static void Label(SpriteBatch b,Rectangle r,string s,Color tint,bool center=false)
    {
        var font=Game1.smallFont;
        Vector2 size=font.MeasureString(s);
        float z=Math.Min(r.Height/size.Y,r.Width/Math.Max(1,size.X));
        var pos=new Vector2(center?(int)(r.Center.X-size.X*z/2):r.Left,(int)(r.Center.Y-size.Y*z/2));
        b.DrawString(font,s,pos,tint,0,Vector2.Zero,z,SpriteEffects.None,1);
    }
    private static void Icon(SpriteBatch b,ModEntry mod,int i,Rectangle r)=>
        b.Draw(mod.Texture,r,new Rectangle(132+24*(i%5),32+24*(i/5),20,20),Color.White);

    internal static void Entry(SpriteBatch b,ModEntry mod,Rectangle r,bool hover)
    {
        int u=r.Height/21;
        Frame(b,r,u,hover?Honey:Cream);
        Icon(b,mod,11,new Rectangle(r.Left+5*u,r.Top+4*u,13*u,13*u));
        Label(b,new Rectangle(r.Left+20*u,r.Top+5*u,34*u,11*u),"模组设置",Ink,true);
        Label(b,new Rectangle(r.Left+55*u,r.Top+6*u,13*u,9*u),"F2",Detail,true);
    }

    private void Row(SpriteBatch b,int index,int icon,string title,string detail,bool? on)
    {
        var r=Area(index);
        Block(b,r,2*unit,focus==index?Detail:new Color(213,139,68));
        r.Inflate(-unit,-unit);
        Block(b,r,unit,focus==index?Honey:Sky);
        int y=(r.Center.Y-yPositionOnScreen)/unit;
        Icon(b,owner,icon,Rect(13,y-8,16,16));
        if(detail==null)Label(b,Rect(34,y-5,86,10),title,Ink);
        else{
            Label(b,Rect(34,y-10,90,10),title,Ink);
            Label(b,Rect(34,y+1,75,9),detail,Detail);
        }
        string state=on==null?(index==0?"部分开启":index==2?"已暂停":"未安装"):on.Value?"已开启":"已关闭";
        Color color=on==null?Detail:on.Value?Green:Red;
        Label(b,Rect(130,y-5,34,10),state,color,true);
        if(on!=null){
            Block(b,Rect(112,y-5,15,10),unit,Ink);
            Block(b,Rect(113,y-4,13,8),unit,on.Value?new Color(89,161,61):new Color(191,110,71));
            Block(b,Rect(on.Value?119:113,y-4,7,8),unit,new Color(255,239,171));
        }
    }
    public override void draw(SpriteBatch b)
    {
        Layout();
        Bar(b,new Rectangle(0,0,Game1.uiViewport.Width,Game1.uiViewport.Height),Color.Black*.43f);
        Block(b,Rect(1,2,176,PanelHeight),unit*2,Color.Black*.35f);
        Frame(b,Rect(0,0,176,PanelHeight),unit,Cream,true);
        Icon(b,owner,11,Rect(54,9,16,16));
        Label(b,Rect(73,11,50,12),"模组设置",Ink,true);
        Row(b,0,6,"全部模组",null,All?true:!phone&&!fish?false:null);
        Row(b,1,0,"鹈鹕镇随身机",phone?$"{owner.Prefs.OpenKey} 打开手机":"手机与银行均暂停",phone);
        Row(b,2,4,"手机银行",!phone?"请先开启随身机":bank?"存款、贷款与利息结算":"仅查收支，暂停银行结算",phone?bank:null);
        Row(b,3,7,"连续完美钓鱼",!HasFish?"请安装钓鱼模组 1.2.0":fish?"进游戏后按 F6 开始钓鱼":"F6 和手机钓鱼功能已停用",HasFish?fish:null);
        Label(b,Rect(9,142,158,10),failed?"保存失败，请检查模组配置文件":"保存后对所有存档生效，无需重启",failed?Red:Detail,true);
        Frame(b,Area(4),unit,focus==4?Honey:Sky);
        Frame(b,Area(5),unit,focus==5?Honey:new Color(223,238,151));
        Label(b,Rect(12,157,54,11),"取消",Ink,true);
        Label(b,Rect(79,157,84,11),"保存并返回",Green,true);
    }

    private int Hit(int x,int y){
        for(int i=0;i<ControlCount;i++)if(Area(i).Contains(x,y))return i;
        return -1;
    }
    public override void performHoverAction(int x,int y){
        if(x==oldX && y==oldY)return;
        oldX=x;oldY=y;focus=Hit(x,y);
    }
    public override void gameWindowSizeChanged(Rectangle oldBounds,Rectangle newBounds)=>Layout();
    public override bool readyToClose()=>false;
    public override void snapToDefaultClickableComponent()=>focus=0;
    internal void Cancel(){
        if(TitleMenu.subMenu==this)TitleMenu.subMenu=null;
        owner.Sound("bigDeSelect");
    }
    private void Apply()
    {
        bool previous=owner.Prefs.Enabled, previousBank=owner.Prefs.BankEnabled;
        bool savedFish=owner.Fishing?.IsEnabled()==true;
        try{
            if(HasFish && fish!=savedFish)owner.Fishing.SetEnabled(fish);
            owner.Prefs.Enabled=phone;
            owner.Prefs.BankEnabled=bank;
            owner.Save();
        }catch(Exception ex){
            owner.Prefs.Enabled=previous;
            owner.Prefs.BankEnabled=previousBank;
            try{if(HasFish)owner.Fishing.SetEnabled(savedFish);}
            catch(Exception rollback){owner.Monitor.Log(rollback.ToString(),LogLevel.Error);}
            owner.Monitor.Log(ex.ToString(),LogLevel.Error);
            failed=true;return;
        }
        TitleMenu.subMenu=null;
        owner.Sound("coin");
    }
    private void Choose(int i)
    {
        switch(i){
            case 0:bool next=!All;phone=bank=next;fish=HasFish&&next;break;
            case 1:phone=!phone;break;
            case 2:if(!phone)return;bank=!bank;break;
            case 3:if(!HasFish)return;fish=!fish;break;
            case 4:Cancel();return;
            case 5:Apply();return;
            default:return;
        }
        owner.Sound();
    }
    public override void receiveLeftClick(int x,int y,bool playSound=true)=>Choose(Hit(x,y));
    public override void receiveRightClick(int x,int y,bool playSound=true)=>Cancel();
    public override void receiveKeyPress(Keys key)
    {
        switch(key){
            case Keys.Escape:case Keys.F2:Cancel();break;
            case Keys.Up:case Keys.Left:focus=(focus<0?ControlCount-1:(focus+ControlCount-1)%ControlCount);break;
            case Keys.Down:case Keys.Right:case Keys.Tab:focus=(focus+1)%ControlCount;break;
            case Keys.Enter:case Keys.Space:Choose(focus<0?0:focus);break;
        }
    }
    public override void receiveGamePadButton(Buttons button)
    {
        switch(button){
            case Buttons.A:receiveKeyPress(Keys.Enter);break;
            case Buttons.B:Cancel();break;
            case Buttons.DPadLeft:case Buttons.DPadUp:receiveKeyPress(Keys.Up);break;
            case Buttons.DPadRight:case Buttons.DPadDown:receiveKeyPress(Keys.Down);break;
        }
    }
}
