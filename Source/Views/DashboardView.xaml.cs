
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp5.Data;
using Microsoft.EntityFrameworkCore;

namespace WpfApp5.Views
{
    public partial class DashboardView : UserControl
    {
        public DashboardView()
        {
            InitializeComponent();

            // По умолчанию выбираем сегодняшний день
            AvailabilityDatePicker.SelectedDate = DateTime.Today;

            // Загружаем статистику
            LoadDashboardStats();

            // Сразу показываем свободные номера на сегодня
            LoadAvailableRooms(DateTime.Today);
        }

        // =====================================
        // СТАТИСТИКА ОТЕЛЯ
        // =====================================

        private void LoadDashboardStats()
        {
            try
            {
                using (var db = new HotelDbContext())
                {
                    DateTime today = DateTime.Today;

                    int totalRooms = db.Rooms
                        .Count(r => r.IsActive);

                    int occupiedRooms = db.Rooms.Count(r =>
                        r.IsActive &&
                        db.Bookings.Any(b =>
                            b.RoomId == r.Id &&
                            b.Status == "Confirmed" &&
                            b.CheckIn <= today &&
                            b.CheckOut > today
                        )
                    );

                    int freeRooms = totalRooms - occupiedRooms;

                    int bookingsCount = db.Bookings
                        .Count(b => b.Status == "Confirmed");

                    TotalRoomsText.Text = totalRooms.ToString();

                    OccupiedRoomsText.Text =
                        occupiedRooms.ToString();

                    FreeRoomsText.Text =
                        freeRooms.ToString();

                    BookingsCountText.Text =
                        bookingsCount.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки статистики:\n" + ex.Message,
                    "Hotel Manager",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // =====================================
        // ПОИСК СВОБОДНЫХ НОМЕРОВ
        // =====================================

        private void CheckAvailabilityButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (AvailabilityDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату.");

                return;
            }

            DateTime selectedDate =
                AvailabilityDatePicker.SelectedDate.Value.Date;

            LoadAvailableRooms(selectedDate);
        }

        private void LoadAvailableRooms(DateTime selectedDate)
        {
            try
            {
                using (var db = new HotelDbContext())
                {
                    // Получаем номера, которые не заняты
                    // в выбранную дату

                    var availableRooms = db.Rooms
                        .AsNoTracking()
                        .Where(r =>
                            r.IsActive &&

                            !db.Bookings.Any(b =>
                                b.RoomId == r.Id &&

                                b.Status == "Confirmed" &&

                                b.CheckIn <= selectedDate &&

                                b.CheckOut > selectedDate
                            )
                        )
                        .OrderBy(r => r.RoomNumber)
                        .Select(r => new
                        {
                            r.Id,
                            r.RoomNumber,
                            r.RoomType,
                            r.Description,
                            r.Capacity,
                            r.PricePerNight
                        })
                        .ToList();

                    // Передаём номера в интерфейс

                    AvailableRoomsList.ItemsSource =
                        availableRooms;

                    // Показываем количество найденных номеров

                    AvailableRoomsCountText.Text =
                        $"Свободных номеров: {availableRooms.Count}";

                    // Если свободных номеров нет,
                    // показываем соответствующее сообщение

                    NoAvailableRoomsText.Visibility =
                        availableRooms.Count == 0
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка проверки свободных номеров:\n" +
                    ex.Message,
                    "Hotel Manager",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
