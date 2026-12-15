using System;
using System.Drawing;
using System.Windows.Forms;

namespace SwObjExporter
{
    /// <summary>Dışa aktarma seçenekleri penceresi (tasarımcı dosyası gerektirmez).</summary>
    internal sealed class OptionsForm : Form
    {
        private readonly ComboBox _units;
        private readonly CheckBox _mtl;
        private readonly CheckBox _hidden;
        private readonly CheckBox _surfaces;

        private static readonly string[] UnitNames = { "mm", "cm", "m", "inch" };
        private static readonly double[] UnitScales = { 1000.0, 100.0, 1.0, 1.0 / 0.0254 };

        public ExportOptions Options { get; private set; }

        public OptionsForm()
        {
            Text = "OBJ Dışa Aktarma Seçenekleri";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(320, 190);
            Font = new Font("Segoe UI", 9f);

            var lbl = new Label { Text = "Çıktı birimi:", Location = new Point(14, 18), AutoSize = true };
            _units = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(120, 14),
                Width = 180
            };
            _units.Items.AddRange(new object[] { "Milimetre (mm)", "Santimetre (cm)", "Metre (m)", "İnç (inch)" });
            _units.SelectedIndex = 0;

            _mtl = new CheckBox { Text = "Renkleri MTL dosyasına yaz", Location = new Point(14, 52), AutoSize = true, Checked = true };
            _surfaces = new CheckBox { Text = "Yüzey gövdelerini dahil et", Location = new Point(14, 78), AutoSize = true, Checked = true };
            _hidden = new CheckBox { Text = "Gizli gövde/bileşenleri dahil et", Location = new Point(14, 104), AutoSize = true };

            var ok = new Button { Text = "Devam", DialogResult = DialogResult.OK, Location = new Point(144, 148), Width = 80 };
            var cancel = new Button { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(230, 148), Width = 80 };
            AcceptButton = ok;
            CancelButton = cancel;

            Controls.AddRange(new Control[] { lbl, _units, _mtl, _surfaces, _hidden, ok, cancel });

            FormClosing += (s, e) =>
            {
                if (DialogResult != DialogResult.OK) return;
                int i = Math.Max(0, _units.SelectedIndex);
                Options = new ExportOptions
                {
                    Scale = UnitScales[i],
                    UnitName = UnitNames[i],
                    WriteMtl = _mtl.Checked,
                    IncludeSurfaces = _surfaces.Checked,
                    IncludeHidden = _hidden.Checked
                };
            };
        }
    }
}
