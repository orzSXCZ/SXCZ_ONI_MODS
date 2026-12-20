// A tiny in-memory test harness for src/Controls.cs. No Unity or ONI binaries.
// The real controls receive synthetic game events and drive a recording animation sink.
using System;
using System.Collections.Generic;
using System.Reflection;
using SXCZ.CNY;
using UnityEngine;

namespace KSerialization {
    public enum MemberSerialization { OptIn }
    public class SerializationConfigAttribute:Attribute {
        public SerializationConfigAttribute(MemberSerialization mode){}
    }
    public class SerializeAttribute:Attribute {}
}
namespace UnityEngine {
    public class GameObject {
        public object Component;
        public T GetComponent<T>() where T:class { return Component as T; }
    }
}
namespace SXCZ.CNY {
    static class Text {
        public static string In(string zh,string en) { return zh; }
    }
}
public enum GameHashes { OperationalChanged=1,CopySettings=2 }
public interface ISidescreenButtonControl {}
public class ButtonMenuTextOverride {}
public static class KAnim {public enum PlayMode {Loop}}
public class KBatchedAnimController {
    public string Clip;
    public float Time;
    public void Play(string name,KAnim.PlayMode mode) { Clip=name; }
    public void SetElapsedTime(float value) {Time=value;}
}
public class Operational {
    public bool IsOperational,IsActive;
    public int Changes;
    public void SetActive(bool on) { IsActive=on; Changes++; }
}
public class KMonoBehaviour {
    public readonly Operational Power=new Operational();
    public readonly KBatchedAnimController View=new KBatchedAnimController();
    private readonly Dictionary<int,Action<object>> events=new Dictionary<int,Action<object>>();
    public T GetComponent<T>() where T:class {return (Power as T)??(View as T);}
    protected virtual void OnSpawn(){}
    protected virtual void OnCleanUp(){}
    protected int Subscribe(int key,Action<object> fn) {events.Add(key,fn);return key;}
    protected void Unsubscribe(ref int key) {events.Remove(key);key=0;}
    public void Emit(GameHashes key,object data=null) {
        Action<object> fn;
        if(events.TryGetValue((int)key,out fn))fn(data);
    }
    public void Spawn() {OnSpawn();}
    public void Remove() {OnCleanUp();if(events.Count!=0)throw new Exception("Leaked event handler");}
    protected int GetInstanceID() {return -1;}
}

static class ControlsTests {
    static void Check(bool ok,string detail) {
        if(!ok)throw new Exception(detail);
    }
    static void Main() {
        var a=new PaperChoice();
        a.Spawn();
        for(int i=0;i<24;i++) {
            Check(a.View.Clip=="animal_"+(i%12) && a.SidescreenButtonTooltip.Contains(Rules.Signs[i%12]),"Zodiac "+i);
            a.OnSidescreenButtonPressed();
        }
        var b=new PaperChoice();
        b.Spawn();
        for(int i=0;i<4;i++)a.OnSidescreenButtonPressed();
        b.Emit(GameHashes.CopySettings,new GameObject{Component=a});
        Check(b.View.Clip=="animal_4","Copy dragon");
        b.Emit(GameHashes.CopySettings,null);
        b.Emit(GameHashes.CopySettings,new GameObject());
        Check(b.View.Clip=="animal_4","Invalid source");
        var saved=typeof(PaperChoice).GetField("animal",BindingFlags.NonPublic | BindingFlags.Instance);
        Check(saved.IsDefined(typeof(KSerialization.SerializeAttribute),false),"Missing serialized field");
        var restored=new PaperChoice();
        saved.SetValue(restored,saved.GetValue(b));
        restored.Spawn();
        Check(restored.View.Clip=="animal_4","Restore from field");
        a.Remove(); b.Remove(); restored.Remove();
        var lamp=new LanternPower();
        lamp.Spawn();
        Check(!lamp.Power.IsActive && lamp.View.Clip=="off","Start unpowered");
        foreach(bool power in new[]{true,true,false,false,true,false}) {
            lamp.Power.IsOperational=power;
            lamp.Emit(GameHashes.OperationalChanged);
            Check(lamp.Power.IsActive==power && lamp.View.Clip==(power?"on":"off"),"Lamp state");
        }
        Check(lamp.Power.Changes==4,"Duplicate events");
        lamp.Remove();
        var knot=new HangingDecor();knot.Spawn();
        Check(knot.View.Clip=="on" && knot.View.Time>=0 && knot.View.Time<4,"Hanger phase");
        knot.Remove();
        Console.WriteLine("PASS: simulated button, copy, field restore, lamp power, hanging loop and cleanup");
    }
}
