
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp5.Models;
using WpfApp5.Data;
using Microsoft.EntityFrameworkCore;

namespace WpfApp5.Views
{
    public partial class RoomDetailsView : UserControl
    {
        private readonly Room room;

        public event EventHandler? BackRequested;

        public RoomDetailsView(Room selectedRoom)
        {
            InitializeComponent();

            room = selectedRoom;

            RoomTitle.Text =
                $"Номер {room.RoomNumber} — {room.RoomType}";

            RoomDescription.Text = room.Description;

            RoomCapacity.Text =
                $"Вместимость: {room.Capacity} человек";

            RoomPrice.Text =
                $"Цена за ночь: {room.PricePerNight:N2} ₽";

            CheckInPicker.SelectedDate = DateTime.Today;
            CheckOutPicker.SelectedDate = DateTime.Today.AddDays(1);

            LoadBookings();
        }

        private void LoadBookings()
        {
            using (var db = new HotelDbContext())
            {
                BookingsGrid.ItemsSource = db.Bookings
                    .AsNoTracking()
                    .Where(b => b.RoomId == room.Id &&
                                b.Status != "Cancelled")
                    .OrderBy(b => b.CheckIn)
                    .ToList();
            }
        }

        private bool TryGetDates(
            out DateTime checkIn,
            out DateTime checkOut)
        {
            checkIn = DateTime.MinValue;
            checkOut = DateTime.MinValue;

            if (CheckInPicker.SelectedDate == null ||
                CheckOutPicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите обе даты.");
                return false;
            }

            checkIn = CheckInPicker.SelectedDate.Value.Date;
            checkOut = CheckOutPicker.SelectedDate.Value.Date;

            if (checkIn < DateTime.Today)
            {
                MessageBox.Show("Дата заезда не может быть в прошлом.");
                return false;
            }

            if (checkOut <= checkIn)
            {
                MessageBox.Show("Дата выезда должна быть позже заезда.");
                return false;
            }

            return true;
        }

        private bool IsAvailable(
            HotelDbContext db,
            DateTime checkIn,
            DateTime checkOut)
        {
            return !db.Bookings.Any(b =>
                b.RoomId == room.Id &&
                b.Status != "Cancelled" &&
                b.CheckIn < checkOut &&
                b.CheckOut > checkIn);
        }

        private void CheckAvailability_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!TryGetDates(out DateTime checkIn,
                                  out DateTime checkOut))
                return;

            using (var db = new HotelDbContext())
            {
                if (IsAvailable(db, checkIn, checkOut))
                {
                    int nights = (checkOut - checkIn).Days;

                    decimal total =
                        nights * room.PricePerNight;

                    AvailabilityText.Text =
                        $"✓ Номер свободен!\n" +
                        $"Ночей: {nights}\n" +
                        $"Стоимость: {total:N2} ₽";

                    AvailabilityText.Foreground =
                        System.Windows.Media.Brushes.LightGreen;
                }
                else
                {
                    AvailabilityText.Text =
                        "✕ Номер занят на выбранные даты.";

                    AvailabilityText.Foreground =
                        System.Windows.Media.Brushes.OrangeRed;
                }
            }
        }


        private void BookRoom_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!TryGetDates(out DateTime checkIn,
                                  out DateTime checkOut))
                return;

            string name = GuestNameBox.Text.Trim();
            string phone = GuestPhoneBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(phone))
            {
                MessageBox.Show("Заполните ФИО и телефон.");
                return;
            }

            try
            {
                using (var db = new HotelDbContext())
                {
                    // Повторная проверка занятости номера
                    if (!IsAvailable(db, checkIn, checkOut))
                    {
                        MessageBox.Show(
                            "Номер уже занят на выбранные даты.");

                        LoadBookings();
                        return;
                    }

                    // Нормализуем телефон для поиска
                    string normalizedPhone = NormalizePhone(phone);

                    if (normalizedPhone.Length == 0)
                    {
                        MessageBox.Show("Введите корректный номер телефона.");
                        return;
                    }

                    // Ищем существующего гостя
                    var guest = db.Guests
                        .AsEnumerable()
                        .FirstOrDefault(g =>
                            NormalizePhone(g.Phone) == normalizedPhone);

                    // Если гостя нет — создаём нового
                    if (guest == null)
                    {
                        guest = new Guest
                        {
                            FullName = name,
                            Phone = phone
                        };

                        db.Guests.Add(guest);
                    }

                    // Рассчитываем стоимость
                    int nights = (checkOut - checkIn).Days;

                    decimal total =
                        nights * room.PricePerNight;

                    // Создаём бронирование и связываем с гостем
                    var booking = new Booking
                    {
                        RoomId = room.Id,

                        Guest = guest,

                        GuestName = name,
                        GuestPhone = phone,

                        CheckIn = checkIn,
                        CheckOut = checkOut,

                        TotalPrice = total,
                        Status = "Confirmed"
                    };

                    db.Bookings.Add(booking);

                    // Сохраняем гостя и бронирование
                    // одним вызовом
                    db.SaveChanges();

                    MessageBox.Show(
                        $"Бронирование создано!\n\n" +
                        $"Гость: {guest.FullName}\n" +
                        $"Номер: {room.RoomNumber}\n" +
                        $"Ночей: {nights}\n" +
                        $"Стоимость: {total:N2} ₽");
                }

                GuestNameBox.Clear();
                GuestPhoneBox.Clear();

                AvailabilityText.Text = "";

                LoadBookings();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка бронирования:\n" + ex.Message);
            }
        }

        // Удаляем пробелы, скобки, дефисы и другие символы телефона
        private string NormalizePhone(string phone)
        {
            return new string(
                phone.Where(char.IsDigit).ToArray());
        }


        private void BackButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
