public class DropDownValue : Value
{
    private DropDownControl ddc;

    private void Awake()
    {
        EnsureInit();
    }

    private void EnsureInit()
    {
        if (ddc == null)
        {
            ddc = GetComponentInChildren<DropDownControl>(true);
        }
    }

    public override object Val
    {
        get
        {
            EnsureInit();
            return ddc.CurrVal() + 1;
        }
        set
        {
            EnsureInit();
            int val = 0;
            if (value is double)
                val = (int)(double)value;
            if (value is int)
                val = (int)value;
            if (value is long)
                val = (int)(long)value;

            val -= 1;
            ddc.SetVal(val >= 0 ? val : 0);
        }
    }

    public override object DefaultVal
    {
        get { return 1; }
    }
}
