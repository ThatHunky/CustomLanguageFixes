using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace UkrUtilities
{
    // Dialogue.randomName для мод-мови складає ім'я з латинських складів. Даємо ім'я зі списків:
    // дітям — людські за статтю, тваринам — клички за статтю, решті (улюбленці, новонароджені
    // тварини, кінь, %name) — нейтральні.
    //
    // Усе, що гра може перейменувати чи закрити, беремо рефлексією за назвою. Пряме посилання не
    // можна: якщо член зникне, SMAPI забракує ВЕСЬ мод ще до запуску, а animalBeingPurchased на ПК
    // public, але на Android private. Чого не знайшли — та гілка тихо спрощується.
    internal static class NamePatch
    {
        private static readonly FieldInfo FarmEventF = AccessTools.Field(typeof(Game1), "farmEvent");
        private static readonly FieldInfo TitleF = AccessTools.Field(typeof(NamingMenu), "title");
        private static readonly FieldInfo PurchasedAnimalF = AccessTools.Field(typeof(PurchaseAnimalsMenu), "animalBeingPurchased");
        private static readonly MethodInfo IsMaleM = AccessTools.Method(typeof(FarmAnimal), "isMale", Type.EmptyTypes);
        private static readonly MethodInfo NameTakenM =
            AccessTools.Method(typeof(Utility), "areThereAnyOtherAnimalsWithThisName", new[] { typeof(string) });

        private static NameLists _names;
        private static Func<bool> _enabled;
        private static Func<bool> _animals;

        public static void Init(NameLists names, Func<bool> enabled, Func<bool> animals)
        {
            _names = names;
            _enabled = enabled;
            _animals = animals;
        }

        public static void Apply(Harmony harmony)
        {
            harmony.Patch(
                original: AccessTools.Method(typeof(Dialogue), "randomName")
                    ?? throw new MissingMethodException(nameof(Dialogue), "randomName"),
                prefix: new HarmonyMethod(typeof(NamePatch), nameof(RandomNamePrefix)));
        }

        // Стартове ім'я тварина отримує в конструкторі, коли її статі ще ніхто не знає (меню купівлі
        // досі показує на ПОПЕРЕДНЮ тварину). Тому переназиваємо після конструктора.
        public static void ApplyAnimalDefaults(Harmony harmony)
        {
            var ctors = typeof(FarmAnimal).GetConstructors().Where(c => c.GetParameters().Length > 0).ToList();
            if (ctors.Count == 0)
                throw new MissingMethodException(nameof(FarmAnimal), ".ctor");
            foreach (var ctor in ctors)
                harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(NamePatch), nameof(FarmAnimalPostfix)));
        }

        private static bool RandomNamePrefix(ref string __result)
        {
            try
            {
                if (!_enabled() || !PackLanguage.IsUkrainian)
                    return true;
                string name = PickForCurrentMenu();
                if (name == null)
                    return true;
                __result = name;
                return false; // ванільний генератор не викликаємо
            }
            catch
            {
                return true; // будь-що пішло не так — ванільне ім'я
            }
        }

        private static void FarmAnimalPostfix(FarmAnimal __instance)
        {
            try
            {
                if (!_enabled() || !_animals() || !PackLanguage.IsUkrainian)
                    return;
                string name = _names.PickAnimal(IsMale(__instance), IsTaken);
                if (name == null)
                    return;
                __instance.Name = name;
                __instance.displayName = name;
            }
            catch { }
        }

        private static string PickForCurrentMenu()
        {
            var menu = Game1.activeClickableMenu;
            if (menu is NamingMenu && BabyIsMale(menu) is bool boy)
                return _names.PickChild(boy);
            if (!_animals())
                return null;
            object animal = menu is PurchaseAnimalsMenu ? PurchasedAnimalF?.GetValue(menu) : null;
            return _names.PickAnimal(IsMale(animal), IsTaken);
        }

        // null — меню називає не дитину. Дитину видає подія народження (вона активна, поки відкрите
        // меню); заголовок — запасний шлях, бо пак може перекласти обидва заголовки однаково.
        private static bool? BabyIsMale(IClickableMenu menu)
        {
            object farmEvent = FarmEventF?.GetValue(null);
            if (farmEvent != null && AccessTools.Field(farmEvent.GetType(), "isMale")?.GetValue(farmEvent) is bool male)
                return male;

            if (TitleF?.GetValue(menu) is not string title)
                return null;
            string girl = Game1.content.LoadString("Strings\\Events:BabyNamingTitle_Female");
            string boy = Game1.content.LoadString("Strings\\Events:BabyNamingTitle_Male");
            if (girl == boy)
                return null;
            return title == boy ? true : title == girl ? false : null;
        }

        // FarmAnimal.Gender у 1.6 завжди Undefined; справжню стать знає лише isMale()
        private static bool? IsMale(object animal) =>
            animal == null ? null : IsMaleM?.Invoke(animal, null) as bool?;

        // Меню купівлі відхиляє ім'я, яке вже має інша тварина, тож зайнятих не пропонуємо.
        // Поки світ вантажиться, обходити локації зарано.
        private static bool IsTaken(string name)
        {
            try
            {
                return Context.IsWorldReady && NameTakenM?.Invoke(null, new object[] { name }) is true;
            }
            catch
            {
                return false;
            }
        }
    }
}
