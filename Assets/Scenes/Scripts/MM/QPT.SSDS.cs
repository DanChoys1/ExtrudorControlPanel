using System;

namespace Program
{
    /// <summary>
    /// Расчёт SSDS (суммарная среднемассовая деформация сдвига), перенесённый из
    /// D:\Projects\ExtrudorControlPanel\ММ\TOPP\EXTRUDER\QPT.PAS.
    ///
    /// Важно: этот файл только ЧИТАЕТ существующие поля <see cref="QPT"/> и пишет
    /// исключительно в новые поля (см. раздел 4.1 плана). Существующая логика
    /// расчёта не меняется.
    ///
    /// Считаются две ветки за один проход:
    ///   SSDS       — «как есть в QPT.PAS» (включая странные индексы);
    ///   SSDS_Fixed — исправленный вариант (раздел 4.6 плана).
    ///
    /// Ссылки на строки QPT.PAS приведены в комментариях у соответствующих мест.
    /// </summary>
    partial class QPT
    {
        // ---------------------------------------------------------------------
        // Константы (QPT.PAS: k_a:=20 строка 477; n_r:=30 строка 540;
        // n_Eta:=60 строка 538 => Vector60 = Array[0..60]).
        // ---------------------------------------------------------------------
        private const int SSDS_KA = 20;      // QPT.PAS 477: k_a
        private const int SSDS_NR = 30;      // QPT.PAS 540: n_r
        private const int SSDS_N = 61;       // Vector60: индексы 0..60
        private const int SSDS_FIXPR = 4738; // TYPESCRI.PAS: FixPr (используется только как метка)

        // ---------------------------------------------------------------------
        // Публичные результаты (только новые поля).
        // ---------------------------------------------------------------------
        public double SSDS = 0;             // вариант 1: как в QPT.PAS
        public double SSDS_Fixed = 0;       // вариант 2: исправленный
        public double[] SSDS_BySect;        // по секциям, вариант 1
        public double[] SSDS_Fixed_BySect;  // по секциям, вариант 2
        public double[] SSDS_ByAlpha;       // итог по i_Alfa, вариант 1
        public double[] SSDS_Fixed_ByAlpha; // итог по i_Alfa, вариант 2
        public double SSDS_Exact = 0;       // вариант 3: точь-в-точь как QPT.PAS
        public double[] SSDS_Exact_BySect;  // по секциям, вариант 3
        public double[] SSDS_Exact_ByAlpha; // итог по i_Alfa, вариант 3
        public bool SSDS_Debug = false;     // временная диагностика (Debug.Log)

        // ---------------------------------------------------------------------
        // Внутренние рабочие массивы (аналоги глобальных массивов QPT.PAS).
        // ---------------------------------------------------------------------
        // интегралы (QPT.PAS 95-103: i0_M, i1_M)
        private double[] ssdsI0M = new double[SSDS_N];
        private double[] ssdsI1M = new double[SSDS_N];

        // скорости поперёк канала (QPT.PAS 164-170: v_X, v_Z, v_Lam)
        private double[] ssdsVX = new double[SSDS_N];
        private double[] ssdsVZ = new double[SSDS_N];
        private double[] ssdsVLam = new double[SSDS_N];

        // профиль и его нормализация (QPT.PAS 171-182: Alfa_X, ALF_x, ALF_x_up)
        private double[] ssdsAlfaX = new double[SSDS_N];
        private double[] ssdsALFx = new double[SSDS_N];
        private double[] ssdsALFxUp = new double[SSDS_N];

        // точки по глубине канала (QPT.PAS 186, 196, 211-216: a_d, a_u)
        private double[] ssdsAd = new double[SSDS_N];
        private double[] ssdsAu = new double[SSDS_N];

        // нижняя половина (QPT.PAS 189-203: vX_dn, v_Lam_dn, Gam_x_dn, Gam_z_dn)
        private double[] ssdsVxdn = new double[SSDS_N];
        private double[] ssdsVlamdn = new double[SSDS_N];
        private double[] ssdsGamXdn = new double[SSDS_N];
        private double[] ssdsGamZdn = new double[SSDS_N];

        // верхняя половина (QPT.PAS 222-243: vX_up, v_Lam_up, Gam_x_up, Gam_z_up)
        private double[] ssdsVxup = new double[SSDS_N];
        private double[] ssdsVlamup = new double[SSDS_N];
        private double[] ssdsGamXup = new double[SSDS_N];
        private double[] ssdsGamZup = new double[SSDS_N];

        // накопленная деформация (нарезная секция; QPT.PAS 701-728: Gm_X, Gm_Z, Gamma)
        private double[] ssdsGmX = new double[SSDS_N];
        private double[] ssdsGmZ = new double[SSDS_N];
        private double[] ssdsGamma = new double[SSDS_N];

        // накопленная деформация по верхней половине / линии тока
        // (QPT.PAS 705-728 и 265-276: Gm_X_up, Gm_Z_up, Gamma_up)
        private double[] ssdsGmXUp = new double[SSDS_N];
        private double[] ssdsGmZUp = new double[SSDS_N];
        private double[] ssdsGammaUp = new double[SSDS_N];

        // QPT.PAS: единый массив Gamma (стр. 158, 715). Хранит «остатки» d[] от
        // предыдущей гладкой секции и НЕ очищается между alpha. Только для SSDS_Exact.
        private double[] ssdsGammaLegacy = new double[SSDS_N];

        // гладкая секция (QPT.PAS 255-276: v_Zet, Alpha_r, Alpha_i, r_i, vZ_up)
        private double[] ssdsVZet = new double[SSDS_N];
        private double[] ssdsAlphaR = new double[SSDS_N];
        private double[] ssdsAlphaI = new double[SSDS_N];
        private double[] ssdsRi = new double[SSDS_N];
        private double[] ssdsVZup = new double[SSDS_N];

        // временные значения из spline в vTETA_vZ (QPT.PAS 269-270: Gam_X_up, Gam_Z_up)
        private double[] ssdsTempGX = new double[SSDS_N];
        private double[] ssdsTempGZ = new double[SSDS_N];

        // коэффициенты spline (свои, НЕ aSpline..dSpline из QPT.cs)
        private double[] ssdsA = new double[SSDS_N];
        private double[] ssdsB = new double[SSDS_N];
        private double[] ssdsC = new double[SSDS_N];
        private double[] ssdsD = new double[SSDS_N];

        // ---------------------------------------------------------------------
        // Скаляры.
        // QPT.PAS 42: dpdzTemp; 55-56: Eta_Mid, Alfa_Mid;
        // 67: Int_v_Lam, Gamma_Al; 69: Q_Z.
        // ---------------------------------------------------------------------
        private double dpdzTemp = 0;
        private double ssdsEtaMid = 0;
        private double ssdsAlfaMid = 0;
        private double ssdsIntVLam = 0;
        private double ssdsGammaAl = 0;
        private double ssdsQZ = 0;

        // =====================================================================
        // Сброс/подготовка (раздел 4.2 плана)
        // =====================================================================
        /// <summary>
        /// Вызывается один раз на каждую i_Alfa (вставка H8 в QPT.init).
        /// Обнуляет новые накопители и готовит Alpha_i как в QPT.PAS 540-541.
        /// </summary>
        void SsdsReset()
        {
            // Размеры массивов по секциям/alpha выделяем один раз (или при смене размера,
            // т.к. QPT.init может вызываться дважды — см. 7.6).
            if (SSDS_BySect == null || SSDS_BySect.Length != nSect)
            {
                SSDS_BySect = new double[nSect];
                SSDS_Fixed_BySect = new double[nSect];
                SSDS_Exact_BySect = new double[nSect];
            }
            int nAlpha = DOP.n_Alfa + 1;
            if (nAlpha < 1) nAlpha = 1;
            if (SSDS_ByAlpha == null || SSDS_ByAlpha.Length != nAlpha)
            {
                SSDS_ByAlpha = new double[nAlpha];
                SSDS_Fixed_ByAlpha = new double[nAlpha];
                SSDS_Exact_ByAlpha = new double[nAlpha];
            }

            // Сохраняем итог предыдущего alpha (новые поля; полезно для полного ByAlpha).
            if (i_Alfa > 0 && i_Alfa - 1 < SSDS_ByAlpha.Length)
            {
                SSDS_ByAlpha[i_Alfa - 1] = SSDS;
                SSDS_Fixed_ByAlpha[i_Alfa - 1] = SSDS_Fixed;
                SSDS_Exact_ByAlpha[i_Alfa - 1] = SSDS_Exact;
            }

            SSDS = 0;
            SSDS_Fixed = 0;
            SSDS_Exact = 0;

            // Накопители по секциям.
            for (int s = 0; s < SSDS_BySect.Length; s++)
            {
                SSDS_BySect[s] = 0;
                SSDS_Fixed_BySect[s] = 0;
                SSDS_Exact_BySect[s] = 0;
            }

            // Обнуляем рабочие массивы (в QPT.PAS они глобальные и стартуют с нулей;
            // чистим на каждом alpha, чтобы не оставалось состояния между расчётами).
            Array.Clear(ssdsI0M, 0, ssdsI0M.Length);
            Array.Clear(ssdsI1M, 0, ssdsI1M.Length);
            Array.Clear(ssdsVX, 0, ssdsVX.Length);
            Array.Clear(ssdsVZ, 0, ssdsVZ.Length);
            Array.Clear(ssdsVLam, 0, ssdsVLam.Length);
            Array.Clear(ssdsAlfaX, 0, ssdsAlfaX.Length);
            Array.Clear(ssdsALFx, 0, ssdsALFx.Length);
            Array.Clear(ssdsALFxUp, 0, ssdsALFxUp.Length);
            Array.Clear(ssdsAd, 0, ssdsAd.Length);
            Array.Clear(ssdsAu, 0, ssdsAu.Length);
            Array.Clear(ssdsVxdn, 0, ssdsVxdn.Length);
            Array.Clear(ssdsVlamdn, 0, ssdsVlamdn.Length);
            Array.Clear(ssdsGamXdn, 0, ssdsGamXdn.Length);
            Array.Clear(ssdsGamZdn, 0, ssdsGamZdn.Length);
            Array.Clear(ssdsVxup, 0, ssdsVxup.Length);
            Array.Clear(ssdsVlamup, 0, ssdsVlamup.Length);
            Array.Clear(ssdsGamXup, 0, ssdsGamXup.Length);
            Array.Clear(ssdsGamZup, 0, ssdsGamZup.Length);
            Array.Clear(ssdsGmX, 0, ssdsGmX.Length);
            Array.Clear(ssdsGmZ, 0, ssdsGmZ.Length);
            Array.Clear(ssdsGamma, 0, ssdsGamma.Length);
            Array.Clear(ssdsGmXUp, 0, ssdsGmXUp.Length);
            Array.Clear(ssdsGmZUp, 0, ssdsGmZUp.Length);
            Array.Clear(ssdsGammaUp, 0, ssdsGammaUp.Length);
            Array.Clear(ssdsVZet, 0, ssdsVZet.Length);
            Array.Clear(ssdsAlphaR, 0, ssdsAlphaR.Length);
            Array.Clear(ssdsRi, 0, ssdsRi.Length);
            Array.Clear(ssdsVZup, 0, ssdsVZup.Length);
            Array.Clear(ssdsTempGX, 0, ssdsTempGX.Length);
            Array.Clear(ssdsTempGZ, 0, ssdsTempGZ.Length);
            Array.Clear(ssdsA, 0, ssdsA.Length);
            Array.Clear(ssdsB, 0, ssdsB.Length);
            Array.Clear(ssdsC, 0, ssdsC.Length);
            Array.Clear(ssdsD, 0, ssdsD.Length);

            // QPT.PAS: Gamma — глобальный массив, между alpha НЕ очищается (стр. 67, 158, 715).
            // Сбрасываем только в начале прогона (i_Alfa==0), чтобы каждый init() был как
            // отдельный запуск программы, а alpha внутри одного init — как в PAS.
            if (i_Alfa == 0)
                Array.Clear(ssdsGammaLegacy, 0, ssdsGammaLegacy.Length);

            dpdzTemp = 0;
            ssdsEtaMid = 0;
            ssdsAlfaMid = 0;
            ssdsIntVLam = 0;
            ssdsGammaAl = 0;
            ssdsQZ = 0;

            // QPT.PAS 540-541: n_r:=30; for i:=0 to n_r do Alpha_i[i]:=i/n_r;
            for (int k = 0; k <= SSDS_NR; k++)
                ssdsAlphaI[k] = (double)k / SSDS_NR;

            if (SSDS_Debug)
            {
                UnityEngine.Debug.Log($"[SSDS] start alpha={i_Alfa}");
            }
        }

        /// <summary>
        /// Вызывается в конце QPT.init (вставка H9) после цикла по i_Alfa.
        /// Записывает итог последнего alpha и (при SSDS_Debug) печатает его.
        /// </summary>
        void SsdsFinishAlpha()
        {
            if (SSDS_ByAlpha != null && SSDS_ByAlpha.Length > 0)
            {
                // После цикла i_Alfa == DOP.n_Alfa + 1, поэтому индекс подрезаем.
                int idx = i_Alfa;
                if (idx < 0) idx = 0;
                if (idx >= SSDS_ByAlpha.Length) idx = SSDS_ByAlpha.Length - 1;
                SSDS_ByAlpha[idx] = SSDS;
                SSDS_Fixed_ByAlpha[idx] = SSDS_Fixed;
                SSDS_Exact_ByAlpha[idx] = SSDS_Exact;

                if (SSDS_Debug)
                {
                    UnityEngine.Debug.Log($"[SSDS] alpha={idx} legacy={SSDS:F1} fixed={SSDS_Fixed:F1} exact={SSDS_Exact:F1}");
                }
            }
        }

        // =====================================================================
        // Spline / kSpline / Tridg (раздел 4.7 плана)
        // Перенесено из DIE.cs (который повторяет UNITSPAS\INTERPOL.PAS),
        // с переименованием и в собственные массивы ssdsA..ssdsD.
        // =====================================================================
        /// <summary>
        /// Сплайн-интерполяция. Аналог Spline из INTERPOL.PAS.
        /// Коэффициенты пересчитываются каждый вызов (в Pascal — Pr:=FixPr).
        /// В начале добавлена защита индексов (7.2): при i_Max&lt;2 Pascal уходил
        /// в отрицательные индексы, в C# это исключение.
        /// </summary>
        double SsdsSpline(double x, int iH, int iK, double[] xM, double[] yM)
        {
            int iHc = Math.Max(0, Math.Min(iH, SSDS_N - 2));
            int iKc = Math.Max(iHc + 1, Math.Min(iK, SSDS_N - 1));

            if (iKc - iHc < 2)
            {
                // Вырожденный диапазон: крайние значения / линейная интерполяция.
                if (x <= xM[iHc]) return yM[iHc];
                if (x >= xM[iKc]) return yM[iKc];
                double den = xM[iKc] - xM[iHc];
                if (Math.Abs(den) < 1e-30) return yM[iHc]; // safety (7.2)
                double t = (x - xM[iHc]) / den;
                return yM[iHc] + (yM[iKc] - yM[iHc]) * t;
            }

            SsdsKSpline(iHc, iKc, xM, yM);

            bool a = x > xM[iHc];
            bool b = x < xM[iKc];
            bool z = xM[iHc] < xM[iKc];
            int i = 0;
            double r = 0, d;

            if ((a && b) || (!a && !b))
            {
                for (int j = iHc; j <= iKc; j++)
                {
                    d = x - xM[j];
                    if (j > iHc && Math.Abs(d) > Math.Abs(r))
                    {
                        j = iKc;
                    }
                    else
                    {
                        i = j;
                        r = d;
                    }
                }
                if ((z && r < 0) || (!z && r >= 0 && i > iHc))
                {
                    i = i - 1;
                }
                d = x - xM[i];
                return ssdsA[i] + d * (ssdsB[i] + d * (ssdsC[i] + d * ssdsD[i]));
            }
            else if ((z && !a) || (!z && a))
            {
                return ssdsA[iHc] + ssdsB[iHc] * (x - xM[iHc]);
            }
            else
            {
                d = xM[iKc] - xM[iKc - 1];
                double pr = ssdsB[iKc - 1] + d * (2 * ssdsC[iKc - 1] + d * 3 * ssdsD[iKc - 1]);
                return yM[iKc] + pr * (x - xM[iKc]);
            }
        }

        /// <summary>Аналог kSpline из INTERPOL.PAS.</summary>
        void SsdsKSpline(int iH, int iK, double[] xM, double[] yM)
        {
            double dx1 = 0, dx2, dy1 = 0, dy2;
            double[] md = new double[SSDS_N];
            double[] bd = new double[SSDS_N];

            for (int i = iH; i < iK; i++)
            {
                ssdsA[i] = yM[i];
                dx2 = xM[i + 1] - xM[i];
                dy2 = yM[i + 1] - yM[i];
                if (i > iH)
                {
                    md[i] = dx2;
                    bd[i] = 2 * (dx1 + dx2);
                    ssdsC[i] = 3 * (dy2 / dx2 - dy1 / dx1);
                }
                dx1 = dx2;
                dy1 = dy2;
            }

            SsdsTridg(iH + 1, iK - 1, bd, md, ssdsC);

            ssdsC[iH] = 0;
            ssdsC[iK] = 0;

            for (int i = iH; i < iK; i++)
            {
                dx2 = xM[i + 1] - xM[i];
                ssdsB[i] = (yM[i + 1] - yM[i]) / dx2 - dx2 * (ssdsC[i + 1] + 2 * ssdsC[i]) / 3.0;
                ssdsD[i] = (ssdsC[i + 1] - ssdsC[i]) / 3.0 / dx2;
            }
        }

        /// <summary>Аналог Tridg из INTERPOL.PAS.</summary>
        void SsdsTridg(int H, int K, double[] B, double[] M, double[] C)
        {
            double r = B[H];
            C[H] = C[H] / r;
            for (int i = H; i < K; i++)
            {
                B[i] = M[i] / r;
                r = B[i + 1] - M[i] * B[i];
                C[i + 1] = (C[i + 1] - M[i] * C[i]) / r;
            }
            for (int i = K - 1; i >= H; i--)
            {
                C[i] = C[i] - B[i] * C[i + 1];
            }
        }

        // =====================================================================
        // Нарезная секция (раздел 4.3 плана) — аналог vX_vZ + накопление Gm.
        // QPT.PAS 164-245 (vX_vZ) и 699-728 (накопление).
        // =====================================================================
        /// <summary>
        /// Вызывается на каждом шаге нарезной секции (вставка H4).
        /// Читает: n_Eta, Eta, H, dp_dx, dpdzTemp, Eta_X, Eta_Z, sn, cs, dLm,
        /// Gamma_XX, Gamma_ZZ, ssdsI0M, ssdsI1M.
        /// </summary>
        void SsdsScrewedStep(int iCycle)
        {
            const int ka = SSDS_KA;

            // QPT.PAS 700-703: на i=0 обнуляется только Gm_X/Gm_Z и Gm_X_up/Gm_Z_up.
            // Финальные данные от этого шага не зависят (см. 7.4).
            if (iCycle == 0)
            {
                for (int j = 0; j <= ka; j++)
                {
                    ssdsGmX[j] = 0;
                    ssdsGmZ[j] = 0;
                }
                for (int j = ka; j <= 2 * ka; j++)
                {
                    ssdsGmXUp[j] = 0;
                    ssdsGmZUp[j] = 0;
                }
                return;
            }

            // QPT.PAS 165-170: поле скоростей поперёк канала.
            double dEta = 1.0 / n_Eta;
            for (int k = 0; k <= n_Eta; k++)
            {
                ssdsVX[k] = H * H * dp_dx * (ssdsI1M[k] - Eta_X * ssdsI0M[k]);
                ssdsVZ[k] = H * H * dpdzTemp * (ssdsI1M[k] - Eta_Z * ssdsI0M[k]);
                ssdsVLam[k] = ssdsVZ[k] * sn - ssdsVX[k] * cs;
            }

            // QPT.PAS 171-174: профиль Alfa_X и его центрирование.
            ssdsAlfaX[0] = 0;
            for (int k = 1; k <= n_Eta; k++)
                ssdsAlfaX[k] = ssdsAlfaX[k - 1] - (ssdsVX[k - 1] + ssdsVX[k]) / 2 * dEta;
            for (int k = 0; k <= n_Eta; k++)
                ssdsAlfaX[k] -= ssdsAlfaX[n_Eta] * k / n_Eta;

            // QPT.PAS 176-177: MinMax и нормировка на Alfa_Max.
            double aMax = 0;
            int iMax = 0;
            for (int k = 0; k <= n_Eta; k++)
            {
                if (k == 0 || ssdsAlfaX[k] > aMax)
                {
                    aMax = ssdsAlfaX[k];
                    iMax = k;
                }
            }
            if (Math.Abs(aMax) < 1e-30) aMax = 1.0; // safety, значения отличаются только в вырожденном случае (7.2)
            for (int k = 0; k <= n_Eta; k++)
                ssdsAlfaX[k] /= aMax;

            // QPT.PAS 179-182: Eta_Mid и Alfa_Mid.
            ssdsEtaMid = SsdsSpline(0, iMax - 2, iMax + 2, ssdsVX, Eta);
            ssdsAlfaMid = SsdsSpline(ssdsEtaMid, iMax - 2, iMax + 2, Eta, ssdsAlfaX);
            if (Math.Abs(ssdsAlfaMid) < 1e-30) ssdsAlfaMid = 1.0; // safety (7.2)
            for (int k = 0; k <= n_Eta; k++)
                ssdsAlfaX[k] /= ssdsAlfaMid;

            // QPT.PAS 185-204: нижняя половина — a_d, ALF_x, vX_dn, v_Lam_dn, Gam_*_dn.
            for (int k = 0; k <= ka; k++)
            {
                ssdsAd[k] = ssdsEtaMid * k / ka;
                ssdsALFx[k] = SsdsSpline(ssdsAd[k], 0, iMax + 1, Eta, ssdsAlfaX);
                ssdsALFx[2 * ka - k] = ssdsALFx[k];
                ssdsVxdn[k] = SsdsSpline(ssdsAd[k], 0, iMax + 1, Eta, ssdsVX);
                ssdsGamXdn[k] = SsdsSpline(ssdsAd[k], 0, iMax + 1, Eta, Gamma_XX);
                ssdsGamZdn[k] = SsdsSpline(ssdsAd[k], 0, iMax + 1, Eta, Gamma_ZZ);
                ssdsVlamdn[k] = SsdsSpline(ssdsAd[k], 0, iMax + 1, Eta, ssdsVLam);
            }
            for (int k = 0; k <= ka; k++)
            {
                if (k == 0)
                    ssdsAd[ka] = ssdsEtaMid;
                else
                    ssdsAd[ka + k] = SsdsSpline(ssdsALFx[ka + k], iMax + 1, n_Eta, ssdsAlfaX, Eta);
                ssdsVxdn[ka + k] = SsdsSpline(ssdsAd[ka + k], iMax - 1, n_Eta, Eta, ssdsVX);
                ssdsGamXdn[ka + k] = SsdsSpline(ssdsAd[ka + k], iMax - 1, n_Eta, Eta, Gamma_XX);
                ssdsGamZdn[ka + k] = SsdsSpline(ssdsAd[ka + k], iMax - 1, n_Eta, Eta, Gamma_ZZ);
                ssdsVlamdn[ka + k] = SsdsSpline(ssdsAd[ka + k], iMax - 1, n_Eta, Eta, ssdsVLam);
            }

            // QPT.PAS 210-216: верхняя половина — a_u.
            double da = (1 - ssdsEtaMid) / ka;
            ssdsAu[ka] = 0;
            for (int k = 1; k <= ka; k++)
            {
                ssdsAu[ka + k] = ssdsAu[ka + k - 1] + da;
                da = da / (1 + 4.0 / ka);
            }
            ssdsAu[ka] = ssdsEtaMid;
            for (int k = 1; k <= ka; k++)
                ssdsAu[ka + k] = ssdsEtaMid + ssdsAu[ka + k] / ssdsAu[2 * ka] * (1 - ssdsEtaMid);

            // QPT.PAS 217-231: ALF_x_up и поля для верхней половины.
            for (int k = 0; k <= ka; k++)
            {
                if (k == 0)
                    ssdsALFxUp[ka] = ssdsAlfaMid;
                else
                    ssdsALFxUp[ka + k] = SsdsSpline(ssdsAu[ka + k], iMax, n_Eta, Eta, ssdsAlfaX);
                ssdsALFxUp[ka - k] = ssdsALFxUp[ka + k];
                ssdsVxup[ka + k] = SsdsSpline(ssdsAu[ka + k], iMax, n_Eta, Eta, ssdsVX);
                ssdsGamXup[ka + k] = SsdsSpline(ssdsAu[ka + k], iMax, n_Eta, Eta, Gamma_XX);
                ssdsGamZup[ka + k] = SsdsSpline(ssdsAu[ka + k], iMax, n_Eta, Eta, Gamma_ZZ);
                ssdsVlamup[ka + k] = SsdsSpline(ssdsAu[ka + k], iMax, n_Eta, Eta, ssdsVLam);
            }

            // QPT.PAS 232-244.
            ssdsAu[0] = 0;
            for (int k = 0; k <= ka; k++)
            {
                if (k > 0)
                    ssdsAu[ka - k] = SsdsSpline(ssdsALFxUp[ka + k], 0, iMax, ssdsAlfaX, Eta);
                ssdsVxup[ka - k] = SsdsSpline(ssdsAu[ka - k], 0, iMax, Eta, ssdsVX);
                ssdsGamXup[ka - k] = SsdsSpline(ssdsAu[ka - k], 0, iMax, Eta, Gamma_XX);
                ssdsGamZup[ka - k] = SsdsSpline(ssdsAu[ka - k], 0, iMax, Eta, Gamma_ZZ);
                ssdsVlamup[ka - k] = SsdsSpline(ssdsAu[ka - k], 0, iMax, Eta, ssdsVLam);
            }

            // QPT.PAS 704-728: накопление деформации вдоль линий тока.
            // ВНИМАНИЕ: в Pascal записано `for j:=1 to k_a{-1}`; {-1} — комментарий,
            // т.е. цикл реально 1..k_a.
            for (int j = 1; j <= ka; j++)
            {
                double vXd = ssdsVxdn[j];
                double vLd = ssdsVlamdn[j];
                double gXd = ssdsGamXdn[j];
                double gZd = ssdsGamZdn[j];
                double vXu = ssdsVxdn[ka + j];
                double vLu = ssdsVlamdn[ka + j];
                double gXu = ssdsGamXdn[ka + j];
                double gZu = ssdsGamZdn[ka + j];
                double znam = vLu * vXd - vLd * vXu;
                // znam == 0 даёт Inf/NaN и в Pascal; в варианте 1 не защищаем (паритет).
                ssdsGmX[j] += dLm * (gXu * vXd - gXd * vXu) / znam;
                ssdsGmZ[j] += dLm * (gZu * vXd - gZd * vXu) / znam;
                ssdsGamma[j] = Math.Sqrt(ssdsGmX[j] * ssdsGmX[j] + ssdsGmZ[j] * ssdsGmZ[j]);
                ssdsGammaLegacy[j] = ssdsGamma[j]; // QPT.PAS 715: Gamma[j]:=sqrt(...)
            }
            // Верхний цикл ssdsGammaLegacy НЕ трогает: в QPT.PAS 718-727 Gamma не
            // пишется, только Gamma_up (см. F1).
            for (int j = ka + 1; j <= 2 * ka - 1; j++)
            {
                double vXd = ssdsVxup[j];
                double vLd = ssdsVlamup[j];
                double gXd = ssdsGamXup[j];
                double gZd = ssdsGamZup[j];
                double vXu = ssdsVxup[2 * ka - j];
                double vLu = ssdsVlamup[2 * ka - j];
                double gXu = ssdsGamXup[2 * ka - j];
                double gZu = ssdsGamZup[2 * ka - j];
                double znam = vLu * vXd - vLd * vXu;
                ssdsGmXUp[j] += dLm * (gXu * vXd - gXd * vXu) / znam;
                ssdsGmZUp[j] += dLm * (gZu * vXd - gZd * vXu) / znam;
                ssdsGammaUp[j] = Math.Sqrt(ssdsGmXUp[j] * ssdsGmXUp[j] + ssdsGmZUp[j] * ssdsGmZUp[j]);
            }
            ssdsGammaUp[ka] = ssdsGamma[ka];

            // F1 / 7.1: в QPT.PAS Gamma — единый массив: MuEff_g пишет Gamma[i]=d[i],
            // а нарезная секция перезаписывает Gamma[1..k_a]. Поэтому Gamma[0] и
            // Gamma[k_a+1..2*k_a-1] остаются от предыдущей гладкой секции. Это
            // воспроизводит отдельный ssdsGammaLegacy (SSDS_Exact), см. раздел 1
            // дополнения SSDS_QPT_exact_plan.md. В ssdsGamma/ssdsGammaUp эти
            // элементы остаются 0 и используются вариантом SSDS/SSDS_Fixed.
        }

        // =====================================================================
        // Нарезная секция: накопление по секции (раздел 4.4 плана).
        // QPT.PAS 737-756.
        // =====================================================================
        /// <summary>Вставка H5: считается один раз на секцию (на последнем шаге).</summary>
        void SsdsScrewedAccumulate(int iSect, int iCycle)
        {
            const int ka = SSDS_KA;
            if (iCycle != SCT[iSect].n_cykle) return;

            ssdsIntVLam = 0;
            ssdsGammaAl = 0;
            double gFixed = 0;
            double gExact = 0;

            // QPT.PAS 739-752 (внешний j:=0..k_a с if j>0 эквивалентен j:=1..k_a).
            for (int j = 1; j <= ka; j++)
            {
                double dsLow = (ssdsVlamdn[j] + ssdsVlamdn[j - 1]) / 2 * (ssdsAd[j] - ssdsAd[j - 1]);
                ssdsIntVLam += dsLow;
                // ВАРИАНТ 1 (без алиасинга): изолированный ssdsGamma.
                ssdsGammaAl += (ssdsGamma[j] + ssdsGamma[j - 1]) / 2 * dsLow;
                // ВАРИАНТ 2 (исправленный): нижняя половина та же.
                gFixed += (ssdsGamma[j] + ssdsGamma[j - 1]) / 2 * dsLow;
                // ВАРИАНТ 3 (PAS 745): читаем единый Gamma (легаси).
                gExact += (ssdsGammaLegacy[j] + ssdsGammaLegacy[j - 1]) / 2 * dsLow;

                double dsUp = (ssdsVlamup[j + ka] + ssdsVlamup[j - 1 + ka]) / 2 * (ssdsAu[j + ka] - ssdsAu[j - 1 + ka]);
                ssdsIntVLam += dsUp;

                // ВАРИАНТ 1 (PAS 750 «как в исходнике по опечатке»: Gamma_up + Gamma).
                ssdsGammaAl += (ssdsGammaUp[j + ka] + ssdsGamma[j - 1 + ka]) / 2 * dsUp;
                // ВАРИАНТ 2 (исправлено: Gamma_up + Gamma_up).
                gFixed += (ssdsGammaUp[j + ka] + ssdsGammaUp[j - 1 + ka]) / 2 * dsUp;
                // ВАРИАНТ 3 (PAS 750 буквально): Gamma_up + Gamma (легаси).
                gExact += (ssdsGammaUp[j + ka] + ssdsGammaLegacy[j - 1 + ka]) / 2 * dsUp;
            }

            // safety (7.2): в Pascal деление на 0 давало NaN/переполнение.
            if (Math.Abs(ssdsIntVLam) < 1e-12) return;

            double dApprox = ssdsGammaAl / ssdsIntVLam;
            double dExact = gExact / ssdsIntVLam;
            double dFixed = gFixed / ssdsIntVLam;

            SSDS += dApprox;
            SSDS_Exact += dExact;
            SSDS_Fixed += dFixed;

            if (SSDS_BySect != null && iSect >= 0 && iSect < SSDS_BySect.Length)
            {
                SSDS_BySect[iSect] += dApprox;
                SSDS_Exact_BySect[iSect] += dExact;
                SSDS_Fixed_BySect[iSect] += dFixed;
            }
        }

        // =====================================================================
        // Гладкая секция (раздел 4.5 плана).
        // QPT.PAS 255-277 (vTETA_vZ) и 789-842 (накопление).
        // =====================================================================
        /// <summary>Вставка H6.</summary>
        void SsdsSmoothStep(int iCycle)
        {
            if (iCycle == 0)
            {
                // QPT.PAS 789-791: обнуление накопителей верхней половины.
                for (int j = 1; j <= SSDS_NR; j++)
                {
                    ssdsGmXUp[j] = 0;
                    ssdsGmZUp[j] = 0;
                }
                return;
            }

            // QPT.PAS 158: MuEff_g пишет Gamma[i]:=d[i] для всех i. Воспроизводим
            // буквально — это источник «остатков» d[] для SSDS_Exact (F1).
            for (int k = 0; k <= n_Eta; k++)
                ssdsGammaLegacy[k] = d[k];

            SsdsVThetaVZ();
        }

        /// <summary>Аналог vTETA_vZ (QPT.PAS 255-277).</summary>
        void SsdsVThetaVZ()
        {
            // safety (7.2): без Q_M дальнейшие деления дадут NaN.
            if (Math.Abs(Q_M) < 1e-30) return;

            // QPT.PAS 256-259.
            // В Pascal Gm_Z — это c[] из MuEff_g (строка 158), а не накопитель
            // нарезной секции. Поэтому читаем существующее поле c[] (только чтение).
            ssdsVZet[0] = 0;
            ssdsQZ = 0;
            for (int k = 1; k <= n_Eta; k++)
            {
                ssdsVZet[k] = ssdsVZet[k - 1] + (c[k - 1] + c[k]) / 2 * (r[k] - r[k - 1]);
                ssdsQZ += Math.PI * (r[k] * r[k] - r[k - 1] * r[k - 1]) *
                          (ssdsVZet[k] + ssdsVZet[k - 1]) / 2;
            }

            // QPT.PAS 260-264.
            ssdsAlphaR[0] = 0;
            for (int k = 1; k <= n_Eta; k++)
            {
                ssdsAlphaR[k] = ssdsAlphaR[k - 1] + Math.PI *
                                (r[k] * r[k] - r[k - 1] * r[k - 1]) *
                                (ssdsVZet[k] + ssdsVZet[k - 1]) / 2 / Q_M;
            }
            double alphaREnd = ssdsAlphaR[n_Eta];
            if (Math.Abs(alphaREnd) < 1e-30) alphaREnd = 1.0; // safety (7.2)
            for (int k = 0; k <= n_Eta; k++)
                ssdsAlphaR[k] /= alphaREnd;

            // QPT.PAS 265-276.
            ssdsGammaUp[0] = 0;
            ssdsGammaUp[SSDS_NR] = 0;
            for (int k = 0; k <= SSDS_NR; k++)
            {
                ssdsRi[k] = SsdsSpline(ssdsAlphaI[k], 0, n_Eta, ssdsAlphaR, r);
                ssdsVZup[k] = SsdsSpline(ssdsRi[k], 0, n_Eta, r, ssdsVZet);
                // Gm_X == d[] (QPT.PAS 158: Gm_X[i]:=d), Gm_Z == c[] (Gm_Z[i]:=c).
                ssdsTempGX[k] = SsdsSpline(ssdsRi[k], 0, n_Eta, r, d);
                ssdsTempGZ[k] = SsdsSpline(ssdsRi[k], 0, n_Eta, r, c);
                if (k > 0 && k < SSDS_NR)
                {
                    ssdsGmXUp[k] += ssdsTempGX[k] * dLm / ssdsVZup[k];
                    ssdsGmZUp[k] += ssdsTempGZ[k] * dLm / ssdsVZup[k];
                    ssdsGammaUp[k] = Math.Sqrt(ssdsGmXUp[k] * ssdsGmXUp[k] +
                                               ssdsGmZUp[k] * ssdsGmZUp[k]);
                }
            }
        }

        /// <summary>Вставка H7 (QPT.PAS 834-842).</summary>
        void SsdsSmoothAccumulate(int iSect, int iCycle)
        {
            if (iCycle != SCT[iSect].n_cykle) return;
            if (Math.Abs(Q_M) < 1e-30) return; // safety (7.2)

            // QPT.PAS 793: на последнем шаге Gamma_Al обнуляется.
            ssdsGammaAl = 0;
            double gFixed = 0;

            // 7.3: в варианте 1 используется r[i] (номер цикла). Для типового
            // сценария n_cykle <= n_Eta, но подстрахуемся от выхода за границы.
            int iL = iCycle;
            if (iL < 1) iL = 1;
            if (iL > n_Eta) iL = n_Eta;

            for (int j = 1; j <= SSDS_NR; j++)
            {
                // ВАРИАНТ 1 (как в PAS, строка 836-837): r[i]/r[i-1], скорость v_Z.
                double dr2L = Math.PI * (r[iL] * r[iL] - r[iL - 1] * r[iL - 1]);
                double vL = (ssdsVZ[j] + ssdsVZ[j - 1]) / 2;
                ssdsGammaAl += (ssdsGammaUp[j] + ssdsGammaUp[j - 1]) / 2 * vL * dr2L / Q_M;

                // ВАРИАНТ 2 (исправлено): r[j]/r[j-1], скорость линии тока vZ_up.
                double dr2F = Math.PI * (r[j] * r[j] - r[j - 1] * r[j - 1]);
                double vF = (ssdsVZup[j] + ssdsVZup[j - 1]) / 2;
                gFixed += (ssdsGammaUp[j] + ssdsGammaUp[j - 1]) / 2 * vF * dr2F / Q_M;
            }

            SSDS += ssdsGammaAl;
            SSDS_Exact += ssdsGammaAl; // гладкая секция алиасингом Gamma не пользуется
            SSDS_Fixed += gFixed;

            if (SSDS_BySect != null && iSect >= 0 && iSect < SSDS_BySect.Length)
            {
                SSDS_BySect[iSect] += ssdsGammaAl;
                SSDS_Exact_BySect[iSect] += ssdsGammaAl;
                SSDS_Fixed_BySect[iSect] += gFixed;
            }
        }
    }
}
