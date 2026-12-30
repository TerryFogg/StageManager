using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ClosedXML.Excel;

namespace StageManager
{
    public partial class ScriptViewer : UserControl
    {
        private readonly Dictionary<string, Font> fontCache =
            new Dictionary<string, Font>();

        private readonly Font lineNumberFont =
            new Font("Segoe UI", 8, FontStyle.Italic);

        public ScriptViewer()
        {
            InitializeComponent();

            dataGridView1.ColumnHeadersVisible = false;
            dataGridView1.RowHeadersVisible = true;
        }

        private void ScriptViewer_Load(object sender, EventArgs e)
        {
            if (DesignMode)
            {
                return;
            }
        }

        internal List<string> ReadShows()
        {
            List<string> shows = new List<string>();

            string documentsPath =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.MyDocuments);

            string showsPath = Path.Combine(
                documentsPath, "QLTG_Shows");

            if (!Directory.Exists(showsPath))
            {
                Directory.CreateDirectory(showsPath);
            }

            foreach (string showDir in Directory.GetDirectories(showsPath))
            {
                shows.Add(Path.GetFileName(showDir));
            }

            return shows;
        }

        internal void ReadExcelFile(string ScriptPath, string Script)
        {
            string documentsPath =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.MyDocuments);

            string fullFileName = Path.Combine(
                documentsPath, "QLTG_Shows", ScriptPath, Script);

            dataGridView1.SuspendLayout();

            try
            {
                // Disable automatic sizing during loading.
                dataGridView1.AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.None;

                dataGridView1.AutoSizeRowsMode =
                    DataGridViewAutoSizeRowsMode.None;

                dataGridView1.DefaultCellStyle.WrapMode =
                    DataGridViewTriState.True;

                dataGridView1.RowsDefaultCellStyle.Padding =
                    new Padding(2, 4, 2, 4);

                LoadExcelWithFormatting(fullFileName, dataGridView1);

                dataGridView1.RowHeadersVisible = true;


                // Configure the line number column.
                if (dataGridView1.Columns.Count > 0)
                {
                    DataGridViewColumn col = dataGridView1.Columns[0];

                    col.AutoSizeMode =
                        DataGridViewAutoSizeColumnMode.None;

                    col.Width = 45;

                    col.DefaultCellStyle.Font = lineNumberFont;

                    col.DefaultCellStyle.ForeColor = Color.Gray;

                    col.DefaultCellStyle.Alignment =
                        DataGridViewContentAlignment.MiddleRight;
                }

                // Allow remaining columns to fill available space.
                for (int c = 1; c < dataGridView1.Columns.Count; c++)
                {
                    dataGridView1.Columns[c].AutoSizeMode =
                        DataGridViewAutoSizeColumnMode.Fill;
                }

                // Automatically size only displayed rows.
                dataGridView1.AutoSizeRowsMode =
                    DataGridViewAutoSizeRowsMode.DisplayedCells;

                foreach (DataGridViewColumn col in dataGridView1.Columns)
                {
                    col.SortMode =
                        DataGridViewColumnSortMode.NotSortable;
                }
            }
            finally
            {
                dataGridView1.ResumeLayout();
            }
        }

        public void LoadExcelWithFormatting(
            string path, DataGridView grid)
        {
            using (var wb = new XLWorkbook(path))
            {
                var ws = wb.Worksheet(1);

                grid.SuspendLayout();

                try
                {
                    grid.Rows.Clear();
                    grid.Columns.Clear();

                    var firstRow = ws.FirstRowUsed();
                    var lastColumn = ws.LastColumnUsed();

                    if (firstRow == null || lastColumn == null)
                    {
                        return;
                    }

                    int colCount = lastColumn.ColumnNumber();

                    // Create line number column.
                    grid.Columns.Add("LineNumber", "#");

                    // Create Excel columns.
                    for (int c = 1; c <= colCount; c++)
                    {
                        grid.Columns.Add(
                            "col" + c,
                            firstRow.Cell(c).GetString());
                    }

                    // Read Excel rows.
                    foreach (var row in ws.RowsUsed().Skip(1))
                    {
                        int rowIndex = grid.Rows.Add();

                        // Actual Excel worksheet row number.
                        grid.Rows[rowIndex].Cells[0].Value =
                            row.RowNumber().ToString();

                        for (int c = 1; c <= colCount; c++)
                        {
                            var cell = row.Cell(c);
                            var gridCell =
                                grid.Rows[rowIndex].Cells[c];

                            // Cell value.
                            gridCell.Value = cell.GetString();

                            // Background colour.
                            var fill =
                                cell.Style.Fill.BackgroundColor;

                            if (fill != null &&
                                fill.ColorType == XLColorType.Color)
                            {
                                gridCell.Style.BackColor =
                                    Color.FromArgb(
                                        fill.Color.R,
                                        fill.Color.G,
                                        fill.Color.B);
                            }

                            // Excel font formatting.
                            var font = cell.Style.Font;

                            FontStyle style = FontStyle.Regular;

                            if (font.Bold)
                            {
                                style |= FontStyle.Bold;
                            }

                            if (font.Italic)
                            {
                                style |= FontStyle.Italic;
                            }

                            string key =
                                $"{font.FontSize}_{(int)style}";

                            if (!fontCache.TryGetValue(
                                key, out Font cachedFont))
                            {
                                cachedFont = new Font(
                                    grid.Font.FontFamily,
                                    (float)font.FontSize,
                                    style);

                                fontCache.Add(key, cachedFont);
                            }

                            gridCell.Style.Font = cachedFont;

                            // Excel font colour.
                            var fontColor = font.FontColor;

                            if (fontColor.ColorType == XLColorType.Color)
                            {
                                gridCell.Style.ForeColor =
                                    Color.FromArgb(
                                        fontColor.Color.R,
                                        fontColor.Color.G,
                                        fontColor.Color.B);
                            }
                        }
                    }
                }
                finally
                {
                    grid.ResumeLayout();
                }
            }
        }

    }
}