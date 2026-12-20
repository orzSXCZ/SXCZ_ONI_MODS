using UnityEngine;
using KSerialization;
namespace SXCZ.CNY {
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class HangingDecor : KMonoBehaviour {
        protected override void OnSpawn() {
            base.OnSpawn();
            var anim=GetComponent<KBatchedAnimController>();
            anim.Play("on",KAnim.PlayMode.Loop);
            anim.SetElapsedTime((GetInstanceID() & 127)/32f);
        }
    }
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class LanternPower : KMonoBehaviour {
        private Operational power;
        private int subscription;
        protected override void OnSpawn() {
            base.OnSpawn();
            power=GetComponent<Operational>();
            subscription=Subscribe((int)GameHashes.OperationalChanged,Refresh);
            Refresh(null);
        }
        void Refresh(object data) {
            bool on=power.IsOperational;
            if(power.IsActive!=on) power.SetActive(on);
            GetComponent<KBatchedAnimController>().Play(on?"on":"off",KAnim.PlayMode.Loop);
        }
        protected override void OnCleanUp() {
            Unsubscribe(ref subscription);
            base.OnCleanUp();
        }
    }
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PaperChoice : KMonoBehaviour, ISidescreenButtonControl {
        [Serialize] private int animal;
        private int subscription;
        protected override void OnSpawn() {
            base.OnSpawn();
            subscription=Subscribe((int)GameHashes.CopySettings,Copy);
            Set(animal);
        }
        protected override void OnCleanUp() {
            Unsubscribe(ref subscription);
            base.OnCleanUp();
        }
        private void Copy(object data) {
            var source=data as GameObject;
            if(source==null)return;
            var other=source.GetComponent<PaperChoice>();
            if(other!=null)Set(other.animal);
        }
        private void Set(int n) {
            animal=Rules.Index(n);
            GetComponent<KBatchedAnimController>().Play("animal_"+animal,KAnim.PlayMode.Loop);
        }
        public string SidescreenTitle {get {return Text.In("生肖窗花","Zodiac");}}
        public string SidescreenButtonText {get {return Text.In("切换生肖","Next animal");}}
        public string SidescreenButtonTooltip {get {return Text.In("当前生肖为"+Rules.Signs[animal]+"，点击切换到"+Rules.Signs[Rules.Index(animal+1)]+"。",
            Rules.Names[animal]+" → "+Rules.Names[Rules.Index(animal+1)]);}}
        public void OnSidescreenButtonPressed() { Set(animal+1); }
        public void SetButtonTextOverride(ButtonMenuTextOverride textOverride) { }
        public bool SidescreenEnabled() {return true;}
        public bool SidescreenButtonInteractable() {return true;}
        public int HorizontalGroupID() {return -1;}
        public int ButtonSideScreenSortOrder() {return 20;}
    }
}
