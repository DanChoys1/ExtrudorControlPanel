using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ExtruderColor
{
    // Результат цветового расчёта для текущего индекса термодеструкции.
    public struct ColorEvaluation
    {
        public bool HasValue;
        public bool Enabled;

        public double L;
        public double A;
        public double B;

        public double DeltaE;
        public double Threshold;
        public bool IsWithinTolerance;

        public Color UnityColor;

        public LabColor Lab => new LabColor(L, A, B);

        public static ColorEvaluation Disabled()
        {
            return new ColorEvaluation
            {
                HasValue = false,
                Enabled = false,
                UnityColor = Color.gray
            };
        }
    }

    // Набор правил формирования цвета экструдата для одного сценария.
    // Правила задают опорные точки (Id -> L*a*b*), цвет между точками
    // линейно интерполируется. Эталон задаётся отдельно и не зависит от Id.
    [Serializable]
    public class ColorRuleSet
    {
        public string ScenarioName = "default";

        // Если false — цветовой расчёт отключён, в результатах выводится «—».
        public bool Enabled = true;

        // Эталонный цвет, с которым сравнивается текущий цвет экструдата.
        public double ReferenceL = 80.0;
        public double ReferenceA = 0.0;
        public double ReferenceB = 10.0;

        public List<ColorRule> Rules = new List<ColorRule>();

        public static ColorRuleSet CreateDefault(string scenarioName = "default")
        {
            var set = new ColorRuleSet
            {
                ScenarioName = string.IsNullOrEmpty(scenarioName) ? "default" : scenarioName,
                Enabled = true,
                ReferenceL = 80.0,
                ReferenceA = 0.0,
                ReferenceB = 10.0
            };

            // Нейтральная стартовая база: от светлого материала к тёмному
            // пожелтевшему/подгоревшему при росте индекса термодеструкции.
            // Все значения доступны для редактирования инструктором.
            set.Rules.Add(new ColorRule(0.0, 80.0, 0.0, 10.0, 3.0));
            set.Rules.Add(new ColorRule(5.0, 76.0, 2.0, 14.0, 4.0));
            set.Rules.Add(new ColorRule(20.0, 68.0, 6.0, 20.0, 5.0));
            set.Rules.Add(new ColorRule(50.0, 55.0, 10.0, 26.0, 8.0));
            set.Rules.Add(new ColorRule(100.0, 40.0, 14.0, 32.0, 12.0));

            return set;
        }

        public ColorRuleSet Clone()
        {
            var copy = new ColorRuleSet
            {
                ScenarioName = ScenarioName,
                Enabled = Enabled,
                ReferenceL = ReferenceL,
                ReferenceA = ReferenceA,
                ReferenceB = ReferenceB,
                Rules = new List<ColorRule>()
            };

            if (Rules != null)
            {
                foreach (var rule in Rules)
                {
                    if (rule != null) copy.Rules.Add(rule.Clone());
                }
            }

            return copy;
        }

        public bool Validate(out string error)
        {
            error = null;

            if (!IsFinite(ReferenceL) || !IsFinite(ReferenceA) || !IsFinite(ReferenceB))
            {
                error = "Эталонный цвет содержит недопустимые значения.";
                return false;
            }

            if (!Enabled)
            {
                return true;
            }

            if (Rules == null || Rules.Count == 0)
            {
                error = "Добавьте хотя бы одну точку правил цвета.";
                return false;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rule in Rules)
            {
                if (rule == null)
                {
                    error = "В правилах есть пустая точка.";
                    return false;
                }

                if (!IsFinite(rule.Id) || !IsFinite(rule.L) ||
                    !IsFinite(rule.A) || !IsFinite(rule.B) ||
                    !IsFinite(rule.DeltaEThreshold))
                {
                    error = "В правилах есть нечисловые значения.";
                    return false;
                }

                if (rule.Id < 0.0)
                {
                    error = "Индекс термодеструкции не может быть отрицательным.";
                    return false;
                }

                if (rule.L < 0.0 || rule.L > 100.0)
                {
                    error = "L* должен находиться в диапазоне 0…100.";
                    return false;
                }

                if (rule.DeltaEThreshold < 0.0)
                {
                    error = "Допуск ΔE не может быть отрицательным.";
                    return false;
                }

                string key = rule.Id.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                if (!ids.Add(key))
                {
                    error = $"Индекс Id={rule.Id:0.###} задан более одного раза.";
                    return false;
                }
            }

            return true;
        }

        public ColorEvaluation Evaluate(double id)
        {
            if (!Enabled || Rules == null || Rules.Count == 0)
            {
                return ColorEvaluation.Disabled();
            }

            var points = Rules
                .Where(r => r != null)
                .OrderBy(r => r.Id)
                .ToList();

            if (points.Count == 0)
            {
                return ColorEvaluation.Disabled();
            }

            if (double.IsNaN(id) || double.IsInfinity(id))
            {
                id = points[0].Id;
            }

            double l;
            double a;
            double b;
            double threshold;

            if (id <= points[0].Id)
            {
                l = points[0].L;
                a = points[0].A;
                b = points[0].B;
                threshold = points[0].DeltaEThreshold;
            }
            else if (id >= points[points.Count - 1].Id)
            {
                var last = points[points.Count - 1];
                l = last.L;
                a = last.A;
                b = last.B;
                threshold = last.DeltaEThreshold;
            }
            else
            {
                int right = 1;
                while (right < points.Count && points[right].Id < id)
                {
                    right++;
                }

                var p0 = points[right - 1];
                var p1 = points[right];
                double span = p1.Id - p0.Id;
                double t = span <= 1e-12 ? 1.0 : (id - p0.Id) / span;

                l = Lerp(p0.L, p1.L, t);
                a = Lerp(p0.A, p1.A, t);
                b = Lerp(p0.B, p1.B, t);
                threshold = Lerp(p0.DeltaEThreshold, p1.DeltaEThreshold, t);
            }

            var current = new LabColor(l, a, b);
            var reference = new LabColor(ReferenceL, ReferenceA, ReferenceB);
            double deltaE = Colorimetry.DeltaE(current, reference);

            return new ColorEvaluation
            {
                HasValue = true,
                Enabled = true,
                L = l,
                A = a,
                B = b,
                DeltaE = deltaE,
                Threshold = threshold,
                IsWithinTolerance = deltaE <= threshold,
                UnityColor = Colorimetry.LabToColor(current)
            };
        }

        private static double Lerp(double first, double second, double t)
        {
            return first + (second - first) * t;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
