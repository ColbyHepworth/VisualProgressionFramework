using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace VisualProgression
{
    /// <summary>Nice Bill Tab keeps the icons of the bench it last showed. Makes it read them again.</summary>
    internal static class NiceBillTabIcons
    {
        private const string PackageId = "Andromeda.NiceBillTab";

        private static bool looked;
        private static FieldInfo lastBench;

        /// <summary>Makes Nice Bill Tab rebuild its bench's lists on its next draw. Does nothing without Nice Bill Tab.</summary>
        public static void ReadAgain()
        {
            if (!looked)
            {
                looked = true;
                lastBench = FindLastBench();
            }
            if (lastBench == null)
            {
                return;
            }
            // This runs inside VFE Tribals' and Node Research's age change, so it must never throw into them.
            try
            {
                lastBench.SetValue(null, null);
            }
            catch (Exception)
            {
                lastBench = null;
                WarnNotFound();
            }
        }

        // Nice Bill Tab rebuilds a bench's recipe list, icons included, when this differs from the selected bench. Its
        // own tab closing sets it to null the same way.
        private static FieldInfo FindLastBench()
        {
            if (!ModsConfig.IsActive(PackageId))
            {
                return null;
            }
            Type drawer = AccessTools.TypeByName("NiceBillTab.TabBillsDrawer");
            FieldInfo field = drawer == null ? null : AccessTools.Field(drawer, "LastSelTable");
            if (field != null && field.IsStatic && !field.IsInitOnly && !field.FieldType.IsValueType)
            {
                return field;
            }
            WarnNotFound();
            return null;
        }

        private static void WarnNotFound()
        {
            Log.Warning("[Visual Progression] Couldn't find where Nice Bill Tab keeps its bench, so its recipe list may show "
                + "an older age's icons until another bench is selected.");
        }
    }
}
