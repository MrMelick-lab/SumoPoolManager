using SumoPoolManager.Models;
using SumoPoolManager.Services;
using CsvHelper;
using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper.Configuration;
using System.ComponentModel;

namespace SumoPoolUI
{
    public partial class FrmManagePool : Form
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Pool Pool { get; set; } = new();

        private readonly IScoreCalculator ScoreCalculator;
        private readonly ToolStripMenuItem exportShortResultsMenuItem;
        private readonly ToolStripMenuItem exportLongResultsMenuItem;
        private List<Records> lastResults = [];

        public FrmManagePool(IScoreCalculator scoreCalculator)
        {
            InitializeComponent();
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? System.Drawing.SystemIcons.Application;
            ScoreCalculator = scoreCalculator;
            exportShortResultsMenuItem = new("Exporter les résultats (format court)...") { Enabled = false };
            exportShortResultsMenuItem.Click += ExportShortResultsAsText_Click;
            exportLongResultsMenuItem = new("Exporter les résultats (format long)...") { Enabled = false };
            exportLongResultsMenuItem.Click += ExportLongResultsAsText_Click;
            menuToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            menuToolStripMenuItem.DropDownItems.Add(exportShortResultsMenuItem);
            menuToolStripMenuItem.DropDownItems.Add(exportLongResultsMenuItem);
            listScore.View = View.Details; // Display items in a grid
            listScore.Columns.Add("Name", 120);
            listScore.Columns.Add("Score", 50);
            listScore.Columns.Add("Rikishi", 550);
            listScore.Columns.Add("Remplacements", 350);
        }

        private async void BtnCalculerScore_Click(object sender, EventArgs e)
        {
            var validationResult = Validation();
            if (!validationResult.IsValid())
            {
                MessageBox.Show(string.Join(Environment.NewLine, validationResult.Messages), "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Cursor = Cursors.WaitCursor;
            lblCalculEnCours.Visible = true;
            lastResults.Clear();
            exportShortResultsMenuItem.Enabled = false;
            exportLongResultsMenuItem.Enabled = false;
            Pool.TimestampId = txtPool.Text;
            var injuredRikishiChronological = txtBlesses.Lines
                .Select(name => name.Trim())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList();
            var resultatsNotOrdrered = await ScoreCalculator.CalculateScoreForPoolUntilSelectedDay(
                Pool.Participants,
                Pool.TimestampId,
                Convert.ToInt16(cboJour.SelectedItem),
                injuredRikishiChronological);
            var orderedResults = resultatsNotOrdrered.OrderByDescending(x => x.Score).ThenBy(x => x.Name).ToList();
            listScore.Items.Clear();
            var records = new List<Records>();
            foreach (var particiant in orderedResults)
            {
                var substitutions = string.Join("; ", particiant.SubstitutionDetails);
                AddItem(particiant.Name, particiant.Score, particiant.Rikishis, substitutions);
                var listofRikishiNames = particiant.Rikishis.Select(r => r.NameAndScore);
                listofRikishiNames = listofRikishiNames.Order();
                var rikishisNameAndScores = string.Join(", ", listofRikishiNames);
                records.Add(new() { Name = particiant.Name, Score = particiant.Score, RikihisNameAndScores = rikishisNameAndScores, Substitutions = substitutions });
            }
            listScore.Refresh();
            CsvConfiguration config = new(CultureInfo.InvariantCulture);
            await using (StreamWriter writer = new(".\\resultatPool.csv"))
            await using (CsvWriter csv = new(writer, config))
            {
                csv.WriteRecords(records);
            }
            lastResults = records;
            exportShortResultsMenuItem.Enabled = lastResults.Count > 0;
            exportLongResultsMenuItem.Enabled = lastResults.Count > 0;
            Cursor = Cursors.Default;
            lblCalculEnCours.Visible = false;

        }

        private void ExportShortResultsAsText_Click(object? sender, EventArgs e) => ExportResultsAsText(shortFormat: true);

        private void ExportLongResultsAsText_Click(object? sender, EventArgs e) => ExportResultsAsText(shortFormat: false);

        private void ExportResultsAsText(bool shortFormat)
        {
            if (lastResults.Count == 0)
                return;

            using var saveDialog = new SaveFileDialog
            {
                Title = shortFormat ? "Exporter les résultats (format court)" : "Exporter les résultats (format long)",
                Filter = "Fichier texte (*.txt)|*.txt",
                DefaultExt = "txt",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = $"resultatPool_{Pool.TimestampId}_jour{cboJour.SelectedItem}{(shortFormat ? "_court" : string.Empty)}.txt"
            };

            if (saveDialog.ShowDialog(this) != DialogResult.OK)
                return;

            var headers = shortFormat
                ? new[] { "Participant", "Score" }
                : ["Participant", "Score", "Rikishi", "Remplacements"];
            List<string[]> rows = lastResults.ConvertAll(result => shortFormat
                ? new[] { result.Name, result.Score.ToString(CultureInfo.InvariantCulture) }
                :
                [
                    result.Name,
                    result.Score.ToString(CultureInfo.InvariantCulture),
                    result.RikihisNameAndScores,
                    result.Substitutions
                ]);
            var widths = Enumerable.Range(0, headers.Length)
                .Select(column => Math.Max(headers[column].Length, rows.Max(row => row[column].Length)))
                .ToArray();
            var separator = "+" + string.Join("+", widths.Select(width => new string('-', width + 2))) + "+";
            var builder = new System.Text.StringBuilder();
            builder.AppendLine($"Pool {Pool.TimestampId} - Jour {cboJour.SelectedItem}");
            builder.AppendLine();
            builder.AppendLine(separator);
            builder.AppendLine("| " + string.Join(" | ", headers.Select((header, column) => header.PadRight(widths[column]))) + " |");
            builder.AppendLine(separator);
            foreach (var row in rows)
                builder.AppendLine("| " + string.Join(" | ", row.Select((value, column) => value.PadRight(widths[column]))) + " |");
            builder.AppendLine(separator);

            File.WriteAllText(saveDialog.FileName, builder.ToString(), System.Text.Encoding.UTF8);
            MessageBox.Show(this, "Le résultat a été exporté.", "Export terminé", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void AddItem(string name, int score, List<Rikishi> rikishis, string substitutions = "")
        {
            var item = new ListViewItem(name);
            item.SubItems.Add(score.ToString());
            var listofRikishiNames = rikishis.Select(r => r.NameAndScore);
            listofRikishiNames = listofRikishiNames.Order();
            item.SubItems.Add(string.Join(", ", listofRikishiNames));
            item.SubItems.Add(substitutions);
            listScore.Items.Add(item);
        }

        private void OuvrirUnPoolCsvToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (fileDialogPool.ShowDialog() == DialogResult.OK)
            {
                using var poolStream = new StreamReader(fileDialogPool.FileName);
                using var csv = new CsvReader(poolStream, CultureInfo.InvariantCulture);
                var records = csv.GetRecords<CsvRecords>().ToList();
                Pool = new();
                txtBlesses.Clear();
                lastResults.Clear();
                exportShortResultsMenuItem.Enabled = false;
                exportLongResultsMenuItem.Enabled = false;
                listScore.Items.Clear();
                foreach (var record in records)
                {
                    var participant = new Participant
                    {
                        Name = record.PseudoTwitch,
                        Rikishis =
                        [
                            new() { Name = record.YokozunaOzeki},
                            new() { Name = record.Sekiwake},
                            new() { Name = record.KomusubiAndMaegashira1},
                            new() { Name = record.Maegashira2To4 },
                            new() { Name = record.Maegashira5To7},
                            new() { Name = record.Maegashira8To11 },
                            new() { Name= record.Maegashira12To17 }
                        ]
                    };
                    foreach (var replacementName in new[] { record.RikishiReplacement1, record.RikishiReplacement2 })
                    {
                        if (!string.IsNullOrWhiteSpace(replacementName))
                            participant.Rikishis.Add(new() { Name = replacementName, IsReplacement = true });
                    }

                    Pool.Participants.Add(participant);
                    AddItem(participant.Name, participant.Score, participant.Rikishis);
                    listScore.Refresh();
                }
            }
        }

        private ValidationResult Validation()
        {
            var result = new ValidationResult();
            if(!ValidPoolId().IsMatch(txtPool.Text))
                result.Messages.Add("Veuilez entrer un identifiant de pool valide soit annéjour genre 202309 pour le pool de sepemtre 2023");

            if (Pool.Participants.Count == 0)
                result.Messages.Add("Veuillez sélection un fichier csv qui contient au moins un participant");

            if(cboJour.SelectedItem is null)
                result.Messages.Add("Veuillez sélectionner un jour");

            return result;
        }

        [GeneratedRegex("^[0-9]{6}$")]
        private static partial Regex ValidPoolId();
    }
}
