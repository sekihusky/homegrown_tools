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
        { "長度", new[] { new Unit("公尺 m", 1), new Unit("公分 cm", .01), new Unit("毫米 mm", .001),
            new Unit("公里 km", 1000), new Unit("英吋 in", .0254), new Unit("英尺 ft", .3048), new Unit("英里 mi", 1609.344) } },
        { "重量", new[] { new Unit("公斤 kg", 1), new Unit("公克 g", .001), new Unit("台斤", .6),
            new Unit("磅 lb", .45359237), new Unit("公噸 t", 1000) } },
        { "溫度", new[] { new Unit("攝氏 °C", 1), new Unit("華氏 °F", 5.0 / 9, 32), new Unit("克耳文 K", 1, 273.15) } },
        { "面積", new[] { new Unit("平方公尺 m²", 1), new Unit("坪", 400.0 / 121), new Unit("公頃 ha", 10000),
            new Unit("平方公里 km²", 1000000), new Unit("平方英尺 ft²", .09290304) } },
        { "容量", new[] { new Unit("公升 L", 1), new Unit("毫升 mL", .001), new Unit("立方公尺 m³", 1000),
            new Unit("美制加侖 gal", 3.785411784) } },
        { "速度", new[] { new Unit("公里／小時 km/h", 1), new Unit("公尺／秒 m/s", 3.6), new Unit("英里／小時 mph", 1.609344) } },
        { "資料大小", new[] { new Unit("位元組 B", 1), new Unit("位元 bit", .125), new Unit("KB", 1e3),
            new Unit("MB", 1e6), new Unit("GB", 1e9), new Unit("TB", 1e12), new Unit("KiB", 1024),
            new Unit("MiB", 1048576), new Unit("GiB", 1073741824), new Unit("TiB", 1099511627776) } }
    };

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new UnitConverter());
    }

    private UnitConverter() : base("單位換算")
    {
        var category = Selector("類別");
        foreach (string name in categories.Keys) category.Items.Add(name);
        category.SelectedIndexChanged += delegate { SetOptions(categories[category.Text], 0, 1); };
        AddRow(Row(Caption("類別"), category));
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
