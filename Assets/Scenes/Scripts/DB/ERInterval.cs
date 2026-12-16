#nullable disable

namespace Database
{
    public partial class ERInterval
    {
        public long Id { get; set; }
        public long IdPolymer { get; set; }
        public int Ord { get; set; }
        public double TEqInt { get; set; }
        public double ERInt { get; set; }

        public virtual Polymer IdPolymerNavigation { get; set; }
    }
}
