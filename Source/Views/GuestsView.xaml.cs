
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp5.Data;
using WpfApp5.Models;
using Microsoft.EntityFrameworkCore;

namespace WpfApp5.Views
{
    public partial class GuestsView : UserControl
    {
        private List<Guest> allGuests = new();

        private Guest? selectedGuest;

        private bool isInitializing = true;

        public GuestsView()
        {
            InitializeComponent();

            isInitializing = false;

            LoadGuests();
        }

        // Загрузка гостей
        private void LoadGuests()
        {
            try
            {
                using (var db = new HotelDbContext())
                {
                    allGuests = db.Guests
    .AsNoTracking()
    .Include(g => g.Bookings)
    .OrderBy(g => g.FullName)
    .ToList();

                    int living = db.Guests.Count(g =>
                        g.Bookings.Any(b =>
                            b.Status == "CheckedIn" &&
                            b.CheckIn <= DateTime.Today &&
                            b.CheckOut > DateTime.Today));

                    int completed = db.Guests.Count(g =>
                        g.Bookings.Any(b =>
                            b.Status == "Completed"));

                    TotalGuestsText.Text = allGuests.Count.ToString();
                    LivingGuestsText.Text = living.ToString();
                    CompletedGuestsText.Text = completed.ToString();
                }

                ApplyFilters();
                ClearDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки гостей:\n" + ex.Message);
            }
        }

        // Поиск и фильтрация
        private void ApplyFilters()
        {
            if (isInitializing)
                return;

            string search = SearchBox.Text.Trim().ToLower();

            int filter = StatusFilter.SelectedIndex;

            var filtered = allGuests.Where(g =>
                (g.FullName ?? "").ToLower().Contains(search) ||
                (g.Phone ?? "").ToLower().Contains(search));

            if (filter == 1)
            {
                filtered = filtered.Where(g =>
                    g.Bookings.Any(b =>
                        b.Status == "CheckedIn" &&
                        b.CheckIn <= DateTime.Today &&
                        b.CheckOut > DateTime.Today));
            }
            else if (filter == 2)
            {
                filtered = filtered.Where(g =>
                    g.Bookings.Any(b => b.Status == "Completed"));
            }
            else if (filter == 3)
            {
                filtered = filtered.Where(g =>
                    g.Bookings.Any(b => b.Status == "Cancelled"));
            }

            GuestsGrid.ItemsSource = filtered.ToList();
        }

        // Очистка правой панели
        private void ClearDetails()
        {
            selectedGuest = null;

            FullNameBox.Text = "";
            PhoneBox.Text = "";
            EmailBox.Text = "";
            PassportBox.Text = "";

            GuestStatusText.Text = "Не выбран";

            HistoryGrid.ItemsSource = null;

            FullNameBox.IsEnabled = false;
            PhoneBox.IsEnabled = false;
            EmailBox.IsEnabled = false;
            PassportBox.IsEnabled = false;

            SaveButton.IsEnabled = false;
            EditButton.IsEnabled = false;
        }

        // Выбор гостя
        private void GuestsGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (GuestsGrid.SelectedItem is not Guest guest)
                return;

            selectedGuest = guest;

            FullNameBox.Text = guest.FullName;
            PhoneBox.Text = guest.Phone;
            EmailBox.Text = guest.Email ?? "";
            PassportBox.Text = guest.PassportNumber ?? "";

            using (var db = new HotelDbContext())
            {
                var history = db.Bookings
                    .AsNoTracking()
                    .Include(b => b.Room)
                    .Where(b => b.GuestId == guest.Id)
                    .OrderByDescending(b => b.CheckIn)
                    .ToList();

                HistoryGrid.ItemsSource = history;

                bool living = history.Any(b =>
                    b.Status == "CheckedIn" &&
                    b.CheckIn <= DateTime.Today &&
                    b.CheckOut > DateTime.Today);

                bool future = history.Any(b =>
                    b.Status == "Confirmed" &&
                    b.CheckIn > DateTime.Today);

                if (living)
                    GuestStatusText.Text = "Проживает";
                else if (future)
                    GuestStatusText.Text = "Ожидает заселения";
                else if (history.Any(b => b.Status == "Completed"))
                    GuestStatusText.Text = "Выселился";
                else if (history.Any(b => b.Status == "Cancelled"))
                    GuestStatusText.Text = "Есть отменённые брони";
                else
                    GuestStatusText.Text = "Нет активных бронирований";
            }

            EditButton.IsEnabled = true;
        }

        // Поиск
        private void SearchBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Фильтр
        private void StatusFilter_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Редактирование
        private void EditButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedGuest == null)
                return;

            FullNameBox.IsEnabled = true;
            PhoneBox.IsEnabled = true;
            EmailBox.IsEnabled = true;
            PassportBox.IsEnabled = true;

            SaveButton.IsEnabled = true;
        }

        // Сохранение изменений
        private void SaveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedGuest == null)
                return;

            string name = FullNameBox.Text.Trim();
            string phone = PhoneBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(phone))
            {
                MessageBox.Show(
                    "ФИО и телефон обязательны.");

                return;
            }

            try
            {
                using (var db = new HotelDbContext())
                {
                    var guest = db.Guests.FirstOrDefault(
                        g => g.Id == selectedGuest.Id);

                    if (guest == null)
                    {
                        MessageBox.Show("Гость не найден.");
                        LoadGuests();
                        return;
                    }

                    guest.FullName = name;
                    guest.Phone = phone;
                    guest.Email = string.IsNullOrWhiteSpace(EmailBox.Text)
                        ? null
                        : EmailBox.Text.Trim();

                    guest.PassportNumber =
                        string.IsNullOrWhiteSpace(PassportBox.Text)
                        ? null
                        : PassportBox.Text.Trim();

                    // Обновляем старые поля бронирований
                    var bookings = db.Bookings
                        .Where(b => b.GuestId == guest.Id)
                        .ToList();

                    foreach (var booking in bookings)
                    {
                        booking.GuestName = guest.FullName;
                        booking.GuestPhone = guest.Phone;
                    }

                    db.SaveChanges();
                }

                MessageBox.Show("Данные гостя обновлены!");

                LoadGuests();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка сохранения:\n" + ex.Message);
            }
        }

        private void CheckInButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (HistoryGrid.SelectedItem is not Booking selected)
            {
                MessageBox.Show("Выберите бронирование в истории гостя.");
                return;
            }

            if (selected.Status != "Confirmed")
            {
                MessageBox.Show("Заселить можно только подтверждённое бронирование.");
                return;
            }

            if (DateTime.Today < selected.CheckIn.Date ||
                DateTime.Today >= selected.CheckOut.Date)
            {
                MessageBox.Show(
                    "Заселение возможно только в период проживания.");
                return;
            }

            try
            {
                using (var db = new HotelDbContext())
                {
                    var booking = db.Bookings
                        .FirstOrDefault(b => b.Id == selected.Id);

                    if (booking == null || booking.Status != "Confirmed")
                    {
                        MessageBox.Show("Бронирование больше недоступно.");
                        return;
                    }

                    booking.Status = "CheckedIn";

                    db.SaveChanges();
                }

                MessageBox.Show("Гость успешно заселён!");

                int guestId = selectedGuest!.Id;

                LoadGuests();

                GuestsGrid.SelectedItem =
                    allGuests.FirstOrDefault(g => g.Id == guestId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка заселения:\n" + ex.Message);
            }
        }

        private void CheckOutButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (HistoryGrid.SelectedItem is not Booking selected)
            {
                MessageBox.Show("Выберите бронирование.");
                return;
            }

            if (selected.Status != "CheckedIn")
            {
                MessageBox.Show("Гость не заселён.");
                return;
            }

            if (DateTime.Today < selected.CheckOut.Date)
            {
                MessageBox.Show(
                    "Дата выселения ещё не наступила.");
                return;
            }

            try
            {
                using (var db = new HotelDbContext())
                {
                    var booking = db.Bookings
                        .FirstOrDefault(b => b.Id == selected.Id);

                    if (booking == null || booking.Status != "CheckedIn")
                    {
                        MessageBox.Show("Бронирование больше недоступно.");
                        return;
                    }

                    booking.Status = "Completed";

                    db.SaveChanges();
                }

                MessageBox.Show("Гость успешно выселен!");

                int guestId = selectedGuest!.Id;

                LoadGuests();

                GuestsGrid.SelectedItem =
                    allGuests.FirstOrDefault(g => g.Id == guestId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выселения:\n" + ex.Message);
            }
        }

        private void DeleteGuestButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedGuest == null)
            {
                MessageBox.Show("Сначала выберите гостя.");
                return;
            }

            var result = MessageBox.Show(
                $"Удалить гостя {selectedGuest.FullName}?\n\n" +
                "История его бронирований останется в базе.",
                "Удаление гостя",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new HotelDbContext())
                {
                    var guest = db.Guests
                        .FirstOrDefault(g => g.Id == selectedGuest.Id);

                    if (guest == null)
                    {
                        MessageBox.Show("Гость не найден.");
                        LoadGuests();
                        return;
                    }

                    db.Guests.Remove(guest);

                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Гость удалён. История бронирований сохранена.");

                LoadGuests();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления гостя:\n" + ex.Message);
            }
        }

    }

}
