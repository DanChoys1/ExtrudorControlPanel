using System;

namespace ExtruderColor
{
    // Одна точка базы правил: при достижении индекса термодеструкции Id
    // экструдат имеет цвет L*a*b*. Между точками цвет интерполируется.
    [Serializable]
    public class ColorRule
    {
        public double Id;
        public double L = 80.0;
        public double A = 0.0;
        public double B = 10.0;

        // Допустимое цветовое отклонение от эталона в этой точке.
        public double DeltaEThreshold = 5.0;

        public ColorRule()
        {
        }

        public ColorRule(double id, double l, double a, double b, double threshold = 5.0)
        {
            Id = id;
            L = l;
            A = a;
            B = b;
            DeltaEThreshold = threshold;
        }

        public LabColor ToLab()
        {
            return new LabColor(L, A, B);
        }

        public ColorRule Clone()
        {
            return new ColorRule(Id, L, A, B, DeltaEThreshold);
        }
    }
}
