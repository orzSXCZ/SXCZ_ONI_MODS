using System;
using UnityEngine;
namespace SXCZ.CNY {
    // Short-lived, unpersisted animation controller. No new entity or chore is created.
    internal sealed class Visual : IDisposable {
        private KBatchedAnimController anim;
        private string clip;
        private readonly float z;
        private readonly float phase;
        private Vector3 lastPosition;
        private bool positioned;
        public bool Ready {get {return anim!=null && anim.isActiveAndEnabled && anim.GetCurrentAnim()!=null;}}
        public Visual(string file, Transform owner, Grid.SceneLayer layer, float depth, string first,
                      float scale, float delay=0f) {
            phase=delay;
            z=Grid.GetLayerZ(layer)+depth;
            try {
                anim=FXHelpers.CreateEffect(file,owner.position,owner,false,layer,true);
                if(anim==null) throw new InvalidOperationException("Unavailable effect "+file);
                anim.destroyOnAnimComplete=false;
                anim.initialAnim=first;
                anim.initialMode=KAnim.PlayMode.Loop;
                anim.animScale=scale;
                anim.isMovable=true;
                anim.gameObject.SetActive(true);
                Play(first);
            } catch { Dispose(); throw; }
        }
        public void Play(string name) {
            if(clip==name)return;
            if(!anim.HasAnimation(name))throw new InvalidOperationException("Missing clip "+name);
            anim.Play(name,KAnim.PlayMode.Loop);
            if(phase>0f)anim.SetElapsedTime(phase);
            clip=name;
        }
        public void Move(Vector3 p,bool mirror,float angle,KBatchedAnimController model) {
            p.z=z;
            bool changed=!positioned || lastPosition!=p || anim.transform.position!=p;
            if(changed) {
                anim.transform.SetPosition(p);
                lastPosition=p;
                positioned=true;
            }
            if(anim.FlipX!=mirror) { anim.FlipX=mirror;changed=true; }
            if(!Mathf.Approximately(anim.Rotation,angle)) { anim.Rotation=angle;changed=true; }
            if(!Same(anim.TintColour,model.TintColour)) { anim.TintColour=model.TintColour;changed=true; }
            if(!Same(anim.HighlightColour,model.HighlightColour)) { anim.HighlightColour=model.HighlightColour;changed=true; }
            if(anim.OverlayColour!=model.OverlayColour) { anim.OverlayColour=model.OverlayColour;changed=true; }
            if(changed)anim.SetDirty();
        }
        private static bool Same(Color32 a,Color32 b) {
            return a.r==b.r && a.g==b.g && a.b==b.b && a.a==b.a;
        }
        public void Visible(bool yes) {
            if(anim==null)return;
            if(anim.gameObject.activeSelf!=yes) {
                anim.gameObject.SetActive(yes);
                if(yes) { positioned=false; var old=clip; clip=null; Play(old); }
            }
        }
        public void Dispose() {
            if(anim!=null) {
                anim.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(anim.gameObject);
                anim=null;
            }
        }
    }
}
