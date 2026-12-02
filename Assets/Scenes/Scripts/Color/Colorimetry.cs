using System;
using UnityEngine;

namespace ExtruderColor
{
    // Цветовая координата в пространстве CIE L*a*b* (D65).
    public struct LabColor
    {
        public double L;
        public double A;
        public double B;

        public LabColor(double l, double a, double b)
        {
            L = l;
            A = a;
            B = b;
        }

        public override string ToString()
        {
            return $"L*={L:F2}, a*={A:F2}, b*={B:F2}";
        }
    }

    // Преобразования цветовых пространств и расчёт цветового отклонения.
    // Используется стандартный наблюдатель CIE 1931 и белая точка D65.
    public static class Colorimetry
    {
        private const double Xn = 0.95047;
        private const double Yn = 1.00000;
        private const double Zn = 1.08883;

        private const double Epsilon = 216.0 / 24389.0;
        private const double Kappa = 24389.0 / 27.0;

        public static LabColor XyzToLab(double x, double y, double z)
        {
            double fx = F(x / Xn);
            double fy = F(y / Yn);
            double fz = F(z / Zn);

            return new LabColor(
                116.0 * fy - 16.0,
                500.0 * (fx - fy),
                200.0 * (fy - fz));
        }

        public static void LabToXyz(LabColor lab, out double x, out double y, out double z)
        {
            double fy = (lab.L + 16.0) / 116.0;
            double fx = fy + lab.A / 500.0;
            double fz = fy - lab.B / 200.0;

            x = Xn * FInv(fx);
            y = Yn * FInv(fy);
            z = Zn * FInv(fz);
        }

        // Лабораторные координаты -> цвет Unity (sRGB, гамма-коррекция).
        public static Color LabToColor(LabColor lab)
        {
            LabToXyz(lab, out double x, out double y, out double z);

            double r = 3.2404542 * x - 1.5371385 * y - 0.4985314 * z;
            double g = -0.9692660 * x + 1.8760108 * y + 0.0415560 * z;
            double b = 0.0556434 * x - 0.2040259 * y + 1.0572252 * z;

            r = LinearToSrgb(r);
            g = LinearToSrgb(g);
            b = LinearToSrgb(b);

            return new Color(
                (float)Clamp01(r),
                (float)Clamp01(g),
                (float)Clamp01(b),
                1f);
        }

        public static Color RgbToColor(double r, double g, double b)
        {
            return new Color(
                (float)Clamp01(r / 255.0),
                (float)Clamp01(g / 255.0),
                (float)Clamp01(b / 255.0),
                1f);
        }

        // Цвет Unity (sRGB) -> CIE L*a*b*.
        public static LabColor ColorToLab(Color color)
        {
            double r = SrgbToLinear(color.r);
            double g = SrgbToLinear(color.g);
            double b = SrgbToLinear(color.b);

            double x = 0.4124564 * r + 0.3575761 * g + 0.1804375 * b;
            double y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * b;
            double z = 0.0193339 * r + 0.1191920 * g + 0.9503041 * b;

            return XyzToLab(x, y, z);
        }

        // Классическое отклонение CIE76 (ΔE*ab).
        public static double DeltaE76(LabColor first, LabColor second)
        {
            double dL = first.L - second.L;
            double da = first.A - second.A;
            double db = first.B - second.B;

            return Math.Sqrt(dL * dL + da * da + db * db);
        }

        // Современное отклонение CIEDE2000. Оставлено для случаев, когда
        // требуется более точная перцептивная оценка различия цветов.
        public static double DeltaE2000(LabColor first, LabColor second)
        {
            double L1 = first.L;
            double a1 = first.A;
            double b1 = first.B;
            double L2 = second.L;
            double a2 = second.A;
            double b2 = second.B;

            double C1 = Math.Sqrt(a1 * a1 + b1 * b1);
            double C2 = Math.Sqrt(a2 * a2 + b2 * b2);
            double Cbar = (C1 + C2) / 2.0;

            double Cbar7 = Math.Pow(Cbar, 7.0);
            double G = 0.5 * (1.0 - Math.Sqrt(Cbar7 / (Cbar7 + Math.Pow(25.0, 7.0))));

            double a1p = (1.0 + G) * a1;
            double a2p = (1.0 + G) * a2;

            double C1p = Math.Sqrt(a1p * a1p + b1 * b1);
            double C2p = Math.Sqrt(a2p * a2p + b2 * b2);

            double h1p = HueDegrees(b1, a1p);
            double h2p = HueDegrees(b2, a2p);

            double dLp = L2 - L1;
            double dCp = C2p - C1p;

            double dhp;
            if (C1p * C2p == 0.0)
            {
                dhp = 0.0;
            }
            else
            {
                dhp = h2p - h1p;
                if (dhp > 180.0) dhp -= 360.0;
                else if (dhp < -180.0) dhp += 360.0;
            }

            double dHp = 2.0 * Math.Sqrt(C1p * C2p) * Math.Sin(DegToRad(dhp / 2.0));

            double Lbarp = (L1 + L2) / 2.0;
            double Cbarp = (C1p + C2p) / 2.0;

            double hbarp;
            if (C1p * C2p == 0.0)
            {
                hbarp = h1p + h2p;
            }
            else if (Math.Abs(h1p - h2p) <= 180.0)
            {
                hbarp = (h1p + h2p) / 2.0;
            }
            else if (h1p + h2p < 360.0)
            {
                hbarp = (h1p + h2p + 360.0) / 2.0;
            }
            else
            {
                hbarp = (h1p + h2p - 360.0) / 2.0;
            }

            double t = 1.0
                       - 0.17 * Math.Cos(DegToRad(hbarp - 30.0))
                       + 0.24 * Math.Cos(DegToRad(2.0 * hbarp))
                       + 0.32 * Math.Cos(DegToRad(3.0 * hbarp + 6.0))
                       - 0.20 * Math.Cos(DegToRad(4.0 * hbarp - 63.0));

            double dTheta = 30.0 * Math.Exp(-Math.Pow((hbarp - 275.0) / 25.0, 2.0));
            double Cbarp7 = Math.Pow(Cbarp, 7.0);
            double Rc = 2.0 * Math.Sqrt(Cbarp7 / (Cbarp7 + Math.Pow(25.0, 7.0)));

            double Sl = 1.0 + (0.015 * Math.Pow(Lbarp - 50.0, 2.0)) /
                         Math.Sqrt(20.0 + Math.Pow(Lbarp - 50.0, 2.0));
            double Sc = 1.0 + 0.045 * Cbarp;
            double Sh = 1.0 + 0.015 * Cbarp * t;
            double Rt = -Math.Sin(DegToRad(2.0 * dTheta)) * Rc;

            double dLTerm = dLp / Sl;
            double dCTerm = dCp / Sc;
            double dHTerm = dHp / Sh;

            return Math.Sqrt(
                dLTerm * dLTerm +
                dCTerm * dCTerm +
                dHTerm * dHTerm +
                Rt * dCTerm * dHTerm);
        }

        // Основная формула, используемая в модели: CIE76.
        public static double DeltaE(LabColor first, LabColor second)
        {
            return DeltaE76(first, second);
        }

        private static double F(double t)
        {
            return t > Epsilon ? Math.Pow(t, 1.0 / 3.0) : (Kappa * t + 16.0) / 116.0;
        }

        private static double FInv(double t)
        {
            double t3 = t * t * t;
            return t3 > Epsilon ? t3 : (116.0 * t - 16.0) / Kappa;
        }

        private static double HueDegrees(double b, double a)
        {
            if (Math.Abs(a) < 1e-15 && Math.Abs(b) < 1e-15) return 0.0;

            double h = RadToDeg(Math.Atan2(b, a));
            return h < 0.0 ? h + 360.0 : h;
        }

        private static double DegToRad(double degrees)
        {
            return degrees * Math.PI / 180.0;
        }

        private static double RadToDeg(double radians)
        {
            return radians * 180.0 / Math.PI;
        }

        private static double SrgbToLinear(double c)
        {
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        private static double LinearToSrgb(double c)
        {
            return c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
        }

        private static double Clamp01(double value)
        {
            if (double.IsNaN(value)) return 0.0;
            if (value < 0.0) return 0.0;
            if (value > 1.0) return 1.0;
            return value;
        }
    }
}
