using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

// Player interaction: tool input, markers, and toolbar registration.
namespace Vacuumer
{
    public sealed class VacuumTool : InterfaceTool
    {
        private TaskIcon indicator;
        private bool pressed;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            indicator = new TaskIcon(transform, true);
            visualizer = indicator.GameObject;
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
            ToolMenu.Instance.PriorityScreen.Show(false);
        }

        public override void OnMouseMove(Vector3 position)
        {
            int cell = Grid.PosToCell(position);
            bool valid = Grid.IsValidCell(cell) && Grid.IsVisible(cell);
            bool show = valid && hasFocus && ShowHoverUI() && !pressed;
            if (show) indicator.SetPosition(cell);
            indicator.Show(show);
        }

        public override void OnLeftClickDown(Vector3 position)
        {
            if (!ShowHoverUI() || !ClusterManager.Instance.IsPositionInActiveWorld(position)) return;
            int cell = Grid.PosToCell(position);
            if (!Grid.IsValidCell(cell) || !Grid.IsVisible(cell)) return;
            pressed = true;
            indicator.Show(false);
        }

        public override void OnLeftClickUp(Vector3 position)
        {
            if (!pressed) return;
            pressed = false;
            if (!ShowHoverUI() || !ClusterManager.Instance.IsPositionInActiveWorld(position)) return;
            int cell = Grid.PosToCell(position);
            if (!Grid.IsValidCell(cell) || !Grid.IsVisible(cell)) return;
            KMonoBehaviour.PlaySound(GlobalAssets.GetSound("Tile_Confirm"));
            var existing = Grid.Objects[cell, VacuumTask.PlacerLayer];
            var priority = ToolMenu.Instance.PriorityScreen.GetLastSelectedPriority();
            if (existing != null)
            {
                if (existing.GetComponent<VacuumTask>() != null)
                    existing.GetComponent<Prioritizable>().SetMasterPriority(priority);
                return;
            }
            if (!VacuumTask.HasGas(cell))
            {
                string message = Grid.Element[cell].id == SimHashes.Vacuum
                    ? VacuumStrings.ALREADY_VACUUM : VacuumStrings.NOT_GAS;
                PopFXManager.Instance.SpawnFX(PopFXManager.Instance.sprite_Negative, message, null,
                    Grid.CellToPosCCC(cell, Grid.SceneLayer.FXFront2));
                return;
            }
            // Reserve the cell immediately, as MopTool does, even if OnSpawn is deferred.
            var marker = Util.KInstantiate(Assets.GetPrefab(VacuumMarkerConfig.Id));
            marker.transform.SetPosition(Grid.CellToPosCBC(cell, Grid.SceneLayer.Move));
            Grid.Objects[cell, VacuumTask.PlacerLayer] = marker;
            marker.SetActive(true);
            marker.GetComponent<Prioritizable>().SetMasterPriority(priority);
            marker.GetComponent<VacuumTask>().PlayConfirm();
            indicator.Show(false);
        }

        public override void OnFocus(bool focus)
        {
            hasFocus = focus;
            if (!focus) pressed = false;
            OnMouseMove(PlayerController.GetCursorPos(KInputManager.GetMousePos()));
        }

        // Native right-click handling pans on drag and exits on click release; only handle Escape here.
        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape)) PlayerController.Instance.ActivateTool(SelectTool.Instance);
        }

        protected override void OnCleanUp()
        {
            if (indicator != null) indicator.Dispose();
            base.OnCleanUp();
        }
    }

    // Both markers share a one-cell canvas while retaining their native layer, depth, material, and animation.
    // Preview uses the ClearTool cursor and placed tasks use their own native mask.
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
            GameObject = preview ? Object.Instantiate(ClearTool.Instance.visualizer, parent, false)
                : parent.Find("Mask").gameObject;
            GameObject.SetActive(false);
            offset = preview ? new Vector3(0, 0, -.15f) : GameObject.transform.localPosition;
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
            if (preview) Object.Destroy(GameObject);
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
            // Use the running game's sentinel for a mouse-only tool.
            __instance.basicTools.Add(ToolMenu.CreateToolCollection(VacuumAssets.TaskName, VacuumAssets.IconId,
                VacuumInput.NoHotkey, nameof(VacuumTool),
                VacuumAssets.ToolDescription, false));
        }
    }

    [HarmonyPatch(typeof(ToolMenu), nameof(ToolMenu.OnKeyDown))]
    internal static class ToolbarInputPatch
    {
        // Native mouse-only tools use NumActions, but the keyboard loop indexes actions and bindings with it.
        // Skip the sentinel at both lookup points; retain native checks for real shortcuts.
        internal static bool IsAction(KButtonEvent e, Action action)
            => action != VacuumInput.NoHotkey && e.IsAction(action);

        internal static bool CompareActionKeyCodes(Action first, Action second)
            => first != VacuumInput.NoHotkey && second != VacuumInput.NoHotkey && GameInputMapping.CompareActionKeyCodes(first, second);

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
