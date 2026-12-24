
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfApp5.Models;
using WpfApp5.Data;
using Microsoft.EntityFrameworkCore;

namespace WpfApp5.Views
{
    public partial class RoomsView : UserControl
    {
        private List<Room> allRooms = new();

        // Событие выбора номера
        public event Action<Room>? RoomSelected;

        public RoomsView()
        {
            InitializeComponent();

            LoadRooms();
        }

        // Загружаем номера из PostgreSQL
        private void LoadRooms()
        {
            try
            {
                using (var db = new HotelDbContext())
                {
                    allRooms = db.Rooms
                        .AsNoTracking()
                        .Where(r => r.IsActive)
                        .OrderBy(r => r.RoomNumber)
                        .ToList();
                }

                RoomsItems.ItemsSource = allRooms;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить номера:\n" + ex.Message);
            }
        }

        // Поиск по номеру и типу
        private void SearchBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            string search = SearchBox.Text.Trim().ToLower();

            RoomsItems.ItemsSource = allRooms
                .Where(r =>
                    r.RoomNumber.ToString().Contains(search) ||
                    r.RoomType.ToLower().Contains(search))
                .ToList();
        }

        // Нажатие на карточку
        private void RoomCard_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.DataContext is Room selectedRoom)
            {
                RoomSelected?.Invoke(selectedRoom);
            }
        }
    }
}
