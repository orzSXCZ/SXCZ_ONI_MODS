using TUNING;
using UnityEngine;

namespace Gingerbread
{
    public sealed class RedVelvetCakeConfig : IEntityConfig
    {
        public const string ID = "redvelvetcake";
        public const string Anim = "redvelvetcake_kanim";

        public static EdiblesManager.FoodInfo GetFoodInfo()
        {
            RedVelvetCakeStrings.Register();
            var existing = EdiblesManager.GetFoodInfo(ID);
            if (existing != null) return existing;

            var source = FOOD.FOOD_TYPES.SPICEBREAD;
            return new EdiblesManager.FoodInfo(ID, 4800000f, 5,
                source.PreserveTemperature, source.RotTemperature, 4800f, true, true)
            {
                StaleTime = 2400f
            }.WithOverTheMoon();
        }

        public GameObject CreatePrefab()
        {
            var food = GetFoodInfo();
            var prefab = EntityTemplates.CreateLooseEntity(ID, RedVelvetCakeStrings.Name,
                RedVelvetCakeStrings.Description, 1f, unitMass: false, Assets.GetAnim(Anim),
                "object", Grid.SceneLayer.Front, EntityTemplates.CollisionShape.RECTANGLE,
                0.85f, 0.75f, isPickupable: true);
            return EntityTemplates.ExtendEntityToFood(prefab, food);
        }

        public void OnPrefabInit(GameObject inst) { }
        public void OnSpawn(GameObject inst) { }
    }
}
