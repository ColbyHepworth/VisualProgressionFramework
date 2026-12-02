using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VisualProgression
{
    /// <summary>
    /// Gives items a surgery produces, like hemogen packs and ova, items gathered from an animal, like milk, wool and a
    /// boomalope's chemfuel, items the colony mines or deep drills, items the colony's Vanilla Expanded Framework
    /// processors put out, and items a colonist's job makes by name (found by
    /// <see cref="JobProductLookHook"/>) the look of the colony's age. They all make and place their items themselves
    /// instead of going through a bill's crafting step, so an item gets its look as it's made, before it can join a
    /// stack on the ground. A harvested organ gets the colony's age too. An implant removed from a body gets the age of
    /// the patient's faction, since it came from them.
    /// </summary>
    public static class MadeItemLookHook
    {
        private const int WarningKey = 0x56504735;
        private static bool makingProducts;
        private static bool notFromABody;
        private static Faction surgeryPatientFaction;
        private static HashSet<ThingDef> implants;

        [HarmonyPatch(typeof(Bill_Medical), nameof(Bill_Medical.Notify_IterationCompleted))]
        public static class DuringSurgery
        {
            // Read before the operation runs, since it can kill the patient.
            private static void Prefix(Bill_Medical __instance, out (bool makingProducts, Faction patientFaction) __state)
            {
                __state = (makingProducts, surgeryPatientFaction);
                makingProducts = true;
                surgeryPatientFaction = __instance.GiverPawn?.Faction;
            }

            private static void Finalizer((bool makingProducts, Faction patientFaction) __state)
            {
                makingProducts = __state.makingProducts;
                surgeryPatientFaction = __state.patientFaction;
            }
        }

        /// <summary>The game's milking and shearing, and mods' that build on it, gather through this one method.</summary>
        [HarmonyPatch(typeof(CompHasGatherableBodyResource), nameof(CompHasGatherableBodyResource.Gathered))]
        public static class DuringGathering
        {
            private static void Prefix(out bool __state)
            {
                __state = makingProducts;
                makingProducts = true;
            }

            private static void Finalizer(bool __state)
            {
                makingProducts = __state;
            }
        }

        /// <summary>
        /// Animals from Vanilla Expanded mods (and others using its animal products) are gathered by its own job, which
        /// skips <see cref="CompHasGatherableBodyResource.Gathered"/>.
        /// </summary>
        [HarmonyPatch]
        public static class DuringExpandedGathering
        {
            private static bool Prepare()
            {
                return ModsConfig.IsActive("OskarPotocki.VanillaFactionsExpanded.Core") && TargetMethod() != null;
            }

            private static MethodBase TargetMethod()
            {
                return AccessTools.Method("VEF.AnimalBehaviours.CompAnimalProduct:InformGathered");
            }

            private static void Prefix(out bool __state)
            {
                __state = makingProducts;
                makingProducts = true;
            }

            private static void Finalizer(bool __state)
            {
                makingProducts = __state;
            }
        }

        /// <summary>
        /// What one of the colony's Vanilla Expanded Framework processors puts out, like a stew pot's stews or a
        /// cheese press's cheese. The processor makes and places each result itself, on its own tick or when a pawn
        /// empties it.
        /// </summary>
        [HarmonyPatch]
        public static class DuringProcessing
        {
            private static bool Prepare()
            {
                if (!ModsConfig.IsActive("OskarPotocki.VanillaFactionsExpanded.Core"))
                {
                    return false;
                }
                if (TargetMethod() == null)
                {
                    Log.Warning("[Visual Progression] Couldn't find Vanilla Expanded Framework's processor code, so what its processors make keeps its normal art.");
                    return false;
                }
                return true;
            }

            private static MethodBase TargetMethod()
            {
                return AccessTools.Method("PipeSystem.Process:TrySpawnAtCell");
            }

            private static void Prefix(ThingWithComps ___parent, out (bool makingProducts, bool notFromABody) __state)
            {
                __state = (makingProducts, notFromABody);
                if (___parent != null && ___parent.Faction == Faction.OfPlayer)
                {
                    makingProducts = true;
                    notFromABody = true;
                }
            }

            private static void Finalizer((bool makingProducts, bool notFromABody) __state)
            {
                makingProducts = __state.makingProducts;
                notFromABody = __state.notFromABody;
            }
        }

        /// <summary>
        /// What a rock drops when one of the colony's pawns mines it. Rock broken any other way, by an explosion or
        /// another faction's pawn, drops items with their normal art.
        /// </summary>
        [HarmonyPatch(typeof(Mineable), "TrySpawnYield", new[] { typeof(Map), typeof(bool), typeof(Pawn) })]
        public static class DuringMining
        {
            // First, so the mark also covers what other mods add to the yield in their own patches here.
            [HarmonyPriority(Priority.First)]
            private static void Prefix(Pawn pawn, out (bool makingProducts, bool notFromABody) __state)
            {
                __state = (makingProducts, notFromABody);
                if (IsColonys(pawn))
                {
                    makingProducts = true;
                    notFromABody = true;
                }
            }

            private static void Finalizer((bool makingProducts, bool notFromABody) __state)
            {
                makingProducts = __state.makingProducts;
                notFromABody = __state.notFromABody;
            }
        }

        /// <summary>What a deep drill brings up when one of the colony's pawns works it.</summary>
        [HarmonyPatch(typeof(CompDeepDrill), "TryProducePortion")]
        public static class DuringDeepDrilling
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(Pawn driller, out (bool makingProducts, bool notFromABody) __state)
            {
                __state = (makingProducts, notFromABody);
                if (IsColonys(driller))
                {
                    makingProducts = true;
                    notFromABody = true;
                }
            }

            private static void Finalizer((bool makingProducts, bool notFromABody) __state)
            {
                makingProducts = __state.makingProducts;
                notFromABody = __state.notFromABody;
            }
        }

        // The game's own test for whether mined ore is the colony's (Mineable.TrySpawnYield forbids it otherwise).
        private static bool IsColonys(Pawn miner)
        {
            return miner != null && miner.Faction == Faction.OfPlayer;
        }

        [HarmonyPatch(typeof(ThingMaker), nameof(ThingMaker.MakeThing))]
        public static class MadeItem
        {
            private static void Postfix(Thing __result)
            {
                if (__result == null || (!makingProducts && !JobProductLookHook.IsMaking(__result.def)))
                {
                    return;
                }
                // An error here would stop the surgery, gathering or job partway, after its other effects.
                try
                {
                    CompAgeLook look = __result.TryGetComp<CompAgeLook>();
                    if (look == null)
                    {
                        return;
                    }
                    // Outside a surgery there's no patient, so an implant a job makes keeps its normal art. What
                    // comes out of the ground or a processor is never an implant, even when some surgery gives the
                    // same item back, like the wood of a peg leg.
                    if (!notFromABody && Implants().Contains(__result.def))
                    {
                        look.ApplyLookForFactionAge(surgeryPatientFaction);
                    }
                    else
                    {
                        look.ApplyLookForColonyAge();
                    }
                }
                catch (Exception e)
                {
                    Log.WarningOnce("[Visual Progression] Couldn't give a made item its look: " + e, WarningKey);
                }
            }
        }

        // Items that come out of a body when an implant is removed, like bionics, glands or a peg leg's wood. Several game
        // and mod surgeries spawn them, each its own way, so they're recognized by what they are rather than by which
        // surgery made them. Natural organs come from body parts instead, and get the colony's age like other products.
        private static HashSet<ThingDef> Implants()
        {
            if (implants == null)
            {
                implants = new HashSet<ThingDef>();
                foreach (HediffDef hediff in DefDatabase<HediffDef>.AllDefsListForReading)
                {
                    if (hediff.spawnThingOnRemoved != null)
                    {
                        implants.Add(hediff.spawnThingOnRemoved);
                    }
                }
            }
            return implants;
        }
    }
}
