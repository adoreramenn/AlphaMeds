using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.NetworkPackets;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace AlphaMeds;

/// <summary>Inventory: "Use", "Use all" and dropping a med on a body part.</summary>
public class ApplyItemPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        // The overload with a single body part calls this one
        return AccessTools.DeclaredMethod(typeof(PlayerHealthController), nameof(PlayerHealthController.ApplyItem),
            [typeof(Item), typeof(OneAndList<EBodyPart>), typeof(Il2CppSystem.Nullable<float>)]);
    }

    [PatchPrefix]
    public static bool Prefix(PlayerHealthController __instance, Item item, OneAndList<EBodyPart> bodyParts, Il2CppSystem.Nullable<float> amount, ref bool __result)
    {
        try
        {
            Player player = __instance.Player;
            if (!MedManager.Handles(player, item))
            {
                return true;
            }

            // Same check vanilla does first
            if (__instance.TryTriggerTearGasCoughIfNeeded(item))
            {
                __result = false;
                return false;
            }

            var parts = new List<EBodyPart>();
            for (int i = 0; i < bodyParts.Length; i++)
            {
                parts.Add(bodyParts[i]);
            }

            __result = MedManager.Start(player, item, parts, amount);
            return false;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
            __result = false;
            return false;
        }
    }
}

/// <summary>Quick slot keys.</summary>
public class QuickUsePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player), nameof(Player.ApplyQuickUseItem),
            [typeof(Item), typeof(Callback<IHandsController>)]);
    }

    [PatchPrefix]
    public static bool Prefix(Player __instance, Item item, Callback<IHandsController> callback)
    {
        try
        {
            if (!MedManager.Handles(__instance, item))
            {
                return true;
            }

            if (!__instance.ActiveHealthController.TryTriggerTearGasCoughIfNeeded(item))
            {
                MedManager.Start(__instance, item, [EBodyPart.Common], new Il2CppSystem.Nullable<float>());
            }

            // Vanilla answers with an empty result when nothing ends up in your hands
            callback?.Invoke(new Result<IHandsController>());
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
        }

        return false;
    }
}

/// <summary>Keeps "Use" and the body parts available in the UI while another med is running.</summary>
public class ReadyToApplyPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BaseHealthController<ActiveHealthController.Effect>), "ReadyToApplyItem");
    }

    [PatchPrefix]
    public static bool Prefix(BaseHealthController<ActiveHealthController.Effect> __instance, Item item, ref IResult __result)
    {
        // Other health controllers share this code, so only step in when it's needed
        if (!MedManager.AnyActive)
        {
            return true;
        }

        try
        {
            Player player = GamePlayerOwner.MyPlayer;
            if (!MedManager.Handles(player, item) ||
                !MedManager.Same(player.ActiveHealthController, __instance) ||
                !player.ActiveHealthController.IsAlive ||
                MedManager.IsInUse(item))
            {
                return true;
            }

            __result = SuccessfulResult.New;
            return false;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
            return true;
        }
    }
}

/// <summary>
/// A running med stops itself when anything happens to an item that isn't in your hands. That includes a second med.
/// Here it only stops when its own item is moved or dropped.
/// </summary>
public class MedInterruptPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(ActiveHealthController.MedEffect), nameof(ActiveHealthController.MedEffect.ActiveEventsHandler));
    }

    [PatchPrefix]
    public static bool Prefix(ActiveHealthController.MedEffect __instance, ItemEventArgs eventArgs)
    {
        if (!MedManager.IsTracked(__instance))
        {
            return true;
        }

        if (eventArgs is RemoveItemEventArgs && MedManager.Same(eventArgs.Item, __instance.MedItem))
        {
            __instance.ForceResidue();
        }

        return false;
    }
}

/// <summary>
/// Backup for <see cref="MedInterruptPatch"/>, one level deeper. If the game reaches this check without going through
/// the patched handler, meds still don't cancel each other.
/// </summary>
public class MedInterruptCheckPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(MedEffectHelper), nameof(MedEffectHelper.DoesEventStopMedEffect));
    }

    [PatchPrefix]
    public static bool Prefix(ItemEventArgs eventArgs, Item itemInHands, ref bool __result)
    {
        if (!MedManager.AnyActive || !MedManager.IsInLocalHands(itemInHands))
        {
            return true;
        }

        if (eventArgs is RemoveItemEventArgs)
        {
            MedManager.Stop(eventArgs.Item);
        }

        __result = false;
        return false;
    }
}

/// <summary>The action bar shows one med at a time. When that one is done, show the next one that's still running.</summary>
public class ActionBarHandoverPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(UsingPanel), nameof(UsingPanel.OnEffectRemoved));
    }

    [PatchPostfix]
    public static void Postfix(UsingPanel __instance, IHealthEffect effect)
    {
        if (!MedManager.AnyActive || !Plugin.ShowActionBar.Value || __instance._effect != null)
        {
            return;
        }

        var next = MedManager.LatestExcept(effect);
        if (next == null)
        {
            return;
        }

        __instance._effect = next.Cast<IHealthEffect>();
        __instance.ShowPanel(LocalizationExtensions.LocalizedName(next.MedItem), next.CurStateTimeLeft);
    }
}
