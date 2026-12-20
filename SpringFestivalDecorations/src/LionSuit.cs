using System;
using HarmonyLib;
using UnityEngine;
namespace SXCZ.CNY {
    // ApplyEquipment covers equipment changes. OnSpawn covers an already equipped save.
    [HarmonyPatch(typeof(WearableAccessorizer), "OnSpawn")]
    internal static class OnWearerSpawn {
        static void Postfix(WearableAccessorizer __instance) {
            if(Mod.Config.lionSuit && __instance.GetComponent<MinionIdentity>()!=null)
                __instance.gameObject.AddOrGet<LionSuit>();
        }
    }
    [HarmonyPatch(typeof(WearableAccessorizer), nameof(WearableAccessorizer.ApplyEquipment))]
    internal static class OnWear {
        static void Postfix(WearableAccessorizer __instance,Equippable __0) {
            if(Mod.Config.lionSuit && LionSuit.IsAtmo(__0) && __instance.GetComponent<MinionIdentity>()!=null)
                __instance.gameObject.AddOrGet<LionSuit>().Notify(true);
        }
    }
    [HarmonyPatch(typeof(WearableAccessorizer), nameof(WearableAccessorizer.RemoveEquipment))]
    internal static class OnRemove {
        static void Postfix(WearableAccessorizer __instance,Equippable __0) {
            if(!LionSuit.IsAtmo(__0))return;
            var follower=__instance.GetComponent<LionSuit>();
            if(follower!=null)follower.Notify(false);
        }
    }

    public sealed class LionSuit : MonoBehaviour {
        private const string Asset="sxcz_cny_lion_kanim";
        private const int Priority=17861;
        private KBatchedAnimController model;
        private Equipment equipment;
        private SymbolOverrideController overrides;
        private Visual helm,coat,pack;
        private bool wearing,failed,hands,feet,reported;
        private float nextCheck;
        private HashedString eyes,body,hand,foot;
        private static readonly HashedString Goggles="snapTo_goggles",Chest="snapTo_chest";
        public static bool IsAtmo(Equippable item) {
            return item!=null && item.def!=null && item.def.Id==AtmoSuitConfig.ID;
        }
        public void Notify(bool on) {
            wearing=on;
            nextCheck=Time.unscaledTime+.25f;
            if(!on)Release();
        }
        private void Start() {
            model=GetComponent<KBatchedAnimController>();
            equipment=GetComponent<Equipment>();
            nextCheck=0;
        }
        private void OnDisable() { Release(); nextCheck=0f; }
        private void Release() {
            if(helm!=null)helm.Dispose();
            if(coat!=null)coat.Dispose();
            if(pack!=null)pack.Dispose();
            helm=coat=pack=null;
            if(overrides!=null && (hands || feet)) {
                if(hands)overrides.RemoveSymbolOverride(hand,Priority);
                if(feet)overrides.RemoveSymbolOverride(foot,Priority);
                overrides.ApplyOverrides();
            }
            hands=feet=false;
        }
        private void Install() {
            KAnimFile file;
            if(!Assets.TryGetAnim(Asset,out file))throw new InvalidOperationException("Missing "+Asset);
            var slots=Db.Get().AccessorySlots;
            eyes=slots.Eyes.targetSymbolId;
            body=slots.Body.targetSymbolId;
            hand=slots.Hand.targetSymbolId;
            foot=slots.Foot.targetSymbolId;
            float scale=Mod.Config.lionScale;
            helm=new Visual(Asset,transform,Grid.SceneLayer.Front,-.008f,"helmet",scale);
            coat=new Visual(Asset,transform,Grid.SceneLayer.Front,-.004f,"jacket",scale);
            pack=new Visual(Asset,transform,Grid.SceneLayer.Creatures,.01f,"pack",scale);
            // Override only the two limb symbols, so paired hands and boots keep their native motion.
            overrides=GetComponent<SymbolOverrideController>();
            if(overrides!=null) {
                var b=file.GetData().build;
                var g=b.GetSymbol("sxcz_cny_lion_glove");
                var f=b.GetSymbol("sxcz_cny_lion_boot");
                if(g!=null) { overrides.AddSymbolOverride(hand,g,Priority);hands=true; }
                if(f!=null) { overrides.AddSymbolOverride(foot,f,Priority);feet=true; }
                overrides.ApplyOverrides();
            }
        }
        private bool TryAnchor(HashedString key,Vector3 root,out Vector3 p,out float angle) {
            bool valid;
            var m=model.GetSymbolTransform(key,out valid);
            p=new Vector3(m.m03,m.m13,root.z);
            angle=0;
            if(!valid || !((p-root).sqrMagnitude<8f))return false;
            angle=Mathf.Atan2(m.m10,m.m00)*Mathf.Rad2Deg;
            if(angle>90)angle-=180;
            if(angle< -90)angle+=180;
            return true;
        }
        private void LateUpdate() {
            if(failed || model==null)return;
            try {
                if(Time.unscaledTime>=nextCheck) {
                    nextCheck=Time.unscaledTime+.5f;
                    if(equipment!=null) {
                        var slot=equipment.GetSlot(Db.Get().AssignableSlots.Suit);
                        if(slot!=null) {
                            var eq=slot.assignable as Equippable;
                            bool actual=IsAtmo(eq) && eq.isEquipped;
                            if(wearing!=actual)Notify(actual);
                        }
                    }
                }
                if(!wearing)return;
                bool visible=model.enabled && model.IsVisible();
                if(!visible){
                    if(helm!=null){helm.Visible(false);coat.Visible(false);pack.Visible(false);}
                    return;
                }
                if(helm==null)Install();
                Vector3 root=model.PositionIncludingOffset;
                Vector3 head,torso;float ha,ta;
                bool followHead=TryAnchor(Goggles,root,out head,out ha) || TryAnchor(eyes,root,out head,out ha);
                bool followTorso=TryAnchor(Chest,root,out torso,out ta) || TryAnchor(body,root,out torso,out ta);
                if(!followHead)head=root+Vector3.up*1.23f;
                if(!followTorso)torso=root+Vector3.up*.68f;
                bool mirror=!model.FlipX;
                float sign=mirror?-1:1;
                if(!reported && Mod.Config.diagnostics) {
                    Log.Info("Lion anchors head="+followHead+" chest="+followTorso+" hand="+hands+" foot="+feet);
                    reported=true;
                }
                helm.Visible(true);coat.Visible(true);pack.Visible(true);
                helm.Move(head,mirror,ha,model);
                coat.Move(torso,mirror,ta,model);
                pack.Move(torso+new Vector3(-.295f*sign,.06f,0f),mirror,ta,model);
            } catch(Exception e) {
                failed=true; Log.Warn("Lion skin disabled for this wearer. "+e);
                Release();
            }
        }
    }
}
