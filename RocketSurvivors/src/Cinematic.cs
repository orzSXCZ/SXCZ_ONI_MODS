using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RocketSurvivors
{
    // All scenery lives on the starter world's render layers. It never enters the save.
    internal sealed class Cinematic
    {
        internal const float CabinDuration = 5.2f;
        internal const float BlastDuration = 2.6f;
        internal const float DescentDuration = 8.2f;
        internal const float SalvageTime = 6.9f;
        private readonly CameraController camera;
        private readonly Surface surface;
        private readonly Vector3 deck;
        private readonly MinionIdentity[] crew;
        private readonly KBatchedAnimController[] actors;
        private readonly Color32[] tints;
        private readonly bool[] faces;
        private readonly Grid.SceneLayer[] actorLayers;
        private readonly bool[] exiting;
        private KAnimFile exitAnimation;
        private readonly List<KBatchedAnimController> scenery = new List<KBatchedAnimController>();
        private readonly List<KBatchedAnimController> lamps = new List<KBatchedAnimController>();
        private readonly List<FallingPiece> falling = new List<FallingPiece>();
        private KBatchedAnimController console, blast;
        private GameObject overlay;
        private Image fade;
        private int alert = -1;
        private bool boom, prepared;
        private float aspect => Mathf.Max(0.5f, (float)Screen.width / Mathf.Max(1, Screen.height));

        private sealed class FallingPiece
        {
            internal KBatchedAnimController Art;
            internal Vector3 Target;
            internal float Delay, Height, Drift;
            internal int Passenger, Phase;
        }

        internal Cinematic(CameraController camera, MinionIdentity[] crew, Surface surface)
        {
            this.camera = camera;
            this.crew = crew;
            this.surface = surface;
            deck = new Vector3(surface.X + 0.5f, surface.Site.Deck + 0.01f, Grid.GetLayerZ(Grid.SceneLayer.Move));
            actors = Array.ConvertAll(crew, p => p.GetComponent<KBatchedAnimController>());
            tints = new Color32[actors.Length];
            faces = new bool[actors.Length];
            actorLayers = new Grid.SceneLayer[actors.Length];
            exiting = new bool[actors.Length];
        }

        private static Image Panel(Transform parent, string name, float lower, float upper)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, lower);
            rect.anchorMax = new Vector2(1, upper);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = Color.black;
            return image;
        }

        internal void Cover()
        {
            overlay = new GameObject("RocketSurvivors.Cut", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            Panel(overlay.transform, "Upper", 0.942f, 1);
            Panel(overlay.transform, "Lower", 0, 0.058f);
            fade = Panel(overlay.transform, "Transition", 0, 1);
        }

        private KBatchedAnimController Art(string file, string anim, Vector3 pos, Grid.SceneLayer layer,
            float size = 1f)
        {
            if (!Assets.TryGetAnim(file, out var asset) || asset == null)
                throw new InvalidOperationException("Missing animation " + file);
            pos.z = Grid.GetLayerZ(layer);
            var fx = FXHelpers.CreateEffect(file, pos, layer: layer, set_inactive: true);
            scenery.Add(fx);
            fx.sceneLayer = layer;
            fx.initialAnim = anim;
            fx.initialMode = KAnim.PlayMode.Loop;
            fx.animWidth = fx.animHeight = size;
            fx.visibilityType = KAnimControllerBase.VisibilityType.Always;
            fx.forceUseGameTime = true;
            if (file == "escape_pod_kanim") fx.fgLayer = Grid.SceneLayer.BuildingFront;
            fx.gameObject.SetActive(true);
            if (fx.CurrentAnim == null || fx.currentAnim != anim) fx.Play(anim, KAnim.PlayMode.Loop);
            return fx;
        }

        private KBatchedAnimController Prop(string file, string anim, float x, float y,
            Grid.SceneLayer layer = Grid.SceneLayer.Building, float size = 1f)
        {
            return Art(file, anim, deck + new Vector3(x, y, 0f), layer, size);
        }

        private static void Seek(KBatchedAnimController art, float fraction)
        {
            if (art == null || art.CurrentAnim == null) return;
            art.SetPositionPercent(Mathf.Clamp(fraction, 0f, 0.999f));
            // Normal world actors are skipped by the batched updater while paused.
            art.UpdateAnim(0f);
            art.SetDirty();
        }

        private static void Sound(string name)
        {
            string path = GlobalAssets.GetSound(name, true);
            if (!string.IsNullOrEmpty(path)) KFMOD.PlayUISound(path);
        }

        private void Frame(Vector3 center, float zoom)
        {
            camera.SnapTo(center, zoom);
        }

        private static float Ease(float f) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(f));
        private static Vector3 Shake(float t) => new Vector3(Mathf.Sin(t * 59f) * 0.105f,
            Mathf.Sin(t * 73f + 1f) * 0.075f, 0f);

        internal void BeginCabin()
        {
            for (int i = 0; i < crew.Length; i++)
            {
                faces[i] = actors[i].FlipX;
                tints[i] = actors[i].TintColour;
                actorLayers[i] = actors[i].sceneLayer;
            }
            prepared = true;
            // Trim the shoulders of the cabin and leave two open viewports over the deck.
            for (int x = -5; x <= 5; x++)
            {
                int roof = Math.Abs(x) == 5 ? 3 : 4;
                for (int y = -1; y <= roof; y++)
                {
                    bool hull = y < 0 || y == roof || Math.Abs(x) == 5;
                    if (hull)
                    {
                        Prop("floor_rocket_kanim", "ui", x, y, Grid.SceneLayer.BuildingBack, 1.01f);
                    }
                    else if (!(y == 2 && (Math.Abs(x) == 2 || Math.Abs(x) == 3)))
                    {
                        var wall = Prop("walls_kanim", "off", x, y, Grid.SceneLayer.InteriorWall);
                        wall.TintColour = y == 3 ? new Color32(87, 111, 133, 255)
                            : new Color32(133, 160, 177, 255);
                    }
                }
            }
            Prop("rocket_hatch_door_kanim", "closed", 0, 0, Grid.SceneLayer.BuildingBack);
            Prop("storagelocker_kanim", "on", -4, 0);
            Prop("rocket_interior_port_gas_in_kanim", "gas_in", -4, 2);
            Prop("rocket_interior_port_gas_out_kanim", "gas_out", 4, 2);
            console = Prop("rocket_control_station_kanim", "working_loop", 3.45f, 0);
            for (int i = -1; i <= 1; i++)
                lamps.Add(Prop("ceilinglight_kanim", "on", i * 3, 3, Grid.SceneLayer.BuildingFront));

            for (int i = 0; i < crew.Length; i++)
            {
                float offset = (i - (crew.Length - 1) * 0.5f) * 2.03f;
                crew[i].transform.SetPosition(deck + Vector3.right * offset);
                actors[i].FlipX = i == crew.Length - 1;
                Idle(i);
            }
            Cabin(0);
        }

        internal void Cabin(float t)
        {
            float warning = Mathf.Max(0f, t - 1.85f);
            float pulse = warning <= 0 ? 0 : 0.5f + 0.5f * Mathf.Cos(warning * 8f);
            float roll = Ease(warning / 3.1f);
            float pull = Ease(t / 4.5f);
            float size = Mathf.Lerp(Mathf.Max(2.5f, 3.5f / aspect), Mathf.Max(4.15f, 6.6f / aspect), pull);
            Frame(deck + new Vector3(0.85f * (1f - pull), 1.28f + 0.59f * pull, 0) +
                Shake(t) * (roll + roll * roll), size);
            if (warning > 0 && (int)(warning / 0.79f) > alert)
            {
                if (alert < 0) console.Play("on_alert", KAnim.PlayMode.Loop);
                alert = (int)(warning / 0.79f);
                Sound("Warning");
            }
            Seek(console, Mathf.Repeat(t * 0.65f, 1f));
            foreach (var lamp in lamps)
                lamp.TintColour = Color.Lerp(Color.white, new Color(1f, 0.22f, 0.12f), pulse);
            for (int i = 0; i < crew.Length; i++)
            {
                if (warning > 2.54f + i * 0.1f && actors[i].currentAnim != "fall_loop" &&
                    actors[i].HasAnimation("fall_loop"))
                    actors[i].Play("fall_loop", KAnim.PlayMode.Loop);
                Seek(actors[i], Mathf.Repeat(t * (warning > 2.54f ? 2.1f : 0.33f) + 0.21f * i, 1f));
                if (warning > 0.38f + i * 0.22f) actors[i].FlipX = false;
            }
            fade.color = t < 0.65f ? new Color(0, 0, 0, 1f - Ease(t / 0.65f)) :
                Color.Lerp(new Color(1, 0.08f, 0.025f, pulse * 0.2f), Color.white,
                    Ease((t - CabinDuration + 0.26f) / 0.24f));
        }

        internal void BreakUp()
        {
            ClearScenery();
            for (int i = 0; i < actors.Length; i++)
                actors[i].TintColour = new Color32(255, 255, 255, 0);
            blast = Prop("rocket_self_destruct_kanim", "explode", 0, 1.5f, Grid.SceneLayer.FXFront, 3.7f);
            Blast(0);
        }

        internal void Blast(float t)
        {
            float f = Mathf.Clamp01(t / 2.2f);
            Seek(blast, f);
            float hit = Mathf.Clamp01((t - 1.21f) / 0.16f) * (1f - Ease((t - 1.37f) / 0.6f));
            if (t >= 1.24f && !boom)
            {
                boom = true;
                Sound("Asteroid_explode");
            }
            Frame(deck + Vector3.up * 1.5f + Shake(t) * hit * 2,
                Mathf.Max(4.3f, 4.2f / aspect) + 1.4f * Ease(f));
            fade.color = new Color(1, 1, 1, Mathf.Max(1f - Ease(t / 0.24f),
                hit * 0.45f, Ease((t - 2.05f) / 0.48f)));
        }

        private void AddPiece(Vector3 destination, int passenger, float delay, float drift, string file)
        {
            bool occupied = passenger >= 0;
            float height = Mathf.Min(17, surface.Top - destination.y - 2);
            var layer = occupied ? Grid.SceneLayer.Building : Grid.SceneLayer.BuildingBack;
            var art = Art(file, occupied ? "landing" : "falling",
                destination + new Vector3(drift, height, 0f), layer);
            destination.z = Grid.GetLayerZ(layer);
            falling.Add(new FallingPiece { Art = art, Target = destination,
                Height = height, Drift = drift, Passenger = passenger, Delay = delay });
        }

        internal void BeginDescent()
        {
            ClearScenery();
            Assets.TryGetAnim("anim_interacts_escape_pod_kanim", out exitAnimation);
            for (int i = 0; i < crew.Length; i++)
                AddPiece(surface.Seat(i, crew.Length), i, i * 0.29f,
                    (i - (crew.Length - 1) * 0.5f) * 2.4f, "escape_pod_kanim");
            AddPiece(surface.Spot(-5), -1, 0.45f, -2.1f, "rocket_debris1_kanim");
            AddPiece(surface.Spot(5), -1, 0.92f, 2.7f, "rocket_debris2_kanim");
            AddPiece(surface.Spot(1), -1, 1.19f, 1.65f, "rocket_debris3_kanim");
            Descent(0);
        }

        internal void Descent(float t)
        {
            float impact = 0;
            foreach (var piece in falling)
            {
                float age = Mathf.Max(0f, t - piece.Delay);
                float f = Mathf.Clamp01(age / 3.25f);
                float after = age - 3.25f;
                var art = piece.Art;
                bool pod = piece.Passenger >= 0;
                float drop = 1f - f * (0.43f + 0.57f * f);
                art.transform.SetPosition(piece.Target + new Vector3(piece.Drift * (1f - f), piece.Height * drop, 0f));
                if (after < 0)
                {
                    Seek(art, Mathf.Repeat(age * (pod ? 2.4f : 1.35f), 1f));
                    continue;
                }
                if (piece.Phase == 0)
                {
                    piece.Phase = 1;
                    art.Play(pod ? "grounded_pre" : "land", KAnim.PlayMode.Once);
                    if (piece.Passenger == 0) Sound("Asteroid_explode");
                }
                impact = Mathf.Max(impact, 1f - Ease(after / 0.28f));
                float duration = pod ? 0.65f : 1.25f;
                if (after < duration) Seek(art, after / duration);
                else
                {
                    if (piece.Phase == 1)
                    {
                        piece.Phase = 2;
                        art.Play(pod ? "deploying" : "landed", KAnim.PlayMode.Once);
                        if (pod) StartExit(piece.Passenger);
                    }
                    float open = Mathf.Clamp01((after - duration) / 2.45f);
                    Seek(art, open);
                    if (pod)
                    {
                        int i = piece.Passenger;
                        if (exiting[i])
                            Seek(actors[i], open);
                        else if (open > 0.58f)
                        {
                            actors[i].TintColour = tints[i];
                            actors[i].FlipX = i == crew.Length - 1;
                            Seek(actors[i], Mathf.Repeat(t * 0.3f + i * 0.15f, 1f));
                        }
                    }
                    art.TintColour = new Color(1, 1, 1, 1f - Ease(t - SalvageTime));
                }
            }

            var lead = falling[0].Art.transform.GetPosition();
            float widen = Ease((t - 1.6f) / 2.1f);
            float finish = Ease((t - 5.4f) / 2.8f);
            Vector3 center = Vector3.Lerp(lead + Vector3.up, SurvivorCenter(), widen);
            float zoom = Mathf.Lerp(Mathf.Max(4f, 5.5f / aspect), Mathf.Max(5.1f, 7.8f / aspect), widen);
            Frame(center + Shake(t) * impact, Mathf.Lerp(zoom, FinalZoom(), finish));
            fade.color = new Color(1, 1, 1, 1f - Ease(t / 0.62f));
        }

        private void Idle(int i)
        {
            if (actors[i].HasAnimation("idle_default"))
                actors[i].Play("idle_default", KAnim.PlayMode.Loop);
        }

        private void StartExit(int i)
        {
            var actor = actors[i];
            Idle(i);
            if (exitAnimation == null) return;
            // Match CargoDropperMinion's three layers and the passenger's 144-frame clip.
            actor.AddAnimOverrides(exitAnimation);
            exiting[i] = true;
            actor.SetSceneLayer(Grid.SceneLayer.BuildingUse);
            actor.FlipX = false;
            actor.TintColour = tints[i];
            actor.Play("deploying", KAnim.PlayMode.Once);
        }

        private void RestoreActor(int i)
        {
            var actor = actors[i];
            if (actor == null) return;
            actor.TintColour = tints[i];
            actor.FlipX = faces[i];
            if (exiting[i])
            {
                actor.SetSceneLayer(actorLayers[i]);
                actor.RemoveAnimOverrides(exitAnimation);
                exiting[i] = false;
            }
            Idle(i);
            actor.UpdateAnim(0f);
        }

        private Vector3 SurvivorCenter() => new Vector3(surface.X + 0.5f,
            (surface.Site.Highest + surface.Site.Lowest) * 0.5f + 0.85f, 0f);
        private float FinalZoom() => Mathf.Min(18f, Mathf.Max(7.8f, 9.2f / aspect));
        internal void FrameSurvivors() => Frame(SurvivorCenter(), FinalZoom());

        private void ClearScenery()
        {
            foreach (var art in scenery)
                if (art != null) Util.KDestroyGameObject(art.gameObject);
            scenery.Clear();
            lamps.Clear();
        }

        internal void Clear()
        {
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            if (prepared)
                for (int i = 0; i < actors.Length; i++)
                    try { RestoreActor(i); }
                    catch (Exception e) { Debug.LogWarning("[RocketSurvivors] Restore actor: " + e); }
            ClearScenery();
        }
    }
}
