
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using WpfApp5.Data;

namespace WpfApp5.Views
{
    public partial class ReportsView : UserControl
    {
        public ReportsView()
        {
            InitializeComponent();

            StartDatePicker.SelectedDate =
                new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            EndDatePicker.SelectedDate = DateTime.Today;

            // При открытии вкладки просто загружаем статистику
            GenerateReport(false);
        }

        // Создание документа отчёта

        private FlowDocument CreateReportDocument(
            DateTime start,
            DateTime end,
            decimal roomIncome,
            decimal servicesIncome,
            int confirmed,
            int cancelled,
            int checkedIn,
            int completed,
            double occupancy)
        {
            FlowDocument document = new FlowDocument
            {
                PagePadding = new Thickness(50),
                PageWidth = 793,
                PageHeight = 1122,
                ColumnWidth = 1000,
                FontFamily = new FontFamily("Arial"),
                FontSize = 12
            };

            document.Blocks.Add(new Paragraph(
                new Run("HOTEL MANAGER"))
            {
                FontSize = 26,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            });

            document.Blocks.Add(new Paragraph(
                new Run("ОТЧЁТ О РАБОТЕ ОТЕЛЯ"))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center
            });

            document.Blocks.Add(new Paragraph(
                new Run($"Период: {start:dd.MM.yyyy} — {end:dd.MM.yyyy}"))
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 10, 0, 25)
            });

            document.Blocks.Add(new Paragraph(
                new Run("ФИНАНСОВАЯ СТАТИСТИКА"))
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold
            });

            document.Blocks.Add(new Paragraph(
                new Run($"Доход от проживания: {roomIncome:N2} ₽")));

            document.Blocks.Add(new Paragraph(
                new Run($"Доход от дополнительных услуг: {servicesIncome:N2} ₽")));

            document.Blocks.Add(new Paragraph(
                new Run($"ОБЩАЯ ВЫРУЧКА: {roomIncome + servicesIncome:N2} ₽"))
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 10, 0, 25)
            });

            document.Blocks.Add(new Paragraph(
                new Run("СТАТИСТИКА БРОНИРОВАНИЙ"))
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold
            });

            document.Blocks.Add(new Paragraph(
                new Run($"Подтверждено: {confirmed}")));

            document.Blocks.Add(new Paragraph(
                new Run($"Отменено: {cancelled}")));

            document.Blocks.Add(new Paragraph(
                new Run($"Проживают: {checkedIn}")));

            document.Blocks.Add(new Paragraph(
                new Run($"Завершено: {completed}")));

            document.Blocks.Add(new Paragraph(
                new Run("ЗАГРУЗКА ОТЕЛЯ"))
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 20, 0, 5)
            });

            document.Blocks.Add(new Paragraph(
                new Run($"Текущая загрузка: {occupancy:N1}%")));

            document.Blocks.Add(new Paragraph(
                new Run($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}"))
            {
                Margin = new Thickness(0, 30, 0, 0),
                TextAlignment = TextAlignment.Right
            });

            return document;
        }


        // Нажатие кнопки формирования
        private void GenerateReport_Click(
            object sender,
            RoutedEventArgs e)
        {
            GenerateReport(true);
        }

        // Формирование статистики
        private void GenerateReport(bool showPreview)
        {
            if (StartDatePicker.SelectedDate == null ||
                EndDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите период отчёта.");
                return;
            }

            DateTime start = StartDatePicker.SelectedDate.Value.Date;
            DateTime end = EndDatePicker.SelectedDate.Value.Date;

            if (end < start)
            {
                MessageBox.Show(
                    "Конец периода не может быть раньше начала.");
                return;
            }

            decimal roomIncome = 0;
            decimal servicesIncome = 0;

            int confirmed = 0;
            int cancelled = 0;
            int checkedIn = 0;
            int completed = 0;

            double occupancy = 0;

            try
            {
                using (var db = new HotelDbContext())
                {
                    var bookings = db.Bookings
                        .Include(b => b.Room)
                        .Where(b =>
                            b.CheckIn <= end &&
                            b.CheckOut > start &&
                            b.Status != "Cancelled")
                        .ToList();

                    // Доход от проживания
                    roomIncome = bookings.Sum(b =>
                    {
                        DateTime from = b.CheckIn.Date > start
                            ? b.CheckIn.Date
                            : start;

                        DateTime to = b.CheckOut.Date < end.AddDays(1)
                            ? b.CheckOut.Date
                            : end.AddDays(1);

                        int nights = Math.Max(0, (to - from).Days);

                        return nights * b.Room.PricePerNight;
                    });

                    // Доход от дополнительных услуг
                    servicesIncome = db.BookingServices
                        .Where(bs =>
                            bs.Booking.CheckIn <= end &&
                            bs.Booking.CheckOut > start &&
                            bs.Booking.Status != "Cancelled")
                        .Sum(bs =>
                            (decimal?)(bs.Quantity * bs.UnitPrice)) ?? 0;

                    // Статистика бронирований
                    confirmed = bookings.Count(b =>
                        b.Status == "Confirmed");

                    cancelled = db.Bookings.Count(b =>
                        b.CheckIn <= end &&
                        b.CheckOut > start &&
                        b.Status == "Cancelled");

                    checkedIn = bookings.Count(b =>
                        b.Status == "CheckedIn");

                    completed = bookings.Count(b =>
                        b.Status == "Completed");

                    // Загрузка номеров на текущую дату
                    int totalRooms = db.Rooms.Count(r => r.IsActive);

                    int occupiedRooms = db.Bookings
                        .Where(b =>
                            b.Status == "CheckedIn" &&
                            b.CheckIn <= DateTime.Today &&
                            b.CheckOut > DateTime.Today)
                        .Select(b => b.RoomId)
                        .Distinct()
                        .Count();

                    occupancy = totalRooms == 0
                        ? 0
                        : occupiedRooms * 100.0 / totalRooms;
                }

                // Обновление показателей на странице
                RoomIncomeText.Text = $"{roomIncome:N2} ₽";

                ServicesIncomeText.Text =
                    $"{servicesIncome:N2} ₽";

                TotalIncomeText.Text =
                    $"{roomIncome + servicesIncome:N2} ₽";

                ConfirmedText.Text = confirmed.ToString();
                CancelledText.Text = cancelled.ToString();
                CheckedInText.Text = checkedIn.ToString();
                CompletedText.Text = completed.ToString();

                OccupancyText.Text =
                    $"Загрузка отеля: {occupancy:N1}%";

                OccupancyProgress.Value = occupancy;

                // Открываем предварительный просмотр,
                // только если пользователь нажал кнопку
                if (showPreview)
                {
                    FlowDocument report = CreateReportDocument(
                        start,
                        end,
                        roomIncome,
                        servicesIncome,
                        confirmed,
                        cancelled,
                        checkedIn,
                        completed,
                        occupancy);

                    ReportPreviewWindow preview =
                        new ReportPreviewWindow(report);

                    preview.Owner = Window.GetWindow(this);
                    preview.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка формирования отчёта:\n" + ex.Message);
            }
        }
    }
}
