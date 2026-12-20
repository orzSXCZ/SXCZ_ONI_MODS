using UnityEngine;

namespace Gingerbread
{
    public sealed class ChristmasWreathConfig : IBuildingConfig
    {
        public const string ID = "ChristmasWreath";
        public const string Anim = "christmaswreath_kanim";

        public override BuildingDef CreateBuildingDef()
        {
            ChristmasWreathStrings.Register();
            var def = BuildingTemplates.CreateBuildingDef(ID, 1, 1, Anim, 30, 10f,
                new[] { 25f }, new[] { GameTags.BuildingWood.ToString() }, 800f,
                BuildLocationRule.Anywhere, new EffectorValues { amount = 20, radius = 4 },
                TUNING.NOISE_POLLUTION.NONE);
            def.Floodable = false;
            def.Overheatable = false;
            def.Entombable = false;
            def.AlwaysOperational = true;
            def.SceneLayer = Grid.SceneLayer.InteriorWall;
            def.ViewMode = OverlayModes.Decor.ID;
            def.DefaultAnimState = "off";
            def.AudioCategory = "Wood";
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
        }
    }
}
