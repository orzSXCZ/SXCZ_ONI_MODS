using System.Collections.Generic;

namespace Gingerbread
{
    public static class GingerbreadRecipe
    {
        public static ComplexRecipe Register()
        {
            var ingredients = new[]
            {
                new ComplexRecipe.RecipeElement("ColdWheatSeed", 8f),
                new ComplexRecipe.RecipeElement(SpiceNutConfig.ID, 1f),
                new ComplexRecipe.RecipeElement("RawEgg", 0.25f)
            };
            var results = new[]
            {
                new ComplexRecipe.RecipeElement(GingerbreadConfig.ID, 1f,
                    ComplexRecipe.RecipeElement.TemperatureOperation.Heated)
            };
            string id = ComplexRecipeManager.MakeRecipeID(GourmetCookingStationConfig.ID, ingredients, results);
            var manager = ComplexRecipeManager.Get();
            foreach (var recipe in manager.preProcessRecipes)
                if (recipe.id == id) return recipe;
            foreach (var recipe in manager.recipes)
                if (recipe.id == id) return recipe;

            var source = SpiceBreadConfig.recipe;
            var created = new ComplexRecipe(id, ingredients, results)
            {
                time = source.time,
                description = GingerbreadStrings.RecipeDescription,
                nameDisplay = source.nameDisplay,
                fabricators = new List<Tag>(source.fabricators),
                sortOrder = source.sortOrder + 1,
                requiredTech = source.requiredTech,
                RequiresAllIngredientsDiscovered = source.RequiresAllIngredientsDiscovered
            };
            created.SetDLCRestrictions(source.GetRequiredDlcIds(), source.GetForbiddenDlcIds());
            return created;
        }
    }
}
