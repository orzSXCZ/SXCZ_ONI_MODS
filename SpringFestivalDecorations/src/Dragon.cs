using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SXCZ.CNY {
    [HarmonyPatch(typeof(DivergentWormConfig),nameof(DivergentWormConfig.OnSpawn))]
    internal static class OnAdultSpawn {
        static void Postfix(GameObject __0) {
            if(!Mod.Config.dragonGrub || __0==null)return;
            var id=__0.GetComponent<KPrefabID>();
            if(id!=null && id.IsPrefabID(DivergentWormConfig.ID))__0.AddOrGet<Dragon>();
        }
    }
    // Keep the native controllers and their animation events running. Only the
    // visible drawings are replaced, and only after the entire puppet is ready.
    public sealed class Dragon : MonoBehaviour {
        const string Asset="sxcz_cny_long_kanim";
        private sealed class Link : IDisposable {
            public KBatchedAnimController original;
            public SegmentedCreature.CreatureSegment segment;
            public Visual art;
            public bool tail;
            private readonly List<KAnimHashedString> covered=new List<KAnimHashedString>();
            public void Cover() {
                if(covered.Count!=0)return;
                var build=original.curBuild;
                if(build==null || build.symbols==null)throw new InvalidOperationException("Missing segment symbols");
                foreach(var symbol in build.symbols) {
                    if(symbol==null || (symbol.flags & (int)KAnim.SymbolFlags.SnapTo)!=0)continue;
                    if(!original.GetSymbolVisiblity(symbol.hash))continue;
                    covered.Add(symbol.hash);
                    original.SetSymbolVisiblity(symbol.hash,false);
                }
            }
            public void Restore() {
                if(original!=null)foreach(var s in covered)original.SetSymbolVisiblity(s,true);
                covered.Clear();
            }
            public void Dispose() {
                if(art!=null)art.Dispose();
                Restore();
            }
        }
        private readonly List<Link> links=new List<Link>();
        private KBatchedAnimController model;
        private SegmentedCreature.Instance rig;
        private int framesWaiting;
        private bool failed,reported,mirrored;
        private Vector3 previous;
        private float movingUntil;
        private string lastAnim,headClip;
        private bool lastMoving;

        private void Start() {
            model=GetComponent<KBatchedAnimController>();
            previous=transform.position;
            if(model!=null)mirrored=!model.FlipX;
        }
        private void OnDisable() { Release(); }
        private void Release() {
            foreach(var part in links)part.Dispose();
            links.Clear();
            rig=null; framesWaiting=0;lastAnim=null;
        }
        private bool Bind() {
            rig=gameObject.GetSMI<SegmentedCreature.Instance>();
            if(rig==null || rig.segments==null || rig.segments.Count<2 || model.curBuild==null)return false;
            KAnimFile file;
            if(!Assets.TryGetAnim(Asset,out file))throw new InvalidOperationException("Missing "+Asset);
            var first=rig.GetHeadSegmentNode();
            var body=rig.GetFirstBodySegmentNode();
            if(first==null || body==null)return false;
            bool forward=body.Previous==first || (body.Next!=first && body.Previous==null);
            var nodes=new List<SegmentedCreature.CreatureSegment>();
            for(var node=body;node!=null && node!=first;node=forward ? node.Next : node.Previous) {
                if(node.Value==null || node.Value.animController==null || node.Value.animController.curBuild==null)return false;
                if(node.Value.animController!=model)nodes.Add(node.Value);
            }
            if(nodes.Count<1)return false;
            var head=new Link {original=model};
            links.Add(head);
            head.art=new Visual(Asset,transform,Grid.SceneLayer.Creatures,-.030f,"idle",Mod.Config.dragonScale);
            for(int i=0;i<nodes.Count;i++) {
                var node=nodes[i];
                var part=new Link {original=node.animController,segment=node,tail=i==nodes.Count-1};
                links.Add(part);
                part.art=new Visual(Asset,transform,Grid.SceneLayer.Creatures,
                    -.028f+.002f*i,Rules.SegmentClip(part.tail,false),Mod.Config.dragonScale,.16f*(nodes.Count-1-i));
            }
            if(Mod.Config.diagnostics && !reported) {
                Log.Info("Adult Grubgrub has "+nodes.Count+" linked body/tail controllers. Config count="+
                    rig.def.numBodySegments+", min/max spacing="+rig.def.minSegmentSpacing+"/"+rig.def.maxSegmentSpacing);
                foreach(var part in links){
                    var names=new List<string>();
                    foreach(var s in part.original.curBuild.symbols)if(s!=null)names.Add(s.hash.ToString());
                    Log.Info(part.original.curBuild.name+" "+string.Join(",",names.ToArray()));
                }
                reported=true;
            }
            return true;
        }
        private void LateUpdate() {
            if(failed || model==null)return;
            try { Follow(); }
            catch(Exception e) {
                failed=true;
                Log.Warn("Dragon visual disabled for this critter. "+e);
                Release();
            }
        }
        private void Follow() {
            if(!model.enabled || !model.IsVisible()) {
                foreach(var p in links)p.art.Visible(false);
                return;
            }
            if(links.Count==0 && !Bind()) {
                if(++framesWaiting>300)throw new InvalidOperationException("The original segmented rig was not ready.");
                return;
            }
            Vector3 root=model.PositionIncludingOffset;
            float dx=root.x-previous.x;
            if(Mathf.Abs(dx)>.0005f && Mathf.Abs(dx)<1.5f) {
                movingUntil=Time.time+.15f;
                mirrored=dx<0;
            }
            previous=root;
            bool moving=Time.time<movingUntil;
            var current=model.GetCurrentAnim();
            string state=current==null?"":current.name;
            if(headClip==null || lastAnim!=state || lastMoving!=moving) {
                lastAnim=state;lastMoving=moving;
                headClip=Rules.HeadClip(state,moving);
            }
            // Hide both replacement and native art together during storage or pickup transitions.
            bool hideBody=current!=null && rig.def.hideBoddyWhenStartingAnimNames!=null &&
                rig.def.hideBoddyWhenStartingAnimNames.Contains(current.id);
            Vector3 prev=root;
            for(int i=0;i<links.Count;i++) {
                var p=links[i];
                if(p.original==null) { Release();return; }
                bool show=i==0 || (!hideBody && p.original.enabled && p.original.gameObject.activeInHierarchy);
                p.art.Visible(show);
                if(!show){ p.Restore(); continue; }
                bool left=mirrored;
                Vector3 anchor=root;
                float tilt=0;
                if(i>0) {
                    // Segment.Position comes from the native recorded path and includes bends.
                    anchor=p.segment.Position;
                    float x=prev.x-anchor.x,y=prev.y-anchor.y;
                    if(Mathf.Abs(x)>.04f)left=x<0;
                    if(i==1 && Mathf.Abs(x)>.06f && !moving)mirrored=left;
                    tilt=Mathf.Clamp(Mathf.Atan2(y,Mathf.Abs(x)+.001f)*Mathf.Rad2Deg,-45,45);
                    if(left)tilt=-tilt;
                    // A vertical pivot is already included in the art. Retain path elevation on steps.
                    if(Mathf.Abs(anchor.y-root.y)<.44f)anchor.y=root.y;
                }
                p.art.Play(i==0 ? headClip : Rules.SegmentClip(p.tail,moving));
                p.art.Move(anchor,left,tilt,p.original);
                prev=anchor;
            }
            foreach(var link in links)if(link.art.Ready)link.Cover();else link.Restore();
        }
    }
}
