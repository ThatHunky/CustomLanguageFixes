using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using StardewValley.BellsAndWhistles;

namespace UkrUtilities
{
    // «¶» у тексті = примусовий новий рядок. У SpriteText уже є свій знак розриву, '^', але в рядках
    // діалогів його поставити не можна: там '^' ділить репліку на чоловічий і жіночий варіанти.
    // Тож пишуть «¶», а ми міняємо його на '^' на вході в SpriteText, коли репліку вже розібрано.
    //
    // Довжина рядка не змінюється: на індексах тримаються друкарська машинка й поділ на сторінки.
    // Priority.First — щоб заміну бачили інші моди (JustifyPatch з Custom Language Fixes знає лише '^').
    internal static class LineBreakPatch
    {
        private const char Mark = '¶';

        // методи, що самі обходять рядок по символах; решта SpriteText кличе їх
        private static readonly string[] Targets =
        {
            "drawString", "getWidthOfString", "getHeightOfString",
            "getSubstringBeyondHeight", "getIndexOfSubstringBeyondHeight"
        };

        private static Func<bool> _enabled; // null, поки не пропатчено ВСІ методи

        public static void Apply(Harmony harmony, Func<bool> enabled)
        {
            var missing = new List<string>(Targets);
            // шукаємо за назвою і параметром s, а не за повною сигнатурою: її гра вже змінювала
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(SpriteText)))
            {
                if (!Targets.Contains(method.Name)
                    || !method.GetParameters().Any(p => p.Name == "s" && p.ParameterType == typeof(string)))
                    continue;
                harmony.Patch(method, prefix: new HarmonyMethod(typeof(LineBreakPatch), nameof(Prefix)) { priority = Priority.First });
                if (method.Name == "getSubstringBeyondHeight" && method.ReturnType == typeof(string))
                    harmony.Patch(method, postfix: new HarmonyMethod(typeof(LineBreakPatch), nameof(BeyondHeightPostfix)));
                missing.Remove(method.Name);
            }
            if (missing.Count > 0)
                throw new MissingMethodException(nameof(SpriteText), string.Join(", ", missing));
            // Вмикаємо аж тепер. Якби частина методів переносила рядок, а частина ні, розміри вікна
            // не збіглися б із намальованим текстом; краще не переносити зовсім.
            _enabled = enabled;
        }

        private static void Prefix(ref string s, out bool __state)
        {
            __state = false;
            // малювання тексту йде щокадру, тож спершу найдешевша перевірка
            if (s == null || s.IndexOf(Mark) < 0 || _enabled?.Invoke() != true || !PackLanguage.IsUkrainian)
                return;
            // «¶ слово»: пробіл переносимо перед розрив, інакше новий рядок почнеться з відступу
            s = s.Replace("¶ ", " ^").Replace(Mark, '^');
            __state = true;
        }

        // DialogueBox ділить довгу репліку за цим залишком: перший його символ (зазвичай пробіл) лишає
        // на старій сторінці, решту після Trim показує на новій. Якщо межа припала на наш розрив:
        // - залишок починається з '^' — нова сторінка мала б порожній перший рядок, тож ставимо пробіли;
        // - '^' стоїть одразу перед залишком — перша літера потрапила б на обидві сторінки, тож додаємо пробіл.
        // Решту '^' повертаємо як «¶»: залишок можуть ділити ще раз, і Prefix має знову впізнати в ньому розрив.
        private static void BeyondHeightPostfix(string s, ref string __result, bool __state)
        {
            if (!__state || string.IsNullOrEmpty(__result))
                return;
            int lead = 0;
            while (lead < __result.Length && (__result[lead] == ' ' || __result[lead] == '^'))
                lead++;
            int before = s.Length - __result.Length - 1;
            if (lead == __result.Length)
                __result = ""; // далі самі розриви — порожня сторінка не потрібна
            else if (lead > 0)
                __result = new string(' ', lead) + __result.Substring(lead);
            else if (before >= 0 && s[before] == '^')
                __result = " " + __result;
            __result = __result.Replace('^', Mark);
        }
    }
}
