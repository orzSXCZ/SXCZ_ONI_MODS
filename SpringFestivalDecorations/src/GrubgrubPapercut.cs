using TUNING;
using UnityEngine;

namespace SXCZ.CNY {
    public sealed class GrubgrubPapercutConfig : IBuildingConfig {
        public const string ID = "SXCZ_CNY_GrubgrubPapercut";
        public override string[] GetRequiredDlcIds() => DlcManager.EXPANSION1;

        public override BuildingDef CreateBuildingDef() {
            var def = BuildingTemplates.CreateBuildingDef(ID, 1, 1, "sxcz_cny_grubgrub_kanim",
                20, 10f, new[] { 5f }, new[] { MATERIALS.BUILDABLERAW }, 800f,
                BuildLocationRule.NotInTiles, new EffectorValues(5, 2), NOISE_POLLUTION.NONE);
            def.Deprecated = true;
            def.Floodable = false;
            def.Overheatable = false;
            def.SceneLayer = Grid.SceneLayer.BuildingBack;
            def.ObjectLayer = ObjectLayer.Canvases;
            def.ViewMode = OverlayModes.Decor.ID;
            def.DefaultAnimState = "on";
            def.PermittedRotations = PermittedRotations.FlipH;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefabTag) {
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), prefabTag);
        }

        public override void DoPostConfigureComplete(GameObject go) {}
    }
}
