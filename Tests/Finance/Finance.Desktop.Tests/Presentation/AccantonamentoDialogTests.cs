using System.Reflection;

using Finance.Desktop.Configuration;
using Finance.Desktop.Models;
using Finance.Desktop.Services;
using Finance.Desktop.Tests.Infrastructure;

using FluentAssertions;

namespace Finance.Desktop.Tests.Presentation
{
    public sealed class AccantonamentoDialogTests
    {
        [Fact]
        public Task Quotas_WhenEditing_KeepsOtherPeriodsAndSupportsZero() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var http = new HttpClient();
            var client = new FinanceApiClient(http, new ApiConfiguration { BaseUrl = "https://localhost/" });
            var date = new DateOnly(2026, 12, 31);
            var config = new AccantonamentoConfiguration(date, 400m, 900m, null, [new(date, 300m)]);
            using var dialog = new AccantonamentoDialog(client, new Conto(Guid.NewGuid(), "Fondo", "Fondo risparmi", 400m), config);
            DateTimePicker input = Field<DateTimePicker>(dialog, "quotaDateInput");
            input.Value = new DateTime(2027, 2, 1);
            Field<NumericUpDown>(dialog, "quotaInput").Value = 0;

            // Act
            typeof(AccantonamentoDialog).GetMethod("SetQuotaClick", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(dialog, [null, EventArgs.Empty]);

            // Assert
            List<QuotaAccantonamento> quotas = Field<List<QuotaAccantonamento>>(dialog, "_quotas");
            quotas.Should().Equal(new QuotaAccantonamento(date, 300m), new QuotaAccantonamento(new DateOnly(2027, 2, 1), 0m));
            Field<NumericUpDown>(dialog, "dayInput").Enabled.Should().BeFalse();
            Field<CheckBox>(dialog, "endOfMonth").Checked = false;
            Field<NumericUpDown>(dialog, "dayInput").Enabled.Should().BeTrue();
            dialog.CancelButton.Should().Be(Field<Button>(dialog, "cancelButton"));
            SavePreview(dialog, "accantonamento-configurazione.png");
            return Task.CompletedTask;
        });

        [Fact]
        public Task Card_WhenFund_ShowsRealExpectedAndDifference() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var http = new HttpClient();
            using var main = new MainForm(new FinanceApiClient(http, new ApiConfiguration { BaseUrl = "https://localhost/" }));
            var date = new DateOnly(2026, 12, 9);
            var conto = new Conto(Guid.NewGuid(), "Fondo", "Fondo risparmi", 400m, PreviousPeriodBalance: 300m,
                IsAccantonamento: true, SnapshotDate: date.AddMonths(-1), Accantonamento: new(date, 400m, 900m, -500m));

            // Act
            using var card = (Control)typeof(MainForm).GetMethod("CreateContoCard", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(main, [conto, false])!;

            // Assert
            string[] labels = Texts(card).ToArray();
            labels.Should().Contain(item => item.Contains("Reale:"));
            labels.Should().Contain(item => item.Contains("Previsto maturato:"));
            labels.Should().Contain(item => item.Contains("Scostamento:"));
            conto.UsesCycleTimeline.Should().BeFalse();
            using var host = new Form { ClientSize = new Size(650, 310) };
            host.Controls.Add(card);
            SavePreview(host, "accantonamento-card.png");
            return Task.CompletedTask;
        });

        private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target)!;

        private static IEnumerable<string> Texts(Control root)
        {
            yield return root.Text;
            foreach (Control child in root.Controls)
            {
                foreach (string text in Texts(child))
                {
                    yield return text;
                }
            }
        }

        private static void SavePreview(Form form, string name)
        {
            string? directory = Environment.GetEnvironmentVariable("FINANCE_PREVIEW_DIRECTORY");
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }
            Directory.CreateDirectory(directory);
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-30000, -30000);
            form.Opacity = 0;
            form.Show();
            form.PerformLayout();
            using var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
            bitmap.Save(Path.Combine(directory, name));
            form.Close();
        }
    }
}
