using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KSerialization;
using UnityEngine;

// Persistent room task, marker prefab, room changes, tools, chore panel, and breathing restrictions.
namespace Vacuumer
{
    // One persistent task per designated room stores its scope, manages targets, and displays a marker.
    // Three reusable sites handle extraction; Workable supplies the native skill requirement status.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class VacuumTask : Workable
    {
        internal const int PlacerLayer = 8;
        private static readonly HashSet<VacuumTask> active = new HashSet<VacuumTask>();

        // Persist the designated room and rebuild its runtime state on load.
        [Serialize] private int[] roomCells;

        // Rebuild runtime state on load; scope remains fixed despite door or wall changes.
        private HashSet<int> scope;
        private readonly List<VacuumWorkSite> sites = new List<VacuumWorkSite>();
        private RoomHighlight highlight;
        private StatusItem displayedWorkStatus;
        private bool lacksSkill;
        private bool refreshQueued;
        private bool confirmOnSpawn;
        private int markerCell = Grid.InvalidCell;
        internal bool Closing { get; private set; }
        internal bool RoomMissing { get; private set; }
        internal ISet<int> Cells => scope;
        internal IReadOnlyList<VacuumWorkSite> WorkSites => sites;

        internal static bool HasGas(int cell) => Grid.IsValidCell(cell) && !Grid.Solid[cell]
            && Grid.Element[cell].IsGas && Grid.Mass[cell] > 0f;
        internal static bool Open(int cell) => Grid.IsValidCell(cell) && !Grid.Solid[cell]
            && (Grid.Element[cell].IsGas || Grid.Element[cell].id == SimHashes.Vacuum);
        internal static VacuumTask At(int cell)
            => active.FirstOrDefault(task => task != null && !task.Closing && task.scope.Contains(cell));

        internal static bool BlocksBreathing(int cell)
            => active.Any(task => !task.Closing && !task.RoomMissing && task.scope.Contains(cell));

        internal static bool CanMark(int cell)
        {
            if (!HasGas(cell) || Grid.Objects[cell, PlacerLayer] != null || At(cell) != null) return false;
            var room = RoomRules.Capture(cell);
            return room != null && room.Any(HasGas) && !room.Any(c => At(c) != null);
        }

        internal static int MarkerCell(int[] cells)
            => RoomRules.Center(cells.Where(c => Open(c) && Grid.Objects[c, PlacerLayer] == null), Grid.WidthInCells);

        internal void SetRoom(int[] cells)
        {
            roomCells = cells == null ? null : (int[])cells.Clone();
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            showProgressBar = false;
            lightEfficiencyBonus = false;
            // Show colony skill requirements on the persistent room task; native chores enforce worker eligibility.
            requiredSkillPerk = RoomRules.VacuumPerk;
            shouldShowSkillPerkStatusItem = true;
            requireMinionToWork = true;
            SetWorkTime(float.PositiveInfinity);
            Subscribe((int)GameHashes.Cancel, _ => Finish());
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            markerCell = Grid.PosToCell(this);
            if (!RestoreRoomScope())
            {
                Finish();
                return;
            }

            transform.SetPosition(Grid.CellToPosCBC(markerCell, Grid.SceneLayer.Move));
            active.Add(this);
            Grid.Objects[markerCell, PlacerLayer] = gameObject;
            Prioritizable.AddRef(gameObject);
            GetComponent<KSelectable>().SetName(VacuumAssets.TaskName);
            highlight = RoomHighlight.Create(transform);
            highlight.Show(scope, markerCell);
            if (confirmOnSpawn) PlayConfirm();
            Subscribe((int)GameHashes.RefreshUserMenu, _ => Game.Instance.userMenu.AddButton(gameObject,
                new KIconButtonMenu.ButtonInfo("icon_cancel", VacuumStrings.CANCEL_NAME, Finish,
                    Action.NumActions, tooltipText: VacuumStrings.CANCEL_DESCRIPTION)));
            // Workable subscribes to RolesUpdated and MinionMigration; also handle arrivals and removals.
            Subscribe(Game.Instance.gameObject, (int)GameHashes.MinionDelta, UpdateStatusItem);
            RefreshRoomBoundary();
            if (!RoomMissing) CreateWorkSites();
            UpdateStatusItem();
            RefreshWork();
        }

        private bool RestoreRoomScope()
        {
            if (roomCells == null || roomCells.Length == 0) return false;

            scope = new HashSet<int>(roomCells.Where(Grid.IsValidCell));
            if (scope.Count == 0 || scope.Any(cell => At(cell) != null)) return false;

            int center = MarkerCell(scope.ToArray());
            // Preserve invalid tasks on load so even a fully filled scope can show its error and be cancelled.
            if (center == Grid.InvalidCell)
                center = RoomRules.Center(scope.Where(c => Grid.Objects[c, PlacerLayer] == null ||
                    Grid.Objects[c, PlacerLayer] == gameObject), Grid.WidthInCells);
            if (center == Grid.InvalidCell) return false;
            markerCell = center;
            return true;
        }

        internal void PlayConfirm()
        {
            if (Closing) return;
            // OnSpawn may follow SetActive a frame later; remember clicks without replaying confirmation on load.
            confirmOnSpawn = highlight == null;
            if (highlight != null) highlight.PlayConfirm();
        }

        internal static void OnRoomsRefreshed()
        {
            foreach (var task in active.ToArray()) task.RefreshRoomBoundary();
        }

        private void RefreshRoomBoundary()
        {
            if (Closing || scope == null) return;

            // Check boundaries only on initial load and after native room rebuilding.
            // Compare cells rather than Room instances to allow recovery after rebuilding or loading.
            var currentRoom = RoomRules.Capture(markerCell);
            bool missing = currentRoom == null || !scope.SetEquals(currentRoom);
            if (RoomMissing == missing) return;
            RoomMissing = missing;
            if (RoomMissing) RemoveSites();
            else CreateWorkSites();
            UpdateStatus();
            QueueRefresh();
        }

        internal void QueueRefresh()
        {
            if (Closing || refreshQueued) return;
            refreshQueued = true;
            // Defer once until the current work or gas callback unwinds before possibly deleting the task.
            GameScheduler.Instance.ScheduleNextGameTick("Room vacuum work changed", _ =>
            {
                if (this == null) return;
                refreshQueued = false;
                RefreshWork();
            });
        }

        internal void RefreshWork()
        {
            if (Closing || scope == null || RoomMissing) return;

            // Stopped consumers outlive the room briefly to bottle their remaining simulation results.
            if (!scope.Any(HasGas))
            {
                Finish();
                return;
            }

            foreach (var site in sites) site.EnsureChore();
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            highlight.SetBlocked(RoomMissing || lacksSkill);
            highlight.ShowArea(!RoomMissing);
            GetComponent<KSelectable>().SetStatusItem(Db.Get().StatusItemCategories.Main,
                RoomMissing ? VacuumAssets.RoomMissing :
                sites.Any(site => site.worker != null) ? VacuumAssets.Working : VacuumAssets.Waiting);
        }

        protected override void UpdateStatusItem(object data = null)
        {
            if (Closing) return;
            var selectable = GetComponent<KSelectable>();
            if (selectable == null) return;

            // Keep Workable's status selection rules, driven by native skill and population events.
            lacksSkill = !MinionResume.AnyMinionHasPerk(requiredSkillPerk, this.GetMyWorldId());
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
            else
            {
                status = workingStatusItem;
                statusData = this;
            }

            // Repeated removal and addition triggers fading, causing flicker and duplicate status rows.
            if (status != displayedWorkStatus)
            {
                workStatusItemHandle = selectable.RemoveStatusItem(workStatusItemHandle, immediate: true);
                if (status != null) workStatusItemHandle = selectable.AddStatusItem(status, statusData);
                displayedWorkStatus = status;
            }

            // base.OnSpawn calls this before initialization; update visuals only once ready.
            if (scope == null || highlight == null) return;
            UpdateStatus();
            QueueRefresh();
        }

        private void CreateWorkSites()
        {
            if (sites.Count != 0) return;
            for (int i = 0; i < Math.Min(3, scope.Count); i++)
            {
                int cell = RoomRules.SpreadTarget(scope, sites.Select(site => site.TargetCell), Grid.WidthInCells);
                sites.Add(VacuumWorkSite.Create(this, cell));
            }
        }

        internal void CancelAt(int cell)
        {
            // An invalid room has no visible area; only its visible marker cell accepts cancellation.
            if (!RoomMissing || cell == markerCell) Finish();
        }

        internal void Finish()
        {
            if (Closing) return;
            // Stop scheduling and breathing restrictions first; outstanding callbacks still settle their gas.
            Closing = true;
            RemoveSites();
            gameObject.DeleteObject();
        }

        private void RemoveSites()
        {
            foreach (var site in sites) if (site != null) site.Remove();
            sites.Clear();
        }

        protected override void OnCleanUp()
        {
            Closing = true;
            active.Remove(this);
            RemoveSites();
            if (highlight != null) highlight.Dispose();
            if (Grid.IsValidCell(markerCell) && Grid.Objects[markerCell, PlacerLayer] == gameObject)
                Grid.Objects[markerCell, PlacerLayer] = null;
            base.OnCleanUp();
        }
    }

    // Saveable room marker; keep its ID and component type names stable for existing saves.
    public sealed class VacuumMarkerConfig : CommonPlacerConfig, IEntityConfig
    {
        public const string Id = "VacuumerMarker";
        public string[] GetDlcIds() => null;

        public GameObject CreatePrefab()
        {
            var material = new Material(Assets.instance.mopPlacerAssets.material);
            material.mainTexture = VacuumAssets.MarkerIcon.texture;
            material.color = Color.white;
            var go = CreatePrefab(Id, VacuumAssets.TaskName, material);
            go.transform.Find("Mask").gameObject.SetActive(false);
            go.AddTag(GameTags.NotConversationTopic);
            go.AddOrGet<VacuumTask>();
            return go;
        }

        public void OnPrefabInit(GameObject go) { }
        public void OnSpawn(GameObject go) { }
    }

    // Task markers are outside the building layer and do not receive native UpdateRoom events.
    // Notify tasks after the entire native rebuild to avoid temporary demolition or merge results.
    [HarmonyPatch(typeof(RoomProber), nameof(RoomProber.Refresh))]
    internal static class RoomChangePatch
    {
        internal static void Postfix() => VacuumTask.OnRoomsRefreshed();
    }

    // Use the native cleanup filter; only cancellation of invalid rooms is limited to the marker cell.
    [HarmonyPatch(typeof(FilteredDragTool), nameof(FilteredDragTool.GetFilterLayerFromGameObject))]
    internal static class CleanupFilterPatch
    {
        internal static void Postfix(GameObject input, ref string __result)
        {
            if (input.GetComponent<VacuumTask>() != null) __result = "CleanAndClear";
        }
    }

    [HarmonyPatch(typeof(CancelTool), "OnDragTool")]
    internal static class RoomCancelPatch
    {
        internal static void Postfix(CancelTool __instance, int cell)
        {
            if (__instance.IsActiveLayer("CleanAndClear")) VacuumTask.At(cell)?.CancelAt(cell);
        }
    }

    [HarmonyPatch(typeof(PrioritizeTool), "OnDragTool")]
    internal static class RoomPriorityPatch
    {
        internal static void Postfix(PrioritizeTool __instance, int cell)
        {
            if (!__instance.IsActiveLayer("CleanAndClear")) return;
            var room = VacuumTask.At(cell);
            if (room != null) room.GetComponent<Prioritizable>().SetMasterPriority(
                ToolMenu.Instance.PriorityScreen.GetLastSelectedPriority());
        }
    }

    [HarmonyPatch(typeof(BuildingChoresPanel), "RefreshDetails")]
    internal static class TaskPanelPatch
    {
        private static readonly Func<BuildingChoresPanel, string, ChoreType, RectTransform, HierarchyReferences> GetChoreEntry =
            AccessTools.MethodDelegate<Func<BuildingChoresPanel, string, ChoreType, RectTransform, HierarchyReferences>>(
                AccessTools.Method(typeof(BuildingChoresPanel), "GetChoreEntry"));
        private static readonly Func<BuildingChoresPanel, BuildingChoresPanel.DupeEntryData, RectTransform, BuildingChoresPanelDupeRow> GetDupeEntry =
            AccessTools.MethodDelegate<Func<BuildingChoresPanel, BuildingChoresPanel.DupeEntryData, RectTransform, BuildingChoresPanelDupeRow>>(
                AccessTools.Method(typeof(BuildingChoresPanel), "GetDupeEntry"));
        private static readonly AccessTools.FieldRef<ChoreDriver, Chore.Precondition.Context> CurrentContext =
            AccessTools.FieldRefAccess<ChoreDriver, Chore.Precondition.Context>("context");

        internal static void Prefix(BuildingChoresPanel __instance, GameObject ___selectedTarget, HierarchyReferences ___choreGroup)
        {
            var room = ___selectedTarget.GetComponent<VacuumTask>();
            if (room == null) return;

            // Show one room chore and each Duplicant's best native scheduling result across all room targets.
            var entry = GetChoreEntry(__instance, VacuumAssets.TaskName, VacuumAssets.ChoreType,
                ___choreGroup.GetReference<RectTransform>("EntriesContainer"));
            var parent = entry.GetReference<RectTransform>("DupeContainer");
            foreach (var data in CollectEntries(room.WorkSites)) GetDupeEntry(__instance, data, parent);
            // Leave child sites out of native matching; retain native row recycling and counter resets.
        }

        internal static List<BuildingChoresPanel.DupeEntryData> CollectEntries(IEnumerable<VacuumWorkSite> sites)
        {
            var entries = new List<BuildingChoresPanel.DupeEntryData>();
            var chores = new HashSet<Chore>(sites.Where(site => site != null && site.CurrentChore != null)
                .Select(site => site.CurrentChore));
            if (chores.Count == 0) return entries;
            foreach (var identity in Components.LiveMinionIdentities.Items)
            {
                var consumer = identity.GetComponent<ChoreConsumer>();
                if (consumer == null) continue;
                var data = FindEntry(chores, consumer);
                if (data != null) entries.Add(data);
            }
            entries.Sort();
            return entries;
        }

        internal static BuildingChoresPanel.DupeEntryData FindEntry(ISet<Chore> chores, ChoreConsumer consumer)
        {
            // A running chore may be absent from candidate snapshots; use its native driver context.
            var current = CurrentContext(consumer.choreDriver);
            if (current.chore != null && chores.Contains(current.chore) && current.chore.driver == consumer.choreDriver)
                return Entry(current, 0);

            var snapshot = consumer.GetLastPreconditionSnapshot();
            if (snapshot.doFailedContextsNeedSorting)
            {
                snapshot.failedContexts.Sort();
                snapshot.doFailedContextsNeedSorting = false;
            }
            int rank = 0;
            // Match native order: successful candidates in reverse, then failed candidates in reverse.
            var data = Find(snapshot.succeededContexts);
            return data ?? Find(snapshot.failedContexts);

            BuildingChoresPanel.DupeEntryData Find(List<Chore.Precondition.Context> contexts)
            {
                for (int i = contexts.Count - 1; i >= 0; i--)
                {
                    var context = contexts[i];
                    if (context.chore.driver != null && context.chore.driver != consumer.choreDriver) continue;
                    bool available = context.IsPotentialSuccess();
                    if (available) rank++;
                    if (chores.Contains(context.chore)) return Entry(context, available ? rank : int.MaxValue);
                }
                return null;
            }

            BuildingChoresPanel.DupeEntryData Entry(Chore.Precondition.Context context, int rank)
                => new BuildingChoresPanel.DupeEntryData
                {
                    consumer = consumer,
                    context = context,
                    personalPriority = consumer.GetPersonalPriority(context.chore.choreType),
                    rank = rank
                };
        }
    }

    // Exclude ambient oxygen in designated rooms; native suit and mask tank behavior remains unchanged.
    [HarmonyPatch]
    internal static class VacuumBreathingCellPatch
    {
        internal static MethodBase TargetMethod() => AccessTools.Method(typeof(GasBreatherFromWorldProvider),
            nameof(GasBreatherFromWorldProvider.GetBestBreathableCellAroundSpecificCell),
            new[] { typeof(int), typeof(CellOffset[]), typeof(OxygenBreather), typeof(float).MakeByRefType() });

        internal static bool Prefix(int theSpecificCell, ref float totalBreathableMassAroundCell,
            ref GasBreatherFromWorldProvider.BreathableCellData __result)
        {
            if (!VacuumTask.BlocksBreathing(theSpecificCell)) return true;
            totalBreathableMassAroundCell = 0;
            __result = new GasBreatherFromWorldProvider.BreathableCellData
                { Cell = theSpecificCell, ElementID = SimHashes.Vacuum, IsBreathable = false };
            return false;
        }
    }

    [HarmonyPatch(typeof(GasBreatherFromWorldProvider), "GetBreathableCellMass")]
    internal static class VacuumBreathingMassPatch
    {
        internal static bool Prefix(int cell, ref SimHashes elementID, ref float __result)
        {
            // Neighbor searches from outside cannot draw oxygen from a designated room through a door.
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
