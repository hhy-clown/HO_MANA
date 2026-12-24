
using System.Windows;
using WpfApp5.Views;
using WpfApp5.Models;

namespace WpfApp5
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // При запуске показываем главную страницу
            ShowDashboard();
        }

        // Главная панель
        private void ShowDashboard()
        {
            MainContent.Content = new DashboardView();
        }

        // Каталог номеров
        private void ShowRooms()
        {
            var roomsView = new RoomsView();

            roomsView.RoomSelected += room =>
            {
                ShowRoomDetails(room);
            };

            MainContent.Content = roomsView;
        }

        // Информация о выбранном номере
        private void ShowRoomDetails(Room room)
        {
            var detailsView = new RoomDetailsView(room);

            detailsView.BackRequested += (sender, args) =>
            {
                ShowRooms();
            };

            MainContent.Content = detailsView;
        }

        private void DashboardButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowDashboard();
        }
        private void ServicesButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            MainContent.Content = new ServicesView();
        }
        private void RoomsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowRooms();
        }

        // Раздел гостей
        private void ShowGuests()
        {
            MainContent.Content = new GuestsView();
        }

        private void GuestsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowGuests();
        }

        private void ShowBookings()
        {
            MainContent.Content = new BookingsView();
        }

        private void BookingsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowBookings();
        }

        // Раздел отчётов
        private void ShowReports()
        {
            MainContent.Content = new ReportsView();
        }

        private void ReportsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowReports();
        }

    }
}
