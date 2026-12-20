using System.Collections.Generic;
using HarmonyLib;

namespace Gingerbread
{
    public static class ChristmasHat
    {
        public const string ID = "hat_gingerbread_christmas";
        public const string Anim = "christmashat_kanim";

        internal static void Register(Db database)
        {
            var slot = database.AccessorySlots.Hat;
            if (slot.Lookup(ID) != null) return;
            var file = Assets.GetAnim(Anim);
            var symbol = file.GetData().build.GetSymbol(ID);
            var accessory = new Accessory(ID, database.Accessories, slot, file.batchTag, symbol, file);
            slot.accessories.Add(accessory);
            HashCache.Get().Add(accessory.IdHash.HashValue, ID);
            Assets.Sprites[ID] = Def.GetUISpriteFromMultiObjectAnim(file, "ui", true);
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class ChristmasHatRegistrationPatch
    {
        private static void Postfix(Db __instance) => ChristmasHat.Register(__instance);
    }

    [HarmonyPatch(typeof(MinionResume), nameof(MinionResume.GetAllHats))]
    internal static class ChristmasHatListPatch
    {
        private static void Postfix(List<MinionResume.HatInfo> __result)
        {
            if (!__result.Exists(hat => hat.Hat == ChristmasHat.ID))
                __result.Add(new MinionResume.HatInfo(Strings.Get(ChristmasHatStrings.Name), ChristmasHat.ID));
        }
    }

    [HarmonyPatch(typeof(MinionResume), nameof(MinionResume.OwnsHat))]
    internal static class ChristmasHatOwnershipPatch
    {
        private static void Postfix(string hatId, ref bool __result)
        {
            if (hatId == ChristmasHat.ID) __result = true;
        }
    }
}
