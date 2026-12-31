using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ValleyPhone;

// Pixel units. The case, landscape and app sprites share a single point-sampled atlas.
internal sealed class Art
{
    public const int W = 128, H = 206;
    private readonly Color[] pixels = new Color[256 * 256];
    private int ox, oy;
    private const int Ink=0x51272b,Dark=0x803e26,Red=0xc54838,Rose=0xf77858,
        Light=0xffe493,Paper=0xffedbd,White=0xfff9dd,Gold=0xffba36,Amber=0xe47b22,
        Leaf=0x83c840,Pine=0x328558,Shade=0x215550, Mint=0xc5ed6c,
        Blue=0x3581b4,Aqua=0x61c9db,Ice=0xbdf3ec,Plum=0x624379;
    private static Color C(int c) => new((byte)(c>>16),(byte)(c>>8),(byte)c);
    private void R(int x,int y,int w,int h,int c)
    {
        var color=C(c);
        for(int i=0;i<h;i++) Array.Fill(pixels,color,ox+x+256*(oy+y+i),w);
    }
    private void P(int x,int y,int c) => R(x,y,1,1,c);
    private void Box(int x,int y,int w,int h,int c,int d=1)
    {
        for(int i=0;i<h;i++){
            int cut=Math.Max(0,d-Math.Min(i,h-1-i));
            R(x+cut,y+i,w-2*cut,1,c);
        }
    }
    private void Ball(int x,int y,int r,int c)
    {
        for(int i=-r;i<=r;i++){
            int w=(int)Math.Sqrt((r+.35)*(r+.35)-i*i);
            R(x-w,y+i,2*w+1,1,c);
        }
    }
    private void Line(int x,int y,int x2,int y2,int c)
    {
        int n=Math.Max(1,Math.Max(Math.Abs(x-x2),Math.Abs(y-y2)));
        for(int i=0;i<=n;i++)P(x+(x2-x)*i/n,y+(y2-y)*i/n,c);
    }
    private void Star(int x,int y,int c) {R(x-1,y,3,1,c); R(x,y-1,1,3,c);}
    private void Frame(int style)
    {
        int wood=style==1?0x428d80:style==2?0xbc6371:0xc86a32;
        int glint=style==1?0x73b796:style==2?0xe89082:0xf29845;
        int edge=style==1?0x235662:style==2?0x783957:0x903e26;
        Box(0,0,W,H,0x371d26,10);
        Box(1,1,126,203,Dark,9);
        Box(2,2,124,200,edge,8);
        Box(3,2,122,198,glint,7);
        Box(4,4,120,195,wood,6);
        R(10,2,108,1,Light); R(3,10,1,181,Light);
        R(124,10,1,181,edge); R(9,199,110,1,edge);
        var rng=new Random(729);
        for(int i=0;i<125;i++) {
            int y=rng.Next(5,198),x=rng.Next(5,111);
            R(x,y,rng.Next(2,12),1,i%3==0?edge:glint);
        }
        foreach(int x in new[]{5,121}) for(int i=0;i<9;i++)
            R(x,rng.Next(14,172),1,rng.Next(3,15),i%2==0?glint:edge);
        // Brass inset and bevel.
        Box(6,14,116,174,Light,5); Box(6,13,116,174,edge,5);
        Box(7,14,114,172,Ink,4); Box(8,15,112,170,Amber,3);
        Box(9,16,110,168,Paper,2); R(9,51,110,132,Paper);
        R(9,53,1,128,0xe9b56e);R(118,53,1,128,0xe9b56e);
        for(int i=0;i<88;i++)P(rng.Next(11,117),rng.Next(55,182),i%2==0?0xf9dba1:0xfff6d1);
        R(11,183,106,1,0xe4ae60);
        for(int i=0;i<2;i++)foreach(int x in new[]{11,116}) {
            int y=i==0?8:193;
            Ball(x,y,3,edge);Ball(x,y,2,Gold);P(x-1,y-1,White);R(x-1,y,3,1,Dark);
        }
        // Recessed speaker, tiny jewel, home button and brass return arrow.
        Box(48,5,32,6,Light,2);Box(48,5,32,5,edge,2);Box(49,6,30,3,Ink);
        for(int i=51;i<78;i+=3)P(i,7,wood);
        Ball(86,7,3,Ink);Ball(86,7,2,Pine);Star(85,6,Mint);
        Box(50,187,28,14,Ink,5);Box(51,188,26,12,Dark,4);
        Box(52,188,24,10,Gold,4);Box(53,188,22,8,Light,3);
        R(63,192,2,5,Shade);Box(58,190,5,4,Shade);R(60,192,3,3,Shade);
        Box(65,189,5,5,Shade);R(65,192,3,3,Shade);R(66,190,3,2,Leaf);
        R(59,191,3,1,Leaf);R(65,192,2,1,Pine);P(68,190,Mint);
        for(int i=0;i<2;i++){
            int col=i==0?edge:Light;
            for(int j=-3;j<=3;j++)R(25+Math.Abs(j),193+j-i,2,1,col);
            R(27,193-i,7,2,col);R(33,194-i,2,3,col);
        }
        for(int i=-3;i<=3;i++) {
            R(96+i,194+i,2,2,edge);R(96-i,194+i,2,2,edge);
        }
        for(int i=-3;i<=3;i++) {
            R(96+i,192+i,2,2,Light);R(96-i,192+i,2,2,Light);
        }
        // Open page background and focus tiles.
        ox=132;oy=0;
        Box(0,0,32,30,0xd59248,3); Box(1,1,30,28,0xffcc64,2);
        Box(2,2,28,25,0xffdf87,2);R(4,1,24,1,White);
        ox=166;Box(0,0,32,30,0xf8d79a,3);
        ox=200;Box(0,0,32,30,0xecba78,3);
        Box(1,1,30,28,0xfff3cc,2);R(3,1,26,1,White);
        ox=oy=0;
    }

    private void View(int season)
    {
        ox=132;oy=130+season*30;
        int grass=new[]{0x8bc946,0x64b856,0xea9138,0xcaecfa}[season];
        int ridge=new[]{0x4c9c4e,0x318c67,0xb8612b,0x689abc}[season];
        int pine=new[]{0x206b4e,0x175949,0x78402f,0x396082}[season];
        int tip=new[]{0x469647,0x268565,0xca4f22,0x95c7e7}[season];
        R(0,0,110,29,0x6fc7ef);R(0,5,110,23,0x89d9f6);R(0,10,110,17,0xa7e5f5);
        R(0,14,110,12,0xd0f4ef);
        foreach(int x in new[]{2,42,81}){
            int y=4+x%5;
            Box(x,y,26,3,White);Box(x+4,y-2,16,3,White);
            Box(x+9,y-4,8,4,White);R(x+2,y+3,17,1,0xc9f4fb);
        }
        foreach(int x in new[]{13,27,67,80,97}){
            int h=12+x%7;
            for(int i=0;i<=h;i++){
                int l=Math.Max(0,x-i),r=Math.Min(109,x+i);
                R(l,23-h+i,r-l+1,1,0x6687b4);
                R(l,23-h+i,x-l+1,1,0x92b6d3);
                if(i<4)R(l,23-h+i,r-l+1,1,White);
            }
            P(x-2,27-h,White);P(x+3,27-h,White);
        }
        for(int x=0;x<110;x++){
            int y=18+(int)(3*Math.Sin(.12*x));
            R(x,y,1,27-y,ridge); R(x,y,1,1,grass);
            y=22+(int)(2*Math.Sin(.09*x+1));
            R(x,y,1,28-y,grass);
        }
        // River, red roof, fence and trees.
        for(int i=0;i<9;i++){
            int x=47+(int)(Math.Sin(i*.53)*6);
            R(x,19+i,2+i*2,1,Blue);R(x+1,19+i,i*2+1,1,Aqua);
            if(i%3==2)R(x+2,19+i,i,1,Ice);
        }
        R(71,19,28,1,Dark);R(71,21,28,1,Dark);
        for(int x=73;x<99;x+=5) {R(x,18,2,6,Dark);R(x,18,1,5,Light);}
        R(73,11,15,12,Ink);R(74,13,13,9,Light);R(76,17,4,6,Dark);
        R(82,17,4,4,Amber);R(83,17,2,3,White);
        R(84,7,3,5,Ink);R(85,7,1,3,Red);Box(86,4,4,2,White);Box(89,2,4,2,White);
        for(int i=0;i<7;i++){
            R(77-i,9+i,7+i*2,1,Ink);
            if(i>0)R(78-i,9+i,5+i*2,1,i==1?Rose:i==6?0x992e29:Red);
        }
        foreach(int x in new[]{4,11,18,26,33,66,95,101,105}){
            int h=17-x%9,y=24-x%3;
            R(x-1,y-5,2,6,Dark);
            for(int i=0;i<h-1;i++){
                int w=Math.Min(4,(i%4+i/4+1)/2);
                R(x-w,y-h+i,2*w+1,1,pine);R(x-w,y-h+i,w+1,1,tip);
            }
        }
        for(int x=2;x<109;x+=7) {P(x,24+x%3,White);P(x-1,25+x%3,ridge);}
        R(0,28,110,1,Dark);R(0,27,110,1,ridge);
        ox=oy=0;
    }

    private void Icons()
    {
        for(int k=0;k<12;k++) {
            ox=132+k%5*24;oy=32+k/5*24;
            switch(k) {
                case 0: // A letter with a ruby seal
                    Box(0,3,20,15,Ink,2);R(1,4,18,13,Amber);R(2,5,16,10,Light);
                    R(0,5,1,11,Ink);R(19,5,1,11,Ink);Line(1,16,9,9,Dark);Line(18,16,10,9,Dark);
                    for(int i=0;i<8;i++){R(1+i,4+i,18-i*2,2,Dark);R(1+i,4+i,18-i*2,1,White);}
                    Ball(10,11,3,Ink);Ball(10,11,2,Red);P(9,10,White);break;
                case 1: // Instant camera
                    Box(1,4,18,14,Ink,2);Box(2,5,16,11,0xa45346);
                    R(2,6,16,4,Light);R(4,2,5,3,Ink);R(5,2,3,2,Rose);
                    Box(11,2,5,3,Ink);R(12,3,3,2,White);
                    Ball(10,11,5,Ink);Ball(10,11,4,White);Ball(10,11,3,Plum);Ball(10,11,2,Blue);
                    Star(9,10,Ice);R(3,6,3,2,Red);break;
                case 2: // Folded map with marker
                    for(int x=1;x<19;x++){
                        int y=2+Math.Abs((x+1)%12-6)/2;
                        R(x,y,1,15,Ink); if(x>1&&x<18)R(x,y+1,1,13,x>6&&x<13?Gold:Light);
                        if(x>1&&x<18)R(x,y+7+x%3/2,1,3,Aqua);
                    }
                    Box(4,6,4,4,Leaf);R(5,6,2,3,Pine);Ball(13,5,5,Ink);Ball(13,5,4,Red);
                    for(int i=0;i<5;i++)R(9+i,8+i,9-2*i,1,i==4?Ink:Red);
                    Ball(13,5,2,White);break;
                case 3: // Market stall
                    R(3,7,14,12,Ink);R(4,8,12,10,Amber);R(5,9,10,5,Dark);
                    R(2,13,16,3,Ink);R(3,13,14,2,Light);
                    for(int i=0;i<6;i++)R(Math.Max(0,4-i),2+i,Math.Min(20,12+2*i),1,Ink);
                    for(int i=0;i<5;i++){
                        int x=1+i*4; int col=i%2==0?Red:White;
                        Box(x,6,i==4?2:4,4,Ink);R(x,6,i==4?2:3,3,col);
                        Line(5+i*2,3,x,6,col);Line(6+i*2,3,x+1,6,col);Line(6+i*2,3,x+2,6,col);
                    }
                    R(5,3,10,1,Rose);Ball(7,12,2,Leaf);Ball(12,12,2,Rose);break;
                case 4: // Purse
                    Box(5,1,10,5,Ink);R(6,2,8,2,Gold);R(8,3,2,2,Amber);
                    Box(2,6,16,13,Ink,4);Box(3,7,14,11,Amber,3);Box(4,7,11,9,Gold,3);
                    R(6,5,8,2,Dark);R(6,5,7,1,Red);
                    Ball(10,12,4,Dark);Ball(10,12,3,Light);
                    R(8,10,5,1,Amber);R(8,12,5,1,Amber);R(10,10,1,5,Amber);Star(16,6,White);break;
                case 5: // Chest
                    Box(1,3,18,15,Ink,2);Box(2,4,16,5,Amber);R(2,10,16,7,Dark);
                    R(2,11,16,2,0xc66a2a);R(2,14,16,2,0xb05722);R(3,4,14,1,Light);
                    foreach(int x in new[]{3,14}){R(x,4,3,13,Ink);R(x+1,4,1,12,Gold);}
                    R(1,9,18,1,Ink);Box(7,8,6,6,Ink);R(8,9,4,4,Gold);R(9,9,2,1,Light);R(10,11,1,2,Ink);break;
                case 6: // Seedling
                    Box(2,13,16,6,Ink,2);Box(3,14,14,4,Dark);R(5,14,8,1,Amber);R(6,16,2,1,Amber);
                    R(9,6,3,10,Shade);R(10,8,1,7,Leaf);
                    for(int i=0;i<2;i++){
                        int x=i*10,y=i==0?5:1;
                        Box(x,y,10,8,Shade,2);Box(x+1,y+1,8,6,Pine);Box(x+1,y+1,7,4,Leaf);
                        R(x+2,y+1,5,1,Mint);
                        Line(x+(i==0?3:6),y+3,i==0?9:10,y+7,Shade);
                    }break;
                case 7: // Trout
                    for(int i=0;i<10;i++){
                        int w=Math.Abs(5-i);
                        R(1,5+i,7-w,1,Ink);if(w<5)R(2,5+i,5-w,1,Blue);
                    }
                    Box(8,2,6,5,Ink);R(9,3,4,3,Aqua);Box(8,13,5,5,Ink);R(9,14,3,3,Blue);
                    Box(4,4,16,12,Ink,4);Box(5,5,14,10,Blue,3);Box(6,7,13,7,Aqua,2);
                    R(8,12,9,2,Ice);R(5,9,7,1,0xf99572);R(13,7,1,6,Blue);
                    Ball(16,9,2,White);Ball(16,9,1,Ink);P(16,8,White);R(17,12,2,1,Ink);
                    P(8,6,Ice);P(10,7,Ice);P(11,5,Ice);break;
                case 8: // Produce
                    Box(4,6,13,13,Ink,4);Box(5,7,11,11,Red,3);Box(6,7,9,8,Rose,3);
                    R(7,9,2,3,White);Line(10,7,12,1,Ink);Line(9,6,11,1,Dark);
                    Box(3,1,7,5,Shade);Box(4,2,5,3,Leaf);R(5,2,2,1,Mint);
                    Ball(15,14,4,Ink);Ball(15,14,3,Gold);R(14,12,2,4,Amber);Star(15,12,White);break;
                case 9: // Heart
                    R(4,6,12,4,Red);for(int i=0;i<2;i++){int x=5+9*i;Ball(x,7,5,Ink);Ball(x,7,4,Red);}
                    for(int i=0;i<10;i++){
                        R(i,9+i,20-2*i,1,Ink);
                        if(i<9)R(i+1,9+i,18-2*i,1,i<5?Rose:Red);
                    }
                    R(7,7,6,4,Rose);Box(2,4,7,6,Rose,2);Box(11,4,7,6,Rose,2);Star(5,6,White);P(14,4,White);break;
                case 10: // Calendar
                    Box(1,3,18,16,Ink,2);R(2,5,16,12,Light);R(2,4,16,4,Red);R(3,8,14,8,White);
                    foreach(int x in new[]{5,13}){R(x,1,3,5,Ink);R(x+1,2,1,3,Ice);}
                    for(int i=0;i<6;i++)R(4+4*(i%3),9+4*(i/3),3,2,i==4?Red:Dark);break;
                case 11: // Cogwheel
                    for(int j=0;j<2;j++){
                        int s=j==0?0:1,c=j==0?Ink:0x8795a7;
                        R(7+s,s,6-2*s,20-2*s,c);R(s,7+s,20-2*s,6-2*s,c);
                        for(int i=0;i<4;i++)Box(2+i%2*10+s,2+i/2*10+s,6-2*s,6-2*s,c);
                        Ball(10,10,8-s,c);
                    }
                    Ball(10,10,6,Ice);Ball(10,10,5,0x7886a2);Ball(10,10,4,Ink);Ball(10,10,3,Gold);
                    Ball(10,10,2,Amber);P(9,9,Light);R(8,1,4,1,White);break;
            }
        }
    }
    public static Color[] Render(int frame)
    {
        var a=new Art();a.Frame(frame);for(int i=0;i<4;i++)a.View(i);a.Icons();return a.pixels;
    }
    public static Texture2D Create(GraphicsDevice device,int frame)
    {
        var result=new Texture2D(device,256,256);
        result.SetData(Render(frame));return result;
    }
}
