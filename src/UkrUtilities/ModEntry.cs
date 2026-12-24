using System;
using System.IO;
using CustomLanguage.Shared;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

namespace UkrUtilities
{
    public class ModConfig
    {
        // Enabled і CustomNamesForAnimals — ключі зі старого UKRUTILITIES: config.json гравців лишається чинним.
        public bool Enabled { get; set; } = true;               // весь мод
        public bool CustomNamesForAnimals { get; set; } = true; // false — українські імена лише для дітей
        public bool LineBreaks { get; set; } = true;            // «¶» у тексті = новий рядок
    }

    public class ModEntry : Mod
    {
        private ModConfig _config;

        public override void Entry(IModHelper helper)
        {
            _config = helper.ReadConfig<ModConfig>();
            var names = NameLists.Load(Path.Combine(helper.DirectoryPath, "assets"),
                file => this.Monitor.Log(helper.Translation.Get("log.names-missing", new { file }), LogLevel.Warn));

            // Кожен патч ставиться окремо: якщо апдейт гри зламає один, решта мода працює далі.
            // Умови читаються щоразу, тому перемикачі діють одразу, без перезапуску.
            var harmony = new Harmony(this.ModManifest.UniqueID);
            this.TryApply("names", () =>
            {
                // Init теж тут: він запускає статичні поля NamePatch, а ті впадуть, якщо з гри зникне тип
                NamePatch.Init(names, () => _config.Enabled, () => _config.CustomNamesForAnimals);
                NamePatch.Apply(harmony);
            });
            this.TryApply("animal-defaults", () => NamePatch.ApplyAnimalDefaults(harmony));
            this.TryApply("line-breaks", () => LineBreakPatch.Apply(harmony, () => _config.Enabled && _config.LineBreaks));

            helper.Events.GameLoop.GameLaunched += (_, _) => this.RegisterMenu();
        }

        private void TryApply(string feature, Action apply)
        {
            try
            {
                apply();
            }
            catch (Exception ex)
            {
                string name = this.Helper.Translation.Get("feature." + feature);
                this.Monitor.Log(this.Helper.Translation.Get("log.patch-failed", new { feature = name, error = ex.Message }), LogLevel.Warn);
                this.Monitor.Log(ex.ToString(), LogLevel.Trace);
            }
        }

        private void RegisterMenu()
        {
            var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (gmcm == null)
                return;
            string T(string key) => this.Helper.Translation.Get(key);
            gmcm.Register(this.ModManifest, () => _config = new ModConfig(), () => this.Helper.WriteConfig(_config));
            gmcm.AddBoolOption(this.ModManifest, () => _config.Enabled, v => _config.Enabled = v,
                () => T("config.enabled.name"), () => T("config.enabled.desc"));
            gmcm.AddBoolOption(this.ModManifest, () => _config.CustomNamesForAnimals, v => _config.CustomNamesForAnimals = v,
                () => T("config.animals.name"), () => T("config.animals.desc"));
            gmcm.AddBoolOption(this.ModManifest, () => _config.LineBreaks, v => _config.LineBreaks = v,
                () => T("config.line-breaks.name"), () => T("config.line-breaks.desc"));
        }
    }

    internal static class PackLanguage
    {
        // Списки імен українські, тож працюємо лише з українською мод-мовою. Спершу код мови:
        // CurrentModLanguage лишається не-null і після перемикання НАЗАД на ванільну мову.
        public static bool IsUkrainian =>
            LocalizedContentManager.CurrentLanguageCode == LocalizedContentManager.LanguageCode.mod
            && string.Equals(LocalizedContentManager.CurrentModLanguage?.LanguageCode, "uk", StringComparison.OrdinalIgnoreCase);
    }
}
