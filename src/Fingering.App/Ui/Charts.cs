// Grafik batang neobrutalism tanpa pustaka tambahan.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Fingering.Core;

namespace Fingering.Ui;

public static class Charts
{
    const double PlotHeight = 150;

    static Border Bar(string color, ChartPoint p, string unit)
    {
        var b = new Border { Background = Neo.B(color), BorderBrush = Neo.B(Neo.Ink), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4) };
        ToolTip.SetTip(b, $"{p.Label}: {p.Value:N0} {unit}");
        return b;
    }

    static Border Panel(string title, string sub, Control body, int total)
    {
        var p = new StackPanel { Spacing = 8 };
        p.Children.Add(Neo.Text(title.ToUpperInvariant(), 14, FontWeight.Black));
        p.Children.Add(Neo.Text(sub, 11, FontWeight.SemiBold, "#444444", true));
        p.Children.Add(total > 0 ? body : Neo.Text("Belum ada data bro.", 13));
        return Neo.Card(p, Neo.White, 6, 14);
    }

    /// <summary>Batang tegak, satu per titik. everyLabel = tampilkan label sumbu tiap sekian batang.</summary>
    public static Control Columns(string title, string sub, IReadOnlyList<ChartPoint> data, string color, string unit, int everyLabel = 1)
    {
        int max = Math.Max(1, data.Max(p => p.Value));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", data.Select(_ => "*"))), RowDefinitions = new RowDefinitions("Auto,Auto") };
        for (int i = 0; i < data.Count; i++)
        {
            var point = data[i];
            var stack = new StackPanel { Height = PlotHeight + 18, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(1.5, 0) };
            var column = new DockPanel { Height = PlotHeight + 18, LastChildFill = false, Background = Brushes.Transparent };
            ToolTip.SetTip(column, $"{point.Label}: {point.Value:N0} {unit}");
            if (point.Value > 0)
            {
                var bar = Bar(color, point, unit);
                bar.Height = Math.Max(5, PlotHeight * point.Value / max);
                DockPanel.SetDock(bar, Dock.Bottom); column.Children.Add(bar);
                // angka hanya di batang tertinggi supaya tidak bertumpuk; sisanya lewat tooltip
                if (point.Value == max)
                {
                    var value = Neo.Text(point.Value.ToString("N0"), 10, FontWeight.Black);
                    value.HorizontalAlignment = HorizontalAlignment.Center;
                    DockPanel.SetDock(value, Dock.Bottom); column.Children.Add(value);
                }
            }
            Grid.SetColumn(column, i); grid.Children.Add(column);
            if (i % everyLabel != 0) continue;
            var label = Neo.Text(point.Label, 10, FontWeight.Bold);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(label, i); Grid.SetRow(label, 1); Grid.SetColumnSpan(label, Math.Min(everyLabel, data.Count - i));
            grid.Children.Add(label);
        }
        return Panel(title, sub, grid, data.Sum(p => p.Value));
    }

    /// <summary>Batang mendatar dengan nama dan persentase.</summary>
    public static Control Rows(string title, string sub, IReadOnlyList<ChartPoint> data, string color, string unit)
    {
        int total = data.Sum(p => p.Value), max = data.Count == 0 ? 1 : Math.Max(1, data.Max(p => p.Value));
        var list = new StackPanel { Spacing = 6 };
        foreach (var point in data)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("170,*,110") };
            var name = Neo.Text(point.Label, 12, FontWeight.Bold);
            name.TextTrimming = TextTrimming.CharacterEllipsis; name.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(name);
            var track = new Grid { Height = 20, ColumnDefinitions = new ColumnDefinitions($"{point.Value}*,{max - point.Value}*") };
            var bar = Bar(color, point, unit); bar.MinWidth = 5;
            track.Children.Add(bar);
            Grid.SetColumn(track, 1); row.Children.Add(track);
            var value = Neo.Text($"{point.Value:N0} · {(double)point.Value / total:P0}", 12, FontWeight.Black);
            value.HorizontalAlignment = HorizontalAlignment.Right; value.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(value, 2); row.Children.Add(value);
            list.Children.Add(row);
        }
        return Panel(title, sub, list, total);
    }
}
