using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.UI;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using MedEffect = EFT.HealthSystem.ActiveHealthController.MedEffect;

namespace AlphaMeds;

/// <summary>
/// Starts med effects directly on the health system and keeps track of them.
/// In vanilla the effect does all the work too (healing, using up and removing the item);
/// the item in your hands and its animation only wait for it.
/// </summary>
public static class MedManager
{
    private class ActiveMed
    {
        public Player Player;
        public Item Item;
        public MedEffect Effect;
        public Queue<EBodyPart> NextParts;

        public bool Running => Effect.State != EEffectState.Residued && Effect.State != EEffectState.Removed;
    }

    private static readonly List<ActiveMed> Active = [];

    public static bool AnyActive => Active.Count > 0;

    public static bool Same(Il2CppObjectBase left, Il2CppObjectBase right)
    {
        return left != null && right != null && left.Pointer == right.Pointer;
    }

    /// <summary>Only the local player's meds are changed. Bots keep their animations.</summary>
    public static bool Handles(Player player, Item item)
    {
        return Plugin.Enabled.Value &&
            player != null &&
            player.IsYourPlayer &&
            player.ActiveHealthController != null &&
            // Something is already being used the vanilla way, such as food
            player.HandsController is not Player.MedsController &&
            (item is Meds || (Plugin.InstantFood.Value && item is FoodDrink));
    }

    public static bool IsInUse(Item item) => Active.Any(med => med.Running && Same(med.Item, item));

    public static bool IsTracked(MedEffect effect) => Active.Any(med => Same(med.Effect, effect));

    /// <summary>Whether this is what the local player is holding, including nothing at all.</summary>
    public static bool IsInLocalHands(Item item)
    {
        Player player = Active[0].Player;
        Item held = player != null ? player.InventoryController?.ItemInHands : null;
        return item == null ? held == null : Same(item, held);
    }

    /// <summary>Stops the running med that uses this item, if there is one.</summary>
    public static void Stop(Item item)
    {
        Active.FirstOrDefault(med => med.Running && Same(med.Item, item))?.Effect.ForceResidue();
    }

    /// <summary>The most recently started med that is still running, other than the given one.</summary>
    public static MedEffect LatestExcept(IHealthEffect effect)
    {
        var other = effect as Il2CppObjectBase;
        return Active.LastOrDefault(med => med.Effect.State == EEffectState.Started && !Same(med.Effect, other))?.Effect;
    }

    public static bool Start(Player player, Item item, IEnumerable<EBodyPart> parts, Il2CppSystem.Nullable<float> amount)
    {
        if (IsInUse(item))
        {
            return false;
        }

        ActiveHealthController health = player.ActiveHealthController;
        EFTHardSettings.Instance.MED_EFFECT_USING_PANEL = Plugin.ShowActionBar.Value;

        using var hidden = new HideRunningMeds();

        var queue = new Queue<EBodyPart>(Resolve(health, item, parts));
        while (queue.Count > 0)
        {
            EBodyPart part = queue.Dequeue();
            if (IsBusy(item, part) || !health.CanApplyItem(item, part))
            {
                continue;
            }

            MedEffect effect = (health.DoMedEffect(item, part, amount) as Il2CppObjectBase)?.TryCast<MedEffect>();
            if (effect == null)
            {
                continue;
            }

            Active.Add(new ActiveMed { Player = player, Item = item, Effect = effect, NextParts = queue });
            ReleaseHands(player, item);

            if (Singleton<GUISounds>.Instantiated)
            {
                Singleton<GUISounds>.Instance.PlayItemSound(item.ItemSound, EInventorySoundType.use, false);
            }

            return true;
        }

        return false;
    }

    public static void Update()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            ActiveMed med = Active[i];

            // Left the raid, or died
            if (med.Player == null || med.Player.ActiveHealthController == null || !med.Player.ActiveHealthController.IsAlive)
            {
                Active.RemoveAt(i);
                continue;
            }

            if (med.Running)
            {
                KeepMoving(med.Player);
                continue;
            }

            Active.RemoveAt(i);

            // "Use all" goes on to the next body part, as long as the item has something left
            bool interrupted = med.Effect._interrupted || med.Effect._wasInterrupted;
            if (!interrupted && med.NextParts.Count > 0 && med.Item.CurrentAddress != null)
            {
                Start(med.Player, med.Item, med.NextParts.ToArray(), new Il2CppSystem.Nullable<float>());
            }
        }
    }

    /// <summary>Turns "wherever it's needed" into body parts that aren't being treated yet.</summary>
    private static List<EBodyPart> Resolve(ActiveHealthController health, Item item, IEnumerable<EBodyPart> parts)
    {
        List<EBodyPart> requested = parts.ToList();
        if (requested.Count == 0)
        {
            requested.Add(EBodyPart.Common);
        }

        if (requested.Count > 1 || requested[0] != EBodyPart.Common || !IsLimitedToBodyPart(item))
        {
            return requested;
        }

        var priority = health.BodyPartsPriority(item, false);
        for (int i = 0; i < priority.Length; i++)
        {
            EBodyPart part = priority[i];
            if (part == EBodyPart.Common || (!IsBusy(item, part) && health.CanApplyItem(item, part)))
            {
                // One use treats one body part
                return [part];
            }
        }

        return [];
    }

    private static bool IsLimitedToBodyPart(Item item)
    {
        return item is Meds && item is not Drugs && item is not Stimulator;
    }

    private static bool IsBusy(Item item, EBodyPart part)
    {
        return Plugin.OnePerBodyPart.Value &&
            part != EBodyPart.Common &&
            IsLimitedToBodyPart(item) &&
            Active.Any(med => med.Running && IsLimitedToBodyPart(med.Item) && med.Effect.BodyPart == part);
    }

    /// <summary>
    /// The effect marks its item as busy in your hands, which blocks reloading, vaulting and other meds.
    /// The game ignores marks that are out of date, and still cleans this one up when the med is done.
    /// </summary>
    private static void ReleaseHands(Player player, Item item)
    {
        var events = player.InventoryController?.ActiveEvents;
        if (events == null)
        {
            return;
        }

        for (int i = 0; i < events.Count; i++)
        {
            if (events[i] is DrainItemEventArgs drain && Same(drain.Item, item))
            {
                drain._creationTimes = 0;
                drain._timeoutForOutdate = 0;
            }
        }
    }

    private static void KeepMoving(Player player)
    {
        MovementContext movement = player.MovementContext;
        if (!Plugin.FreeMovement.Value || movement == null)
        {
            return;
        }

        if (movement.PhysicalConditionIs(EPhysicalCondition.HealingLegs))
        {
            movement.SetPhysicalCondition(EPhysicalCondition.HealingLegs, false);
        }

        if (movement.PhysicalConditionIs(EPhysicalCondition.UsingMeds))
        {
            movement.SetPhysicalCondition(EPhysicalCondition.UsingMeds, false);
        }
    }

    /// <summary>
    /// The game won't start a med while another one is active. This hides the running ones for the length of one call,
    /// without raising any events.
    /// </summary>
    private sealed class HideRunningMeds : IDisposable
    {
        private readonly List<MedEffect> _hidden = [];

        public HideRunningMeds()
        {
            foreach (ActiveMed med in Active)
            {
                if (med.Effect.State == EEffectState.Started)
                {
                    med.Effect._State_k__BackingField = EEffectState.Paused;
                    _hidden.Add(med.Effect);
                }
            }
        }

        public void Dispose()
        {
            foreach (MedEffect effect in _hidden)
            {
                if (effect._State_k__BackingField == EEffectState.Paused)
                {
                    effect._State_k__BackingField = EEffectState.Started;
                }
            }
        }
    }
}

public class MedRunner : MonoBehaviour
{
    public MedRunner(IntPtr pointer) : base(pointer)
    {
    }

    public void Update()
    {
        if (!MedManager.AnyActive)
        {
            return;
        }

        MedManager.Update();
    }
}
