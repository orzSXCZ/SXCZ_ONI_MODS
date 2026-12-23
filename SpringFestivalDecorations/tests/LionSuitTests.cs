using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using SXCZ.CNY;
using Database;

namespace HarmonyLib { class HarmonyPatch:Attribute { public HarmonyPatch(Type t,string name) {} } }
namespace Database {
    enum PermitRarity { Universal }
    enum PermitCategory { AtmoSuitHelmet=7,AtmoSuitBody,AtmoSuitGloves,AtmoSuitBelt,AtmoSuitShoes }
    class ClothingOutfitResource {
        public string Id;
        public string[] parts;
        public ClothingOutfitResource(string id,string[] ids,string label,ClothingOutfitUtility.OutfitType type,string[] a,string[] b){
            Id=id;parts=ids;
        }
    }
}
class ClothingOutfitUtility { public enum OutfitType { AtmoSuit } }
class ClothingItemInfo {
    public string id,anim;
    public PermitCategory category;
    public ClothingItemInfo(string key,string label,string desc,PermitCategory part,PermitRarity rarity,string file,string[] a,string[] b){
        id=key;category=part;anim=file;
    }
}
class Assets {
    public static string missing;
    public static bool TryGetAnim(string anim,out object file){
        file=new object();
        return anim!=missing && System.IO.File.Exists("ChineseNewYear/anim/assets/"+anim.Substring(0,anim.Length-6)+"/"+anim.Substring(0,anim.Length-6)+"_build.bytes");
    }
}
class BlueprintCollection {
    public List<ClothingItemInfo> clothingItems=new List<ClothingItemInfo>();
    public List<ClothingOutfitResource> outfits=new List<ClothingOutfitResource>();
}
class Blueprints_Default { public BlueprintCollection blueprintCollection=new BlueprintCollection(); }
class Mod { public static Mod Config=new Mod(); public bool lionSuit=true; }
class Log { public static void Warn(string s){Console.WriteLine(s);} public static void Info(string s){} }
static class InventoryOrganization {
    public static Dictionary<string,List<string>> subcategoryIdToPermitIdsMap = new Dictionary<string,List<string>>();
    public static class PermitSubcategories {
        public const string ATMOSUIT_HELMETS_BASIC="helmets", ATMOSUIT_BODIES_BASIC="bodies",
            ATMOSUIT_GLOVES_BASIC="gloves", ATMOSUIT_BELTS_BASIC="belts", ATMOSUIT_SHOES_BASIC="shoes";
    }
}
class Test {
    static void Apply(Blueprints_Default db){
        typeof(LionSuitBlueprintPatch).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{db});
    }
    static void Check(bool ok){if(!ok)throw new Exception("Wardrobe test failed");}
    static void Main(){
        var db=new Blueprints_Default();
        var c=db.blueprintCollection;
        var original=new ClothingItemInfo("permit_atmo_gloves_hatch","","",PermitCategory.AtmoSuitGloves,PermitRarity.Universal,"atmo_gloves_hatch_kanim",null,null);
        c.clothingItems.Add(original);
        Mod.Config.lionSuit=false;Apply(db);Check(c.clothingItems.Count==1);
        Mod.Config.lionSuit=true;Apply(db);Apply(db);
        Check(c.clothingItems.Count==5 && c.outfits.Count==2 && c.clothingItems[0]==original);
        Check(c.clothingItems.Select(x=>x.anim).Distinct().Count()==5);
        var groups=new[]{"helmets","bodies","gloves","belts","shoes"};
        var map=InventoryOrganization.subcategoryIdToPermitIdsMap;
        var patch=typeof(LionSuitInventoryPatch).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(var group in groups)map.Add(group,new List<string>{"existing"});
        Mod.Config.lionSuit=false;patch.Invoke(null,null);
        Check(map.Values.All(ids=>ids.Count==1));
        Mod.Config.lionSuit=true;patch.Invoke(null,null);
        for(int i=0;i<2;i++)
            Check(map[groups[i]].SequenceEqual(new[]{"existing",c.outfits[0].parts[i],c.outfits[1].parts[i]}));
        Check(groups.Skip(2).All(g=>map[g].SequenceEqual(new[]{"existing"})));
        map.Clear();map.Add("bodies",new List<string>());
        patch.Invoke(null,null);
        Check(map.Count==1 && map["bodies"].Count==2);
        Console.WriteLine("PASS: 4 wardrobe items grouped, existing items retained, disabled and missing groups");
        Check(c.outfits[0].parts.SequenceEqual(new[]{"sxcz_cny_atmo_helmet_lion","sxcz_cny_atmosuit_lion"}));
        Check(c.outfits[1].parts.SequenceEqual(new[]{"sxcz_cny_atmo_helmet_white_lion","sxcz_cny_atmosuit_white_lion","AtmoShoesBasicYellow"}));
        db=new Blueprints_Default();Assets.missing="sxcz_cny_atmosuit_lion_kanim";Apply(db);
        Check(db.blueprintCollection.outfits.Single().Id=="sxcz_cny_outfit_white_lion" && db.blueprintCollection.clothingItems.Count==2);
        Console.WriteLine("PASS: original item retained, 2 outfits, 4 distinct assets, duplicate, disabled and missing asset tests");
    }
}
