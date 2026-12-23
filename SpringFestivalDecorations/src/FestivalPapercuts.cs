using Database;
using HarmonyLib;
using TUNING;
using UnityEngine;

namespace SXCZ.CNY {
    // GeneratedBuildings instantiates each concrete config by its public default constructor.
    public abstract class FestivalPapercutConfig : IBuildingConfig {
        private readonly string id;
        private readonly string anim;

        protected FestivalPapercutConfig(string id, string asset) {
            this.id = id;
            anim = "sxcz_cny_" + asset + "_kanim";
        }

        public override BuildingDef CreateBuildingDef() {
            var def = BuildingTemplates.CreateBuildingDef(id, 1, 1, anim,
                20, 10f, new[] { 5f }, new[] { MATERIALS.BUILDABLERAW }, 800f,
                BuildLocationRule.NotInTiles, new EffectorValues(5, 2), NOISE_POLLUTION.NONE);
            def.Deprecated = id != WindowPaperConfig.ID;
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

    public sealed class HatchPapercutConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_HatchPapercut";
        public HatchPapercutConfig() : base(ID, "hatch") {}
    }

    public sealed class DreckoPapercutConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_DreckoPapercut";
        public DreckoPapercutConfig() : base(ID, "drecko") {}
    }

    public sealed class PacuPapercutConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_PacuPapercut";
        public PacuPapercutConfig() : base(ID, "pacu") {}
    }

    public sealed class PokeshellPapercutConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_PokeshellPapercut";
        public PokeshellPapercutConfig() : base(ID, "pokeshell") {}
    }

    public sealed class ShoveVolePapercutConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_ShoveVolePapercut";
        public ShoveVolePapercutConfig() : base(ID, "shove_vole") {}
    }

    public sealed class CuddlePipPapercutConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_CuddlePipPapercut";
        public CuddlePipPapercutConfig() : base(ID, "cuddle_pip") {}
    }

    public sealed class GassyMooPapercutConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_GassyMooPapercut";
        public GassyMooPapercutConfig() : base(ID, "gassy_moo") {}
    }

    public sealed class WindowPaperConfig : FestivalPapercutConfig {
        public const string ID = "SXCZ_CNY_WindowPaper";
        public WindowPaperConfig() : base(ID, "window_paper") {}

        public override BuildingDef CreateBuildingDef() {
            var def = base.CreateBuildingDef();
            def.DefaultAnimState = "off";
            def.RequiredSkillPerkID = Db.Get().SkillPerks.CanArt.Id;
            def.BaseTimeUntilRepair = -1f;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag tag) {
            base.ConfigureBuildingTemplate(go, tag);
            go.AddOrGet<BuildingComplete>().isArtable = true;
            go.GetComponent<KPrefabID>().AddTag(GameTags.Decoration);
        }

        public override void DoPostConfigureComplete(GameObject go) {
            Papercut.Attach(go);
        }
    }

    public sealed class Papercut : Artable {
        private const float Duration = 40f;

        internal static void Attach(GameObject go) {
            var paper = go.AddComponent<Papercut>();
            paper.defaultAnimName = "off";
            // AddComponent may already have initialized the template with the vanilla 80.
            paper.artWorkTime = Duration;
            paper.SetWorkTime(Duration);
        }

        protected override void OnPrefabInit() {
            artWorkTime = Duration;
            base.OnPrefabInit();
            SetOffsetTable(OffsetGroups.InvertedStandardTable);
        }

        public override Vector3 GetTargetPoint() {
            var target = base.GetTargetPoint();
            target.y = transform.position.y + GetComponent<Building>().Def.HeightInCells * 0.5f;
            return target;
        }

        public override Workable.AnimInfo GetAnim(WorkerBase worker) {
            // Workable normally requires a splash prefab. Set the aim explicitly
            // because the controller skips targeting when its hit effect is null.
            var anim = base.GetAnim(worker);
            anim.smi = new MultitoolController.Instance(this, worker, "paint", null);
            var handler = worker.GetComponent<AnimEventHandler>();
            var target = GetTargetPoint();
            handler.SetTargetPos(target);
            handler.UpdateWorkTarget(target);
            return anim;
        }

        // Saved remaining work is restored after prefab init. Do not reset valid progress.
        private void SyncDuration() {
            artWorkTime = workTime = Duration;
            if (workTimeRemaining > Duration)
                workTimeRemaining = System.Math.Min(Duration, workTimeRemaining * 0.5f);
        }

        protected override void OnStartWork(WorkerBase worker) {
            SyncDuration();
            base.OnStartWork(worker);
        }

        protected override void OnSpawn() {
            SyncDuration();
            base.OnSpawn();
            Subscribe((int)GameHashes.ArtableStateChanged, UpdateDecor);
            UpdateDecor(CurrentStage);
        }

        private void UpdateDecor(object stage) {
            bool blank = string.IsNullOrEmpty(stage as string) || (string)stage == "Default";
            GetComponent<DecorProvider>().SetValues(new EffectorValues(blank ? 0 : 5, 2));
        }
    }

    // GameUtil.DestroyCell omits Canvases. Only touch our paper and old save prefabs.
    [HarmonyPatch(typeof(SandboxDestroyerTool), "OnPaintCell")]
    internal static class PaperSandboxDestroy {
        internal static void Postfix(int __0) {
            if (!Grid.IsValidCell(__0)) return;
            var go = Grid.Objects[__0, (int)ObjectLayer.Canvases];
            if (go == null) return;
            var building = go.GetComponent<Building>();
            if (building == null || building.Def == null) return;
            var id = building.Def.PrefabID;
            if (id == WindowPaperConfig.ID || FestivalPapercutMenu.LegacyIds.Contains(id))
                Util.KDestroyGameObject(go);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class FestivalPapercutMenu {
        internal static readonly System.Collections.Generic.HashSet<string> LegacyIds =
            new System.Collections.Generic.HashSet<string>();
        private static ArtableStatusItem finished;

        internal static void Prefix() {
            bool zh = Localization.GetCurrentLanguageCode()?.StartsWith("zh") == true;
            const string id = WindowPaperConfig.ID;
            string key = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            Strings.Add(key + ".NAME", zh ? "窗花纸" : "Window Paper");
            Strings.Add(key + ".DESC", zh ? "一张红纸，等着复制人剪出新春窗花。" : "A sheet of red paper waiting for an artist.");
            Strings.Add(key + ".EFFECT", zh ? "建成后由具备艺术技能的复制人随机剪出一款窗花。完成后可指定图案重新剪制。" : "An artist cuts a random design. Select a finished piece to request another design.");
            BUILDINGS.PLANSUBCATEGORYSORTING[id] = "decor";
            ModUtil.AddBuildingToPlanScreen("Furniture", id, "decor");

            // All artists can produce every design and the vanilla picker shows the entire set.
            const string status = "SXCZ_CNY_CutPaper";
            Strings.Add("STRINGS.BUILDING.STATUSITEMS.SXCZ_CNY_CUTPAPER.NAME", zh ? "剪制完成" : "Paper Cut Complete");
            Strings.Add("STRINGS.BUILDING.STATUSITEMS.SXCZ_CNY_CUTPAPER.TOOLTIP", zh ? "可选择另一款图案重新剪制。" : "Select a new design to have the paper cut again.");
            finished = new ArtableStatusItem(status, ArtableStatuses.ArtableStatusType.LookingUgly);
            FramedHatchConfig.Register(zh, finished);
            Add(HatchPapercutConfig.ID, "hatch", zh, "好吃哈奇", "Hatch",
                "好吃哈奇张开大嘴，连外圈的齿轮也想尝一口。", "A Hatch opens wide to take a bite out of the gear around it.");
            Add(DreckoPapercutConfig.ID, "drecko", zh, "毛鳞壁虎", "Drecko",
                "毛鳞壁虎藏进叶丛，背上的绒毛卷成一朵朵祥云。", "A Drecko nestles among the leaves, its fleece curling into little clouds.");
            Add(PacuPapercutConfig.ID, "pacu", zh, "帕库鱼", "Pacu",
                "帕库鱼摆尾吐泡，祝殖民地年年有余。", "A Pacu blows bubbles and wishes the colony a year of plenty.");
            Add(PokeshellPapercutConfig.ID, "pokeshell", zh, "抛壳蟹", "Pokeshell",
                "抛壳蟹挥着双螯，横着走来拜年。", "A Pokeshell sidles up to wave both claws in a New Year greeting.");
            Add(ShoveVolePapercutConfig.ID, "shove_vole", zh, "锹环田鼠", "Shove Vole",
                "锹环田鼠钻出地面，鼻尖还沾着新年的第一粒沙。", "A Shove Vole surfaces with the first grain of sand of the year on its nose.");
            Add(CuddlePipPapercutConfig.ID, "cuddle_pip", zh, "毛绒树鼠", "Cuddle Pip",
                "毛绒树鼠捧着一颗心，等着新年的第一个拥抱。", "A Cuddle Pip holds a heart and waits for the first hug of the year.");
            Add(GassyMooPapercutConfig.ID, "gassy_moo", zh, "释气海牛", "Gassy Moo",
                "释气海牛悠悠飘过星空，把福气送到小行星。", "A Gassy Moo drifts through the stars, bringing good fortune to the asteroid.");
            if (DlcManager.IsExpansion1Active())
                Add(GrubgrubPapercutConfig.ID, "grubgrub", zh, "虫果果虫", "Grubgrub",
                    "辰龙。大果虫拱起背，细心照料刚冒头的虫果苗。", "A Grubgrub arches its back to tend a young Grubfruit plant, playing the Dragon of the Chinese zodiac.");
        }

        private static void Add(string id, string asset, bool zh, string animal, string english, string desc, string englishDesc) {
            LegacyIds.Add(id);
            string key = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            string title = zh ? animal + "窗花" : english + " Paper Cut";
            string description = zh ? desc : englishDesc;
            Strings.Add(key + ".NAME", title);
            Strings.Add(key + ".DESC", description);
            Strings.Add(key + ".EFFECT", zh ? "提高周围的装饰度。" : "Improves nearby Decor.");

            var stages = Db.GetArtableStages();
            string stageId = WindowPaperConfig.ID + "_" + asset;
            if (stages.TryGet(stageId) != null) return;
            var stage = stages.Add(stageId, title, description, PermitRarity.Universal,
                "sxcz_cny_" + asset + "_kanim", "on", 0, true, "LookingUgly",
                WindowPaperConfig.ID, "", asset == "grubgrub" ? DlcManager.EXPANSION1 : null, null);
            stage.statusItem = finished;
        }
    }
}

