using System;
using HarmonyLib;
using Verse;

namespace VisualProgression
{
    /// <summary>Applies the framework's Harmony patches when the game loads mods.</summary>
    public class VisualProgressionMod : Mod
    {
        public VisualProgressionMod(ModContentPack content) : base(content)
        {
            var harmony = new Harmony("groovy.visualprogression.framework");
            // The game's own hooks go first, each alone, so a failed hook can't stop the others.
            TryPatch(harmony, typeof(LookListsHook), "look lists from ItemLooksDef aren't attached, so those items keep their normal art");
            TryPatch(harmony, typeof(CraftedItemLookHook), "crafted items keep their normal art");
            TryPatch(harmony, typeof(StartingItemsLookHook.WhileMapIsMade), "starting items keep their normal art");
            TryPatch(harmony, typeof(StartingItemsLookHook.AfterMapIsMade), "starting items added after the map keep their normal art");
            TryPatch(harmony, typeof(FactionMapLookHook), "other factions' bases and sites keep their normal art");
            TryPatch(harmony, typeof(PawnGearLookHook), "pawns' gear keeps its normal art");
            TryPatch(harmony, typeof(FinishedBuildingLookHook), "finished buildings keep their normal art");
            TryPatch(harmony, typeof(BuildingPreviewLookHooks.PlacingLook), "buildings show their normal art while they're placed and as blueprints");
            TryPatch(harmony, typeof(BuildingPreviewLookHooks.BlueprintLook), "rebuilt buildings' blueprints show the look of the age the old one was built in");
            TryPatch(harmony, typeof(MadeItemLookHook.MadeItem), "new items never get a look as they're made, so surgery, gathering and job products keep their normal art");
            TryPatch(harmony, typeof(MadeItemLookHook.DuringSurgery), "surgeries aren't watched, so their products keep their normal art");
            TryPatch(harmony, typeof(MadeItemLookHook.DuringGathering), "gathering from animals isn't watched, so milk, wool and the like keep their normal art");
            TryPatch(harmony, typeof(MadeItemLookHook.DuringExpandedGathering), "gathering from Vanilla Expanded animals isn't watched, so their products keep their normal art");
            TryPatch(harmony, typeof(MadeItemLookHook.DuringProcessing), "Vanilla Expanded processors aren't watched, so what they make keeps its normal art");
            TryPatch(harmony, typeof(MadeItemLookHook.DuringMining), "mining isn't watched, so mined items keep their normal art");
            TryPatch(harmony, typeof(MadeItemLookHook.DuringDeepDrilling), "deep drilling isn't watched, so drilled items keep their normal art");
            TryPatch(harmony, typeof(HarvestedItemLookHook), "harvesting isn't watched, so what the colony harvests keeps its normal art");
            TryPatch(harmony, typeof(StyleDominanceHook), "Ideology counts things with a look as another ideology's style");
            TryPatch(harmony, typeof(SeparatePilesHooks.PickingUp), "a pawn picking up a pile that can't join what it carries can lose the items");
            TryPatch(harmony, typeof(SeparatePilesHooks.DeliveryPiles), "builders list piles with different looks for one trip and can't gather them");
            TryPatch(harmony, typeof(TradeSilverRowHook), "silver with different looks is listed apart in a trade, and only the first row counts as money");
            TryPatch(harmony, typeof(TradeSilverRowLookHook), "a trade's silver row shows the colony's first silver stack, not the trader's silver");
            TryPatch(harmony, typeof(ItemNameHook), "items without a named look show the type's current-age name");
            TryPatch(harmony, typeof(ArtFromModHooks.SinglePicture), "looks that name a mod's art show the normal art");
            TryPatch(harmony, typeof(ArtFromModHooks.SingleMask), "looks that name a mod's art take the normal mask");
            TryPatch(harmony, typeof(ArtFromModHooks.FacingPictures), "buildings' looks that name a mod's art show the normal art");
            TryPatch(harmony, typeof(ArtFromModHooks.BlueprintArt), "blueprints of looks that name a mod's art show the normal art");
            TryPatch(harmony, typeof(ArtFromModHooks.GhostArt), "placing previews of looks that name a mod's art show the normal art");
            TryPatch(harmony, typeof(ArtFromModHooks.ResizedCopyArt), "packed furniture bigger than one tile shows the normal art");
            TryPatch(harmony, typeof(LayerArt.LayerMaterial), "layers buildings draw over their art show the art of whichever mod wins");
            TryPatch(harmony, typeof(LayerArt.SingleLayerMaterial), "single-picture layers buildings draw over their art show the art of whichever mod wins");
            TryPatch(harmony, typeof(ItemButtonIconHooks.DrugButton), "the take-drug button shows the type's icon");
            TryPatch(harmony, typeof(ItemButtonIconHooks.UseButton), "items' use buttons show the type's icon");
            TryPatch(harmony, typeof(ItemButtonIconHooks.ApparelAbilityButton), "apparel ability buttons show the type's icon");
            TryPatch(harmony, typeof(LookIconMaterials.ItemIcon), "items with a masked look show it without the mask in their icons");
            AgeChangeHooks.Apply(harmony);
        }

        private static void TryPatch(Harmony harmony, Type hook, string whatHappensInstead)
        {
            try
            {
                harmony.CreateClassProcessor(hook).Patch();
            }
            catch (Exception e)
            {
                Log.Warning($"[Visual Progression] Couldn't hook the game, so {whatHappensInstead}: " + e);
            }
        }
    }
}
