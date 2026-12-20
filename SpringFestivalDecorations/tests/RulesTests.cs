using System;
using System.IO;
using System.Linq;
using SXCZ.CNY;

class RulesTests {
    static void Assert(bool result,string message) {
        if(!result)throw new InvalidOperationException(message);
    }
    static void Main() {
        Assert(Rules.Signs.Length==12 && Rules.Names.Length==12 && string.Concat(Rules.Signs)=="鼠牛虎兔龙蛇马羊猴鸡狗猪","Zodiac order");
        Assert(Rules.Names.Distinct().Count()==12,"Unique English labels");
        for(int i=-72;i<=72;i++) {
            int index=Rules.Index(i);
            Assert(index>=0 && index<12 && Rules.Index(index+12)==index && Rules.Index(i-12)==index,"Zodiac cycle");
        }
        Assert(Rules.Index(-1)==11 && Rules.Index(12)==0,"Boundary wrap");
        Assert(Rules.Scale(.1f)==.65f && Rules.Scale(2f)==1.4f && Rules.Scale(.88f)==.88f,"Scale");
        Assert(Rules.Scale(float.NaN)==1 && Rules.Scale(float.PositiveInfinity)==1,"Nonfinite scale");
        string[] still={null,"idle","breath","happy","threat_display"};
        foreach(var s in still) {
            Assert(Rules.HeadClip(s,false)=="idle","Idle "+s);
            Assert(Rules.HeadClip(s,true)=="walk","Moving "+s);
        }
        foreach(var s in new[]{"eat_pre","EATING","plant_eat","CHEW","tend_crop","pollinate","feed","graze"})
            Assert(Rules.HeadClip(s,true)=="tend","Feeding "+s);
        foreach(var s in new[]{"sleep_loop","dead","death","stunned","trussed","trapped","rest"})
            Assert(Rules.HeadClip(s,true)=="rest","Closed eyes "+s);
        Assert(Rules.SegmentClip(true,true)=="tail_walk" && Rules.SegmentClip(true,false)=="tail_idle","Tail");
        Assert(Rules.SegmentClip(false,true)=="bead_walk" && Rules.SegmentClip(false,false)=="bead_idle","Body");
        var items=Catalog.All;
        Assert(items.Length==6 && items.Select(i=>i.Id).Distinct().Count()==6,"Distinct buildings");
        Assert(items.Select(i=>i.Anim).Distinct().Count()==6 && items.Count(i=>i.Ceiling)==3,"Art and placement");
        foreach(var item in items) {
            Assert(item.Materials.Length==item.Mass.Length && item.Mass.All(kg=>kg>0),item.Zh+" mass");
            Assert(item.Materials.All(m=>new[]{"Metal","BuildableRaw","BuildingFiber"}.Contains(m)),item.Zh+" material");
            Assert(item.Decor>0 && item.Radius>0 && item.W>=1 && item.H>=1,item.Zh+" decor");
            string prefix=item.Anim.Substring(0,item.Anim.Length-"_kanim".Length);
            foreach(string ext in new[]{"_0.png","_anim.bytes","_build.bytes"})
                Assert(File.Exists(Path.Combine("ChineseNewYear","anim","assets",prefix,prefix+ext)),item.Anim+ext);
            Console.WriteLine("OK "+item.Id+" "+item.W+"x"+item.H+" "+item.Mass.Sum()+" kg");
        }
        Assert(Catalog.Lantern.Ceiling && Catalog.Lantern.Mass.Sum()==11,"Lantern");
        Assert(Catalog.Cloud.W==2 && !Catalog.Cloud.Ceiling,"Cloud");
        Console.WriteLine("PASS: catalog, building art links, zodiac, scale bounds and animation rules");
    }
}
