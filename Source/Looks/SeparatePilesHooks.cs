using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VisualProgression
{
    /// <summary>
    /// Keeps the game from losing items when two piles of the same item don't stack, as piles with different looks
    /// don't. The game gathers several piles for one delivery by their type alone, and its pickup splits the amount off
    /// a pile before it knows whether the pawn's hands can take it.
    /// </summary>
    public static class SeparatePilesHooks
    {
        /// <summary>
        /// A pawn whose hands can't take any of a pile takes none of it. The game reports the same result itself, but
        /// only after splitting the amount off the pile, and then never puts it back.
        /// </summary>
        [HarmonyPatch(typeof(Pawn_CarryTracker), nameof(Pawn_CarryTracker.TryStartCarry), new[] { typeof(Thing), typeof(int), typeof(bool) })]
        public static class PickingUp
        {
            // Last, so other mods' prefixes see the pickup as they do without this.
            [HarmonyPriority(Priority.Last)]
            private static bool Prefix(Pawn_CarryTracker __instance, Thing item, ref int __result)
            {
                if (item == null || __instance.CarriedThing == null || __instance.innerContainer.CanAcceptAnyOf(item))
                {
                    return true;
                }
                __result = 0;
                return false;
            }
        }

        /// <summary>
        /// A builder's delivery job lists only the nearby piles that stack with its first pile. The rest wait for a
        /// later trip.
        /// </summary>
        [HarmonyPatch(typeof(WorkGiver_ConstructDeliverResources), "FindAvailableNearbyResources")]
        public static class DeliveryPiles
        {
            private static void Postfix(Thing firstFoundResource, Pawn pawn, ref int resTotalAvailable, List<Thing> ___resourcesAvailable)
            {
                if (___resourcesAvailable.Count < 2)
                {
                    return;
                }
                int removed = ___resourcesAvailable.RemoveAll(pile => pile != firstFoundResource && !pile.CanStackWith(firstFoundResource));
                if (removed == 0)
                {
                    return;
                }
                int available = 0;
                foreach (Thing pile in ___resourcesAvailable)
                {
                    available += pile.stackCount;
                }
                resTotalAvailable = Mathf.Min(available, pawn.carryTracker.MaxStackSpaceEver(firstFoundResource.def));
            }
        }
    }
}
