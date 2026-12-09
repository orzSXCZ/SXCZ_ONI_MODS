using System;
using System.Collections.Generic;
using System.Linq;
using TUNING;
using UnityEngine;

// Extraction sites, native gas consumers, and room geometry.
namespace Vacuumer
{
    // Each reusable room target offers a native chore; the game selects its worker and standing cell.
    // Sites are unsaved, have no separate marker or gas storage, and are recreated after loading.
    public sealed class VacuumWorkSite : Workable
    {
        internal VacuumTask Room { get; private set; }
        internal int TargetCell { get; private set; } = Grid.InvalidCell;
        private Chore chore;
        internal Chore CurrentChore => chore;
        private ElementConsumer consumer;
        private bool removing;

        internal static Chore.Precondition RefreshTarget => new Chore.Precondition
        {
            id = "VacuumerRefreshTarget",
            // Move idle targets before the unchanged native navigation check evaluates their position.
            sortOrder = -1,
            canExecuteOnAnyThread = false,
            fn = (ref Chore.Precondition.Context context, object data) =>
            {
                ((VacuumWorkSite)data).RefreshTargetPosition(context.consumerState.navigator);
                return true;
            }
        };

        // Create localized descriptions when registering the chore; gas can move between native evaluations.
        internal static Chore.Precondition GasAvailable => new Chore.Precondition
        {
            id = "VacuumerGasAvailable",
            description = VacuumStrings.ALREADY_VACUUM,
            canExecuteOnAnyThread = false,
            fn = (ref Chore.Precondition.Context context, object data) =>
            {
                var site = (VacuumWorkSite)data;
                return !site.removing && site.Room != null && !site.Room.Closing && !site.Room.RoomMissing
                    && GasAt(site.TargetCell);
            }
        };

        internal static Chore.Precondition PreferSeparateTargets => new Chore.Precondition
        {
            id = "VacuumerPreferSeparateTargets",
            sortOrder = 100,
            canExecuteOnAnyThread = false,
            fn = (ref Chore.Precondition.Context context, object data) =>
            {
                var site = (VacuumWorkSite)data;
                context.priorityMod -= site.WorkersNearTarget(context.consumerState.choreDriver);
                return true;
            }
        };

        private int WorkersNearTarget(ChoreDriver requester)
        {
            // Cross-shaped intakes overlap when their centers are at most two cardinal steps apart.
            // Native ranking prefers fewer workers before travel cost, without making any target unavailable.
            int count = 0;
            foreach (var other in Room.WorkSites)
            {
                var driver = other.CurrentChore?.driver;
                if (driver == null || driver == requester) continue;
                if (Math.Abs(TargetCell % Grid.WidthInCells - other.TargetCell % Grid.WidthInCells) +
                    Math.Abs(TargetCell / Grid.WidthInCells - other.TargetCell / Grid.WidthInCells) <= 2)
                    count++;
            }
            return count;
        }

        private sealed class RoomChore : WorkChore<VacuumWorkSite>
        {
            internal RoomChore(VacuumWorkSite site) : base(VacuumAssets.ChoreType, site,
                on_complete: site.OnChoreComplete, only_when_operational: false,
                is_preemptable: true, allow_prioritization: false)
            {
                SetPrioritizable(site.Room.GetComponent<Prioritizable>());
                AddPrecondition(RefreshTarget, site);
                AddPrecondition(GasAvailable, site);
                AddPrecondition(PreferSeparateTargets, site);
            }
        }

        internal static VacuumWorkSite Create(VacuumTask room, int targetCell)
        {
            var go = new GameObject("Room vacuum work point");
            go.SetActive(false);
            go.transform.SetParent(room.transform, false);
            var id = go.AddComponent<KPrefabID>();
            id.PrefabTag = TagManager.Create("VacuumerWorkPoint", VacuumAssets.TaskName);
            id.AddTag(GameTags.NotConversationTopic);
            var selectable = go.AddComponent<KSelectable>();
            selectable.SetName(VacuumAssets.TaskName);
            selectable.IsSelectable = false;
            go.AddComponent<StateMachineController>();
            var site = go.AddComponent<VacuumWorkSite>();
            site.Room = room;
            site.SetTarget(targetCell);
            go.SetActive(true);
            return site;
        }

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
            shouldShowSkillPerkStatusItem = false;
            shouldTransferDiseaseWithWorker = false;
            workingPstComplete = null;
            workingPstFailed = null;
            workerStatusItem = VacuumAssets.Working;
            workingStatusItem = VacuumAssets.Working;
            attributeConverter = Db.Get().AttributeConverters.TidyingSpeed;
            attributeExperienceMultiplier = DUPLICANTSTATS.ATTRIBUTE_LEVELING.PART_DAY_EXPERIENCE;
            skillExperienceSkillGroup = Db.Get().SkillGroups.Basekeeping.Id;
            skillExperienceMultiplier = SKILLS.PART_DAY_EXPERIENCE;
            requiredSkillPerk = RoomRules.VacuumPerk;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            EnsureChore();
        }

        public override AnimInfo GetAnim(WorkerBase worker)
        {
            var state = new MultitoolController.Instance(this, worker, "pickup", null);
            var events = worker.GetComponent<AnimEventHandler>();
            events.SetTargetPos(GetTargetPoint());
            events.UpdateWorkTarget(GetTargetPoint());
            return new AnimInfo { smi = state };
        }

        // Match the native radius-two consumer: center and four cardinal neighbors.
        internal static bool GasAt(int cell) => VacuumTask.Open(cell) &&
            (VacuumTask.HasGas(cell) || VacuumTask.HasGas(cell - Grid.WidthInCells) ||
             VacuumTask.HasGas(cell + Grid.WidthInCells) ||
             (cell % Grid.WidthInCells > 0 && VacuumTask.HasGas(cell - 1)) ||
             (cell % Grid.WidthInCells < Grid.WidthInCells - 1 && VacuumTask.HasGas(cell + 1)));

        private void RefreshTargetPosition(Navigator navigator)
        {
            if (removing || Room == null || Room.Closing || Room.RoomMissing || navigator == null ||
                chore?.driver != null) return;
            if (GasAt(TargetCell) && GetNavigationCost(navigator, TargetCell) >= 0) return;

            var otherTargets = Room.WorkSites.Where(site => site != this).Select(site => site.TargetCell).ToArray();
            var candidates = Room.Cells.Where(cell => !otherTargets.Contains(cell) && GasAt(cell)
                && GetNavigationCost(navigator, cell) >= 0);
            int target = RoomRules.SpreadTarget(candidates, otherTargets, Grid.WidthInCells);
            if (target != Grid.InvalidCell && target != TargetCell) SetTarget(target);
        }

        private void SetTarget(int cell)
        {
            TargetCell = cell;
            transform.SetPosition(Grid.CellToPosCBC(cell, Grid.SceneLayer.Move));
        }

        // Preserve native reach and wall checks while keeping workers inside the room and below the nozzle.
        public override IReadOnlyList<CellOffset> GetOffsets(int cell)
            => base.GetOffsets(cell).Where(offset =>
            {
                int stand = Grid.OffsetCell(cell, offset);
                return Room.Cells.Contains(stand) && VacuumTask.Open(stand) && offset.y < 0;
            }).ToArray();

        protected override bool OnWorkTick(WorkerBase worker, float dt)
        {
            if (Room == null || Room.Closing || Room.RoomMissing || removing) return true;
            if (!GasAt(TargetCell)) return true;
            // ElementConsumer runs on simulation time, so apply native work efficiency to its rate once.
            float rate = RoomRules.BaseRate * GetEfficiencyMultiplier(worker);
            if (consumer != null && consumer.consumptionRate != rate)
            {
                consumer.consumptionRate = rate;
                consumer.RefreshConsumptionRate();
            }
            return false;
        }

        private void StartConsumer(WorkerBase worker)
        {
            var intake = new GameObject("Vacuum intake");
            intake.SetActive(false);
            intake.transform.SetParent(transform, false);
            consumer = intake.AddComponent<ElementConsumer>();
            consumer.configuration = ElementConsumer.Configuration.AllGas;
            consumer.consumptionRadius = 2;
            consumer.consumptionRate = RoomRules.BaseRate * GetEfficiencyMultiplier(worker);
            consumer.storeOnConsume = false;
            consumer.ignoreActiveChanged = true;
            consumer.showInStatusPanel = false;
            consumer.showDescriptor = false;
            // Keep this work session's standing position even if the next worker arrives before late results.
            Vector3 bottlePosition = Grid.CellToPosCCC(Grid.PosToCell(worker), Grid.SceneLayer.Ore);
            var room = Room;
            consumer.OnElementConsumed += result =>
            {
                DropGas(result, bottlePosition);
                if (room != null) room.QueueRefresh();
            };
            consumer.EnableConsumption(true);
            intake.SetActive(true);
        }

        private void StopConsumer()
        {
            if (consumer == null) return;
            consumer.EnableConsumption(false);
            var intake = consumer.gameObject;
            consumer = null;
            // Like Moppable, allow queued simulation results to arrive before destroying the receiver.
            intake.transform.SetParent(null, true);
            GameScheduler.Instance.Schedule("Remove vacuum intake", 1f, _ =>
            {
                if (intake != null) intake.DeleteObject();
            });
        }

        internal static void DropGas(Sim.ConsumedMassInfo result, Vector3 position)
            => GasSourceManager.Instance.CreateChunk(ElementLoader.elements[result.removedElemIdx], result.mass,
                result.temperature, result.diseaseIdx, result.diseaseCount, position);

        internal void EnsureChore()
        {
            if (removing || Room == null || Room.Closing || Room.RoomMissing || chore != null) return;
            chore = new RoomChore(this);
        }

        private void OnChoreComplete(Chore completed)
        {
            if (!ReferenceEquals(chore, completed)) return;
            chore = null;
            Room.QueueRefresh();
        }

        protected override void OnStartWork(WorkerBase worker)
        {
            StartConsumer(worker);
            Room.QueueRefresh();
        }

        protected override void OnCompleteWork(WorkerBase worker)
        {
            StopConsumer();
        }

        protected override void OnStopWork(WorkerBase worker)
        {
            StopConsumer();
            Room.QueueRefresh();
        }

        private void CancelChore()
        {
            if (chore == null) return;
            var previousChore = chore;
            chore = null;
            previousChore.Cancel("Room vacuum work point moved or removed");
        }

        internal void Remove()
        {
            if (removing) return;
            removing = true;
            StopConsumer();
            CancelChore();
            gameObject.DeleteObject();
        }

        protected override void OnCleanUp()
        {
            removing = true;
            StopConsumer();
            CancelChore();
            base.OnCleanUp();
        }
    }

    // Room geometry rules can be tested without a Unity scene.
    internal static class RoomRules
    {
        // Kilograms per simulation second at the base work efficiency.
        internal const float BaseRate = .5f;
        internal const string VacuumPerk = "VacuumerCanEvacuate";

        internal static bool IsRoom(CavityInfo cavity, int limit)
            => cavity?.room != null && cavity.cells != null && cavity.cells.Count > 0 && cavity.cells.Count <= limit;

        internal static int[] Capture(int cell)
        {
            if (!Grid.IsValidCell(cell)) return null;
            var cavity = Game.Instance.roomProber.GetCavityForCell(cell);
            return IsRoom(cavity, TuningData<RoomProber.Tuning>.Get().maxRoomSize) ? cavity.cells.ToArray() : null;
        }

        // Choose the actual cell nearest the centroid so irregular room markers stay inside their scope.
        internal static int Center(IEnumerable<int> cells, int width)
        {
            var candidates = cells.ToArray();
            if (candidates.Length == 0) return Grid.InvalidCell;
            double centerX = candidates.Average(cell => (double)(cell % width));
            double centerY = candidates.Average(cell => (double)(cell / width));
            int closestCell = Grid.InvalidCell;
            double closestDistance = double.MaxValue;

            // Find the minimum without sorting; break distance ties by cell index.
            foreach (int cell in candidates)
            {
                double distance = Math.Pow(cell % width - centerX, 2) + Math.Pow(cell / width - centerY, 2);
                if (distance < closestDistance || (distance == closestDistance && cell < closestCell))
                {
                    closestCell = cell;
                    closestDistance = distance;
                }
            }
            return closestCell;
        }

        // Seed the center, then choose the cell farthest from its nearest existing target.
        internal static int SpreadTarget(IEnumerable<int> candidates, IEnumerable<int> otherTargets, int width)
        {
            var others = otherTargets.ToArray();
            var cells = candidates.Where(cell => !others.Contains(cell)).ToArray();
            if (others.Length == 0) return Center(cells, width);
            int best = Grid.InvalidCell;
            double bestDistance = -1;
            foreach (int cell in cells)
            {
                double distance = others.Min(other => Math.Pow(cell % width - other % width, 2)
                    + Math.Pow(cell / width - other / width, 2));
                if (distance > bestDistance || (distance == bestDistance && cell < best))
                {
                    best = cell;
                    bestDistance = distance;
                }
            }
            return best;
        }

    }
}
