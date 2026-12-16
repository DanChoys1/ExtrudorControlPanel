using Database;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets.Scenes.Scripts.UI
{
    public class DatabaseCollectData
    {
        ExtrusionContext ec = new();

        private static readonly string DesignName = "Designation";
        private static string ConfName = "Configuration";

        private static readonly string BarrelSection = "BarrelSection";
        private static readonly string BarrelConfiguration = "BarrelConfiguration";
        private static readonly string ScrewElement = "ScrewElement";
        private static readonly string ScrewConfiguration = "ScrewConfiguration";
        private static readonly string DieElement = "DieElement";
        private static readonly string DieConfiguration = "DieConfiguration";

        // Конфигурация второго шнека и тип (модель) экструдера — используются
        // только для двухшнековых экструдеров (Extruder.IdScrew2 заполнено).
        private static readonly string ScrewConfiguration_a = "ScrewConfigurationDual_a";
        private static readonly string ExtruderTypeField = "ExtruderType";

        // Двухшнековые конфигурации/секции/полимер: отдельные записи в UI и в списках,
        // но хранятся в тех же справочниках, что и одношнековые (та же оснастка).
        private static readonly string BarrelConfigurationDual = "BarrelConfigurationDual";
        private static readonly string ScrewConfigurationDual = "ScrewConfigurationDual";
        private static readonly string DieConfigurationDual = "DieConfigurationDual";
        private static readonly string BarrelSectionDual = "BarrelSectionDual";
        private static readonly string ScrewElementDual = "ScrewElementDual";
        private static readonly string DieElementDual = "DieElementDual";
        private static readonly string PolymerDual = "PolymerDual";
        private static readonly string ERIntervalsKey = "ERIntervals";

        private static readonly string Extruder = "Extruder";
        private static readonly string Polymer = "Polymer";
        private static readonly string Film = "Film";
        private static readonly string Scenario = "Scenario";

        // Имя математической модели двухшнекового экструдера в справочнике
        // MathModel. Используется и UI (выбор модели), и БД — держать в одном месте.
        public const string DualModelName = "Двухшнековый";

        public static bool IsDualModel(string mathModelName)
        {
            return mathModelName == DualModelName;
        }

        // Какая модель выбрана сейчас в форме (строка «Модель»). Выставляется
        // ExtruderModelSwitcher; определяет, какие ключи сохранять/восстанавливать
        // (одношнековые или двухшнековые).
        public bool IsDualSelected { get; set; }

        public DatabaseCollectData()
        {
            ec.Barrels.Load();
            ec.BarrelParametrs.Load();
            ec.BarrelParametrValues.Load();
            ec.BarrelPossibleСonfigurations.Load();
            ec.BarrelSections.Load();
            ec.BarrelSectionInСonfigurations.Load();
            ec.BarrelSectionParametrs.Load();
            ec.BarrelSectionParametrValues.Load();
            ec.BarrelСonfigurations.Load();

            ec.Screws.Load();
            ec.ScrewParametrs.Load();
            ec.ScrewParametrValues.Load();
            ec.ScrewPossibleСonfigurations.Load();
            ec.ScrewElements.Load();
            ec.ScrewElementInСonfigurations.Load();
            ec.ScrewElementParametrs.Load();
            ec.ScrewElementParametrValues.Load();
            ec.ScrewСonfigurations.Load();

            ec.Dies.Load();
            ec.DieElements.Load();
            ec.DieElementInСonfigurations.Load();
            ec.DieElementParametrs.Load();
            ec.DieElementParametrValues.Load();

            ec.MathModels.Load();
            ec.MathModelCoefficients.Load();
            ec.MathModelCoefficientValues.Load();

            ec.ExtruderTypes.Load();
            ec.Extruders.Load();

            ec.PolymerParametrs.Load();
            ec.Polymers.Load();
            ec.PolymerParametrValues.Load();
            ec.ERIntervals.Load();

            ec.ProcessParametrs.Load();
            ec.Films.Load();
            ec.ProcessParametrValues.Load();

            ec.Scenarios.Load();

            ec.ColorIntervals.Load();

            DropdownDatasEvents.AddDataEvent += AddData;
            DropdownDatasEvents.SaveDataEvent += SaveData;
            DropdownDatasEvents.RemoveDataEvent += RemoveData;
        }

        public Dictionary<string, List<IValue>> GetDatas(string name)
        {
            ConfName = name;
            if (name == BarrelSection)
            {
                return GetElemParametrs(ec.BarrelSections);
            }
            else if (name == BarrelConfiguration)
            {
                return GetConfParametrs(ec.BarrelPossibleСonfigurations);
            }
            else if (name == ScrewElement)
            {
                return GetElemParametrs(ec.ScrewElements);
            }
            else if (name == ScrewConfiguration)
            {
                return GetConfParametrs(ec.ScrewPossibleСonfigurations);
            }
            else if (name == DieElement)
            {
                return GetElemParametrs(ec.DieElements);
            }
            else if (name == DieConfiguration)
            {
                return GetConfParametrs(ec.Dies);
            }
            else if (name == Polymer)
            {
                return GetPolymerParametrs();
            }
            else if (name == Extruder)
            {
                return GetExtruderParametrs();
            }
            else if (name == Film)
            {
                return GetFilmParametrs();
            }
            else if (name == Scenario)
            {
                return GetScenarioParametrs();
            }
            else if (name == ExtruderTypeField)
            {
                // Справочник типов экструдера — только имена (для выбора модели).
                var types = new Dictionary<string, List<IValue>>();
                foreach (var t in ec.ExtruderTypes)
                {
                    types[t.Name] = new List<IValue>();
                }
                return types;
            }
            else if (name == ScrewConfiguration_a || name == ScrewConfigurationDual)
            {
                // Червяки двухшнекового экструдера (первый и второй).
                return GetConfParametrs(ec.ScrewPossibleСonfigurations);
            }
            else if (name == BarrelConfigurationDual)
            {
                return GetConfParametrs(ec.BarrelPossibleСonfigurations);
            }
            else if (name == DieConfigurationDual)
            {
                return GetConfParametrs(ec.Dies);
            }
            else if (name == BarrelSectionDual)
            {
                return GetElemParametrs(ec.BarrelSections);
            }
            else if (name == ScrewElementDual)
            {
                return GetElemParametrs(ec.ScrewElements);
            }
            else if (name == DieElementDual)
            {
                return GetElemParametrs(ec.DieElements);
            }
            else if (name == PolymerDual)
            {
                return GetPolymerParametrs();
            }

            return null;
        }

        void AddData(object _, string nameDataGroup, Dictionary<string, object> dataFields)
        {
            ConfName = nameDataGroup;
            if (nameDataGroup == BarrelSection)
            {
                InitElement(dataFields, ec.BarrelSections, ec.BarrelSectionParametrs);
            }
            else if (nameDataGroup == BarrelConfiguration)
            {
                InitConfig(dataFields, ec.BarrelPossibleСonfigurations, ec.BarrelСonfigurations, ec.BarrelSections, ec.Barrels, ec.BarrelParametrs);
            }
            else if (nameDataGroup == ScrewElement)
            {
                InitElement(dataFields, ec.ScrewElements, ec.ScrewElementParametrs);
            }
            else if (nameDataGroup == ScrewConfiguration)
            {
                InitConfig(dataFields, ec.ScrewPossibleСonfigurations, ec.ScrewСonfigurations, ec.ScrewElements, ec.Screws, ec.ScrewParametrs);
            }
            else if (nameDataGroup == DieElement)
            {
                InitElement(dataFields, ec.DieElements, ec.DieElementParametrs);
            }
            else if (nameDataGroup == DieConfiguration)
            {
                InitConfig(dataFields, ec.Dies, ec.DieElements);
            }
            else if (nameDataGroup == Polymer)
            {
                InitPolymer(dataFields);
            }
            else if (nameDataGroup == Extruder)
            {
                CreateExtruder(dataFields);
            }
            else if (nameDataGroup == Film)
            {
                CreateFilm(dataFields);
            }
            else if (nameDataGroup == Scenario)
            {
                CreateScenario(dataFields);
            }
            else if (nameDataGroup == BarrelConfigurationDual)
            {
                InitConfig(dataFields, ec.BarrelPossibleСonfigurations, ec.BarrelСonfigurations, ec.BarrelSections, ec.Barrels, ec.BarrelParametrs);
            }
            else if (nameDataGroup == ScrewConfigurationDual || nameDataGroup == ScrewConfiguration_a)
            {
                InitConfig(dataFields, ec.ScrewPossibleСonfigurations, ec.ScrewСonfigurations, ec.ScrewElements, ec.Screws, ec.ScrewParametrs);
            }
            else if (nameDataGroup == DieConfigurationDual)
            {
                InitConfig(dataFields, ec.Dies, ec.DieElements);
            }
            else if (nameDataGroup == BarrelSectionDual)
            {
                InitElement(dataFields, ec.BarrelSections, ec.BarrelSectionParametrs);
            }
            else if (nameDataGroup == ScrewElementDual)
            {
                InitElement(dataFields, ec.ScrewElements, ec.ScrewElementParametrs);
            }
            else if (nameDataGroup == DieElementDual)
            {
                InitElement(dataFields, ec.DieElements, ec.DieElementParametrs);
            }
            else if (nameDataGroup == PolymerDual)
            {
                InitPolymer(dataFields);
            }

            ec.SaveChanges();
        }

        void SaveData(object _, string nameDataGroup, string oldDataName, Dictionary<string, object> dataFields)
        {
            ConfName = nameDataGroup;
            if (nameDataGroup == BarrelSection)
            {
                SaveElement(dataFields, oldDataName, ec.BarrelSections);
            }
            else if (nameDataGroup == BarrelConfiguration)
            {
                SaveConfiguration(dataFields, oldDataName, ec.BarrelPossibleСonfigurations, ec.BarrelSections);
            }
            else if (nameDataGroup == ScrewElement)
            {
                SaveElement(dataFields, oldDataName, ec.ScrewElements);
            }
            else if (nameDataGroup == ScrewConfiguration)
            {
                SaveConfiguration(dataFields, oldDataName, ec.ScrewPossibleСonfigurations, ec.ScrewElements);
            }
            else if (nameDataGroup == DieElement)
            {
                SaveElement(dataFields, oldDataName, ec.DieElements);
            }
            else if (nameDataGroup == DieConfiguration)
            {
                SaveConfiguration(dataFields, oldDataName, ec.Dies, ec.DieElements);
            }
            else if (nameDataGroup == Polymer)
            {
                SavePolymer(dataFields, oldDataName);
            }
            else if (nameDataGroup == Extruder)
            {
                SaveExtruder(dataFields, oldDataName);
            }
            else if (nameDataGroup == Film)
            {
                SaveFilm(dataFields, oldDataName);
            }
            else if (nameDataGroup == Scenario)
            {
                SaveScenario(dataFields, oldDataName);
            }
            else if (nameDataGroup == BarrelConfigurationDual)
            {
                SaveConfiguration(dataFields, oldDataName, ec.BarrelPossibleСonfigurations, ec.BarrelSections);
            }
            else if (nameDataGroup == ScrewConfigurationDual || nameDataGroup == ScrewConfiguration_a)
            {
                SaveConfiguration(dataFields, oldDataName, ec.ScrewPossibleСonfigurations, ec.ScrewElements);
            }
            else if (nameDataGroup == DieConfigurationDual)
            {
                SaveConfiguration(dataFields, oldDataName, ec.Dies, ec.DieElements);
            }
            else if (nameDataGroup == BarrelSectionDual)
            {
                SaveElement(dataFields, oldDataName, ec.BarrelSections);
            }
            else if (nameDataGroup == ScrewElementDual)
            {
                SaveElement(dataFields, oldDataName, ec.ScrewElements);
            }
            else if (nameDataGroup == DieElementDual)
            {
                SaveElement(dataFields, oldDataName, ec.DieElements);
            }
            else if (nameDataGroup == PolymerDual)
            {
                SavePolymer(dataFields, oldDataName);
            }

            ec.SaveChanges();
        }

        void RemoveData(object _, string nameDataGroup, string dataName)
        {
            ConfName = nameDataGroup;
            if (nameDataGroup == BarrelSection)
            {
                RemoveElement(dataName, ec.BarrelSections);
            }
            else if (nameDataGroup == BarrelConfiguration)
            {
                RemoveConfiguration(dataName, ec.BarrelPossibleСonfigurations, ec.Barrels, ec.BarrelСonfigurations);
            }
            else if (nameDataGroup == ScrewElement)
            {
                RemoveElement(dataName, ec.ScrewElements);
            }
            else if (nameDataGroup == ScrewConfiguration)
            {
                RemoveConfiguration(dataName, ec.ScrewPossibleСonfigurations, ec.Screws, ec.ScrewСonfigurations);
            }
            else if(nameDataGroup == DieElement)
            {
                RemoveElement(dataName, ec.DieElements);
            }
            else if (nameDataGroup == DieConfiguration)
            {
                RemoveConfiguration(dataName, ec.Dies);
            }
            else if (nameDataGroup == Polymer)
            {
                RemoveElement(dataName, ec.Polymers);
            }
            else if (nameDataGroup == Extruder)
            {
                RemoveExtruder(dataName);
            }
            else if (nameDataGroup == Film)
            {
                RemoveFilm(dataName);
            }
            else if (nameDataGroup == Scenario)
            {
                RemoveScenario(dataName);
            }
            else if (nameDataGroup == BarrelConfigurationDual)
            {
                RemoveConfiguration(dataName, ec.BarrelPossibleСonfigurations, ec.Barrels, ec.BarrelСonfigurations);
            }
            else if (nameDataGroup == ScrewConfigurationDual || nameDataGroup == ScrewConfiguration_a)
            {
                RemoveConfiguration(dataName, ec.ScrewPossibleСonfigurations, ec.Screws, ec.ScrewСonfigurations);
            }
            else if (nameDataGroup == DieConfigurationDual)
            {
                RemoveConfiguration(dataName, ec.Dies);
            }
            else if (nameDataGroup == BarrelSectionDual)
            {
                RemoveElement(dataName, ec.BarrelSections);
            }
            else if (nameDataGroup == ScrewElementDual)
            {
                RemoveElement(dataName, ec.ScrewElements);
            }
            else if (nameDataGroup == DieElementDual)
            {
                RemoveElement(dataName, ec.DieElements);
            }
            else if (nameDataGroup == PolymerDual)
            {
                RemoveElement(dataName, ec.Polymers);
            }

            ec.SaveChanges();
        }

        private void CreateScenario(Dictionary<string, object> data)
        {
            var scen = new Scenario();
            SaveScenarioData(data, scen);
            if (scen.IdExtruderNavigation == null || scen.IdFilmNavigation == null)
            {
                Debug.Log("Не удалось создать сценарий");
                return;
            }
            ec.Scenarios.Add(scen);
        }

        private void SaveScenario(Dictionary<string, object> data, string name)
        {
            var scen = ec.Scenarios.FirstOrDefault(s => s.Name == name);
            if (scen == null)
            {
                Debug.Log("Не найдена сцена");
                return;
            }
            SaveScenarioData(data, scen);
        }

        private void SaveScenarioData(Dictionary<string, object> data, Scenario scen)
        {
            var extr = ec.Extruders.FirstOrDefault(e => e.Brand == data[Extruder].ToString());
            var film = ec.Films.FirstOrDefault(f => f.Type == data[Film].ToString());
            if (extr == null) Debug.Log($"Не найден экструдер {extr}");
            if (film == null) Debug.Log($"Не найден пленка {film}");
            if (extr == null || film == null) return;

            scen.Name = data[DesignName].ToString();
            scen.Throughput = (double)data["G0"];
            scen.Time = (int)data["Time"];
            scen.IdExtruderNavigation = extr;
            scen.IdFilmNavigation = film;
        }

        private void RemoveScenario(string name)
        {
            var s = ec.Scenarios.FirstOrDefault(s => s.Name == name);
            if (s != null) ec.Scenarios.Remove(s);
            else Debug.Log($"Не был найден сценарий {name}");
        }

        private Dictionary<string, List<IValue>> GetScenarioParametrs()
        {
            var valsConfs = new Dictionary<string, List<IValue>>();
            foreach (var s in ec.Scenarios)
            {
                valsConfs[s.Name] = new List<IValue>()
                {
                    new DesignVal { ValName = Film, Val = s.IdFilmNavigation.Type },
                    new DesignVal { ValName = Extruder, Val = s.IdExtruderNavigation.Brand },
                    new DesignVal { ValName = "G0", Val = s.Throughput},
                    new DesignVal { ValName = "Time", Val = s.Time},
                };
            }

            return valsConfs;
        }

        private void CreateFilm(Dictionary<string, object> data)
        {
            var pol = FindPolymer(data);
            if (pol == null)
            {
                Debug.Log($"Не был найден полимер {data[Polymer]}");
                return;
            }

            var film = CreateElement<Film, ProcessParametr>(data, ec.ProcessParametrs);
            film.IdPolymerNavigation = pol;
            ec.Films.Add(film);
        }

        private void SaveFilm(Dictionary<string, object> data, string name)
        {
            var pol = FindPolymer(data);
            if (pol == null)
            {
                Debug.Log($"Не был найден полимер {data[Polymer]}");
                return;
            }

            var film = SaveElement(data, name, ec.Films);
            film.IdPolymerNavigation = pol;
        }

        // Полимер выбирается либо в одношнековом, либо в двухшнековом селекторе.
        private Polymer FindPolymer(Dictionary<string, object> data)
        {
            string key = IsDualSelected && data.ContainsKey(PolymerDual) ? PolymerDual : Polymer;
            if (!data.TryGetValue(key, out object val) || val == null) return null;

            return ec.Polymers.FirstOrDefault(p => p.Name == val.ToString());
        }

        private void RemoveFilm(string name)
        {
            var f = ec.Films.FirstOrDefault(f => f.Type == name);
            if (f != null)  ec.Films.Remove(f); 
            else            Debug.Log($"Не был найдена пленка {name}"); 
        }

        private Dictionary<string, List<IValue>> GetFilmParametrs()
        {
            var valsConfs = new Dictionary<string, List<IValue>>();
            foreach (var f in ec.Films)
            {
                valsConfs[f.Name] = GetParametrs(f);                
                valsConfs[f.Name].Add(new DesignVal{ ValName = Polymer, Val = f.IdPolymerNavigation.Name });
                valsConfs[f.Name].Add(new DesignVal{ ValName = PolymerDual, Val = f.IdPolymerNavigation.Name });
            }

            return valsConfs;
        }

        private void CreateExtruder(Dictionary<string, object> data)
        {
            var extr = new Database.Extruder();
            SetExtruderData(data, extr);
            ec.Extruders.Add(extr);
        }

        private void SaveExtruder(Dictionary<string, object> data, string name)
        {
            var extr = ec.Extruders.FirstOrDefault(e => e.Brand == name);
            SetExtruderData(data, extr);
        }

        private void SetExtruderData(Dictionary<string, object> data, Database.Extruder extr)
        {
            string extruderName = data[DesignName] as string;

            // Ключи конфигураций зависят от модели: в двухшнековой форме
            // используются отдельные селекторы (…Dual), в одношнековой — обычные.
            string barrelKey = PickKey(data, BarrelConfigurationDual, BarrelConfiguration);
            string screwKey = PickKey(data, ScrewConfigurationDual, ScrewConfiguration);
            string dieKey = PickKey(data, DieConfigurationDual, DieConfiguration);
            string screwAKey = IsDualSelected ? ScrewConfiguration_a : ScrewConfiguration_a;

            var barrelName = GetString(data, barrelKey);
            var dieName = GetString(data, dieKey);
            var screwName = GetString(data, screwKey);

            var barrel = ec.Barrels.FirstOrDefault(b => b.Name == barrelName);
            var barrelConf = ec.BarrelPossibleСonfigurations.FirstOrDefault(b => b.IdBodyNavigation == barrel);
            var die = ec.Dies.FirstOrDefault(b => b.Name == dieName);
            var screw = ec.Screws.FirstOrDefault(s => s.Name == screwName);
            var screwConf = ec.ScrewPossibleСonfigurations.FirstOrDefault(s => s.IdScrewNavigation == screw);

            if (barrel == null) Debug.Log($"Не найдено корпуса {barrelName}");
            if (barrelConf == null) Debug.Log($"Не найдено конфигурации корпуса {barrelName}");
            if (die == null) Debug.Log($"Не найдено головки {dieName}");
            if (screw == null) Debug.Log($"Не найдено шнека {screwName}");
            if (screwConf == null) Debug.Log($"Не найдено конфигурации шнека {screwName}");
            if (barrel == null || barrelConf == null || die == null || screw == null || screwConf == null) return;

            // Тип экструдера (и тем самым модель расчёта) выбирается строкой «Модель»
            // на вкладке «Экструдер»: одношнековая/двухшнековая модель.
            // ToList(): IsDualModel нельзя транслировать в SQL.
            var extTypes = ec.ExtruderTypes.ToList();
            ExtruderType extrType = IsDualSelected
                ? extTypes.FirstOrDefault(t => t.IdModelNavigation != null && IsDualModel(t.IdModelNavigation.Name))
                : extTypes.FirstOrDefault(t => t.IdModelNavigation != null && !IsDualModel(t.IdModelNavigation.Name));

            if (extrType == null && data.TryGetValue(ExtruderTypeField, out object typeNameObj))
            {
                string typeName = typeNameObj == null ? null : typeNameObj.ToString();
                extrType = extTypes.FirstOrDefault(t => t.Name == typeName);
            }

            extrType ??= extr.IdTypeNavigation ?? extTypes.First();

            // Второй шнек задаётся только для двухшнековых экструдеров.
            ScrewPossibleСonfiguration screwConf_a = null;
            string screwAName = GetString(data, screwAKey);
            if (!string.IsNullOrEmpty(screwAName))
            {
                var screw_a = ec.Screws.FirstOrDefault(s => s.Name == screwAName);
                screwConf_a = ec.ScrewPossibleСonfigurations.FirstOrDefault(s => s.IdScrewNavigation == screw_a);

                if (screw_a == null) Debug.Log($"Не найдено шнека {screwAName}");
                if (screwConf_a == null) Debug.Log($"Не найдено конфигурации шнека {screwAName}");
            }

            extr.IdBarrelNavigation = barrelConf;
            extr.IdDieNavigation = die;
            extr.IdScrew1Navigation = screwConf;
            extr.IdScrew2Navigation = screwConf_a;
            extr.IdTypeNavigation = extrType;
            extr.Brand = extruderName;
        }

        // При активной двухшнековой форме берём dual-ключ, если он вообще есть в форме,
        // иначе — обычный.
        private string PickKey(Dictionary<string, object> data, string dualKey, string singleKey)
        {
            if (IsDualSelected && data.ContainsKey(dualKey)) return dualKey;
            return singleKey;
        }

        private static string GetString(Dictionary<string, object> data, string key)
        {
            return data.TryGetValue(key, out object v) && v != null ? v.ToString() : null;
        }

        private void RemoveExtruder(string extruderName)
        {
            var extr = ec.Extruders.FirstOrDefault(e => e.Brand == extruderName);
            ec.Extruders.Remove(extr);
        }

        private Dictionary<string, List<IValue>> GetExtruderParametrs()
        {
            var data = new Dictionary<string, List<IValue>>();
            foreach(var extruder in ec.Extruders)
            {
                data[extruder.Brand] = new List<IValue>()
                {
                    new DesignVal {  ValName = DieConfiguration, Val = extruder.IdDieNavigation.Name },
                    new DesignVal {  ValName = ScrewConfiguration, Val = extruder.IdScrew1Navigation.Element.Name },
                    new DesignVal {  ValName = BarrelConfiguration, Val = extruder.IdBarrelNavigation.Element.Name },
                    new DesignVal {  ValName = ExtruderTypeField, Val = extruder.IdTypeNavigation.Name },
                    new DesignVal {  ValName = ScrewConfiguration_a, Val = extruder.IdScrew2Navigation?.Element.Name ?? string.Empty },

                    // Те же значения для двухшнековых селекторов (…Dual), чтобы запись
                    // восстанавливалась в обеих формах.
                    new DesignVal {  ValName = DieConfigurationDual, Val = extruder.IdDieNavigation.Name },
                    new DesignVal {  ValName = ScrewConfigurationDual, Val = extruder.IdScrew1Navigation.Element.Name },
                    new DesignVal {  ValName = BarrelConfigurationDual, Val = extruder.IdBarrelNavigation.Element.Name },
                };
            }

            return data;
        }

        // Модель расчёта (Program.ExtruderModel), соответствующая выбранной марке
        // экструдера: определяется через Extruder → ExtruderType → MathModel.
        public string GetMathModelName(string extruderBrand)
        {
            var extruder = ec.Extruders.FirstOrDefault(e => e.Brand == extruderBrand);
            return extruder?.IdTypeNavigation?.IdModelNavigation?.Name;
        }

        private List<IValue> GetParametrs(IElement element)
        {
            var pars = new List<IValue> { element };
            foreach (var pval in element.Parametrs)
            {
                pars.Add(pval);
            }

            return pars;
        }

        private Dictionary<string, List<IValue>> GetPolymerParametrs()
        {
            var valsConfs = new Dictionary<string, List<IValue>>();
            // Materialize before nested ERIntervals query so the same Npgsql
            // connection is not read twice concurrently.
            foreach (var polymer in ec.Polymers.ToList())
            {
                List<IValue> pars = GetParametrs(polymer);
                pars.Add(new DesignVal
                {
                    ValName = ERIntervalsKey,
                    Val = ReadPolymerERTable(polymer.Id)
                });
                valsConfs[polymer.Name] = pars;
            }

            return valsConfs;
        }

        private ERTableData ReadPolymerERTable(long polymerId)
        {
            var table = new ERTableData();
            var rows = ec.ERIntervals.Local
                .Where(r => r.IdPolymer == polymerId)
                .OrderBy(r => r.Ord)
                .ToList();
            foreach (var row in rows)
            {
                table.items.Add(new ERIntervalItem(row.TEqInt, row.ERInt));
            }

            return table.items.Count > 0 ? table : ERTableData.CreateDefault();
        }

        private ERTableData ExtractERTable(Dictionary<string, object> dataFields)
        {
            if (dataFields != null && dataFields.TryGetValue(ERIntervalsKey, out object value))
            {
                return ERTableData.FromObject(value);
            }

            return null;
        }

        private void InitPolymer(Dictionary<string, object> dataFields)
        {
            Polymer polymer = CreateElement<Polymer, PolymerParametr>(dataFields, ec.PolymerParametrs);
            ERTableData table = ExtractERTable(dataFields) ?? ERTableData.CreateDefault();
            int ord = 1;
            foreach (var item in table.items)
            {
                if (item == null) continue;
                polymer.ERIntervals.Add(new ERInterval
                {
                    IdPolymerNavigation = polymer,
                    Ord = ord++,
                    TEqInt = item.t_eq_int,
                    ERInt = item.e_r_int
                });
            }
            ec.Polymers.Add(polymer);
        }

        private void SavePolymer(Dictionary<string, object> dataFields, string oldDataName)
        {
            Polymer polymer = SaveElement(dataFields, oldDataName, ec.Polymers);
            if (polymer == null) return;

            ERTableData table = ExtractERTable(dataFields);
            if (table == null)
            {
                var existing = ec.ERIntervals.Local.Where(r => r.IdPolymer == polymer.Id).ToList();
                if (existing.Count > 0) return;
                table = ERTableData.CreateDefault();
            }

            var existingRows = ec.ERIntervals.Local
                .Where(r => r.IdPolymer == polymer.Id)
                .OrderBy(r => r.Ord)
                .ToList();
            var items = table.items.Where(i => i != null).ToList();

            // Обновляем существующие строки на месте (без конфликта уникальности
            // (id_polymer, ord) при удалении/вставке в одной транзакции).
            for (int i = 0; i < items.Count; i++)
            {
                ERIntervalItem item = items[i];
                if (i < existingRows.Count)
                {
                    var row = existingRows[i];
                    row.Ord = i + 1;
                    row.TEqInt = item.t_eq_int;
                    row.ERInt = item.e_r_int;
                }
                else
                {
                    ec.ERIntervals.Add(new ERInterval
                    {
                        IdPolymer = polymer.Id,
                        IdPolymerNavigation = polymer,
                        Ord = i + 1,
                        TEqInt = item.t_eq_int,
                        ERInt = item.e_r_int
                    });
                }
            }

            for (int i = items.Count; i < existingRows.Count; i++)
            {
                ec.ERIntervals.Remove(existingRows[i]);
            }
        }

        private Dictionary<string, List<IValue>> GetElemParametrs<T>(DbSet<T> element) where T : class, IElement, new()
        {
            var valsConfs = new Dictionary<string, List<IValue>>();
            foreach (var e in element)
            {
                valsConfs[e.Name] = GetParametrs(e);
            }

            return valsConfs;
        }

        private Dictionary<string, List<IValue>> GetConfParametrs<T>(DbSet<T> possConf) where T : class, IPossibleConfig, new()
        {
            var valsConfs = new Dictionary<string, List<IValue>>();
            foreach (var e in possConf)
            {
                List<IValue> pars = new();
                if (e.Element != null)
                    pars = GetParametrs(e.Element);
                else
                    pars.Add(new DesignVal() { ValName = DesignName, Val = e.Name });
                //pars.Add(e.Config);
                if (e.Config != null)
                {
                    pars.Add(e.Config);

                    // Die.ValName == "DieConfiguration" (одношнековое имя).
                    // Для двухшнекового массива нужен ключ "DieConfigurationDual",
                    // поэтому дублируем список под именем текущего dropdown.
                    pars.Add(new DesignVal { ValName = ConfName, Val = e.Config.Val });
                }
                valsConfs[e.Name] = pars;
            }

            return valsConfs;
        }

        void RemoveElement<E>(string dataName, DbSet<E> els) where E : class, IElement, new()
        {
            foreach (var e in els)
            {
                if (e.Name == dataName)
                {
                    if (e is Polymer polymer)
                    {
                        var erRows = ec.ERIntervals.Local.Where(r => r.IdPolymer == polymer.Id).ToList();
                        foreach (var row in erRows)
                            ec.ERIntervals.Remove(row);
                    }
                    els.Remove(e);
                    break;
                }
            }
        }

        void RemoveConfiguration<P, C, E>(string dataName, DbSet<P> posConfs, DbSet<E> els, DbSet<C> confs) where P : class, IPossibleConfig, new() 
                                                                                                            where C : class, IConfig, new()
                                                                                                            where E : class, IElement, new()
        {
            foreach (var b in posConfs)
            {
                if (b.Name == dataName)
                {
                    posConfs.Remove(b);
                    els.Remove(b.Element as E);
                    confs.Remove(b.Config as C);
                    break;
                }
            }
        }

        void RemoveConfiguration<P>(string dataName, DbSet<P> confs) where P : class, IPossibleConfig, new()
        {
            foreach (var b in confs)
            {
                if (b.Name == dataName)
                {
                    confs.Remove(b);
                    break;
                }
            }
        }

        E SaveElement<E>(Dictionary<string, object> dataFields, string oldDataName, DbSet<E> els) where E : class, IElement, new()
        {
            foreach (var e in els)
            {
                if (e.Name == oldDataName)
                {
                    e.Name = dataFields[DesignName].ToString();
                    foreach (var p in e.Parametrs)
                    {
                        if (dataFields.TryGetValue(p.ValName, out object v))
                        {
                            if (v is int)
                                p.Value = (int)v;
                            if (v is double)
                                p.Value = (double)v;
                        }
                    }
                    return e;
                }
            }

            return null;
        }

        void SaveConfiguration<P, EC>(Dictionary<string, object> dataFields, string oldDataName, DbSet<P> conf, DbSet<EC> confElem) where P : class, IPossibleConfig, new()
                                                                                                                                    where EC : class, IElement, new()
        {
            P b = null;
            foreach (var d in conf)
            {
                if (d.Name == oldDataName)
                {
                    b = d;
                    break;
                }
            }

            if (b == null)
            {
                Debug.Log("Не была найдена возможная конфигурация для сохранения");
                return;
            }

            IElement e = b.Element;
            if (e != null)
            {
                foreach (var p in e.Parametrs)
                {
                    if (dataFields.ContainsKey(p.ValName))
                    {
                        var v = dataFields[p.ValName];
                        if (v is int)
                            p.Value = (int)v;
                        if (v is double)
                            p.Value = (double)v;
                    }
                    else
                    {
                        // Q1Q2 — dual-only параметр первого шнека; в одношнековой
                        // конфигурации его отсутствие в форме штатно.
                        if (p.ValName != "Q1Q2")
                            Debug.Log($"Нет парметра {p.ValName}");
                    }
                }
            }

            IConfig c = b.Config;
            foreach (var data in dataFields)
            {
                if (data.Value is MyList<string>)
                {
                    c.ConfigElements = CreateConfigElements(data.Value as MyList<string>, confElem);
                    break;
                }
            }

            b.Name = dataFields[DesignName].ToString();
        }

        void InitConfig<P, C, EC, E, T>(Dictionary<string, object> datas, DbSet<P> conf, DbSet<C> _, DbSet<EC> elemsConf, DbSet<E> elems, DbSet<T> parms)
                                                                                                            where P : class, IPossibleConfig, new() where C : class, IConfig, new()
                                                                                                            where EC : class, IElement, new() where E : class, IElement, new()
                                                                                                            where T : class, IPar
        {
            var elem = CreateElement<E, T>(datas, parms);
            elems.Add(elem);
            conf.Add(CreateConfig<P, C, EC, E>(datas, elemsConf, elem));
        }
        void InitConfig<P, EC>(Dictionary<string, object> datas, DbSet<P> conf, DbSet<EC> elemsConf) where P : class, IPossibleConfig, IConfig, new()
                                                                                                        where EC : class, IElement, new()
        {
            conf.Add(CreateConfig<P,EC>(datas, elemsConf));
        }

        void InitElement<E,T>(Dictionary<string, object> datas, DbSet<E> elems, DbSet<T> parms) where E : class, IElement, new() where T : class, IPar
        {
            elems.Add(CreateElement<E, T>(datas, parms));
        }

        P CreateConfig<P, C, EC, E>(Dictionary<string, object> datas, DbSet<EC> elemsConf, E elem) where P : class, IPossibleConfig, new()
                                                                                                    where C : class, IConfig, new()
                                                                                                    where EC : class, IElement, new()
                                                                                                    where E : class, IElement, new()
        {
            var confElems = new List<IConfigElement>();
            foreach (var field in datas)
            {
                if (field.Value is MyList<string>)
                {
                    confElems = CreateConfigElements(field.Value as MyList<string>, elemsConf);
                }
            }

            var conf = new C() { Name = ConfName, ConfigElements = confElems };

            return new P() { Config = conf, Element = elem };
        }

        P CreateConfig<P, EC>(Dictionary<string, object> datas, DbSet<EC> elemsConf) where P : class, IPossibleConfig, IConfig, new()
                                                                                            where EC : class, IElement, new()
        {
            var confElems = new List<IConfigElement>();
            foreach (var field in datas)
            {
                if (field.Value is MyList<string>)
                {
                    confElems = CreateConfigElements(field.Value as MyList<string>, elemsConf);
                }
            }

            IConfig newConf = new P() { ConfigElements = confElems };
            newConf.Name = datas[DesignName].ToString();
            return newConf as P;
        }

        List<IConfigElement> CreateConfigElements<E>(MyList<string> conf, DbSet<E> elements) where E : class, IElement
        {
            var newConf = new List<IConfigElement>();
            int i = 0;
            foreach (var name in conf)
            {
                E el = elements.FirstOrDefault(n => n.Name == name);
                if (el != null)
                {
                    newConf.Add(new ConfigElementInstance() { Number = ++i, IdElement = el.Id });
                    if (i == conf.Count) break;
                }
            }

            if (i != conf.Count)
            {
                Debug.Log($"Не было найдено элементов конфигурации {conf.Count - i} шт");
            }

            return newConf;
        }

        E CreateElement<E, T>(Dictionary<string, object> datas, DbSet<T> parms) where E : class, IElement, new()
                                                                                where T : class, IPar
        {
            E element = new E();
            SetElementValues(element, datas, parms);

            return element;
        }

        void SetElementValues<E, T>(E element, Dictionary<string, object> datas, DbSet<T> parms) where E : class, IElement, new()
                                                                                                    where T : class, IPar
        {
            var parVals = new List<IParametr>();
            foreach (var field in datas)
            {
                if (field.Value is double)
                {
                    parVals.Add(GetPar(parms, field.Key, (double)field.Value));
                }
                else if (field.Value is int)
                {
                    parVals.Add(GetPar(parms, field.Key, (int)field.Value));
                }
            }

            element.Name = datas[DesignName].ToString();
            element.Parametrs = parVals;
        }

        IParametr GetPar<T>(DbSet<T> parms, string des, double val) where T : class, IPar
        {
            foreach (var p in parms)
            {
                if (p.Designation == des)
                {
                    return new ParametrInstance() { IdParametr = p.Id, Value = val };
                }
            }

            Debug.Log($"Не было найдено параметра {des}");
            return new ParametrInstance();
        }
    }
}
