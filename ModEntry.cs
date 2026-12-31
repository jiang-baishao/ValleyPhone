using System;
using System.Collections.Generic;
using StardewModdingAPI.Utilities;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace ValleyPhone;

public interface IFishing
{
    bool IsEnabled();
    void SetEnabled(bool enabled);
    bool IsRunning();
    void Toggle();
    int GetReserve();
    int GetLastCast();
    int GetPower();
    void Configure(int reserve, int lastCast, int power);
}

public sealed class Settings
{
    public bool Enabled { get; set; } = true;
    public bool BankEnabled { get; set; } = true;
    public SButton OpenKey { get; set; } = SButton.F5;
    public bool Sounds { get; set; } = true;
    public int Frame { get; set; } = 0;
}

public sealed class ModEntry : Mod
{
    internal IFishing Fishing;
    internal BankService Bank;
    internal bool BankActive => Prefs.Enabled && Prefs.BankEnabled;
    internal readonly PerScreen<HashSet<string>> Likes = new(() => new());
    internal readonly PerScreen<Dictionary<string,string>> Replies = new(() => new());
    private void ResetFeed()
    {
        Likes.ResetAllScreens();
        Replies.ResetAllScreens();
    }
    internal Settings Prefs;
    private Texture2D texture;
    internal Texture2D Texture
    {
        get
        {
            if (texture == null || texture.IsDisposed)
                texture = Art.Create(Game1.graphics.GraphicsDevice, Prefs.Frame);
            return texture;
        }
    }

    public override void Entry(IModHelper helper)
    {
        Prefs = helper.ReadConfig<Settings>();
        Bank = new BankService(helper, Monitor, () => BankActive);
        if (Prefs.OpenKey is not (SButton.F5 or SButton.Tab or SButton.F8 or SButton.P))
            Prefs.OpenKey = SButton.F5;
        Prefs.Frame = Math.Clamp(Prefs.Frame, 0, 2);
        helper.Events.GameLoop.GameLaunched += (_, _) => {
            if (helper.ModRegistry.IsLoaded("Local.PerfectFishing"))
                Fishing = helper.ModRegistry.GetApi<IFishing>("Local.PerfectFishing");
        };
        new TitleSwitch(this).Register(helper);
        helper.Events.Input.ButtonPressed += Button;
        helper.Events.GameLoop.DayStarted += (_, _) => ResetFeed();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => { ResetFeed(); texture?.Dispose(); texture = null; };
    }

    internal void Save(bool redraw = false)
    {
        Helper.WriteConfig(Prefs);
        if (redraw) { texture?.Dispose(); texture = null; }
    }

    internal void Sound(string cue = "smallSelect")
    {
        if (Prefs.Sounds) Game1.playSound(cue);
    }

    private void Button(object sender, ButtonPressedEventArgs e)
    {
        if (!Prefs.Enabled || e.Button != Prefs.OpenKey || !Context.IsWorldReady || Game1.IsChatting) return;
        if (Game1.activeClickableMenu is PhoneMenu phone)
        {
            Helper.Input.Suppress(e.Button);
            phone.Close();
            return;
        }
        if (!Context.IsPlayerFree || Game1.eventUp || Game1.currentMinigame != null ||
            Game1.isWarping || Game1.fadeToBlack || (!Context.CanPlayerMove && Fishing?.IsRunning() != true))
            return;
        Helper.Input.Suppress(e.Button);
        Game1.activeClickableMenu = new PhoneMenu(this);
        Sound("bigSelect");
    }
}
