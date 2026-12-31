using System.Linq;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace ValleyPhone;

internal sealed partial class PhoneMenu
{
    private void OpenNative(IClickableMenu menu)
    {
        menu.exitFunction+=ResumePhone;
        Game1.activeClickableMenu=menu;
    }

    private void ResumePhone()
    {
        // A shop or another mod may have queued its own next menu.
        if(Game1.activeClickableMenu!=null)return;
        Layout();
        selected=-1;
        Refresh();
        Game1.activeClickableMenu=this;
    }

    private sealed class PhoneCalendar : Billboard
    {
        public PhoneCalendar():base(false){}

        public override void receiveLeftClick(int x,int y,bool playSound=true)
        {
            if(!isWithinBounds(x,y) && readyToClose())exitThisMenu(playSound);
            else base.receiveLeftClick(x,y,playSound);
        }
    }

    private sealed class PhoneGameMenu : GameMenu
    {
        public PhoneGameMenu(int tab):base(tab){}

        public override void receiveLeftClick(int x,int y,bool playSound=true)
        {
            // MapPage switches to the previous inventory tab on a miss.
            if(currentTab==mapTab && GetCurrentPage() is MapPage map &&
                !map.points.Values.Any(point=>point.containsPoint(x,y)))
            {
                if(readyToClose())exitThisMenu(playSound);
                return;
            }
            if(currentTab==socialTab && !isWithinBounds(x,y) &&
                !tabs.Any(tab=>tab.containsPoint(x,y)) && readyToClose())
            {
                exitThisMenu(playSound);
                return;
            }
            base.receiveLeftClick(x,y,playSound);
        }

        public override void receiveRightClick(int x,int y,bool playSound=true)
        {
            if(currentTab==mapTab && readyToClose())exitThisMenu(playSound);
            else base.receiveRightClick(x,y,playSound);
        }

        public override void receiveKeyPress(Keys key)
        {
            // GameMenu normally bypasses exitFunction when the menu key is pressed.
            if((currentTab==mapTab || currentTab==socialTab) && readyToClose() &&
               (Game1.options.doesInputListContain(Game1.options.menuButton,key) ||
                (currentTab==mapTab && Game1.options.doesInputListContain(Game1.options.mapButton,key))))
                exitThisMenu();
            else base.receiveKeyPress(key);
        }
    }
}
