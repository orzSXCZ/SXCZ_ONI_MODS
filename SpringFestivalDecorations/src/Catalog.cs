using TUNING;
using UnityEngine;

namespace SXCZ.CNY {
    internal sealed class Item {
        public readonly string Id, Anim, Zh, En, ZhDesc, EnDesc, ZhEffect, EnEffect;
        public readonly int W, H, Decor, Radius;
        public readonly string[] Materials;
        public readonly float[] Mass;
        public readonly bool Ceiling;
        public Item(string id,string art,string zh,string en,int w,int h,bool ceiling,int decor,int radius,
                    string[] materials,float[] mass,string zhDesc,string enDesc,
                    string zhEffect="提高周围的装饰度。",string enEffect="Improves nearby Decor.") {
            Id="SXCZ_CNY_"+id; Anim="sxcz_cny_"+art+"_kanim"; Zh=zh; En=en;
            W=w; H=h; Ceiling=ceiling; Decor=decor; Radius=radius; Materials=materials; Mass=mass;
            ZhDesc=zhDesc; EnDesc=enDesc; ZhEffect=zhEffect; EnEffect=enEffect;
        }
    }
    internal static class Catalog {
        public static readonly Item Fu = new Item("Fu","fu","倒福","Good Fortune",1,1,false,5,2,
            new[]{MATERIALS.BUILDABLERAW},new[]{5f},"福倒了，福就到了。","Turn fortune upside down and it arrives at your door.");
        public static readonly Item Paper = new Item("Paper","zodiac","十二生肖窗花","Zodiac Paper Cut",1,1,false,5,2,
            new[]{MATERIALS.BUILDABLERAW},new[]{5f},"一圈梅花，十二位轮流值班的小客人。","Twelve little guests take turns among the plum blossoms.",
            "提高装饰度。选中后可以切换生肖，也可以复制设置。","Improves Decor. Select to change the animal or copy its settings.");
        public static readonly Item Knot = new Item("Knot","knot","中国结","Chinese Knot",1,2,true,10,3,
            new[]{MATERIALS.BUILDINGFIBER},new[]{1f},"一根红绳绕了好多圈，谁都舍不得解开。","One long red cord, tied for good luck.");
        public static readonly Item Lantern = new Item("Lantern","lantern","新春红灯笼","New Year Lantern",1,1,true,8,3,
            new[]{MATERIALS.METAL,MATERIALS.BUILDINGFIBER},new[]{10f,1f},"给晚班回家的复制人留一盏灯。","A warm welcome for the night shift.",
            "通电时发出暖光。断电后仍可提供装饰度。","Casts a warm light while powered. Retains its Decor without power.");
        public static readonly Item Fire = new Item("Crackers","crackers","红色挂鞭炮","Hanging Firecrackers",1,2,true,10,3,
            new[]{MATERIALS.BUILDABLERAW,MATERIALS.METAL},new[]{5f,1f},"挂起来热闹，睡觉时安静。","All the colour, none of the noise.",
            "一串装饰用的仿制鞭炮。不能点燃。","Decorative replicas. They cannot be lit.");
        public static readonly Item Cloud = new Item("Cloud","cloud","如意祥云","Auspicious Cloud",2,1,false,8,3,
            new[]{MATERIALS.BUILDABLERAW},new[]{10f},"这朵云不会变成雨。","No rain in the forecast.",
            "可以左右翻转的祥云墙饰。","A decorative cloud that can be mirrored horizontally.");
        public static readonly Item[] All = { Fu,Paper,Knot,Lantern,Fire,Cloud };
        public static BuildingDef Make(Item x) {
            var def = BuildingTemplates.CreateBuildingDef(x.Id,x.W,x.H,x.Anim,20,10f,
                (float[])x.Mass.Clone(),(string[])x.Materials.Clone(),800f,
                x.Ceiling ? BuildLocationRule.OnCeiling : BuildLocationRule.NotInTiles,
                new EffectorValues(x.Decor,x.Radius),NOISE_POLLUTION.NONE);
            def.Floodable=false;
            def.Overheatable=false;
            def.AudioCategory="Metal";
            def.AudioSize="small";
            def.SceneLayer=x.Ceiling ? Grid.SceneLayer.Building : Grid.SceneLayer.BuildingBack;
            def.ObjectLayer=x.Ceiling ? ObjectLayer.Building : ObjectLayer.Canvases;
            def.DefaultAnimState="on";
            if(x==Cloud) def.PermittedRotations=PermittedRotations.FlipH;
            if(x==Lantern) {
                def.RequiresPowerInput=true;
                def.PowerInputOffset=new CellOffset(0,0);
                def.EnergyConsumptionWhenActive=5f;
                def.SelfHeatKilowattsWhenActive=.15f;
                def.ViewMode=OverlayModes.Light.ID;
                def.DefaultAnimState="off";
            }
            return def;
        }
        public static void NoFoundation(Tag tag) {
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation),tag);
        }
    }
}
