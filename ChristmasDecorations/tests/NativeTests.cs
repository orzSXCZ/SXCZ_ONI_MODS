using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Collections.Generic;
using HarmonyLib;
using Gingerbread;

internal static class NativeTests
{
    private static string managed;
    private static string mod;
    private static int passed;

    private static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string file = new AssemblyName(args.Name).Name + ".dll";
        foreach (string directory in new[] { AppDomain.CurrentDomain.BaseDirectory, mod, managed })
        {
            string path = Path.Combine(directory, file);
            if (File.Exists(path)) return Assembly.LoadFrom(path);
        }
        return null;
    }

    private static void Expect(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        passed++;
        Console.WriteLine("PASS: " + description);
    }

    public static int Main(string[] args)
    {
        managed = args[0];
        mod = args[1];
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { Run(); Console.WriteLine("Passed " + passed + " integration checks."); return 0; }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static bool AllDlc(ref bool __result) { __result = true; return false; }
    private static bool BaseGame(ref bool __result) { __result = false; return false; }
    private static bool DefWithoutUnity(object[] __args, ref BuildingDef __result)
    {
        // Capture the native factory arguments without allocating a Unity ScriptableObject.
        var def = (BuildingDef)FormatterServices.GetUninitializedObject(typeof(BuildingDef));
        AccessTools.Field(typeof(BuildingDef), "searchTerms").SetValue(def, new List<string>());
        def.PrefabID = (string)__args[0];
        def.WidthInCells = (int)__args[1];
        def.HeightInCells = (int)__args[2];
        def.ConstructionTime = (float)__args[5];
        def.Mass = (float[])__args[6];
        def.MaterialCategory = (string[])__args[7];
        def.BuildLocationRule = (BuildLocationRule)__args[9];
        def.BaseDecor = ((EffectorValues)__args[10]).amount;
        def.BaseDecorRadius = ((EffectorValues)__args[10]).radius;
        __result = def;
        return false;
    }
    private static bool AnimGroup(HashedString __0, ref KAnimGroupFile.Group __result)
    {
        __result = new KAnimGroupFile.Group(__0);
        return false;
    }

    private static bool SpriteWithoutUnity(ref UnityEngine.Sprite __result)
    {
        __result = null;
        return false;
    }

    private static bool WallpaperCategoryWithoutUnity()
    {
        // Avoid inventory thumbnails that require Unity; retain the actual category map.
        string category = InventoryOrganization.PermitSubcategories.BUILDING_WALLPAPER_FANCY;
        if (!InventoryOrganization.subcategoryIdToPermitIdsMap.ContainsKey(category))
            InventoryOrganization.subcategoryIdToPermitIdsMap.Add(category, new List<string> { "existing-wallpaper" });
        string beds = InventoryOrganization.PermitSubcategories.BUILDINGS_BED_COT;
        if (!InventoryOrganization.subcategoryIdToPermitIdsMap.ContainsKey(beds))
            InventoryOrganization.subcategoryIdToPermitIdsMap.Add(beds, new List<string> { "Bed_stringlights" });
        return false;
    }

    private static void Run()
    {
        // Replace platform queries that need the Unity player.
        var harmony = new Harmony("gingerbread.offline.tests");
        harmony.Patch(AccessTools.Method(typeof(DlcManager), "IsCorrectDlcSubscribed", new[] { typeof(string[]), typeof(string[]) }),
            prefix: new HarmonyMethod(typeof(FoodEffectTests), nameof(FoodEffectTests.CheckDlc)));
        harmony.Patch(AccessTools.Method(typeof(DlcManager), "IsCorrectDlcSubscribed", new[] { typeof(IHasDlcRestrictions) }),
            prefix: new HarmonyMethod(typeof(NativeTests), nameof(AllDlc)));
        harmony.Patch(AccessTools.Method(typeof(DlcManager), "IsExpansion1Active"),
            prefix: new HarmonyMethod(typeof(NativeTests), nameof(BaseGame)));
        foreach (var type in typeof(GingerbreadConfig).Assembly.GetTypes())
            if (type != OverTheMoonTests.JoyPatch) harmony.CreateClassProcessor(type).Patch();
        LocalizationTests.Run(harmony, mod, Expect);

        var food = GingerbreadConfig.GetFoodInfo();
        var source = TUNING.FOOD.FOOD_TYPES.SPICEBREAD;
        Expect(food.Id == "gingerbread" && source.Id == "SpiceBread", "Separate lowercase food ID; original Pepper Bread retained");
        Expect(food.CaloriesPerUnit == 4000000f && food.Quality == source.Quality,
            "Gingerbread provides 4000 kcal per kg and retains native Pepper Bread quality");
        Expect(!food.CanRot && source.CanRot && food.Cooked == source.Cooked,
            "Gingerbread never rots; native Pepper Bread remains perishable");
        Expect(food.PreserveTemperature == source.PreserveTemperature && food.RotTemperature == source.RotTemperature,
            "Preservation temperatures match native Pepper Bread");
        Expect(food.Effects.SequenceEqual(source.Effects.Concat(new[] { FoodEffects.RadiationReduction }))
            && !ReferenceEquals(food.Effects, source.Effects) && !source.Effects.Contains(FoodEffects.RadiationReduction),
            "Gingerbread receives its radiation recovery effect without changing native Pepper Bread");
        Expect(ReferenceEquals(food, GingerbreadConfig.GetFoodInfo()), "Repeated registration reuses the same food");
        Expect(EdiblesManager.GetAllLoadedFoodTypes().Count(f => f.Id == "gingerbread") == 1,
            "Food registered exactly once in the native consumables registry");

        var cake = RedVelvetCakeConfig.GetFoodInfo();
        Expect(cake.Id == "redvelvetcake" && cake.Id != food.Id,
            "Cake has a separate persistent food ID");
        Expect(cake.CaloriesPerUnit == 4800000f && cake.Quality == 5 && cake.Cooked,
            "Cake provides 4800 kcal at quality +5 and counts as cooked food");
        Expect(cake.CanRot && cake.SpoilTime == 4800f && cake.StaleTime == 2400f
            && cake.PreserveTemperature == source.PreserveTemperature && cake.RotTemperature == source.RotTemperature,
            "Cake spoils after eight cycles and becomes stale after four cycles");
        Expect(cake.GetRequiredDlcIds() == null && cake.GetForbiddenDlcIds() == null,
            "Cake is available without a DLC requirement");
        Expect(cake.Name == "Red Velvet Cake" && !string.IsNullOrEmpty(cake.Description),
            "Native FoodInfo resolves the cake's localized display strings");
        Expect(ReferenceEquals(cake, RedVelvetCakeConfig.GetFoodInfo())
            && EdiblesManager.GetAllLoadedFoodTypes().Count(f => f.Id == "redvelvetcake") == 1,
            "Repeated cake registration keeps a single native consumables entry");

        // Execute the native recipe setup with the actual mod Harmony postfix.
        var configure = AccessTools.Method(typeof(GourmetCookingStationConfig), "ConfigureRecipes");
        configure.Invoke(new GourmetCookingStationConfig(), null);
        var recipe = ComplexRecipeManager.Get().preProcessRecipes.Single(r => r.results[0].material == (Tag)"gingerbread");
        Expect(recipe.ingredients.Length == 3 && recipe.ingredients[0].material == (Tag)"ColdWheatSeed" && recipe.ingredients[0].amount == 8f
            && recipe.ingredients[1].material == SpiceNutConfig.ID && recipe.ingredients[1].amount == 1f
            && recipe.ingredients[2].material == (Tag)"RawEgg" && recipe.ingredients[2].amount == 0.25f,
            "Gas Range recipe consumes 8 grains, 1 kg Pincha Peppernut and 0.25 kg Raw Egg");
        Expect(recipe.results.Length == 1 && recipe.results[0].amount == 1f
            && recipe.results[0].temperatureOperation == ComplexRecipe.RecipeElement.TemperatureOperation.Heated
            && recipe.results[0].amount * food.CaloriesPerUnit == 4000000f,
            "Recipe produces 1 kg of heated gingerbread totaling 4000 kcal");
        float alternativeCalories = recipe.ingredients[0].amount / 3f * TUNING.FOOD.FOOD_TYPES.COLD_WHEAT_BREAD.CaloriesPerUnit
            + recipe.ingredients[2].amount * TUNING.FOOD.FOOD_TYPES.COOKED_EGG.CaloriesPerUnit;
        Expect(recipe.results[0].amount * food.CaloriesPerUnit >= alternativeCalories,
            "Gingerbread preserves the calories available from cooking its wheat and eggs separately");
        Expect(recipe.fabricators.SequenceEqual(SpiceBreadConfig.recipe.fabricators) && recipe.time == SpiceBreadConfig.recipe.time,
            "Crafting station and time match the native Pepper Bread recipe");
        Expect(ReferenceEquals(recipe, GingerbreadRecipe.Register()), "Repeated recipe registration does not duplicate it");
        Expect(SpiceBreadConfig.recipe.ingredients[0].amount == 10f && SpiceBreadConfig.recipe.ingredients[1].amount == 1f,
            "Native Pepper Bread ingredient amounts are unchanged");
        Expect(typeof(IEntityConfig).IsAssignableFrom(typeof(GingerbreadConfig)), "Food config is discoverable by the native entity loader");

        var cakeRecipe = ComplexRecipeManager.Get().preProcessRecipes.Single(r => r.results[0].material == (Tag)"redvelvetcake");
        Expect(cakeRecipe.ingredients.Length == 3
            && cakeRecipe.ingredients[0].material == (Tag)"ColdWheatSeed" && cakeRecipe.ingredients[0].amount == 3f
            && cakeRecipe.ingredients[1].material == (Tag)"RawEgg" && cakeRecipe.ingredients[1].amount == 1f
            && cakeRecipe.ingredients[2].material == (Tag)"PrickleFruit" && cakeRecipe.ingredients[2].amount == 1f,
            "Cake recipe consumes 3 grains, 1 kg Raw Egg and 1 kg Bristle Berry");
        Expect(cakeRecipe.results.Length == 1 && cakeRecipe.results[0].amount == 1f
            && cakeRecipe.results[0].temperatureOperation == ComplexRecipe.RecipeElement.TemperatureOperation.Heated,
            "Cake recipe produces one heated unit");
        Expect(cakeRecipe.fabricators.SequenceEqual(new Tag[] { GourmetCookingStationConfig.ID }) && cakeRecipe.time == 50f,
            "Cake is registered in the native Gas Range with a 50-second cook time");
        Expect(cakeRecipe.GetRequiredDlcIds() == null && cakeRecipe.GetForbiddenDlcIds() == null,
            "Cake recipe is available in both the base game and DLC saves");
        Expect(ReferenceEquals(cakeRecipe, RedVelvetCakeRecipe.Register()) && cakeRecipe.id != recipe.id,
            "Cake and gingerbread recipes remain distinct without duplicate registration");
        Expect(typeof(IEntityConfig).IsAssignableFrom(typeof(RedVelvetCakeConfig)),
            "Cake config is discoverable by the native entity loader");
        VerifyWreath(harmony);
        VerifyWallpaper(harmony);
        Console.WriteLine("Food: " + food.CaloriesPerUnit / 1000f + " kcal, quality " + food.Quality + ", cook time " + recipe.time + " s");
        // Substitute the Unity asset lookup, keeping both binary parsers native.
        harmony.Patch(AccessTools.Method(typeof(KAnimGroupFile), "GetGroup"),
            prefix: new HarmonyMethod(typeof(NativeTests), nameof(AnimGroup)));
        VerifyAnimation("gingerbread");
        VerifyAnimation("redvelvetcake");
        VerifyAnimation("christmaswreath", "off", "place", "ui");
        VerifyAnimation("christmaswallpaper", "off", "place", "ui");
        VerifyAnimation("gingerbreadwallpaper", "off", "place", "ui");
        var database = ChristmasHatTests.Run(harmony, mod, Expect);
        FoodEffectTests.Run(database, Expect);
        OverTheMoonTests.Run(database, Expect);
        ChristmasCotTests.Run(mod, Expect);
        ChristmasCottageCotTests.Run(mod, Expect);
        ChristmasSnowGlobeTests.Run(mod, Expect);
    }

    private static void VerifyWallpaper(Harmony harmony)
    {
        var collection = new BlueprintCollection();
        var provider = new Blueprints_Default { blueprintCollection = collection };
        provider.SetupBuildingFacades();
        provider.SetupBuildingFacades();
        Expect(collection.buildingFacades.Count == 4,
            "Native default-blueprint setup registers both wallpapers and both cots exactly once");
        var info = collection.buildingFacades.Single(item => item.id == ChristmasWallpaper.ID);
        Expect(info.id == ChristmasWallpaper.ID && info.prefabId == ExteriorWallConfig.ID
            && info.animFile == ChristmasWallpaper.Anim,
            "Wallpaper is an ExteriorWall facade with its own persistent ID and animation");
        Expect(info.name == "Christmas Stripe Wallpaper" && !string.IsNullOrEmpty(info.desc),
            "Wallpaper blueprint resolves its localized name and description");
        var gingerbreadInfo = collection.buildingFacades.Single(item => item.id == ChristmasWallpaper.GingerbreadID);
        Expect(gingerbreadInfo.prefabId == ExteriorWallConfig.ID
            && gingerbreadInfo.animFile == ChristmasWallpaper.GingerbreadAnim,
            "Gingerbread wallpaper has a separate ExteriorWall facade and animation");
        Expect(gingerbreadInfo.name == "Gingerbread Wallpaper" && !string.IsNullOrEmpty(gingerbreadInfo.desc),
            "Gingerbread wallpaper resolves its localized name and description");

        // Supply the registered catalogue without calling Unity's Application.isPlaying.
        var previous = AccessTools.Field(typeof(Blueprints), "instance").GetValue(null);
        AccessTools.Field(typeof(Blueprints), "instance").SetValue(null, new Blueprints { all = collection });
        var facades = new Database.BuildingFacades(null);
        AccessTools.Field(typeof(Blueprints), "instance").SetValue(null, previous);
        var facade = facades.Get(ChristmasWallpaper.ID);
        Expect(facade.PrefabID == ExteriorWallConfig.ID && facade.AnimFile == ChristmasWallpaper.Anim,
            "Native BuildingFacades imports the wallpaper into the runtime catalogue");
        Expect(facade.IsUnlocked() && !facade.IsOwnableOnServer()
            && facade.GetRequiredDlcIds() == null && facade.GetForbiddenDlcIds() == null,
            "Wallpaper is available locally without an account item or DLC requirement");
        var gingerbreadFacade = facades.Get(ChristmasWallpaper.GingerbreadID);
        Expect(gingerbreadFacade.PrefabID == ExteriorWallConfig.ID
            && gingerbreadFacade.AnimFile == ChristmasWallpaper.GingerbreadAnim,
            "Native BuildingFacades imports the gingerbread wallpaper alongside the stripe wallpaper");
        Expect(gingerbreadFacade.IsUnlocked() && !gingerbreadFacade.IsOwnableOnServer()
            && gingerbreadFacade.GetRequiredDlcIds() == null && gingerbreadFacade.GetForbiddenDlcIds() == null,
            "Gingerbread wallpaper is available without an account item or DLC requirement");

        harmony.Patch(AccessTools.Method(typeof(Assets), "GetSprite"),
            prefix: new HarmonyMethod(typeof(NativeTests), nameof(SpriteWithoutUnity)));
        var generate = AccessTools.Method(typeof(InventoryOrganization), "GenerateSubcategories");
        harmony.Patch(generate, prefix: new HarmonyMethod(typeof(NativeTests), nameof(WallpaperCategoryWithoutUnity)));
        generate.Invoke(null, null);
        generate.Invoke(null, null);
        var permits = InventoryOrganization.subcategoryIdToPermitIdsMap[
            InventoryOrganization.PermitSubcategories.BUILDING_WALLPAPER_FANCY];
        Expect(permits.Count(id => id == ChristmasWallpaper.ID) == 1 && permits.Contains("existing-wallpaper")
            && InventoryOrganization.GetPermitSubcategory(facade) == InventoryOrganization.PermitSubcategories.BUILDING_WALLPAPER_FANCY,
            "Native inventory setup lists the wallpaper once and retains existing entries");
        Expect(permits.Count(id => id == ChristmasWallpaper.GingerbreadID) == 1
            && InventoryOrganization.GetPermitSubcategory(gingerbreadFacade)
                == InventoryOrganization.PermitSubcategories.BUILDING_WALLPAPER_FANCY,
            "Native inventory setup lists gingerbread wallpaper once in the wallpaper category");
    }

    private static void VerifyWreath(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(BuildingTemplates), "CreateBuildingDef"),
            prefix: new HarmonyMethod(typeof(NativeTests), nameof(DefWithoutUnity)));
        var config = new ChristmasWreathConfig();
        var def = config.CreateBuildingDef();
        Expect(def.PrefabID == ChristmasWreathConfig.ID && def.WidthInCells == 1 && def.HeightInCells == 1,
            "Wreath is a discoverable one-cell building");
        Expect(def.Mass.SequenceEqual(new[] { 25f })
            && def.MaterialCategory.SequenceEqual(new[] { GameTags.BuildingWood.ToString() }),
            "Wreath construction accepts only 25 kg of wood");
        Expect(def.BuildLocationRule == BuildLocationRule.Anywhere
            && def.SceneLayer == Grid.SceneLayer.InteriorWall && def.AlwaysOperational && !def.RequiresPowerInput,
            "Wreath uses the painting layer without floor support or power");
        Expect(def.BaseDecor == 20 && def.BaseDecorRadius == 4 && def.DefaultAnimState == "off",
            "Wreath supplies 20 Decor within four tiles with its completed sprite");
        Mod.RegisterPlan();
        Mod.RegisterPlan();
        var plan = TUNING.BUILDINGS.PLANORDER.Find(p => p.category == new HashedString("Furniture"));
        Expect(plan.buildingAndSubcategoryData.Count(p => p.Key == ChristmasWreathConfig.ID) == 1
            && plan.buildingAndSubcategoryData.Single(p => p.Key == ChristmasWreathConfig.ID).Value == "decor",
            "Furniture registers the wreath once in its decoration subcategory");
        Expect((string)Strings.Get("STRINGS.BUILDINGS.PREFABS.CHRISTMASWREATH.NAME") == "Wreath"
            && !string.IsNullOrEmpty(Strings.Get("STRINGS.BUILDINGS.PREFABS.CHRISTMASWREATH.EFFECT")),
            "Wreath name and effect resolve through the native building string table");
        Expect(config.GetRequiredDlcIds() == null && config.GetForbiddenDlcIds() == null,
            "Wreath is available without a DLC requirement");
    }

    private static void VerifyAnimation(string id, params string[] states)
    {
        bool wallpaper = id == "christmaswallpaper" || id == "gingerbreadwallpaper";
        if (states.Length == 0) states = new[] { "object", "ui" };
        Console.WriteLine("Animation: " + id);
        var data = new KBatchGroupData(new HashedString(id + "-test"));
        var file = new KAnimFileData(id + "_kanim");
        string directory = Path.Combine(mod, "anim", "assets", id);
        var buildReader = new FastReader(File.ReadAllBytes(Path.Combine(directory, id + "_build.bytes")));
        int index = KGlobalAnimParser.ParseBuildData(data, new KAnimHashedString(id + "_kanim"),
            buildReader, new System.Collections.Generic.List<UnityEngine.Texture2D> { null });
        Expect(index == 0 && buildReader.IsFinished && data.GetSymbolCount() == (wallpaper || id == "christmaswreath" ? 3 : 2),
            "Native BILD parser accepts the complete build and all symbols");
        KGlobalAnimParser.PostParse(data);
        var animReader = new FastReader(File.ReadAllBytes(Path.Combine(directory, id + "_anim.bytes")));
        KGlobalAnimParser.ParseAnimData(data, new HashedString(id + "_kanim"), animReader, file);
        Expect(animReader.IsFinished && file.animCount == states.Length && file.elementCount == states.Length,
            "Native ANIM parser accepts all animations without missing symbols");
        Expect(states.All(state => data.anims.Any(a => a.name == state)),
            "Required world, placement and menu animation names are available");
        var world = data.symbolFrameInstances[0];
        var ui = data.symbolFrameInstances[1];
        if (id == "gingerbread" || id == "redvelvetcake")
        {
            float widthRatio = (world.uvMax.x - world.uvMin.x) / (ui.uvMax.x - ui.uvMin.x);
            float heightRatio = (world.uvMax.y - world.uvMin.y) / (ui.uvMax.y - ui.uvMin.y);
            Expect(world.buildImageIdx == ui.buildImageIdx
                && Math.Abs(widthRatio - 0.88f) < 0.005f && Math.Abs(heightRatio - 0.88f) < 0.005f
                && world.uvMin + world.uvMax == ui.uvMin + ui.uvMax
                && world.bboxMax.y - world.bboxMin.y == (id == "gingerbread" ? 156f : 154f),
                "Food menu UVs add centered margins for 12 percent smaller icons, retaining world height");
        }
        else
        {
            Expect(world.uvMin == ui.uvMin && world.uvMax == ui.uvMax && world.buildImageIdx == ui.buildImageIdx,
                "Both native symbols use the same texture region");
        }
        if (id == "christmaswreath")
        {
            Expect(world.bboxMax.x - world.bboxMin.x > 200f
                && world.bboxMax.x - world.bboxMin.x < 235f
                && world.bboxMax.y - world.bboxMin.y == 235f
                && (world.bboxMin.x + world.bboxMax.x) == 0f
                && (world.bboxMin.y + world.bboxMax.y) / 2f == -100f,
                "Wreath art extends beyond one cell at 125 percent size while retaining its center");
            var placement = data.symbolFrameInstances[2];
            Expect(placement.uvMin != world.uvMin && placement.uvMax != world.uvMax
                && placement.buildImageIdx == world.buildImageIdx
                && placement.bboxMin == world.bboxMin && placement.bboxMax == world.bboxMax,
                "Wreath placement uses its own white texture at the completed wreath's size and position");
        }
        if (wallpaper)
        {
            Expect(world.bboxMax.x - world.bboxMin.x == 200f
                && world.bboxMax.y - world.bboxMin.y == 200f,
                "Wallpaper covers exactly one cell without changing its repeat size");
            var icon = data.symbolFrameInstances[2];
            Expect(icon.uvMin != world.uvMin && icon.uvMax != world.uvMax
                && icon.buildImageIdx == world.buildImageIdx,
                "Wallpaper menu uses a separate folded-paper icon while placement retains the flat tile");
        }
    }
}
