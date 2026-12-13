using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using TUNING;
using UnityEngine;

namespace Vacuumer
{
    // SaveLoadRoot already persists the marker position, including for legacy room markers.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class VacuumTask : Workable, ISim200ms
    {
        internal const int PlacerLayer = 8;
        internal const string VacuumPerk = "VacuumerCanEvacuate";
        private const float BaseRate = .5f;
        private const double EmptyWaitSeconds = .5;
        private const int RoomCellLimit = 128;
        private static readonly HashSet<int> markedCells = new HashSet<int>();
        private int cell = Grid.InvalidCell;
        [MyCmpReq] private ElementConsumer consumer = null;
        [MyCmpReq] private KSelectable selectable = null;
        private Vector3 bottlePosition;
        private TaskIcon icon;
        private StatusItem displayedWorkStatus;
        private bool confirmOnSpawn;
        private bool closing;
        private double? emptySince;
        private int roomCheckTicks;

        internal static bool HasGas(int cell) => Grid.IsValidCell(cell) && !Grid.Solid[cell]
            && Grid.Element[cell].IsGas && Grid.Mass[cell] > 0f;

        // A radius-two intake covers the center and its four cardinal neighbors.
        private static bool HasGasInRange(int cell)
        {
            if (!Grid.IsValidCell(cell)) return false;
            return HasGas(cell) || HasGas(Grid.CellLeft(cell)) || HasGas(Grid.CellRight(cell))
                || HasGas(Grid.CellAbove(cell)) || HasGas(Grid.CellBelow(cell));
        }

        private bool UpdateIntake(bool working)
        {
            if (closing) return true;
            var center = Grid.Element[cell];
            bool blocked = Grid.Solid[cell] || (!center.IsGas && center.id != SimHashes.Vacuum);
            bool gas = !blocked && HasGasInRange(cell);
            consumer.EnableConsumption(working && gas);
            if (blocked) return true;
            if (gas)
            {
                emptySince = null;
                return false;
            }

            // Work tick dt is scaled by worker efficiency. Use simulation time for the empty interval.
            double now = GameClock.Instance.GetTimeAsDouble();
            emptySince ??= now;
            return now - emptySince.Value >= EmptyWaitSeconds;
        }

        internal static bool BlocksBreathing(int cell) => markedCells.Contains(cell);

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            SetOffsetTable(OffsetGroups.InvertedStandardTable);
            SetWorkTime(float.PositiveInfinity);
            showProgressBar = false;
            synchronizeAnims = false;
            faceTargetWhenWorking = true;
            requireMinionToWork = true;
            preferUnreservedCell = true;
            lightEfficiencyBonus = false;
            shouldTransferDiseaseWithWorker = false;
            workingPstComplete = null;
            workingPstFailed = null;
            workerStatusItem = VacuumAssets.Working;
            attributeConverter = Db.Get().AttributeConverters.TidyingSpeed;
            attributeExperienceMultiplier = DUPLICANTSTATS.ATTRIBUTE_LEVELING.PART_DAY_EXPERIENCE;
            skillExperienceSkillGroup = Db.Get().SkillGroups.Basekeeping.Id;
            skillExperienceMultiplier = SKILLS.PART_DAY_EXPERIENCE;
            requiredSkillPerk = VacuumPerk;
            Subscribe((int)GameHashes.Cancel, _ => Finish());
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            int target = Grid.PosToCell(this);
            if (!Grid.IsValidCell(target))
            {
                Finish();
                return;
            }
            var existing = Grid.Objects[target, PlacerLayer];
            if (existing != null && existing != gameObject)
            {
                Finish();
                return;
            }

            cell = target;
            if (UpdateIntake(working: false))
            {
                Finish();
                return;
            }
            if (existing == null) Grid.Objects[cell, PlacerLayer] = gameObject;
            markedCells.Add(cell);
            consumer.OnElementConsumed += DropGas;
            Prioritizable.AddRef(gameObject);
            selectable.SetName(VacuumAssets.TaskName);
            icon = new TaskIcon(transform, false);
            icon.SetPosition(cell);
            icon.Show(true);
            if (confirmOnSpawn) icon.PlayConfirm();
            Subscribe((int)GameHashes.RefreshUserMenu, _ => Game.Instance.userMenu.AddButton(gameObject,
                new KIconButtonMenu.ButtonInfo("icon_cancel", VacuumStrings.CANCEL_NAME, Finish,
                    VacuumInput.NoHotkey, tooltipText: VacuumStrings.CANCEL_DESCRIPTION)));
            Subscribe(Game.Instance.gameObject, (int)GameHashes.MinionDelta, UpdateStatusItem);
            Subscribe((int)GameHashes.SelectObject, _ => UpdateRoomWarning());
            UpdateStatusItem();

            // One native chore owns the marker. Interruptions release the worker, not the task.
            new WorkChore<VacuumTask>(VacuumAssets.ChoreType, this, on_complete: _ => Finish(),
                only_when_operational: false);
        }

        internal void PlayConfirm()
        {
            if (icon == null) confirmOnSpawn = true;
            else icon.PlayConfirm();
        }

        public void Sim200ms(float dt)
        {
            // Gas can leave a cell while the errand is waiting or the worker is approaching.
            if (worker == null && UpdateIntake(working: false)) Finish();
            if (roomCheckTicks > 0 && --roomCheckTicks == 0) UpdateRoomWarning();
        }

        private void UpdateRoomWarning()
        {
            if (closing) return;
            // Scan on selection and every five 200 ms simulation ticks until deselected.
            bool selected = selectable.IsSelected;
            roomCheckTicks = selected ? 5 : 0;
            bool show = selected && ExceedsRoomLimit(cell);
            var warning = VacuumAssets.OutsideRoom;
            if (show == selectable.HasStatusItem(warning)) return;
            if (show) selectable.AddStatusItem(warning);
            else selectable.RemoveStatusItem(warning, immediate: true);
        }

        private static bool ExceedsRoomLimit(int start)
        {
            if (!Grid.IsWorldValidCell(start)) return false;
            int world = Grid.WorldIdx[start];
            using var visited = HashSetPool<int, VacuumTask>.Allocate();
            using var cells = ListPool<int, VacuumTask>.Allocate();

            bool Visit(int next)
            {
                if (!Grid.IsValidCellInWorld(next, world)) return false;
                // Mesh and airflow tiles can support a worker while still passing gas.
                var element = Grid.Element[next];
                if ((!element.IsGas && element.id != SimHashes.Vacuum) ||
                    (Grid.Properties[next] & (byte)Sim.Cell.Properties.GasImpermeable) != 0 ||
                    !visited.Add(next)) return false;
                if (visited.Count > RoomCellLimit) return true;
                cells.Add(next);
                return false;
            }

            Visit(start);
            for (int i = 0; i < cells.Count; i++)
            {
                int current = cells[i];
                if (Visit(Grid.CellLeft(current)) || Visit(Grid.CellRight(current)) ||
                    Visit(Grid.CellAbove(current)) || Visit(Grid.CellBelow(current))) return true;
            }
            return false;
        }

        protected override void UpdateStatusItem(object data = null)
        {
            if (closing) return;
            if (selectable == null) return;

            // Keep Workable's status selection rules, driven by native skill and population events.
            bool lacksSkill = !MinionResume.AnyMinionHasPerk(requiredSkillPerk, this.GetMyWorldId());
            StatusItem status = null;
            object statusData = null;
            if (worker == null)
            {
                if (requireMinionToWork && Components.LiveMinionIdentities.GetWorldItems(this.GetMyWorldId()).Count == 0)
                    status = Db.Get().BuildingStatusItems.WorkRequiresMinion;
                else if (shouldShowSkillPerkStatusItem && !string.IsNullOrEmpty(requiredSkillPerk))
                {
                    statusData = requiredSkillPerk;
                    status = !lacksSkill
                        ? readyForSkillWorkStatusItem
                        : DlcManager.FeatureClusterSpaceEnabled()
                            ? Db.Get().BuildingStatusItems.ClusterColonyLacksRequiredSkillPerk
                            : Db.Get().BuildingStatusItems.ColonyLacksRequiredSkillPerk;
                }
            }

            // Repeated removal and addition triggers fading, causing flicker and duplicate status rows.
            if (status != displayedWorkStatus)
            {
                workStatusItemHandle = selectable.RemoveStatusItem(workStatusItemHandle, immediate: true);
                if (status != null) workStatusItemHandle = selectable.AddStatusItem(status, statusData);
                displayedWorkStatus = status;
            }

            if (icon == null) return;
            icon.SetColor(lacksSkill ? new Color(1f, .25f, .25f, 1f) : Color.white);
            selectable.SetStatusItem(Db.Get().StatusItemCategories.Main,
                worker == null ? VacuumAssets.Waiting : VacuumAssets.Working);
        }

        public override AnimInfo GetAnim(WorkerBase worker)
        {
            var state = new MultitoolController.Instance(this, worker, "pickup", null);
            var events = worker.GetComponent<AnimEventHandler>();
            events.SetTargetPos(GetTargetPoint());
            events.UpdateWorkTarget(GetTargetPoint());
            return new AnimInfo { smi = state };
        }

        protected override bool OnWorkTick(WorkerBase worker, float dt)
        {
            if (UpdateIntake(working: true)) return true;
            if (emptySince.HasValue) return false;
            // ElementConsumer runs on simulation time, so apply native work efficiency to its rate once.
            float rate = BaseRate * GetEfficiencyMultiplier(worker);
            if (consumer.consumptionRate != rate)
            {
                consumer.consumptionRate = rate;
                consumer.RefreshConsumptionRate();
            }
            return false;
        }

        protected override void OnStartWork(WorkerBase worker)
        {
            if (closing) return;
            bottlePosition = Grid.CellToPosCCC(Grid.PosToCell(worker), Grid.SceneLayer.Ore);
            consumer.consumptionRate = BaseRate * GetEfficiencyMultiplier(worker);
            UpdateIntake(working: true);
        }

        protected override void OnStopWork(WorkerBase worker) => consumer.EnableConsumption(false);
        protected override void OnCompleteWork(WorkerBase worker) => consumer.EnableConsumption(false);

        private void DropGas(Sim.ConsumedMassInfo result)
            => GasSourceManager.Instance.CreateChunk(ElementLoader.elements[result.removedElemIdx], result.mass,
                result.temperature, result.diseaseIdx, result.diseaseCount, bottlePosition);

        private void Finish()
        {
            if (closing) return;
            closing = true;
            consumer.EnableConsumption(false);
            gameObject.DeleteObject();
        }

        // Native scene changes skip OnCleanUp when switching saves.
        protected override void OnForcedCleanUp()
        {
            markedCells.Remove(cell);
            base.OnForcedCleanUp();
        }

        protected override void OnCleanUp()
        {
            closing = true;
            consumer.OnElementConsumed -= DropGas;
            icon?.Dispose();
            if (Grid.IsValidCell(cell) && Grid.Objects[cell, PlacerLayer] == gameObject)
                Grid.Objects[cell, PlacerLayer] = null;
            base.OnCleanUp();
        }
    }

    public sealed class VacuumMarkerConfig : CommonPlacerConfig, IEntityConfig
    {
        public const string Id = "VacuumerMarker";
        public string[] GetDlcIds() => null;

        public GameObject CreatePrefab()
        {
            var go = CreatePrefab(Id, VacuumAssets.TaskName, Assets.instance.mopPlacerAssets.material);
            go.AddTag(GameTags.NotConversationTopic);
            // The native consumer starts disabled and is excluded from save files.
            var consumer = go.AddOrGet<ElementConsumer>();
            consumer.configuration = ElementConsumer.Configuration.AllGas;
            consumer.consumptionRadius = 2;
            consumer.storeOnConsume = false;
            consumer.ignoreActiveChanged = true;
            consumer.showInStatusPanel = false;
            consumer.showDescriptor = false;
            go.AddOrGet<VacuumTask>();
            return go;
        }

        public void OnPrefabInit(GameObject go) { }
        public void OnSpawn(GameObject go) { }
    }

    // Let both native tools act on the marker in the selected cell, using their mop filters.
    [HarmonyPatch(typeof(FilteredDragTool), nameof(FilteredDragTool.GetFilterLayerFromGameObject))]
    internal static class CleanupFilterPatch
    {
        internal static void Postfix(GameObject input, ref string __result)
        {
            if (input.GetComponent<VacuumTask>() != null) __result = "CleanAndClear";
        }
    }

    [HarmonyPatch(typeof(PrioritizeTool), nameof(PrioritizeTool.GetFilterLayerFromGameObject))]
    internal static class PriorityFilterPatch
    {
        internal static void Postfix(GameObject input, ref string __result)
        {
            if (input.GetComponent<VacuumTask>() != null) __result = ToolParameterMenu.FILTERLAYERS.CLEAN;
        }
    }

    // Only the marked gas cell is excluded from ambient breathing, including neighbor searches.
    [HarmonyPatch(typeof(GasBreatherFromWorldProvider), "GetBreathableCellMass")]
    internal static class VacuumBreathingMassPatch
    {
        internal static bool Prefix(int cell, ref SimHashes elementID, ref float __result)
        {
            if (!VacuumTask.BlocksBreathing(cell)) return true;
            elementID = SimHashes.Vacuum;
            __result = 0;
            return false;
        }
    }

    [HarmonyPatch(typeof(UnderwaterBreathingLocation), nameof(UnderwaterBreathingLocation.CanReserve))]
    internal static class VacuumBreathingStationPatch
    {
        internal static bool Prefix(UnderwaterBreathingLocation __instance, ref bool __result)
        {
            if (!VacuumTask.BlocksBreathing(__instance.breathableCell)) return true;
            __result = false;
            return false;
        }
    }
}
