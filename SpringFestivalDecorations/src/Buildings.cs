using UnityEngine;
using TUNING;
namespace SXCZ.CNY {
    public sealed class FortuneConfig : IBuildingConfig {
        public override BuildingDef CreateBuildingDef() { return Catalog.Make(Catalog.Fu); }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag) { Catalog.NoFoundation(tag); }
        public override void DoPostConfigureComplete(GameObject go) { }
    }
    public sealed class CloudConfig : IBuildingConfig {
        public override BuildingDef CreateBuildingDef() { return Catalog.Make(Catalog.Cloud); }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag) { Catalog.NoFoundation(tag); }
        public override void DoPostConfigureComplete(GameObject go) { }
    }
    public sealed class ZodiacConfig : IBuildingConfig {
        public override BuildingDef CreateBuildingDef() { return Catalog.Make(Catalog.Paper); }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag) { Catalog.NoFoundation(tag); }
        public override void DoPostConfigureComplete(GameObject go) {
            go.AddOrGet<CopyBuildingSettings>().copyGroupTag = Catalog.Paper.Id;
            go.AddOrGet<PaperChoice>();
        }
    }
    public sealed class KnotConfig : IBuildingConfig {
        public override BuildingDef CreateBuildingDef() { return Catalog.Make(Catalog.Knot); }
        public override void DoPostConfigureComplete(GameObject go) { go.AddOrGet<HangingDecor>(); }
    }
    public sealed class FirecrackerConfig : IBuildingConfig {
        public override BuildingDef CreateBuildingDef() { return Catalog.Make(Catalog.Fire); }
        public override void DoPostConfigureComplete(GameObject go) { go.AddOrGet<HangingDecor>(); }
    }
    public sealed class LanternConfig : IBuildingConfig {
        private const int Lux=800;
        private const float Range=3f;
        public override BuildingDef CreateBuildingDef() { return Catalog.Make(Catalog.Lantern); }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag) {
            go.GetComponent<KPrefabID>().AddTag(GameTags.LightSource);
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go) {
            var light=go.AddOrGet<LightShapePreview>();
            light.lux=Lux;light.radius=Range;light.shape=LightShape.Circle;
            light.offset=new CellOffset(0,0);
        }
        public override void DoPostConfigureComplete(GameObject go) {
            go.AddOrGet<EnergyConsumer>();
            var light=go.AddOrGet<Light2D>();
            light.overlayColour=LIGHT2D.FLOORLAMP_OVERLAYCOLOR;
            light.Color=new Color(1f,.66f,.32f,1f);
            light.Range=Range; light.Lux=Lux; light.shape=LightShape.Circle;
            light.Angle=0f; light.Direction=LIGHT2D.FLOORLAMP_DIRECTION;
            light.Offset=Vector2.zero; light.drawOverlay=true;
            light.autoRespondToOperational=true;
            go.AddOrGet<LanternPower>();
        }
    }
}
