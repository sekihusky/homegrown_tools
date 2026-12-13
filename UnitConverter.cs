using System;
using System.Collections.Generic;
using System.Windows.Forms;

internal sealed class UnitConverter : ConversionForm
{
    private sealed class Unit
    {
        public readonly string Name;
        public readonly double Scale;
        public readonly double Offset;

        public Unit(string name, double scale, double offset = 0)
        {
            Name = name;
            Scale = scale;
            Offset = offset;
        }

        public override string ToString() { return Name; }
    }

    private readonly Dictionary<string, Unit[]> categories = new Dictionary<string, Unit[]> {
        { L10n.T("長度"), new[] { new Unit(L10n.T("公尺 m"), 1), new Unit(L10n.T("公分 cm"), .01), new Unit(L10n.T("毫米 mm"), .001),
            new Unit(L10n.T("公里 km"), 1000), new Unit(L10n.T("英吋 in"), .0254), new Unit(L10n.T("英尺 ft"), .3048), new Unit(L10n.T("英里 mi"), 1609.344) } },
        { L10n.T("重量"), new[] { new Unit(L10n.T("公斤 kg"), 1), new Unit(L10n.T("公克 g"), .001), new Unit(L10n.T("台斤"), .6),
            new Unit(L10n.T("磅 lb"), .45359237), new Unit(L10n.T("公噸 t"), 1000) } },
        { L10n.T("溫度"), new[] { new Unit(L10n.T("攝氏 °C"), 1), new Unit(L10n.T("華氏 °F"), 5.0 / 9, 32), new Unit(L10n.T("克耳文 K"), 1, 273.15) } },
        { L10n.T("面積"), new[] { new Unit(L10n.T("平方公尺 m²"), 1), new Unit(L10n.T("坪"), 400.0 / 121), new Unit(L10n.T("公頃 ha"), 10000),
            new Unit(L10n.T("平方公里 km²"), 1000000), new Unit(L10n.T("平方英尺 ft²"), .09290304) } },
        { L10n.T("容量"), new[] { new Unit(L10n.T("公升 L"), 1), new Unit(L10n.T("毫升 mL"), .001), new Unit(L10n.T("立方公尺 m³"), 1000),
            new Unit(L10n.T("美制加侖 gal"), 3.785411784) } },
        { L10n.T("速度"), new[] { new Unit(L10n.T("公里／小時 km/h"), 1), new Unit(L10n.T("公尺／秒 m/s"), 3.6), new Unit(L10n.T("英里／小時 mph"), 1.609344) } },
        { L10n.T("資料大小"), new[] { new Unit(L10n.T("位元組 B"), 1), new Unit(L10n.T("位元 bit"), .125), new Unit("KB", 1e3),
            new Unit("MB", 1e6), new Unit("GB", 1e9), new Unit("TB", 1e12), new Unit("KiB", 1024),
            new Unit("MiB", 1048576), new Unit("GiB", 1073741824), new Unit("TiB", 1099511627776) } }
    };

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new UnitConverter());
    }

    private UnitConverter() : base(L10n.T("單位換算"))
    {
        var category = Selector(L10n.T("類別"));
        foreach (string name in categories.Keys) category.Items.Add(name);
        category.SelectedIndexChanged += delegate { SetOptions(categories[category.Text], 0, 1); };
        AddRow(Row(Caption(L10n.T("類別")), category));
        AddConversionFields();
        category.SelectedIndex = 0;
    }

    protected override string Calculate(decimal input)
    {
        var source = (Unit)From.SelectedItem;
        var target = (Unit)To.SelectedItem;
        double value = ((double)input - source.Offset) * source.Scale / target.Scale + target.Offset;
        return value.ToString("G13");
    }
}
