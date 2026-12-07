using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Fingering.Core;

namespace Fingering.Ui;

public sealed partial class MainWindow
{
    long passwordDeviceId;

    // ---- pegawai (termasuk password user hasil tarikan dari mesin) ----
    Control EmployeesPage()
    {
        var root = new StackPanel();
        root.Children.Add(Heading("Pegawai", "Daftar PIN → nama. Isi lewat MESIN → \"Tarik pegawai\" atau tambah manual. Kolom PASSWORD berisi password user dari mesin yang dipilih."));
        var devices = App.Store.Devices();
        int selected = Math.Max(0, devices.FindIndex(d => d.Id == passwordDeviceId));
        var device = devices.Count > 0 ? devices[selected] : null;
        passwordDeviceId = device?.Id ?? 0;
        var passwords = device == null ? [] : App.Store.DevicePasswordMap(device.Id);

        var q = Neo.Field("", "Cari PIN / nama / NIP", 260);
        var bar = new WrapPanel();
        bar.Children.Add(Neo.Labeled("Cari", q));
        void Place(Button button)
        {
            button.VerticalAlignment = VerticalAlignment.Bottom; button.Margin = new Thickness(0, 0, 8, 10);
            bar.Children.Add(button);
        }
        if (device != null)
        {
            var machine = Neo.Combo(devices.Select(d => $"{d.Name} · {d.Host}"), selected, 280);
            machine.SelectionChanged += (_, _) =>
            {
                if (machine.SelectedIndex < 0) return;
                passwordDeviceId = devices[machine.SelectedIndex].Id;
                Go("pegawai");
            };
            bar.Children.Add(Neo.Labeled("Password dari mesin", machine));
            bool pulling = App.Hub.Jobs.Any(j => j.Kind == "tarik-password" && j.Device == device.Name && !j.Done);
            Place(Neo.Btn(pulling ? "SEDANG MENARIK…" : "TARIK PASSWORD", () => Run(() =>
            {
                var job = App.Hub.Passwords(device.Id); Go("pegawai", keepScroll: true); return job;
            }), "pink", !pulling));
        }
        Place(Neo.Btn("+ TAMBAH", () => EditEmployee(null), "green"));
        root.Children.Add(bar);

        const string columns = "90,*,130,140,90,170,240";
        var list = new StackPanel { MinWidth = 1080 };
        void Fill()
        {
            list.Children.Clear();
            var text = q.Text?.Trim() ?? "";
            var emps = App.Store.Employees(text);
            var known = App.Store.Employees("").Select(e => e.Pin).ToHashSet();
            // User yang ada di mesin tetapi belum masuk daftar pegawai tetap ditampilkan.
            var rows = emps.Select(e => (pin: e.Pin, emp: (Employee?)e))
                .Concat(passwords.Values.Where(p => !known.Contains(p.Pin) &&
                        (text == "" || p.Pin == text || p.Name.Contains(text, StringComparison.OrdinalIgnoreCase)))
                    .Select(p => (pin: p.Pin, emp: (Employee?)null)))
                .OrderBy(r => long.TryParse(r.pin, out var n) ? n : long.MaxValue).ThenBy(r => r.pin, StringComparer.Ordinal).ToList();

            var head = new Grid { ColumnDefinitions = new ColumnDefinitions(columns) };
            string[] hs = ["PIN", "NAMA", "KELOMPOK", "NIP", "STATUS", "PASSWORD", ""];
            for (int i = 0; i < hs.Length; i++) { var t = Neo.Text(hs[i], 11, FontWeight.Black); t.Margin = new Thickness(12, 7); Grid.SetColumn(t, i); head.Children.Add(t); }
            list.Children.Add(new Border { Child = head, Background = Neo.B(Neo.Yellow), BorderBrush = Neo.B(Neo.Ink), BorderThickness = new Thickness(0, 0, 0, 3) });

            foreach (var (pin, e) in rows)
            {
                var pw = passwords.GetValueOrDefault(pin);
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions(columns) };
                string[] cs = e == null ? [pin, pw!.Name == "" ? "(nama belum terbaca)" : pw.Name, "—", "—", "di mesin saja"]
                    : [e.Pin, e.Name, e.Group == "" ? "—" : e.Group, e.Nip == "" ? "—" : e.Nip, e.Status switch { 1 => "aktif", 0 => "nonaktif", _ => "berhenti" }];
                for (int i = 0; i < cs.Length; i++) { var t = Neo.Text(cs[i], 13); t.Margin = new Thickness(12, 7); Grid.SetColumn(t, i); g.Children.Add(t); }

                var candidate = pw?.Analysis.Candidate;
                var hidden = candidate != null ? "••••••••" : pw == null ? "—" : pw.Error == "" && !pw.HasPassword ? "tidak ada" : pw.Status;
                var value = new SelectableTextBlock { Text = hidden, FontSize = 13, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(12, 7), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(value, 5); g.Children.Add(value);

                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Button Small(string label, Action onClick, string color)
                {
                    var b = Neo.Btn(label, onClick, color);
                    b.FontSize = 11; b.Margin = new Thickness(0, 3, 5, 3); b.Padding = new Thickness(8, 2);
                    actions.Children.Add(b);
                    return b;
                }
                if (candidate != null)
                {
                    bool revealed = false;
                    Button? reveal = null;
                    reveal = Small("LIHAT", () =>
                    {
                        revealed = !revealed; value.Text = revealed ? candidate : hidden;
                        reveal!.Content = revealed ? "TUTUP" : "LIHAT";
                    }, "yellow");
                    g.DetachedFromVisualTree += (_, _) => { value.Text = hidden; revealed = false; };
                }
                if (pw != null) Small("DETAIL", () => _ = PasswordDetails(pw), "white");
                if (e != null) Small("UBAH", () => EditEmployee(e), "white");
                Grid.SetColumn(actions, 6); g.Children.Add(actions);
                list.Children.Add(new Border { Child = g, BorderBrush = Neo.B(Neo.Ink), BorderThickness = new Thickness(0, 0, 0, 1.5) });
            }
            if (rows.Count == 0) list.Children.Add(new Border { Padding = new Thickness(14), Child = Neo.Text("Pegawainya mana bro? Tarik dari mesin dulu.", 14) });
        }
        q.TextChanged += (_, _) => Fill();
        Fill();
        root.Children.Add(Neo.Card(new ScrollViewer { Content = list,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled }, Neo.White, 6, 0, 10));
        return root;
    }

    async Task PasswordDetails(DevicePasswordRow row)
    {
        var window = SmallDialog($"Password user · PIN {row.Pin}", out var body);
        window.Width = 590;
        body.Children.Add(Neo.Text($"{row.Device} · {row.Name}\n{row.Status}\nData terakhir: {row.FetchedAt}\nPercobaan terakhir: {row.AttemptedAt}", 13, FontWeight.SemiBold, Neo.Ink, true));
        if (row.Error != "") body.Children.Add(Neo.Text(row.Error, 13, FontWeight.Bold, "#C0143C", true));
        if (row.Analysis.Diagnostic != "") body.Children.Add(Neo.Text("Diagnostik aman (tanpa menampilkan password): " + row.Analysis.Diagnostic, 12, FontWeight.SemiBold, "#444444", true));
        body.Children.Add(Neo.Text("Password user didekripsi dari data mesin. Data mentah tersedia untuk pemeriksaan bila dibuka secara sengaja.", 13, FontWeight.SemiBold, "#444444", true));
        var raw = new TextBox { IsReadOnly = true, Text = "Data mentah disamarkan", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MaxHeight = 180, FontFamily = new FontFamily("Consolas, Menlo, monospace"), FontSize = 12 };
        body.Children.Add(raw);
        bool visible = false;
        Button? toggle = null;
        toggle = Neo.Btn("TAMPILKAN DATA MENTAH", () =>
        {
            visible = !visible;
            raw.Text = visible ? Convert.ToHexString(row.Data ?? []) : "Data mentah disamarkan";
            toggle!.Content = visible ? "SEMBUNYIKAN DATA" : "TAMPILKAN DATA MENTAH";
        }, "yellow", row.Data != null);
        body.Children.Add(toggle);
        body.Children.Add(Neo.Btn("TUTUP", () => window.Close(), "white"));
        window.Closed += (_, _) => raw.Text = "";
        await window.ShowDialog(this);
    }
}
