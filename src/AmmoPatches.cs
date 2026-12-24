using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace AlphaMeds;

/// <summary>
/// Loading a magazine in raid. The game puts in one round, waits, and repeats. This only removes the wait, so ammo
/// checks, stack counts and Mag Drills experience still go through the game's own code.
/// </summary>
public class InstantLoadPatch : ModulePatch
{
    // Not LoadProcess, which does the actual work: the game inlined it, so a patch there never runs
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(Player.PlayerInventoryController.LoadMagazineProcess),
            nameof(Player.PlayerInventoryController.LoadMagazineProcess.Start));
    }

    [PatchPrefix]
    public static void Prefix(Player.PlayerInventoryController.LoadMagazineProcess __instance)
    {
        try
        {
            if (!Plugin.InstantAmmo.Value || !IsLocalPlayers(__instance._inventoryController))
            {
                return;
            }

            // The elite flag only recalculates the wait after each round. The load speed is left alone, because the
            // progress ring uses it.
            __instance._elite = false;
            __instance._cooldown = 0f;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
        }
    }

    public static bool IsLocalPlayers(InventoryController controller)
    {
        Player player = GamePlayerOwner.MyPlayer;
        return player != null && MedManager.Same(controller, player.InventoryController);
    }
}

/// <summary>Unloading a magazine in raid. Same loop as loading, one round at a time.</summary>
public class InstantUnloadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(Player.PlayerInventoryController.UnloadMagazineProcess),
            nameof(Player.PlayerInventoryController.UnloadMagazineProcess.Start));
    }

    [PatchPrefix]
    public static void Prefix(Player.PlayerInventoryController.UnloadMagazineProcess __instance)
    {
        try
        {
            if (!Plugin.InstantUnload.Value || !InstantLoadPatch.IsLocalPlayers(__instance._inventoryController))
            {
                return;
            }

            // The elite flag only recalculates the wait after each round. The unload speed is left alone, because
            // the progress ring uses it each time the rounds go to a new stack.
            __instance._elite = false;
            __instance._cooldown = 0f;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
        }
    }
}

/// <summary>Every round plays a sound. Without the wait they'd all play at once, so keep one per frame.</summary>
public class LoadSoundPatch : ModulePatch
{
    private static int _lastFrame = -1;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(GUISounds), nameof(GUISounds.PlayUILoadSound));
    }

    [PatchPrefix]
    public static bool Prefix()
    {
        if (!Plugin.InstantAmmo.Value)
        {
            return true;
        }

        int frame = Time.frameCount;
        if (frame == _lastFrame)
        {
            return false;
        }

        _lastFrame = frame;
        return true;
    }
}

/// <summary>Same as <see cref="LoadSoundPatch"/>, for unloading.</summary>
public class UnloadSoundPatch : ModulePatch
{
    private static int _lastFrame = -1;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(GUISounds), nameof(GUISounds.PlayUIUnloadSound));
    }

    [PatchPrefix]
    public static bool Prefix()
    {
        if (!Plugin.InstantUnload.Value)
        {
            return true;
        }

        int frame = Time.frameCount;
        if (frame == _lastFrame)
        {
            return false;
        }

        _lastFrame = frame;
        return true;
    }
}
