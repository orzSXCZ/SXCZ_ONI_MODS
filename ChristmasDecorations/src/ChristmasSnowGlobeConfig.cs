using UnityEngine;

namespace Gingerbread
{
    public sealed class ChristmasSnowGlobeConfig : IBuildingConfig
    {
        public const string ID = "ChristmasSnowGlobe";
        public const string Anim = "christmassnowglobe_kanim";

        public override BuildingDef CreateBuildingDef()
        {
            ChristmasSnowGlobeStrings.Register();
            var def = BuildingTemplates.CreateBuildingDef(ID, 2, 3, Anim, 30, 20f,
                new[] { 50f, 2f }, new[] { SimHashes.Glass.ToString(), GameTags.BuildingFiber.ToString() },
                800f, BuildLocationRule.OnFloor,
                new EffectorValues { amount = 30, radius = 8 }, TUNING.NOISE_POLLUTION.NONE);
            def.Floodable = false;
            def.Overheatable = false;
            def.Entombable = false;
            def.AlwaysOperational = true;
            def.ViewMode = OverlayModes.Decor.ID;
            def.DefaultAnimState = "off";
            def.AudioCategory = "Glass";
            def.AudioSize = "small";
            def.BaseTimeUntilRepair = -1f;
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.ARTWORK);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.GetComponent<KPrefabID>().AddTag(GameTags.Decoration);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            GeneratedBuildings.RemoveLoopingSounds(go);
            var controller = go.GetComponent<KBatchedAnimController>();
            controller.initialMode = KAnim.PlayMode.Loop;
            controller.forceUseGameTime = true;
        }
    }
}
