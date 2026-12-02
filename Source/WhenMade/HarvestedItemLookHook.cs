using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VisualProgression
{
    /// <summary>
    /// Gives what one of the colony's pawns harvests from a plant the look of the colony's age, like a crop's yield, a
    /// tree's wood or chemroot's chemfuel. The game takes the item from the plant, so no bill or job names it. It
    /// tells its quests about each harvested item just before placing it, which is where the item gets its look.
    /// </summary>
    [HarmonyPatch(typeof(QuestManager), nameof(QuestManager.Notify_PlantHarvested))]
    public static class HarvestedItemLookHook
    {
        private const int WarningKey = 0x56504856;

        private static void Postfix(Pawn worker, Thing harvested)
        {
            // The game's own test for whether a harvest is the colony's (it forbids the item otherwise).
            if (worker == null || worker.Faction != Faction.OfPlayer)
            {
                return;
            }
            // An error here would stop the harvest before the item is placed.
            try
            {
                harvested?.TryGetComp<CompAgeLook>()?.ApplyLookForColonyAge();
            }
            catch (Exception e)
            {
                Log.WarningOnce("[Visual Progression] Couldn't give a harvested item its look: " + e, WarningKey);
            }
        }
    }
}
