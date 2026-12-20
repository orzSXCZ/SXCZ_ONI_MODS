using System.Collections.Generic;
using TUNING;
using UnityEngine;

namespace Gingerbread
{
    public sealed class GingerbreadConfig : IEntityConfig
    {
        public const string ID = "gingerbread";
        public const string Anim = "gingerbread_kanim";

        public static EdiblesManager.FoodInfo GetFoodInfo()
        {
            GingerbreadStrings.Register();
            var existing = EdiblesManager.GetFoodInfo(ID);
            if (existing != null) return existing;

            var source = FOOD.FOOD_TYPES.SPICEBREAD;
            var food = new EdiblesManager.FoodInfo(ID, 4000000f, source.Quality,
                source.PreserveTemperature, source.RotTemperature, source.SpoilTime,
                false, source.Cooked, source.GetRequiredDlcIds(), source.GetForbiddenDlcIds());
            food.StaleTime = source.StaleTime;
            food.Effects = new List<string>(source.Effects);
            return food.WithRadiationReduction();
        }

        public GameObject CreatePrefab()
        {
            var food = GetFoodInfo();
            var prefab = EntityTemplates.CreateLooseEntity(ID, GingerbreadStrings.Name,
                GingerbreadStrings.Description, 1f, unitMass: false, Assets.GetAnim(Anim),
                "object", Grid.SceneLayer.Front, EntityTemplates.CollisionShape.RECTANGLE,
                0.9f, 0.6f, isPickupable: true);
            return EntityTemplates.ExtendEntityToFood(prefab, food);
        }

        public void OnPrefabInit(GameObject inst) { }
        public void OnSpawn(GameObject inst) { }
    }
}
