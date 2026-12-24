using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Globalization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp5.Data;
using WpfApp5.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace WpfApp5.Views
{
    public partial class BookingsView : UserControl
    {
        private bool isInitializing = true;

        private List<Booking> allBookings = new();

        private Booking? selectedBooking;


        // Загрузка доступных услуг
        private void LoadAvailableServices()
        {
            using (var db = new HotelDbContext())
            {
                ServiceComboBox.ItemsSource = db.Services
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Name)
                    .ToList();
            }
        }

        // Загрузка услуг выбранного бронирования
        private void LoadBookingServices()
        {
            if (selectedBooking == null)
            {
                BookingServicesGrid.ItemsSource = null;
                return;
            }

            using (var db = new HotelDbContext())
            {
                var services = db.BookingServices
                    .AsNoTracking()
                    .Include(bs => bs.Service)
                    .Where(bs => bs.BookingId == selectedBooking.Id)
                    .ToList();

                BookingServicesGrid.ItemsSource = services;
            }
        }

        // Пересчёт итоговой стоимости
        private void RecalculateBookingPrice(
            HotelDbContext db,
            Booking booking)
        {
            db.Entry(booking)
                .Reference(b => b.Room)
                .Load();

            db.Entry(booking)
                .Collection(b => b.BookingServices)
                .Load();

            int nights = (booking.CheckOut - booking.CheckIn).Days;

            decimal roomPrice =
                nights * booking.Room.PricePerNight;

            decimal servicesPrice = booking.BookingServices
                .Sum(bs => bs.Quantity * bs.UnitPrice);

            booking.TotalPrice = roomPrice + servicesPrice;
        }

        // Добавление услуги
        private void AddServiceButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedBooking == null)
            {
                MessageBox.Show("Сначала выберите бронирование.");
                return;
            }

            if (selectedBooking.Status == "Cancelled" ||
                selectedBooking.Status == "Completed")
            {
                MessageBox.Show(
                    "Нельзя добавлять услуги к отменённому или завершённому бронированию.");
                return;
            }

            if (ServiceComboBox.SelectedItem is not Service selectedService)
            {
                MessageBox.Show("Выберите услугу.");
                return;
            }

            if (!int.TryParse(ServiceQuantityBox.Text, out int quantity) ||
                quantity <= 0)
            {
                MessageBox.Show("Количество должно быть положительным числом.");
                return;
            }

            try
            {
                using (var db = new HotelDbContext())
                {
                    var booking = db.Bookings
                        .Include(b => b.Room)
                        .Include(b => b.BookingServices)
                        .FirstOrDefault(b => b.Id == selectedBooking.Id);

                    if (booking == null)
                    {
                        MessageBox.Show("Бронирование не найдено.");
                        LoadBookings();
                        return;
                    }

                    var service = db.Services.FirstOrDefault(s =>
                        s.Id == selectedService.Id && s.IsActive);

                    if (service == null)
                    {
                        MessageBox.Show("Услуга больше недоступна.");
                        LoadAvailableServices();
                        return;
                    }

                    var existing = booking.BookingServices
                        .FirstOrDefault(bs => bs.ServiceId == service.Id);

                    if (existing != null)
                    {
                        // Услуга уже назначена — увеличиваем количество
                        existing.Quantity += quantity;
                    }
                    else
                    {
                        booking.BookingServices.Add(new BookingService
                        {
                            BookingId = booking.Id,
                            ServiceId = service.Id,
                            Quantity = quantity,
                            UnitPrice = service.Price
                        });
                    }

                    RecalculateBookingPrice(db, booking);

                    db.SaveChanges();
                }

                int bookingId = selectedBooking.Id;

                MessageBox.Show("Услуга успешно добавлена!");

                ServiceQuantityBox.Text = "1";

                LoadBookings();
                SelectBookingAfterReload(bookingId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка добавления услуги:\n" + ex.Message);
            }
        }

        // Повторный выбор бронирования после обновления
        private void SelectBookingAfterReload(int bookingId)
        {
            var booking = allBookings.FirstOrDefault(b => b.Id == bookingId);

            if (booking != null)
            {
                BookingsGrid.SelectedItem = booking;
                BookingsGrid.ScrollIntoView(booking);
            }
        }

        // Удаление назначенной услуги
        private void RemoveServiceButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedBooking == null)
            {
                MessageBox.Show("Сначала выберите бронирование.");
                return;
            }

            if (BookingServicesGrid.SelectedItem is not BookingService selected)
            {
                MessageBox.Show("Выберите услугу для удаления.");
                return;
            }

            var result = MessageBox.Show(
                $"Удалить услугу «{selected.Service.Name}»?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                int bookingId = selectedBooking.Id;

                using (var db = new HotelDbContext())
                {
                    var booking = db.Bookings
                        .Include(b => b.Room)
                        .Include(b => b.BookingServices)
                        .FirstOrDefault(b => b.Id == bookingId);

                    if (booking == null)
                        return;

                    var service = booking.BookingServices
                        .FirstOrDefault(bs => bs.ServiceId == selected.ServiceId);

                    if (service == null)
                        return;

                    booking.BookingServices.Remove(service);

                    db.BookingServices.Remove(service);

                    RecalculateBookingPrice(db, booking);

                    db.SaveChanges();
                }

                MessageBox.Show("Услуга удалена.");

                LoadBookings();
                SelectBookingAfterReload(bookingId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления услуги:\n" + ex.Message);
            }
        }


        public BookingsView()
        {
            InitializeComponent();

            isInitializing = false;

            LoadAvailableServices();
            LoadBookings();
        }

        // Загрузка всех бронирований
        private void LoadBookings()
        {
            try
            {
                using (var db = new HotelDbContext())
                {
                    allBookings = db.Bookings
                        .AsNoTracking()
                        .Include(b => b.Room)
                        .OrderByDescending(b => b.Id)
                        .ToList();
                }

                ApplyFilters();
                ClearDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки бронирований:\n" + ex.Message);
            }
        }

        // Поиск и фильтрация
        private void ApplyFilters()
        {
            // Не выполняем фильтрацию во время загрузки XAML
            if (isInitializing ||
                BookingsGrid == null ||
                SearchBox == null ||
                StatusFilter == null)
            {
                return;
            }

            string search = SearchBox.Text.Trim().ToLower();

            int filter = StatusFilter.SelectedIndex;

            var filtered = allBookings.Where(b =>
                (b.GuestName ?? "").ToLower().Contains(search) ||
                (b.GuestPhone ?? "").ToLower().Contains(search) ||
                b.Room.RoomNumber.ToString().Contains(search) ||
                b.Id.ToString().Contains(search));

            if (filter == 1)
            {
                filtered = filtered.Where(b => b.Status == "Confirmed");
            }
            else if (filter == 2)
            {
                filtered = filtered.Where(b => b.Status == "Cancelled");
            }

            BookingsGrid.ItemsSource = filtered.ToList();
        }


        private void DeleteBookingButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedBooking == null)
            {
                MessageBox.Show("Сначала выберите бронирование.");
                return;
            }

            var result = MessageBox.Show(
                $"Вы действительно хотите удалить бронирование №{selectedBooking.Id}?\n\n" +
                "Эту операцию нельзя отменить.",
                "Удаление бронирования",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new HotelDbContext())
                {
                    var booking = db.Bookings
                        .FirstOrDefault(b => b.Id == selectedBooking.Id);

                    if (booking == null)
                    {
                        MessageBox.Show("Бронирование не найдено.");
                        LoadBookings();
                        return;
                    }

                    db.Bookings.Remove(booking);

                    db.SaveChanges();
                }

                MessageBox.Show("Бронирование успешно удалено!");

                LoadBookings();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления бронирования:\n" + ex.Message);
            }
        }


        // Очистка правой панели
        private void ClearDetails()
        {
            selectedBooking = null;

            BookingIdText.Text = "Не выбрано";
            GuestNameText.Text = "";
            GuestPhoneText.Text = "";
            RoomNumberText.Text = "";
            TotalPriceText.Text = "";
            StatusText.Text = "";

            CheckInPicker.SelectedDate = null;
            CheckOutPicker.SelectedDate = null;

            CheckInPicker.IsEnabled = false;
            CheckOutPicker.IsEnabled = false;
            BookingServicesGrid.ItemsSource = null;
            ServiceComboBox.SelectedItem = null;
            ServiceQuantityBox.Text = "1";
        }

        // Выбор бронирования
        private void BookingsGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (BookingsGrid.SelectedItem is Booking booking)
            {
                selectedBooking = booking;

                BookingIdText.Text = booking.Id.ToString();
                GuestNameText.Text = booking.GuestName;
                GuestPhoneText.Text = booking.GuestPhone;

                RoomNumberText.Text =
                    $"{booking.Room.RoomNumber} — {booking.Room.RoomType}";

                CheckInPicker.SelectedDate = booking.CheckIn;
                CheckOutPicker.SelectedDate = booking.CheckOut;

                TotalPriceText.Text =
                    $"{booking.TotalPrice:N2} ₽";

                StatusText.Text = booking.Status switch
                {
                    "Confirmed" => "Подтверждено",
                    "CheckedIn" => "Проживает",
                    "Completed" => "Выселился",
                    "Cancelled" => "Отменено",
                    _ => booking.Status
                };

                bool canEdit = booking.Status == "Confirmed";

                CheckInPicker.IsEnabled = canEdit;
                CheckOutPicker.IsEnabled = canEdit;
                LoadBookingServices();
            }
        }


        // Формирование итогового отчёта
        private void GenerateReportButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedBooking == null)
            {
                MessageBox.Show("Сначала выберите бронирование.");
                return;
            }

            try
            {
                Booking booking;

                using (var db = new HotelDbContext())
                {
                    booking = db.Bookings
                        .AsNoTracking()
                        .Include(b => b.Room)
                        .Include(b => b.BookingServices)
                            .ThenInclude(bs => bs.Service)
                        .FirstOrDefault(b => b.Id == selectedBooking.Id);

                    if (booking == null)
                    {
                        MessageBox.Show("Бронирование не найдено.");
                        return;
                    }
                }

                var document = new FlowDocument
                {
                    PagePadding = new Thickness(50),
                    FontFamily = new FontFamily("Arial"),
                    FontSize = 13,
                    ColumnWidth = 1000
                };

                document.Blocks.Add(new Paragraph(
                    new Run("HOTEL MANAGER"))
                {
                    FontSize = 25,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center
                });

                document.Blocks.Add(new Paragraph(
                    new Run("ИТОГОВЫЙ ОТЧЁТ ПО БРОНИРОВАНИЮ"))
                {
                    FontSize = 17,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center
                });

                void AddLine(string label, string value)
                {
                    document.Blocks.Add(new Paragraph(
                        new Run($"{label}: {value}"))
                    {
                        Margin = new Thickness(0, 5, 0, 5)
                    });
                }

                document.Blocks.Add(new Paragraph(
                    new Run("ИНФОРМАЦИЯ О БРОНИРОВАНИИ"))
                {
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 20, 0, 10)
                });

                AddLine("Номер бронирования", booking.Id.ToString());
                AddLine("Гость", booking.GuestName);
                AddLine("Телефон", booking.GuestPhone);

                AddLine(
                    "Номер комнаты",
                    $"{booking.Room.RoomNumber} — {booking.Room.RoomType}");

                AddLine(
                    "Дата заезда",
                    booking.CheckIn.ToString("dd.MM.yyyy"));

                AddLine(
                    "Дата выезда",
                    booking.CheckOut.ToString("dd.MM.yyyy"));

                int nights = (booking.CheckOut - booking.CheckIn).Days;

                AddLine("Количество ночей", nights.ToString());

                AddLine(
                    "Статус",
                    booking.Status switch
                    {
                        "Confirmed" => "Подтверждено",
                        "CheckedIn" => "Проживает",
                        "Completed" => "Выселился",
                        "Cancelled" => "Отменено",
                        _ => booking.Status
                    });

                document.Blocks.Add(new Paragraph(
                    new Run("ДОПОЛНИТЕЛЬНЫЕ УСЛУГИ"))
                {
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 20, 0, 10)
                });

                decimal servicesTotal = 0;

                if (booking.BookingServices.Any())
                {
                    foreach (var item in booking.BookingServices)
                    {
                        decimal sum = item.Quantity * item.UnitPrice;
                        servicesTotal += sum;

                        AddLine(
                            item.Service.Name,
                            $"{item.Quantity} × {item.UnitPrice:N2} = {sum:N2} ₽");
                    }
                }
                else
                {
                    AddLine("Услуги", "Не заказывались");
                }

                decimal roomTotal = nights * booking.Room.PricePerNight;

                AddLine("Стоимость проживания", $"{roomTotal:N2} ₽");
                AddLine("Стоимость услуг", $"{servicesTotal:N2} ₽");

                document.Blocks.Add(new Paragraph(
                    new Run($"ИТОГО: {roomTotal + servicesTotal:N2} ₽"))
                {
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Right,
                    Margin = new Thickness(0, 25, 0, 10)
                });

                document.Blocks.Add(new Paragraph(
                    new Run($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}"))
                {
                    FontSize = 10,
                    TextAlignment = TextAlignment.Right
                });

                PrintDialog printDialog = new PrintDialog();

                if (printDialog.ShowDialog() == true)
                {
                    document.PageWidth = printDialog.PrintableAreaWidth;
                    document.PageHeight = printDialog.PrintableAreaHeight;

                    IDocumentPaginatorSource paginator = document;

                    printDialog.PrintDocument(
                        paginator.DocumentPaginator,
                        $"Бронирование №{booking.Id}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка формирования отчёта:\n" + ex.Message);
            }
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

        // Обновление
        private void RefreshButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadBookings();
        }

        // Перенос бронирования
        private void RescheduleButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedBooking == null)
            {
                MessageBox.Show("Сначала выберите бронирование.");
                return;
            }

            if (selectedBooking.Status != "Confirmed")
            {
                MessageBox.Show(
                    "Нельзя переносить отменённое бронирование.");
                return;
            }

            if (CheckInPicker.SelectedDate == null ||
                CheckOutPicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите новые даты.");
                return;
            }

            DateTime newCheckIn =
                CheckInPicker.SelectedDate.Value.Date;

            DateTime newCheckOut =
                CheckOutPicker.SelectedDate.Value.Date;

            if (newCheckIn < DateTime.Today)
            {
                MessageBox.Show("Дата заезда не может быть в прошлом.");
                return;
            }

            if (newCheckOut <= newCheckIn)
            {
                MessageBox.Show(
                    "Дата выезда должна быть позже даты заезда.");
                return;
            }

            try
            {
                using (var db = new HotelDbContext())
                {
                    var booking = db.Bookings
                        .Include(b => b.Room)
                        .FirstOrDefault(b => b.Id == selectedBooking.Id);

                    if (booking == null)
                    {
                        MessageBox.Show("Бронирование не найдено.");
                        LoadBookings();
                        return;
                    }

                    bool hasOverlap = db.Bookings.Any(b =>
                        b.RoomId == booking.RoomId &&
                        b.Id != booking.Id &&
                        b.Status == "Confirmed" &&
                        b.CheckIn < newCheckOut &&
                        b.CheckOut > newCheckIn);

                    if (hasOverlap)
                    {
                        MessageBox.Show(
                            "Номер занят на выбранные даты.");

                        return;
                    }

                    booking.CheckIn = newCheckIn;
                    booking.CheckOut = newCheckOut;

                    booking.CheckIn = newCheckIn;
                    booking.CheckOut = newCheckOut;

                    RecalculateBookingPrice(db, booking);

                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Даты бронирования успешно изменены!");

                LoadBookings();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pg &&
                      pg.SqlState == "23P01")
            {
                MessageBox.Show(
                    "Номер уже забронирован на выбранные даты.");

                LoadBookings();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка переноса бронирования:\n" + ex.Message);
            }
        }

        // Отмена бронирования
        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedBooking == null)
            {
                MessageBox.Show("Сначала выберите бронирование.");
                return;
            }

            if (selectedBooking.Status == "Cancelled")
            {
                MessageBox.Show("Это бронирование уже отменено.");
                return;
            }

            var result = MessageBox.Show(
                $"Отменить бронирование №{selectedBooking.Id}?",
                "Подтверждение отмены",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new HotelDbContext())
                {
                    var booking = db.Bookings
                        .FirstOrDefault(b => b.Id == selectedBooking.Id);

                    if (booking == null)
                    {
                        MessageBox.Show("Бронирование не найдено.");
                        LoadBookings();
                        return;
                    }

                    if (booking.Status == "Cancelled")
                    {
                        MessageBox.Show(
                            "Бронирование уже отменено.");

                        LoadBookings();
                        return;
                    }

                    booking.Status = "Cancelled";

                    db.SaveChanges();
                }

                MessageBox.Show("Бронирование отменено.");

                LoadBookings();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка отмены:\n" + ex.Message);
            }
        }
    }
}
