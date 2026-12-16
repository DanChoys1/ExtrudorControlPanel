using System;
using Types;

namespace Program
{
    /// <summary>
    /// Расчёт индекса термодеструкции Id (внутреннее поле MVUL, степень использования
    /// индукционного периода термодеструкции, %)
    /// перенесён из D:\Projects\ExtrudorControlPanel\ММ\TOPP\EXTRUDER\QPT.PAS.
    ///
    /// Файл только ЧИТАЕТ существующие поля QPT и пишет исключительно в новые
    /// поля (см. раздел 1 плана). Существующая логика расчёта не меняется.
    ///
    /// Буквальный перенос формул:
    ///   нарезная секция  — QPT.PAS 686-697;
    ///   гладкая секция   — QPT.PAS 809-824;
    ///   итог по alpha    — QPT.PAS 368-370;
    ///   E_R_Fluent       — DM_UNIT.PAS 148-154.
    ///
    /// Ограничения паритета (раздел 7 плана):
    ///   7.1 — нарезная ветка T>=T_ini, гладкая T>=T_eqv (перенос буквальный);
    ///   7.2 — T берётся из QPT.cs, числового совпадения с PAS не ожидается;
    ///   7.3 — используется общий расход Q_M (как в PAS);
    ///   7.4 — safety на Q_M и t_in_eq (в обычном сценарии не срабатывают);
    ///   7.5 — init вызывается дважды, итог — второй вызов (isAloneQ);
    ///   7.6 — поля экземпляра, дополнительной синхронизации нет.
    /// </summary>
    partial class QPT
    {
        // ---------------------------------------------------------------------
        // Новые публичные результаты (аналоги Res.MVUL, Res.T_ini и т.д.).
        // ---------------------------------------------------------------------
        public double[] MVUL;         // [i_Alfa] — MVUL, %
        public double[] MVUL_TimeEqv; // [i_Alfa] — time_eqv, с
        public double[] MVUL_Time;    // [i_Alfa] — time, с
        public bool MVUL_Debug = false;

        // QPT.PAS 123: VUL: VULCAN. Для одношнековой модели таблица приходит
        // из InitData.vulcan; QPT.init(InitData) копирует её сюда.
        public VULCAN VUL = VULCAN.CreateDefault();

        // QPT.PAS 41-42: time_eqv, time, dVolume, d_time, E_R — новые поля.
        double mvulTimeEqv = 0;
        double mvulTime = 0;
        double mvulDVolume = 0;
        double mvulDTime = 0;
        double mvulER = 0;

        // ---------------------------------------------------------------------
        // QPT.PAS 595: time_eqv:=0; time:=0; перед циклом по i_Alfa.
        // Вставка H2: вызывается в начале каждой i_Alfa.
        // ---------------------------------------------------------------------
        void MvulReset()
        {
            int n = DOP.n_Alfa + 1;
            if (n < 1) n = 1;
            if (MVUL == null || MVUL.Length != n)
            {
                MVUL = new double[n];
                MVUL_TimeEqv = new double[n];
                MVUL_Time = new double[n];
            }
            mvulTimeEqv = 0;
            mvulTime = 0;
            mvulDVolume = 0;
            mvulDTime = 0;
            mvulER = 0;
            if (MVUL_Debug)
                UnityEngine.Debug.Log($"[MVUL] start alpha={i_Alfa}");
        }

        // ---------------------------------------------------------------------
        // Нарезная секция, QPT.PAS 686-697.
        // Вставка H3: сразу после SsdsScrewedStep(i), после блока if (i > 0).
        // Читает: H, W, dz, nL, Q_M, T, DataRec, VUL.
        // ---------------------------------------------------------------------
        void MvulScrewedStep(int iCycle)
        {
            if (iCycle <= 0) return; // в PAS накопление только при i > 0

            double dVolume = H * W * dz * nL;  // QPT.PAS 686
            if (Math.Abs(Q_M) < 1e-30) return; // safety: в PAS было бы Inf/NaN
            double dTime = dVolume / Q_M;      // QPT.PAS 687

            mvulDVolume = dVolume;
            mvulDTime = dTime;
            mvulER = MvulE_R_Fluent(mvulTimeEqv); // QPT.PAS 693

            // QPT.PAS 694-696: в нарезной ветке условие T >= T_ini (так в PAS).
            if (T >= DataRec.T_ini)
            {
                mvulTimeEqv += Math.Exp(mvulER / (T + 273) / (DataRec.T_eqv + 273)
                                        * (T - DataRec.T_eqv)) * dTime;
            }
            mvulTime += dTime; // QPT.PAS 697
        }

        // ---------------------------------------------------------------------
        // Гладкая секция, QPT.PAS 809-824.
        // Вставка H4: сразу после SsdsSmoothStep(i), после блока if (i > 0).
        // Читает: rH, rB, dLm, Q_M, T, DataRec, VUL.
        // ---------------------------------------------------------------------
        void MvulSmoothStep(int iCycle)
        {
            if (iCycle <= 0) return;

            // QPT.PAS 809-810: S_round=(rH-rB)*(rH+rB); dVolume=pi*S_round*dLm
            double dVolume = Math.PI * (rH * rH - rB * rB) * dLm;
            if (Math.Abs(Q_M) < 1e-30) return; // safety
            double dTime = dVolume / Q_M;

            mvulDVolume = dVolume;
            mvulDTime = dTime;
            mvulER = MvulE_R_Fluent(mvulTimeEqv); // QPT.PAS 821

            // QPT.PAS 822-823: в гладкой ветке условие T >= T_eqv (так в PAS).
            if (T >= DataRec.T_eqv)
            {
                mvulTimeEqv += Math.Exp(mvulER / (T + 273) / (DataRec.T_eqv + 273)
                                        * (T - DataRec.T_eqv)) * dTime;
            }
            mvulTime += dTime; // QPT.PAS 824
        }

        // ---------------------------------------------------------------------
        // QPT.PAS 368-370: RES.MVUL[i_Alfa] := time_eqv/DataRec.t_in_eq*100.
        // Вставка H5: в конце каждой i_Alfa, после Res.MP[i_Alfa].
        // ---------------------------------------------------------------------
        void MvulFinishAlpha()
        {
            if (MVUL == null || MVUL.Length == 0) return;

            int idx = i_Alfa;
            if (idx < 0) idx = 0;
            if (idx >= MVUL.Length) idx = MVUL.Length - 1;

            MVUL_TimeEqv[idx] = mvulTimeEqv;
            MVUL_Time[idx] = mvulTime;

            double tIn = DataRec.t_in_eq;
            // safety: в PAS деление на 0 дало бы Inf/NaN
            MVUL[idx] = Math.Abs(tIn) > 1e-30
                ? mvulTimeEqv / tIn * 100.0
                : 0.0;

            if (MVUL_Debug)
            {
                UnityEngine.Debug.Log(
                    $"[MVUL] alpha={idx} timeEqv={mvulTimeEqv:F4} " +
                    $"time={mvulTime:F4} vol/Qm={(Math.Abs(Q_M) > 1e-30 ? Volume / Q_M : 0):F4} " +
                    $"MVUL={MVUL[idx]:F2}%");
            }
        }

        // ---------------------------------------------------------------------
        // DM_UNIT.PAS 148-154 / QPT.PAS 693, 821: поиск E/R по time_eqv.
        // ---------------------------------------------------------------------
        double MvulE_R_Fluent(double timeEqv)
        {
            if (VUL.E_R_int == null || VUL.E_R_int.Length < 2) return 0;

            double er = VUL.E_R_int[1];
            int n = VUL.n_inter;

            if (VUL.t_eq_int != null && n > VUL.t_eq_int.Length - 1)
                n = VUL.t_eq_int.Length - 1;
            if (n > VUL.E_R_int.Length - 1)
                n = VUL.E_R_int.Length - 1;

            for (int k = 1; k <= n; k++)
            {
                if (timeEqv >= VUL.t_eq_int[k])
                    er = VUL.E_R_int[k];
            }
            return er;
        }
    }
}
