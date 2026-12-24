using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;

namespace AlphaMeds;

[BepInPlugin("com.ramen.alphameds", "Alpha Meds", "1.2.1")]
[BepInDependency("com.sptushonka.core")]
public class Plugin : BasePlugin
{
    public static ManualLogSource LogSource;

    public static ConfigEntry<bool> Enabled;
    public static ConfigEntry<bool> ShowActionBar;
    public static ConfigEntry<bool> OnePerBodyPart;
    public static ConfigEntry<bool> FreeMovement;
    public static ConfigEntry<bool> InstantFood;
    public static ConfigEntry<bool> InstantAmmo;
    public static ConfigEntry<bool> InstantUnload;

    public override void Load()
    {
        LogSource = Log;
        Il2CppInjection.RegisterAll(typeof(Plugin).Assembly, Log);

        Enabled = Config.Bind("Alpha Meds", "Enabled", true,
            "Use meds without the hands animation, and several at once.");
        ShowActionBar = Config.Bind("Alpha Meds", "Show action bar", true,
            "Show the progress bar while a med is being used.");
        OnePerBodyPart = Config.Bind("Alpha Meds", "One med per body part", true,
            "Like the alpha: two meds can't treat the same body part at once. Painkillers and stims are not limited.");
        FreeMovement = Config.Bind("Alpha Meds", "Free movement", true,
            "Surgery kits and splints don't stop you from moving while they are being used.");
        InstantFood = Config.Bind("Alpha Meds", "Food and drink too", false,
            "Also skip the animation for food and drinks.");
        InstantAmmo = Config.Bind("Ammo", "Instant magazine loading", true,
            "Loading rounds into a magazine in raid takes no time.");
        InstantUnload = Config.Bind("Ammo", "Instant magazine unloading", true,
            "Unloading a magazine in raid takes no time.");

        // Each patch on its own, so one failure doesn't take the others down
        Enable(new ApplyItemPatch());
        Enable(new QuickUsePatch());
        Enable(new ReadyToApplyPatch());
        Enable(new MedInterruptPatch());
        Enable(new MedInterruptCheckPatch());
        Enable(new ActionBarHandoverPatch());
        Enable(new InstantLoadPatch());
        Enable(new LoadSoundPatch());
        Enable(new InstantUnloadPatch());
        Enable(new UnloadSoundPatch());

        AddComponent<MedRunner>();
        Log.LogInfo("Alpha Meds loaded");
    }

    private void Enable(ModulePatch patch)
    {
        try
        {
            patch.Enable();
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to enable {patch.GetType().Name}: {ex}");
        }
    }
}
