using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ExtruderColor
{
    // Хранение базы правил цвета по сценариям.
    // Файлы лежат в Application.persistentDataPath/ColorRules/<scenario>.json.
    // Это не требует миграции существующей БД и работает как в редакторе,
    // так и в собранном приложении. При необходимости слой хранения можно
    // заменить на таблицы PostgreSQL, не меняя модель ColorRuleSet.
    public static class ColorRuleStorage
    {
        public const string DefaultScenario = "default";

        private static readonly Dictionary<string, ColorRuleSet> Cache =
            new Dictionary<string, ColorRuleSet>(StringComparer.OrdinalIgnoreCase);

        private static string RootDirectory
        {
            get { return Path.Combine(Application.persistentDataPath, "ColorRules"); }
        }

        public static string GetFilePath(string scenarioName)
        {
            return Path.Combine(RootDirectory, SanitizeFileName(scenarioName) + ".json");
        }

        public static ColorRuleSet Get(string scenarioName)
        {
            string key = NormalizeScenarioName(scenarioName);

            if (Cache.TryGetValue(key, out ColorRuleSet cached) && cached != null)
            {
                return cached;
            }

            ColorRuleSet loaded = LoadFromDisk(key);
            if (loaded == null)
            {
                loaded = ColorRuleSet.CreateDefault(key);
            }

            loaded.ScenarioName = key;
            NormalizeRules(loaded);
            Cache[key] = loaded;
            return loaded;
        }

        public static bool Save(string scenarioName, ColorRuleSet ruleSet)
        {
            string key = NormalizeScenarioName(scenarioName);
            if (ruleSet == null)
            {
                ruleSet = ColorRuleSet.CreateDefault(key);
            }

            ruleSet.ScenarioName = key;
            NormalizeRules(ruleSet);

            try
            {
                Directory.CreateDirectory(RootDirectory);
                string json = JsonUtility.ToJson(ruleSet, true);
                File.WriteAllText(GetFilePath(key), json);
                Cache[key] = ruleSet;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ColorRuleStorage] Не удалось сохранить правила цвета '{key}': {e.Message}");
                return false;
            }
        }

        public static void Invalidate(string scenarioName)
        {
            string key = NormalizeScenarioName(scenarioName);
            Cache.Remove(key);
        }

        public static void InvalidateAll()
        {
            Cache.Clear();
        }

        private static ColorRuleSet LoadFromDisk(string scenarioName)
        {
            try
            {
                string path = GetFilePath(scenarioName);
                if (!File.Exists(path)) return null;

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;

                return JsonUtility.FromJson<ColorRuleSet>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ColorRuleStorage] Не удалось прочитать правила цвета '{scenarioName}': {e.Message}");
                return null;
            }
        }

        private static void NormalizeRules(ColorRuleSet ruleSet)
        {
            if (ruleSet.Rules == null)
            {
                ruleSet.Rules = new List<ColorRule>();
            }

            ruleSet.Rules = ruleSet.Rules
                .Where(r => r != null)
                .OrderBy(r => r.Id)
                .ToList();
        }

        private static string NormalizeScenarioName(string scenarioName)
        {
            if (string.IsNullOrWhiteSpace(scenarioName)) return DefaultScenario;
            return scenarioName.Trim();
        }

        private static string SanitizeFileName(string scenarioName)
        {
            string name = NormalizeScenarioName(scenarioName);
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '_');
            }

            name = name.Replace('\\', '_').Replace('/', '_').Trim();
            return string.IsNullOrEmpty(name) ? DefaultScenario : name;
        }
    }
}
