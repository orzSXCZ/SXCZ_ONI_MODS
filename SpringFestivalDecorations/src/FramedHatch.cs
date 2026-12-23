using Database;
using TUNING;
using UnityEngine;

namespace SXCZ.CNY {
    // Optional full-size experiment. Preserve the original 1x1 recipes and saved IDs.
    public sealed class FramedHatchConfig : IBuildingConfig {
        public const string ID = "SXCZ_CNY_FramedHatch";

        public override BuildingDef CreateBuildingDef() {
            var def = BuildingTemplates.CreateBuildingDef(ID, 2, 2, "sxcz_cny_frame_blank_kanim",
                30, 10f, new[] { 400f, 1f }, new[] { "Metal", "BuildingFiber" }, 1600f,
                BuildLocationRule.Anywhere, new EffectorValues(5, 2), NOISE_POLLUTION.NONE);
            def.Floodable = false;
            def.Overheatable = false;
            def.BaseTimeUntilRepair = -1f;
            def.SceneLayer = Grid.SceneLayer.InteriorWall;
            def.ViewMode = OverlayModes.Decor.ID;
            def.DefaultAnimState = "off";
            def.PermittedRotations = PermittedRotations.FlipH;
            def.RequiredSkillPerkID = Db.Get().SkillPerks.CanArt.Id;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag tag) {
            go.AddOrGet<BuildingComplete>().isArtable = true;
            go.GetComponent<KPrefabID>().AddTag(GameTags.Decoration);
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), tag);
        }

        public override void DoPostConfigureComplete(GameObject go) {
            Papercut.Attach(go);
        }

        internal static void Register(bool zh, ArtableStatusItem finished) {
            string key = "STRINGS.BUILDINGS.PREFABS." + ID.ToUpperInvariant();
            Strings.Add(key + ".NAME", zh ? "装裱窗花（试作）" : "Framed Paper Cut (Trial)");
            Strings.Add(key + ".DESC", zh ? "画框里贴着一幅圆形哈奇剪纸。" : "A round Hatch paper cut sits inside the picture frame.");
            Strings.Add(key + ".EFFECT", zh ? "复制人完成创作后，可在白底红剪和红底金剪之间选择重剪。" : "Once complete, an artist can recut the Hatch in either color scheme.");
            BUILDINGS.PLANSUBCATEGORYSORTING[ID] = "decor";
            ModUtil.AddBuildingToPlanScreen("Furniture", ID, "decor");
            Add("red", zh ? "好吃哈奇 · 白底红剪" : "Hatch · Red on White",
                zh ? "红纸剪出小哈奇，齿轮围成一轮月。" : "A red Hatch framed by a gear on white paper.", finished);
            Add("gold", zh ? "好吃哈奇 · 红底金剪" : "Hatch · Gold on Red",
                zh ? "金色哈奇守着一圈好牙，等着开年第一餐。" : "A golden Hatch awaits the first feast of the year.", finished);
        }

        private static void Add(string color, string name, string desc, ArtableStatusItem status) {
            var stages = Db.GetArtableStages();
            string id = ID + "_" + color;
            if (stages.TryGet(id) != null) return;
            var stage = stages.Add(id, name, desc, PermitRarity.Universal,
                "sxcz_cny_frame_" + color + "_kanim", "on", 0, true, "LookingUgly", ID, "", null, null);
            stage.statusItem = status;
        }
    }
}
