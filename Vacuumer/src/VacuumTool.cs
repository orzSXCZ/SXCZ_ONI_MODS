using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

// Player interaction: tool input, room highlights, markers, and toolbar registration.
namespace Vacuumer
{
    // Handles hover previews and designation; VacuumTask owns the resulting room lifecycle.
    public sealed class VacuumTool : InterfaceTool
    {
        private TaskIcon indicator;
        private RoomHighlight preview;
        private bool pressed;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            indicator = new TaskIcon(transform, true);
            visualizer = indicator.GameObject;
            preview = RoomHighlight.Create(transform, true);
            preview.Hide();
        }

        protected override void OnActivateTool()
        {
            base.OnActivateTool();
            pressed = false;
            ToolMenu.Instance.PriorityScreen.Show();
        }

        protected override void OnDeactivateTool(InterfaceTool newTool)
        {
            pressed = false;
            indicator.Show(false);
            preview.Hide();
            ToolMenu.Instance.PriorityScreen.Show(false);
        }

        public override void OnMouseMove(Vector3 position)
        {
            int cell = Grid.PosToCell(position);
            bool valid = Grid.IsValidCell(cell) && Grid.IsVisible(cell);
            bool show = valid && hasFocus && ShowHoverUI() && !pressed;
            indicator.Show(false);
            preview.Hide();
            if (!show) return;
            indicator.SetPosition(cell);
            var existing = VacuumTask.At(cell);
            var room = existing == null ? RoomRules.Capture(cell) : null;
            indicator.Show(true);
            if (existing != null) return;
            if (room != null && VacuumTask.CanMark(cell))
                preview.Show(room, VacuumTask.MarkerCell(room));
        }

        public override void OnLeftClickDown(Vector3 position)
        {
            if (!ShowHoverUI() || !ClusterManager.Instance.IsPositionInActiveWorld(position)) return;
            int cell = Grid.PosToCell(position);
            if (!Grid.IsValidCell(cell) || !Grid.IsVisible(cell)) return;
            pressed = true;
            indicator.Show(false);
            preview.Hide();
        }

        public override void OnLeftClickUp(Vector3 position)
        {
            if (!pressed) return;
            pressed = false;
            if (!ShowHoverUI() || !ClusterManager.Instance.IsPositionInActiveWorld(position)) return;
            int cell = Grid.PosToCell(position);
            if (!Grid.IsValidCell(cell) || !Grid.IsVisible(cell)) return;
            KMonoBehaviour.PlaySound(GlobalAssets.GetSound("Tile_Confirm"));
            var existing = VacuumTask.At(cell);
            if (existing != null)
            {
                existing.GetComponent<Prioritizable>().SetMasterPriority(ToolMenu.Instance.PriorityScreen.GetLastSelectedPriority());
                return;
            }
            var cells = RoomRules.Capture(cell);
            string message = PlacementMessage(VacuumTask.HasGas(cell), Grid.Element[cell].id == SimHashes.Vacuum,
                cells != null, cells != null && cells.Any(VacuumTask.HasGas));
            if (message != null)
            {
                PopFXManager.Instance.SpawnFX(PopFXManager.Instance.sprite_Negative, message, null,
                    Grid.CellToPosCCC(cell, Grid.SceneLayer.FXFront2));
                return;
            }
            if (!VacuumTask.CanMark(cell)) return;
            var marker = Util.KInstantiate(Assets.GetPrefab(VacuumMarkerConfig.Id));
            var task = marker.GetComponent<VacuumTask>();
            // Set the scope before activation so immediate and deferred OnSpawn see the full designation.
            task.SetRoom(cells);
            marker.transform.SetPosition(Grid.CellToPosCBC(VacuumTask.MarkerCell(cells), Grid.SceneLayer.Move));
            marker.SetActive(true);
            marker.GetComponent<Prioritizable>().SetMasterPriority(ToolMenu.Instance.PriorityScreen.GetLastSelectedPriority());
            task.PlayConfirm();
            preview.Hide();
            indicator.Show(false);
        }

        public override void OnFocus(bool focus)
        {
            hasFocus = focus;
            if (!focus) pressed = false;
            OnMouseMove(PlayerController.GetCursorPos(KInputManager.GetMousePos()));
        }

        internal static string PlacementMessage(bool cellHasGas, bool cellIsVacuum, bool isRoom, bool roomHasGas)
        {
            // Vacuum in an empty room gets the completion message; reject other non-gas cells first.
            if (cellIsVacuum && isRoom && !roomHasGas) return VacuumAssets.VacuumMessage;
            if (!cellHasGas) return VacuumAssets.NotGasMessage;
            if (!isRoom) return VacuumAssets.OutdoorsMessage;
            if (!roomHasGas) return VacuumAssets.VacuumMessage;
            return null;
        }

        // Native right-click handling pans on drag and exits on click release; only handle Escape here.
        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape)) PlayerController.Instance.ActivateTool(SelectTool.Instance);
        }

        protected override void OnCleanUp()
        {
            if (preview != null) preview.Dispose();
            if (indicator != null) indicator.Dispose();
            base.OnCleanUp();
        }
    }

    // Hover draws the room area; designation creates the fixed central marker.
    internal sealed class RoomHighlight
    {
        private const float FillOpacity = .08f;
        private readonly GameObject go;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly MeshRenderer areaRenderer;
        private readonly TaskIcon icon;
        private readonly bool preview;
        private readonly float previewDepth;
        private HashSet<int> shown;
        private int anchor = Grid.InvalidCell;

        private RoomHighlight(Transform parent, bool preview)
        {
            this.preview = preview;
            go = new GameObject("Vacuum room highlight");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.identity;
            mesh = new Mesh { name = "Vacuum room footprint" };
            if (preview)
            {
                // Match the native cursor's layer, shader, and depth.
                var native = System.Array.Find(ClearTool.Instance.visualizer.GetComponentsInChildren<MeshRenderer>(true), r => r.enabled);
                go.layer = native.gameObject.layer;
                previewDepth = native.transform.position.z - ClearTool.Instance.visualizer.transform.position.z + InterfaceTool.DepthBias + .01f;
                material = new Material(native.sharedMaterial);
            }
            else
            {
                go.layer = LayerMask.NameToLayer("PlaceWithDepth");
                material = new Material(Shader.Find("Sprites/Default"));
                icon = new TaskIcon(go.transform, false);
            }
            material.mainTexture = Texture2D.whiteTexture;
            // Klei/Unlit Transparent ignores material alpha and uses vertex and texture alpha.
            // Store opacity in vertices and keep material alpha at 1, also supporting Sprites/Default.
            var color = material.color;
            material.color = new Color(color.r, color.g, color.b, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            areaRenderer = go.AddComponent<MeshRenderer>();
            areaRenderer.sharedMaterial = material;
            areaRenderer.shadowCastingMode = ShadowCastingMode.Off;
            areaRenderer.receiveShadows = false;
        }

        internal static RoomHighlight Create(Transform parent, bool preview = false) => new RoomHighlight(parent, preview);
        internal void Hide() => go.SetActive(false);

        internal void Show(IEnumerable<int> cells, int center)
        {
            go.SetActive(true);
            go.transform.position = preview
                ? Grid.CellToPosCBC(center, ClearTool.Instance.visualizerLayer) + new Vector3(0, 0, previewDepth)
                : Grid.CellToPosCBC(center, Grid.SceneLayer.FXFront2);
            if (icon != null)
            {
                icon.SetPosition(center);
                icon.Show(true);
            }
            var room = new HashSet<int>(cells);
            if (anchor == center && shown != null && shown.SetEquals(room)) return;
            shown = room;
            anchor = center;
            BuildGeometry(room, center, Grid.WidthInCells, out var vertices, out var colors, out var triangles);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        internal static void BuildGeometry(ISet<int> room, int center, int width,
            out List<Vector3> vertices, out List<Color> colors, out List<int> triangles)
        {
            vertices = new List<Vector3>();
            colors = new List<Color>();
            triangles = new List<int>();
            foreach (int cell in room)
            {
                float x = cell % width - center % width - .5f;
                float y = cell / width - center / width;
                AddCellFill(vertices, colors, triangles, x, y);
            }
        }

        internal void PlayConfirm() => icon.PlayConfirm();

        // Hide only the area mesh; keep the child marker available for selection and cancellation.
        internal void ShowArea(bool show) => areaRenderer.enabled = show;

        internal void SetBlocked(bool blocked)
        {
            var color = blocked ? new Color(1f, .25f, .25f, 1f) : Color.white;
            material.color = color;
            icon.SetColor(color);
        }

        private static void AddCellFill(List<Vector3> vertices, List<Color> colors, List<int> indices,
            float x, float y)
        {
            int start = vertices.Count;
            vertices.Add(new Vector3(x, y, 0));
            vertices.Add(new Vector3(x + 1, y, 0));
            vertices.Add(new Vector3(x + 1, y + 1, 0));
            vertices.Add(new Vector3(x, y + 1, 0));
            for (int i = 0; i < 4; i++) colors.Add(new Color(1f, 1f, 1f, FillOpacity));
            // The native cursor shader culls back faces; triangles must face the camera on negative Z.
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 1);
            indices.Add(start);
            indices.Add(start + 3);
            indices.Add(start + 2);
        }

        internal void Dispose()
        {
            Object.Destroy(go);
            Object.Destroy(mesh);
            Object.Destroy(material);
            icon?.Dispose();
        }
    }

    // Both markers share a one-cell canvas while retaining their native layer, depth, material, and animation.
    // Preview uses the ClearTool cursor; the placed marker uses MopPlacer's scene Mask.
    internal sealed class TaskIcon
    {
        internal GameObject GameObject { get; }
        private readonly bool preview;
        private readonly Vector3 offset;
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly EasingAnimations animation;

        internal TaskIcon(Transform parent, bool preview)
        {
            this.preview = preview;
            var source = preview ? ClearTool.Instance.visualizer
                : Assets.GetPrefab(MopPlacerConfig.ID).transform.Find("Mask").gameObject;
            GameObject = Object.Instantiate(source, parent, false);
            GameObject.name = "Room gas extraction icon";
            GameObject.SetActive(false);
            offset = preview ? new Vector3(0, 0, -.15f) : source.transform.localPosition;
            foreach (var renderer in GameObject.GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = new Material(renderer.sharedMaterial);
                material.mainTexture = VacuumAssets.MarkerIcon.texture;
                renderer.sharedMaterial = material;
                materials.Add(material);
                if (!renderer.enabled) continue;
                NormalizeCanvas(renderer);
            }
            animation = GameObject.GetComponent<EasingAnimations>();
        }

        private void NormalizeCanvas(MeshRenderer renderer)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            meshes.Add(mesh);

            // Adjust cloned mesh XY for prefab scale and offset differences; preserve UVs and Z depth.
            var center = renderer.transform.InverseTransformPoint(GameObject.transform.position +
                (preview ? new Vector3(0, .5f, 0) : Vector3.zero));
            var bounds = mesh.bounds;
            var scale = renderer.transform.lossyScale;
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i].x = center.x + (vertices[i].x - bounds.center.x) / (bounds.size.x * Mathf.Abs(scale.x));
                vertices[i].y = center.y + (vertices[i].y - bounds.center.y) / (bounds.size.y * Mathf.Abs(scale.y));
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }

        internal void SetPosition(int cell)
        {
            var layer = preview ? ClearTool.Instance.visualizerLayer : Grid.SceneLayer.Move;
            GameObject.transform.position = Grid.CellToPosCBC(cell, layer) + offset;
        }

        internal void Show(bool show) => GameObject.SetActive(show);

        internal void SetColor(Color color)
        {
            foreach (var material in materials) material.color = color;
        }

        internal void PlayConfirm() => animation.PlayAnimation("ScaleUp");

        internal void Dispose()
        {
            // Release owned material and mesh clones along with the scene object.
            Object.Destroy(GameObject);
            foreach (var material in materials) Object.Destroy(material);
            foreach (var mesh in meshes) Object.Destroy(mesh);
        }
    }

    // Parent the tool to the player controller and register it with the native toolbar.
    [HarmonyPatch(typeof(PlayerController), "OnPrefabInit")]
    internal static class RegisterToolPatch
    {
        internal static void Postfix(PlayerController __instance)
        {
            var go = new GameObject(nameof(VacuumTool));
            go.SetActive(false);
            go.transform.SetParent(__instance.transform, false);
            var tool = go.AddComponent<VacuumTool>();
            __instance.tools = __instance.tools.Concat(new InterfaceTool[] { tool }).ToArray();
            go.SetActive(true);
            go.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(ToolMenu), "CreateBasicTools")]
    internal static class ToolbarPatch
    {
        internal static void Postfix(ToolMenu __instance)
        {
            _ = VacuumAssets.Icon;
            // NumActions registers a mouse-only tool without a keyboard binding.
            __instance.basicTools.Add(ToolMenu.CreateToolCollection(VacuumAssets.TaskName, VacuumAssets.IconId,
                Action.NumActions, nameof(VacuumTool),
                VacuumAssets.ToolDescription, false));
        }
    }

    [HarmonyPatch(typeof(ToolMenu), nameof(ToolMenu.OnKeyDown))]
    internal static class ToolbarInputPatch
    {
        // Native mouse-only tools use NumActions, but the keyboard loop indexes actions and bindings with it.
        // Skip the sentinel at both lookup points; retain native checks for real shortcuts.
        internal static bool IsAction(KButtonEvent e, Action action)
            => action != Action.NumActions && e.IsAction(action);

        internal static bool CompareActionKeyCodes(Action first, Action second)
            => first != Action.NumActions && second != Action.NumActions && GameInputMapping.CompareActionKeyCodes(first, second);

        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var isAction = AccessTools.Method(typeof(KButtonEvent), nameof(KButtonEvent.IsAction));
            var compare = AccessTools.Method(typeof(GameInputMapping), nameof(GameInputMapping.CompareActionKeyCodes));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(isAction))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(ToolbarInputPatch), nameof(IsAction));
                }
                else if (instruction.Calls(compare))
                {
                    instruction.operand = AccessTools.Method(typeof(ToolbarInputPatch), nameof(CompareActionKeyCodes));
                }
                yield return instruction;
            }
        }
    }
}
