using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RocketSurvivors
{
    internal sealed class Intro
    {
        private readonly WattsonMessage screen;
        private readonly MinionIdentity[] crew;
        private readonly Vector3[] original;
        private readonly Surface surface;
        private readonly ControlLock controls = new ControlLock();
        private readonly CameraController camera;
        private readonly SpeedControlScreen clock;
        private readonly Cinematic scene;
        private readonly Equippable[] suits;
        private int saveBlocker;
        private bool oldMenu, oldCamera, oldNames, paused, committed, delivered, finished;
        private bool oldRaycast;
        private Vector3 origin;
        private float oldZoom;

        private Intro(WattsonMessage screen, MinionIdentity[] crew, Surface surface)
        {
            this.screen = screen;
            this.crew = crew;
            this.surface = surface;
            camera = CameraController.Instance;
            clock = SpeedControlScreen.Instance;
            scene = new Cinematic(camera, crew, surface);
            original = Array.ConvertAll(crew, c => c.transform.GetPosition());
            suits = new Equippable[crew.Length];
        }

        internal static Intro Prepare(WattsonMessage screen)
        {
            var world = ClusterManager.Instance.GetStartWorld();
            int count = Components.LiveMinionIdentities.Count;
            if (count < 1 || count > 3 || world == null || world.id != ClusterManager.Instance.activeWorldId)
                return null;
            var crew = new MinionIdentity[count];
            for (int i = 0; i < count; i++)
            {
                var person = Components.LiveMinionIdentities[i];
                if (person == null || person.GetMyWorldId() != world.id ||
                    person.GetComponent<KBatchedAnimController>() == null ||
                    person.GetComponent<Navigator>() == null ||
                    person.GetComponent<MinionResume>() == null) return null;
                crew[i] = person;
            }
            var surface = Surface.Find(world, count);
            if (surface == null || Assets.TryGetPrefab(AtmoSuitConfig.ID) == null) return null;
            return new Intro(screen, crew, surface);
        }

        internal void Begin(GameObject dialog, Image background)
        {
            oldMenu = RootMenu.Instance.canTogglePauseScreen;
            oldNames = NameDisplayScreen.Instance.gameObject.activeSelf;
            oldCamera = camera.DisableUserCameraControl;
            oldRaycast = GameScreenManager.Instance.fadePlaneFront.raycastTarget;
            origin = camera.transform.GetPosition();
            oldZoom = camera.OrthographicSize;
            Color oldBackground = background.color;
            try
            {
                saveBlocker = ClusterManager.Instance.AddSaveBlocker("Rocket Survivors opening");
                controls.Refresh();
                PlayerController.Instance.CancelDragging();
                RootMenu.Instance.canTogglePauseScreen = false;
                camera.DisableUserCameraControl = true;
                camera.SetWorldInteractive(false);
                NameDisplayScreen.Instance.gameObject.SetActive(false);
                clock.Pause(false);
                paused = true;
                dialog.GetComponent<KScreen>().Show(false);
                background.color = Color.clear;
                scene.Cover();
                AudioMixer.instance.Stop(AudioMixerSnapshots.Get().NewBaseSetupSnapshot);
                AudioMixer.instance.Start(AudioMixerSnapshots.Get().IntroNIS);
                AudioMixer.instance.activeNIS = true;
                Game.Instance.StartCoroutine(GuardedRun());
            }
            catch
            {
                background.color = oldBackground;
                Safe(scene.Clear);
                RestoreControls();
                if (paused) clock.Unpause(false);
                throw;
            }
        }

        // Drive a single iterator so every frame, including cleanup, stays inside the guard.
        private IEnumerator GuardedRun()
        {
            var sequence = Play();
            float started = Time.realtimeSinceStartup;
            try
            {
                while (screen != null)
                {
                    try
                    {
                        if (Time.realtimeSinceStartup - started > 45f)
                            throw new TimeoutException("Opening exceeded its time limit");
                        controls.Refresh();
                        if (!sequence.MoveNext()) break;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[RocketSurvivors] Opening stopped. " + ex);
                        break;
                    }
                    yield return sequence.Current;
                }
            }
            finally
            {
                Finish();
            }
        }

        private IEnumerator Play()
        {
            // Let the starter components finish OnSpawn before changing equipment.
            yield return null;
            yield return null;
            Debug.Log("[RocketSurvivors] Opening for " + crew.Length + " crew at " + surface.X +
                ", " + surface.Site.Lowest + " (surface).");
            surface.Reveal();
            yield return null;
            if (!surface.StillClear())
                throw new InvalidOperationException("Landing obstructed after discovery");

            scene.BeginCabin();
            float t = 0;
            while (t < Cinematic.CabinDuration)
            {
                scene.Cabin(t);
                yield return null;
                t += Mathf.Min(0.1f, Time.unscaledDeltaTime);
            }

            scene.BreakUp();
            for (int i = 0; i < crew.Length; i++)
            {
                var suit = GameUtil.KInstantiate(Assets.GetPrefab(AtmoSuitConfig.ID),
                    surface.Seat(i, crew.Length), Grid.SceneLayer.Ore);
                suits[i] = suit.GetComponent<Equippable>();
                suit.GetComponent<PrimaryElement>().Temperature = 294.15f;
                suit.SetActive(true);
            }
            t = 0;
            while (t < Cinematic.BlastDuration)
            {
                scene.Blast(t);
                yield return null;
                t += Mathf.Min(0.1f, Time.unscaledDeltaTime);
            }

            if (!surface.StillClear())
                throw new InvalidOperationException("Landing is no longer clear");
            for (int i = 0; i < crew.Length; i++)
            {
                var person = crew[i];
                PlaceOnGround(person, surface.Seat(i, crew.Length));
                var suit = suits[i];
                var tank = suit.GetComponent<SuitTank>();
                var gear = person.GetEquipment();
                if (gear == null || gear.GetSlot(suit.slot) == null || gear.GetSlot(suit.slot).IsAssigned())
                    throw new InvalidOperationException("Unavailable suit slot");
                var store = suit.GetComponent<Storage>();
                float missing = tank.capacity - tank.GetTankAmount();
                if (missing > 0)
                    store.AddGasChunk(SimHashes.Oxygen, missing, 294.15f, byte.MaxValue, 0,
                        keep_zero_mass: false, do_disease_transfer: false);
                suit.Assign(person);
                if (suit.assignee == null) throw new InvalidOperationException("Cannot assign suit");
                if (!suit.isEquipped) gear.Equip(suit);
                if (!suit.isEquipped || tank.capacity <= 0 || !tank.IsFull())
                    throw new InvalidOperationException("Cannot equip a filled suit");
            }

            // No player input, physics or oxygen consumption until all passengers are safe.
            committed = true;
            foreach (var person in crew) GrantSkills(person.GetComponent<MinionResume>());
            scene.BeginDescent();
            t = 0;
            while (t < Cinematic.DescentDuration)
            {
                scene.Descent(t);
                if (t >= Cinematic.SalvageTime) DeliverSupplies();
                yield return null;
                t += Mathf.Min(0.1f, Time.unscaledDeltaTime);
            }
        }

        private static void PlaceOnGround(MinionIdentity person, Vector3 position)
        {
            person.transform.SetPosition(position);
            // Refresh the navigation anchor immediately, just like a native pod exit.
            person.GetComponent<Navigator>().SetCurrentNavType(NavType.Floor);
        }

        internal static void GrantSkills(MinionResume resume)
        {
            resume.ForceAddSkillPoint();
            resume.ForceAddSkillPoint();
        }

        private void DeliverSupplies()
        {
            if (delivered) return;
            delivered = true;
            surface.DropSupplies(crew);
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            Safe(scene.Clear);
            if (Game.Instance != null && screen != null)
            {
                if (committed)
                {
                    Safe(DeliverSupplies);
                    Safe(scene.FrameSurvivors);
                }
                else
                {
                    for (int i = 0; i < crew.Length; i++)
                    {
                        int k = i;
                        Safe(() =>
                        {
                            if (crew[k] != null) PlaceOnGround(crew[k], original[k]);
                        });
                        Safe(() =>
                        {
                            if (suits[k] == null) return;
                            if (suits[k].assignee != null) suits[k].Unassign();
                            Util.KDestroyGameObject(suits[k].gameObject);
                        });
                    }
                    Safe(() => camera.SnapTo(origin, oldZoom));
                }
            }
            RestoreControls();
            if (screen == null || Game.Instance == null) return;
            // Native deactivation restores the HUD, starts the game and schedules its initial save.
            Safe(() => screen.Deactivate());
            Safe(() =>
            {
                if (!clock.IsPaused) clock.Pause(false);
                camera.DisableUserCameraControl = false;
            });
            Debug.Log(committed ? "[RocketSurvivors] Surface handoff complete." :
                "[RocketSurvivors] Returned to the starting base.");
        }

        private void RestoreControls()
        {
            Safe(controls.Release);
            Safe(() => { if (camera != null) camera.DisableUserCameraControl = oldCamera; });
            Safe(() => { if (camera != null) camera.SetWorldInteractive(!oldRaycast); });
            Safe(() => { if (RootMenu.Instance != null) RootMenu.Instance.canTogglePauseScreen = oldMenu; });
            Safe(() =>
            {
                if (NameDisplayScreen.Instance != null)
                    NameDisplayScreen.Instance.gameObject.SetActive(oldNames);
            });
            if (saveBlocker != 0 && ClusterManager.Instance != null)
                Safe(() => ClusterManager.Instance.RemoveSaveBlocker(saveBlocker));
            saveBlocker = 0;
        }

        private static void Safe(System.Action action)
        {
            try { action(); }
            catch (Exception ex) { Debug.LogWarning("[RocketSurvivors] Cleanup: " + ex); }
        }
    }
}
