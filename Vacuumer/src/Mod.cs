using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Database;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

// Mod entry point, localization, database resources, textures, and bionic perks.
namespace Vacuumer
{
    public sealed class Mod : KMod.UserMod2
    {
        internal static KMod.Mod LoadedMod;

        public override void OnLoad(Harmony harmony)
        {
            LoadedMod = mod;
            base.OnLoad(harmony);
            Debug.Log("[Vacuumer] 1.1.4 loaded.");
        }
    }

    // English is the default; the game loads Chinese text from translations/zh.po.
    // Field names form translation keys; keep them stable when editing text.
    public static class VacuumStrings
    {
        public static LocString MOD_TITLE;
        public static LocString MOD_DESCRIPTION;
        public static LocString NAME;
        public static LocString TOOL_DESCRIPTION;
        public static LocString WAITING_NAME;
        public static LocString WAITING_DESCRIPTION;
        public static LocString WORKING_NAME;
        public static LocString WORKING_DESCRIPTION;
        public static LocString OUTSIDE_ROOM;
        public static LocString MOVING_NAME;
        public static LocString CHORE_DESCRIPTION;
        public static LocString CANCEL_NAME;
        public static LocString CANCEL_DESCRIPTION;
        public static LocString NOT_GAS;
        public static LocString ALREADY_VACUUM;
        public static LocString PERK_NAME;

        static VacuumStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            MOD_TITLE = "Vacuumer";
            MOD_DESCRIPTION = "Duplicants can bottle gas at a selected cell, indoors or outdoors.";
            NAME = "Vacuum";
            TOOL_DESCRIPTION = "Pump gas";
            WAITING_NAME = "Vacuuming Errand";
            WAITING_DESCRIPTION = "A Duplicant will vacuum this cell when available";
            WORKING_NAME = "Vacuuming";
            WORKING_DESCRIPTION = "A Duplicant is pumping gas out of this cell";
            OUTSIDE_ROOM = "Not in a room";
            MOVING_NAME = "Going to Vacuum";
            CHORE_DESCRIPTION = "Pump gas from the selected cell into canisters";
            CANCEL_NAME = "Cancel Vacuuming";
            CANCEL_DESCRIPTION = "Cancel this vacuuming errand";
            NOT_GAS = "Not a gas cell";
            ALREADY_VACUUM = "No gas left";
            PERK_NAME = "Gas Pumping";
        }
    }

    // Shared localized text, database references, and lazily loaded textures.
    internal static class VacuumAssets
    {
        internal const string IconId = "vacuumer_icon";
        internal static ChoreType ChoreType;
        internal static Database.SkillPerk VacuumPerk;
        internal static StatusItem Waiting;
        internal static StatusItem Working;
        internal static StatusItem OutsideRoom;
        internal static string TaskName => VacuumStrings.NAME;
        internal static string WaitingName => VacuumStrings.WAITING_NAME;
        internal static string WaitingDescription => VacuumStrings.WAITING_DESCRIPTION;
        internal static string ToolDescription => VacuumStrings.TOOL_DESCRIPTION;
        private static Sprite icon;
        private static Sprite markerIcon;

        internal static Sprite MarkerIcon
        {
            get
            {
                if (markerIcon == null) markerIcon = LoadIcon("vacuum_marker.png", "vacuumer_marker");
                return markerIcon;
            }
        }

        private static Sprite LoadIcon(string file, string name)
        {
            var path = Path.Combine(Path.GetDirectoryName(typeof(Mod).Assembly.Location), "assets", file);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            ImageConversion.LoadImage(texture, File.ReadAllBytes(path));
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.name = name;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), texture.width);
            sprite.name = name;
            return sprite;
        }

        internal static Sprite Icon
        {
            get
            {
                if (icon == null)
                {
                    icon = LoadIcon("vacuum.png", IconId);
                }
                Assets.Sprites[IconId] = icon;
                return icon;
            }
        }
    }

    // Load translations after locale selection and before database and tool creation.
    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class LocalizationPatch
    {
        internal static void Postfix()
        {
            VacuumStrings.ResetToEnglish();
            Localization.RegisterForTranslation(typeof(VacuumStrings));

            // Simplified Chinese uses zh; English has no Locale. Missing catalogs fall back to English.
            string languageCode = Localization.GetLocale()?.Code;
            string folder = Path.Combine(Path.GetDirectoryName(typeof(Mod).Assembly.Location), "translations");
            string path = Path.Combine(folder, languageCode + ".po");
            if (languageCode == "zh_klei" && !File.Exists(path)) path = Path.Combine(folder, "zh.po");
            if (File.Exists(path))
                Localization.OverloadStrings(Localization.LoadStringsFile(path, false));

            // Rebuild keys after OverloadStrings so field values and ToString agree.
            LocString.CreateLocStringKeys(typeof(VacuumStrings), typeof(VacuumStrings).Namespace + ".");
            if (Mod.LoadedMod != null)
            {
                Mod.LoadedMod.title = VacuumStrings.MOD_TITLE;
                Mod.LoadedMod.description = VacuumStrings.MOD_DESCRIPTION;
            }
        }
    }

    // Register the perk, tidying chore type, and statuses after database initialization.
    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class DatabasePatch
    {
        internal static void Postfix()
        {
            var db = Db.Get();
            var perk = VacuumAssets.VacuumPerk = db.SkillPerks.Add(new Database.SimpleSkillPerk(VacuumTask.VacuumPerk, VacuumStrings.PERK_NAME));
            db.Skills.Hauling1.perks.Add(perk);
            // Use mop priorities to participate in native tidying scheduling.
            var mop = db.ChoreTypes.Mop;
            VacuumAssets.ChoreType = db.ChoreTypes.Add(new ChoreType("Vacuumer", db.ChoreTypes,
                new[] { "Basekeeping" }, "", VacuumAssets.TaskName, VacuumStrings.MOVING_NAME, VacuumStrings.CHORE_DESCRIPTION,
                Array.Empty<Tag>(), mop.priority, mop.explicitPriority)
            {
                interruptPriority = mop.interruptPriority,
                reportName = VacuumAssets.TaskName
            });
            VacuumAssets.Waiting = new StatusItem("VacuumerWaiting", VacuumAssets.WaitingName, VacuumAssets.WaitingDescription,
                "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            VacuumAssets.Working = new StatusItem("VacuumerWorking", VacuumStrings.WORKING_NAME, VacuumStrings.WORKING_DESCRIPTION,
                "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            // Keep this row in the details panel only, outside the hover card and world overlays.
            VacuumAssets.OutsideRoom = new StatusItem("VacuumerOutsideRoom", VacuumStrings.OUTSIDE_ROOM, VacuumStrings.OUTSIDE_ROOM,
                "", StatusItem.IconType.Exclamation, NotificationType.BadMinor, false, OverlayModes.None.ID,
                status_overlays: 0, showWorldIcon: false);
        }
    }

    [HarmonyPatch]
    internal static class BionicTidyingPatch
    {
        internal static IEnumerable<MethodBase> TargetMethods()
        {
            // The definition grants/removes perks on installation/removal and supplies booster descriptions.
            yield return AccessTools.Constructor(typeof(BionicUpgrade_SkilledWorker.Def), new[]
            {
                typeof(string), typeof(string), typeof(AttributeModifier[]), typeof(SkillPerk[]), typeof(string[])
            });
            // Native chore requirements read prefab metadata; both paths must expose the same perk.
            yield return AccessTools.Method(typeof(BionicUpgradeComponentConfig),
                nameof(BionicUpgradeComponentConfig.CreateNewUpgradeComponent));
        }

        internal static void Prefix(string __0, ref SkillPerk[] skillPerks)
        {
            // Harmony injects __0 by position because the native methods name their first parameter differently.
            if (__0 != BionicUpgradeComponentConfig.Booster_Tidy1 ||
                skillPerks.Any(perk => perk.Id == VacuumTask.VacuumPerk)) return;
            skillPerks = skillPerks.Append(VacuumAssets.VacuumPerk).ToArray();
        }
    }
}
