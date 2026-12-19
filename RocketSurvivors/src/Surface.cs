using System;
using System.Collections.Generic;
using UnityEngine;

namespace RocketSurvivors
{
    internal sealed class Surface
    {
        internal readonly Landing Site;
        internal readonly int X;
        internal readonly int Top;
        private readonly WorldContainer world;

        internal Surface(WorldContainer world, Landing site, int top)
        {
            this.world = world;
            Site = site;
            X = world.WorldOffset.x + site.Center;
            Top = top;
        }

        internal static Surface Find(WorldContainer world, int count)
        {
            if (world == null || world.IsModuleInterior) return null;
            int top = (int)world.maximumBounds.y - Grid.TopBorderHeight;
            int minY = world.WorldOffset.y + world.Height / 2;
            int left = world.WorldOffset.x;
            int[] heights = new int[world.Width];
            var reserved = new HashSet<int>();
            var spawner = SaveGame.Instance.worldGenSpawner;
            if (spawner != null)
                foreach (var item in spawner.GetSpawnables())
                    if (!item.isSpawned) reserved.Add(item.cell);

            for (int i = 0; i < heights.Length; i++)
            {
                heights[i] = -1;
                int x = left + i;
                for (int y = top; y >= minY; y--)
                {
                    int cell = Grid.XYToCell(x, y);
                    if (!Grid.IsValidCellInWorld(cell, world.id)) break;
                    if (!Grid.Solid[cell] && !Grid.Foundation[cell]) continue;
                    if (y + 3 > top || Grid.Foundation[cell] ||
                        Grid.Element[cell].id == SimHashes.Unobtanium) break;
                    if (Clear(cell, world.id, reserved)) heights[i] = y + 1;
                    break;
                }
            }

            var pad = GameUtil.GetTelepad(world.id);
            int preferred = pad == null ? world.Width / 2 : Grid.CellToXY(Grid.PosToCell(pad)).x - left;
            var site = Landing.Find(heights, top, count, preferred);
            return site == null ? null : new Surface(world, site, top);
        }

        private static bool Clear(int support, int id, HashSet<int> reserved)
        {
            for (int i = 1; i <= 3; i++)
            {
                int c = Grid.OffsetCell(support, 0, i);
                if (!Grid.IsValidCellInWorld(c, id) || Grid.Solid[c] || Grid.Foundation[c] ||
                    Grid.PreventFogOfWarReveal[c] ||
                    Grid.Element[c].IsLiquid || Grid.Objects[c, (int)ObjectLayer.Building] != null ||
                    (reserved != null && reserved.Contains(c))) return false;
            }
            return true;
        }

        internal Vector3 Spot(int dx)
        {
            dx = Math.Max(-Site.Radius, Math.Min(dx, Site.Radius));
            return Grid.CellToPosCBC(Grid.XYToCell(X + dx, Site.Height(dx)), Grid.SceneLayer.Move);
        }

        internal Vector3 Seat(int index, int count) => Spot(Site.Seat(index, count));

        internal void Reveal()
        {
            // Reveal a local column, leaving the rest of the surface and underground fog intact.
            for (int x = X - 17; x <= X + 17; x++)
            {
                if (x < world.minimumBounds.x || x > world.maximumBounds.x) continue;
                int bottom = Site.Lowest - 5 + Math.Abs(x - X) / 3;
                for (int y = bottom; y <= Top; y++)
                {
                    int c = Grid.XYToCell(x, y);
                    if (Grid.IsValidCellInWorld(c, world.id)) Grid.Reveal(c);
                }
            }
        }

        internal bool StillClear()
        {
            // Discovery can instantiate previously hidden objects between the initial scan and touchdown.
            for (int dx = -Site.Radius; dx <= Site.Radius; dx++)
            {
                int support = Grid.XYToCell(X + dx, Site.Height(dx) - 1);
                if (!Grid.IsValidCellInWorld(support, world.id) || !Grid.Solid[support] ||
                    Grid.Foundation[support] || Grid.Element[support].id == SimHashes.Unobtanium ||
                    !Clear(support, world.id, null)) return false;
            }
            return true;
        }

        internal void DropSupplies(MinionIdentity[] crew)
        {
            SpawnItem(FieldRationConfig.ID, 0, crew.Length * 2f);
            Drop(SimHashes.OxyRock, 150f, 1);
            Drop(SimHashes.SandStone, 800f, -4);
            Drop(SimHashes.Cuprite, 200f, 4);
            Drop(SimHashes.Algae, 250f, 2);
            Drop(SimHashes.Dirt, 200f, -1);
            foreach (var person in crew)
            {
                if (person.model != GameTags.Minions.Models.Bionic) continue;
                for (int i = 0; i < 3; i++) SpawnItem("DisposableElectrobank_RawMetal", 2);
                SpawnItem("LubricationStick", -2);
            }
            Salvage(SimHashes.Steel, 100f, -5);
            Salvage(SimHashes.Cuprite, 200f, 5);
        }

        private void Salvage(SimHashes element, float kg, int dx)
        {
            // A new DebrisPayload starts grounded. Only a launch or travel signal sends it to space.
            GameObject wreck = null;
            Storage storage = null;
            try
            {
                var prefab = Assets.TryGetPrefab(DebrisPayloadConfig.ID);
                if (prefab != null)
                {
                    wreck = GameUtil.KInstantiate(prefab, Spot(dx) + Vector3.up * 0.45f, Grid.SceneLayer.Front);
                    var hull = wreck.GetComponent<PrimaryElement>();
                    hull.SetElement(SimHashes.Steel);
                    hull.Temperature = 294.15f;
                    wreck.SetActive(true);
                    wreck.GetComponent<BallisticClusterGridEntity>().Location = world.GetMyWorldLocation();
                    storage = wreck.GetComponent<Storage>();
                    storage.AddOre(element, kg, 294.15f, byte.MaxValue, 0, do_disease_transfer: false);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RocketSurvivors] Salvage container: " + e);
            }
            // AddOre can return null even after adding a new stack. Check the actual contents.
            float packed = storage == null ? 0f : storage.GetMassAvailable(element);
            if (packed <= 0f && wreck != null) Util.KDestroyGameObject(wreck);
            if (packed < kg) Drop(element, kg - packed, dx);
        }

        private void Drop(SimHashes element, float kg, int dx)
        {
            var pos = Spot(dx) + Vector3.up * 0.3f;
            pos.z = Grid.GetLayerZ(Grid.SceneLayer.Ore);
            ElementLoader.FindElementByHash(element).substance.SpawnResource(
                pos, kg, 294.15f, byte.MaxValue, 0, prevent_merge: true);
        }

        private void SpawnItem(string id, int dx, float kg = 0f)
        {
            var prefab = Assets.TryGetPrefab(id);
            if (prefab == null) return;
            var item = GameUtil.KInstantiate(prefab, Spot(dx) + Vector3.up * 0.3f, Grid.SceneLayer.Ore);
            var pe = item.GetComponent<PrimaryElement>();
            if (pe != null)
            {
                if (kg > 0f) pe.Mass = kg;
                pe.Temperature = 294.15f;
            }
            item.SetActive(true);
        }
    }
}
