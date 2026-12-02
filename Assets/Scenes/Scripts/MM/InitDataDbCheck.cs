using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using TypesDual;
using UnityEngine;

namespace Program
{
    /// <summary>
    /// Диагностический тест данных сценария.
    ///
    /// Эталон — активный блок данных двухшнековой модели из
    /// ConsoleApp1/InitData.cs (это данные, которые лежат в БД): DATA_Dual,
    /// секции обоих червяков, корпус, вулканизация, DOP_DATA, FluxDataDual
    /// и секции головки.
    ///
    /// Вызывается из Recalculates сразу после чтения данных сценария
    /// (CollectData.GetInitData) и сравнивает их с эталоном. В консоль Unity
    /// пишется результат: «совпадает» либо список отличий с путями к полям.
    ///
    /// Эталон содержит только двухшнековые данные: в ConsoleApp1/InitData.cs
    /// блоки QPT/DIE закомментированы. Для одношнекового сценария сверка
    /// пропускается с соответствующим сообщением.
    /// </summary>
    public static class InitDataDbCheck
    {
        // Допуск для double: значения проходят через текст поля ввода
        // (DoubleValue), поэтому сравниваем с небольшим относительным допуском.
        private const double DoubleTolerance = 1e-9;

        // Ограничение, чтобы не засорять консоль при массовых отличиях.
        private const int MaxLoggedDifferences = 100;

        /// <summary>
        /// Сверяет данные сценария с эталоном БД и пишет результат в консоль Unity.
        /// Возвращает true, если отличий не найдено (или сверка неприменима).
        /// </summary>
        public static bool CheckAndLog(InitData actual)
        {
            // Явно UnityEngine.Debug, чтобы сообщение гарантированно попало
            // в Console Unity / Player.log, а не в System.Diagnostics.Debug.
            UnityEngine.Debug.Log("[InitDataDbCheck] Запуск сверки данных сценария с эталоном БД...");

            if (actual == null)
            {
                UnityEngine.Debug.LogError("[InitDataDbCheck] initData == null: сверка с эталоном БД невозможна.");
                return false;
            }

            if (actual.model != ExtruderModel.Dual)
            {
                UnityEngine.Debug.Log($"[InitDataDbCheck] Модель сценария: {actual.model}. " +
                                      "В эталоне ConsoleApp1/InitData.cs заполнены только данные " +
                                      "двухшнековой модели — сверка пропущена.");
                return true;
            }

            InitData expected = CreateReferenceDual();

            List<string> differences = new List<string>();
            int compared = 0;

            CompareValue(expected.dataDual, actual.dataDual, "dataDual", differences, ref compared);
            CompareArray(expected.sectDual, actual.sectDual, "sectDual", differences, ref compared);
            CompareArray(expected.sect_aDual, actual.sect_aDual, "sect_aDual", differences, ref compared);
            CompareArray(expected.cylinderDual, actual.cylinderDual, "cylinderDual", differences, ref compared);
            CompareValue(expected.vulcanDual, actual.vulcanDual, "vulcanDual", differences, ref compared);
            CompareValue(expected.dop_dataDual, actual.dop_dataDual, "dop_dataDual", differences, ref compared);
            CompareValue(expected.datDual, actual.datDual, "datDual", differences, ref compared);
            CompareSKg(expected.s_kDual, actual.s_kDual, "s_kDual", differences, ref compared);

            if (differences.Count == 0)
            {
                UnityEngine.Debug.Log($"[InitDataDbCheck] Данные сценария совпадают с эталоном БД " +
                                       $"(ConsoleApp1/InitData.cs). Проверено значений: {compared}.");
                return true;
            }

            StringBuilder log = new StringBuilder();
            log.AppendLine($"[InitDataDbCheck] Данные сценария ОТЛИЧАЮТСЯ от эталона БД " +
                           $"(ConsoleApp1/InitData.cs). Отличий: {differences.Count} " +
                           $"из {compared} проверенных значений.");

            int shown = Math.Min(differences.Count, MaxLoggedDifferences);
            for (int i = 0; i < shown; i++)
            {
                log.AppendLine("  " + differences[i]);
            }

            if (differences.Count > shown)
            {
                log.AppendLine($"  ... и ещё {differences.Count - shown} отличий " +
                               $"(вывод ограничен {MaxLoggedDifferences}).");
            }

            // LogWarning, а не LogError: сообщение видно в Console Unity,
            // но не срабатывает «Error Pause», если он включён.
            UnityEngine.Debug.Log(log.ToString());
            return false;
        }

        ///////////////////////////////////////////////////////////////////////
        // Эталон: активные данные двухшнековой модели из ConsoleApp1/InitData.cs
        ///////////////////////////////////////////////////////////////////////

        private static InitData CreateReferenceDual()
        {
            InitData reference = new InitData(false);
            reference.model = ExtruderModel.Dual;

            // dataDual
            reference.dataDual.nS_1 = 2;
            reference.dataDual.nS_2 = 1;
            reference.dataDual.nS_1a = 2;
            reference.dataDual.nS_2a = 1;
            reference.dataDual.nS_korp = 2;
            reference.dataDual.n_Integr = 250;
            reference.dataDual.n_Graph = 1000;

            reference.dataDual.T0_ = 90;
            reference.dataDual.Mu0_max = 90;
            reference.dataDual.Mu0_min = 0;
            reference.dataDual.b_ = 0.02;
            reference.dataDual.m_ = 0.15;
            reference.dataDual.N_ = 10;
            reference.dataDual.Ro_ = 1250;
            reference.dataDual.T_St = 60;
            reference.dataDual.a_T_ = 1.8e-7;
            reference.dataDual.Lam_T_ = 0.24;
            reference.dataDual.Lam_k = 45.4;
            reference.dataDual.Lam_s = 45.4;
            reference.dataDual.Lam_s_a = 0;
            reference.dataDual.Al_kor = 100;
            reference.dataDual.Al_scr = 100;
            reference.dataDual.Al_scr_a = 0;
            reference.dataDual.Del_s = 10;
            reference.dataDual.Del_s_a = 10;
            reference.dataDual.Al_W_s = 0.1;
            reference.dataDual.Al_W_s_a = 0.1;
            reference.dataDual.T_W_s = 90;
            reference.dataDual.T_W_s_a = 90;
            reference.dataDual.a_W = 2e-5;
            reference.dataDual.a_W_a = 2e-5;
            reference.dataDual.Lam_W = 0.026;
            reference.dataDual.Lam_W_a = 0.026;
            reference.dataDual.Q_W_s = 2;
            reference.dataDual.Q_W_s_a = 2;
            reference.dataDual.T_scr = 0;
            reference.dataDual.T_ini = 30;
            reference.dataDual.T_eqv = 151;
            reference.dataDual.t_in_eq = 40;
            reference.dataDual.t_op_eq = 540;
            reference.dataDual.space = 10;

            // sectDual
            reference.sectDual = new TypesDual.SECT[3];

            reference.sectDual[0].S_Type = 1;
            reference.sectDual[0].Order = 1;
            reference.sectDual[0].Monolit = 1;
            reference.sectDual[0].n_cykle = 0;
            reference.sectDual[0].n_Line = 1;
            reference.sectDual[0].R_or_L = 1;
            reference.sectDual[0].p_W = 0;
            reference.sectDual[0].D_st = 90;
            reference.sectDual[0].D_fin = 90;
            reference.sectDual[0].L_sect = 700;
            reference.sectDual[0].step_ = 90;
            reference.sectDual[0].H_st = 12;
            reference.sectDual[0].H_fin = 10;
            reference.sectDual[0].e_st = 15;
            reference.sectDual[0].e_fin = 15;
            reference.sectDual[0].delta = 0.1;
            reference.sectDual[0].d_Fi = 0;
            reference.sectDual[0].W_a = 3;

            reference.sectDual[1].S_Type = 1;
            reference.sectDual[1].Order = 2;
            reference.sectDual[1].Monolit = 1;
            reference.sectDual[1].n_cykle = 0;
            reference.sectDual[1].n_Line = 1;
            reference.sectDual[1].R_or_L = 1;
            reference.sectDual[1].p_W = 0;
            reference.sectDual[1].D_st = 90;
            reference.sectDual[1].D_fin = 90;
            reference.sectDual[1].L_sect = 200;
            reference.sectDual[1].step_ = 80;
            reference.sectDual[1].H_st = 10;
            reference.sectDual[1].H_fin = 10;
            reference.sectDual[1].e_st = 15;
            reference.sectDual[1].e_fin = 15;
            reference.sectDual[1].delta = 0.01;
            reference.sectDual[1].d_Fi = 0;
            reference.sectDual[1].W_a = 0;

            reference.sectDual[2].S_Type = 2;
            reference.sectDual[2].Order = 3;
            reference.sectDual[2].Monolit = 1;
            reference.sectDual[2].n_cykle = 50;
            reference.sectDual[2].n_Line = 0;
            reference.sectDual[2].R_or_L = 0;
            reference.sectDual[2].p_W = 0;
            reference.sectDual[2].D_st = 90;
            reference.sectDual[2].D_fin = 60;
            reference.sectDual[2].L_sect = 100;
            reference.sectDual[2].step_ = 0;
            reference.sectDual[2].H_st = 10;
            reference.sectDual[2].H_fin = 8;
            reference.sectDual[2].e_st = 0;
            reference.sectDual[2].e_fin = 0;
            reference.sectDual[2].delta = 0;
            reference.sectDual[2].d_Fi = 0;
            reference.sectDual[2].W_a = 0;

            // sect_aDual
            reference.sect_aDual = new TypesDual.SECT_a[3];

            reference.sect_aDual[0].S_Type = 1;
            reference.sect_aDual[0].Order = 1;
            reference.sect_aDual[0].Monolit = 1;
            reference.sect_aDual[0].n_cykle = 0;
            reference.sect_aDual[0].n_Line = 1;
            reference.sect_aDual[0].R_or_L = 1;
            reference.sect_aDual[0].p_W = 0;
            reference.sect_aDual[0].D_st = 90;
            reference.sect_aDual[0].D_fin = 90;
            reference.sect_aDual[0].L_sect = 700;
            reference.sect_aDual[0].step_ = 90;
            reference.sect_aDual[0].H_st = 16;
            reference.sect_aDual[0].H_fin = 10;
            reference.sect_aDual[0].e_st = 12;
            reference.sect_aDual[0].e_fin = 12;
            reference.sect_aDual[0].delta = 0.1;
            reference.sect_aDual[0].d_Fi = 180;
            reference.sect_aDual[0].W_a = 3;

            reference.sect_aDual[1].S_Type = 1;
            reference.sect_aDual[1].Order = 2;
            reference.sect_aDual[1].Monolit = 1;
            reference.sect_aDual[1].n_cykle = 0;
            reference.sect_aDual[1].n_Line = 1;
            reference.sect_aDual[1].R_or_L = 1;
            reference.sect_aDual[1].p_W = 0;
            reference.sect_aDual[1].D_st = 90;
            reference.sect_aDual[1].D_fin = 90;
            reference.sect_aDual[1].L_sect = 200;
            reference.sect_aDual[1].step_ = 80;
            reference.sect_aDual[1].H_st = 10;
            reference.sect_aDual[1].H_fin = 10;
            reference.sect_aDual[1].e_st = 12;
            reference.sect_aDual[1].e_fin = 12;
            reference.sect_aDual[1].delta = 0.01;
            reference.sect_aDual[1].d_Fi = 0;
            reference.sect_aDual[1].W_a = 0;

            reference.sect_aDual[2].S_Type = 2;
            reference.sect_aDual[2].Order = 3;
            reference.sect_aDual[2].Monolit = 1;
            reference.sect_aDual[2].n_cykle = 50;
            reference.sect_aDual[2].n_Line = 0;
            reference.sect_aDual[2].R_or_L = 0;
            reference.sect_aDual[2].p_W = 0;
            reference.sect_aDual[2].D_st = 90;
            reference.sect_aDual[2].D_fin = 60;
            reference.sect_aDual[2].L_sect = 100;
            reference.sect_aDual[2].step_ = 0;
            reference.sect_aDual[2].H_st = 10;
            reference.sect_aDual[2].H_fin = 8;
            reference.sect_aDual[2].e_st = 0;
            reference.sect_aDual[2].e_fin = 0;
            reference.sect_aDual[2].delta = 0;
            reference.sect_aDual[2].d_Fi = 0;
            reference.sect_aDual[2].W_a = 0;

            // cylinderDual
            reference.cylinderDual = new TypesDual.CYLINDER[3];

            reference.cylinderDual[0].L_sec = 600;
            reference.cylinderDual[0].Del_k_ = 15;
            reference.cylinderDual[0].T_W_k_ = 90;
            reference.cylinderDual[0].Al_W_k_ = 350;
            reference.cylinderDual[0].a_W_k_ = 1.4e-7;
            reference.cylinderDual[0].Lam_W_k_ = 0.6;
            reference.cylinderDual[0].Q_W_k_ = 2;
            reference.cylinderDual[0].q_int_k = 0;
            reference.cylinderDual[0].dT_W_k = 0;

            reference.cylinderDual[1].L_sec = 430;
            reference.cylinderDual[1].Del_k_ = 15;
            reference.cylinderDual[1].T_W_k_ = 90;
            reference.cylinderDual[1].Al_W_k_ = 350;
            reference.cylinderDual[1].a_W_k_ = 1.4e-7;
            reference.cylinderDual[1].Lam_W_k_ = 0.6;
            reference.cylinderDual[1].Q_W_k_ = 2;
            reference.cylinderDual[1].q_int_k = 0;
            reference.cylinderDual[1].dT_W_k = 0;

            reference.cylinderDual[2].L_sec = 500;
            reference.cylinderDual[2].Del_k_ = 20;
            reference.cylinderDual[2].T_W_k_ = 50;
            reference.cylinderDual[2].Al_W_k_ = 350;
            reference.cylinderDual[2].a_W_k_ = 1.4e-7;
            reference.cylinderDual[2].Lam_W_k_ = 0.6;
            reference.cylinderDual[2].Q_W_k_ = 3;
            reference.cylinderDual[2].q_int_k = 0;
            reference.cylinderDual[2].dT_W_k = 0;

            // vulcanDual
            reference.vulcanDual.n_inter = 2;

            reference.vulcanDual.i_int[0] = 0;
            reference.vulcanDual.i_int[1] = 1;
            reference.vulcanDual.i_int[2] = 2;
            reference.vulcanDual.i_int[3] = 3;
            reference.vulcanDual.i_int[4] = 4;

            reference.vulcanDual.t_eq_int[0] = 0;
            reference.vulcanDual.t_eq_int[1] = 40;
            reference.vulcanDual.t_eq_int[2] = 540;
            reference.vulcanDual.t_eq_int[3] = 81.6;
            reference.vulcanDual.t_eq_int[4] = 81.6;

            reference.vulcanDual.E_R_int[0] = 0;
            reference.vulcanDual.E_R_int[1] = 9000;
            reference.vulcanDual.E_R_int[2] = 11000;
            reference.vulcanDual.E_R_int[3] = 8875;
            reference.vulcanDual.E_R_int[4] = 9750;

            // dop_dataDual
            reference.dop_dataDual.k_V_air = 0;
            reference.dop_dataDual.Alfa_min = 0.65;
            reference.dop_dataDual.Alfa_max = 0.85;
            reference.dop_dataDual.n_Alfa = 2;

            // FluxDataDual (datDual)
            reference.datDual.N = 20;
            reference.datDual.iR = 30;
            reference.datDual.k_Al = 1.2;
            reference.datDual.k_R = 1.1;

            // DieConfigurationDual (s_kDual)
            reference.s_kDual.Num_S = 2;
            reference.s_kDual.S = new TypesDual.SECTIONS[reference.s_kDual.Num_S];

            reference.s_kDual.S[0].Order = 1;
            reference.s_kDual.S[0].n_cykle = 150;
            reference.s_kDual.S[0].W_st = 80;
            reference.s_kDual.S[0].W_fin = 100;
            reference.s_kDual.S[0].H_st = 80;
            reference.s_kDual.S[0].H_fin = 8;
            reference.s_kDual.S[0].L_sect = 300;
            reference.s_kDual.S[0].T_up = 90;
            reference.s_kDual.S[0].T_dn = 90;

            reference.s_kDual.S[1].Order = 2;
            reference.s_kDual.S[1].n_cykle = 25;
            reference.s_kDual.S[1].W_st = 100;
            reference.s_kDual.S[1].W_fin = 100;
            reference.s_kDual.S[1].H_st = 8;
            reference.s_kDual.S[1].H_fin = 8;
            reference.s_kDual.S[1].L_sect = 50;
            reference.s_kDual.S[1].T_up = 90;
            reference.s_kDual.S[1].T_dn = 90;

            return reference;
        }

        ///////////////////////////////////////////////////////////////////////
        // Рекурсивное сравнение структур / массивов по полям
        ///////////////////////////////////////////////////////////////////////

        private static void CompareValue(object expected, object actual, string path,
                                         List<string> differences, ref int compared)
        {
            // Поле не задано в эталоне (например, расчётные массивы) — не сверяем.
            if (expected == null) return;

            Type type = expected.GetType();

            if (type.IsArray)
            {
                CompareArray((Array)expected, actual as Array, path, differences, ref compared);
                return;
            }

            if (expected is string || type.IsPrimitive || type.IsEnum || expected is decimal)
            {
                compared++;
                if (!ValuesEqual(expected, actual))
                {
                    AddDifference(differences, path, expected, actual);
                }
                return;
            }

            if (actual == null)
            {
                compared++;
                AddDifference(differences, path, expected, null);
                return;
            }

            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (FieldInfo field in fields)
            {
                // Имена записей БД (Designation) к данным расчёта не относятся.
                if (field.Name == "Designation") continue;

                CompareValue(field.GetValue(expected), field.GetValue(actual),
                             path + "." + field.Name, differences, ref compared);
            }
        }

        private static void CompareArray(Array expected, Array actual, string path,
                                         List<string> differences, ref int compared)
        {
            if (actual == null)
            {
                compared++;
                AddDifference(differences, path + ".Length", expected.Length, null);
                return;
            }

            compared++;
            if (expected.Length != actual.Length)
            {
                AddDifference(differences, path + ".Length", expected.Length, actual.Length);
            }

            int count = Math.Min(expected.Length, actual.Length);
            for (int i = 0; i < count; i++)
            {
                CompareValue(expected.GetValue(i), actual.GetValue(i),
                             path + "[" + i + "]", differences, ref compared);
            }
        }

        // У головки количество секций задаётся полем Num_S, а сам массив может
        // быть длиннее (в консольном эталоне он вообще на 61 элемент). Поэтому
        // сверяем Num_S и только первые Num_S секций.
        private static void CompareSKg(TypesDual.S_KG expected, TypesDual.S_KG actual,
                                       string path, List<string> differences, ref int compared)
        {
            compared++;
            if (expected.Num_S != actual.Num_S)
            {
                AddDifference(differences, path + ".Num_S", expected.Num_S, actual.Num_S);
            }

            int count = Math.Min(expected.Num_S, actual.Num_S);
            for (int i = 0; i < count; i++)
            {
                if (expected.S == null || i >= expected.S.Length) break;
                if (actual.S == null || i >= actual.S.Length) break;

                CompareValue(expected.S[i], actual.S[i],
                             path + ".S[" + i + "]", differences, ref compared);
            }
        }

        private static bool ValuesEqual(object expected, object actual)
        {
            if (expected == null || actual == null)
            {
                return expected == null && actual == null;
            }

            if (expected is double expectedDouble && actual is double actualDouble)
            {
                return DoublesEqual(expectedDouble, actualDouble);
            }

            if (expected is float expectedFloat && actual is float actualFloat)
            {
                return DoublesEqual(expectedFloat, actualFloat);
            }

            return expected.Equals(actual);
        }

        private static bool DoublesEqual(double expected, double actual)
        {
            if (double.IsNaN(expected) || double.IsNaN(actual))
            {
                return double.IsNaN(expected) && double.IsNaN(actual);
            }

            if (double.IsInfinity(expected) || double.IsInfinity(actual))
            {
                return expected.Equals(actual);
            }

            double scale = Math.Max(1d, Math.Max(Math.Abs(expected), Math.Abs(actual)));
            return Math.Abs(expected - actual) <= DoubleTolerance * scale;
        }

        private static void AddDifference(List<string> differences, string path,
                                          object expected, object actual)
        {
            differences.Add($"{path}: эталон = {FormatValue(expected)}, " +
                            $"сценарий = {FormatValue(actual)}");
        }

        private static string FormatValue(object value)
        {
            if (value == null) return "<null>";
            if (value is double doubleValue) return doubleValue.ToString("G17", CultureInfo.InvariantCulture);
            if (value is float floatValue) return floatValue.ToString("G9", CultureInfo.InvariantCulture);

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }
}
