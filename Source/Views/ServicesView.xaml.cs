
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
    public partial class ServicesView : UserControl
    {
        private List<Service> allServices = new();

        private Service? selectedService;

        public ServicesView()
        {
            InitializeComponent();

            LoadServices();
        }

        // Загрузка услуг
        private void LoadServices()
        {
            try
            {
                using (var db = new HotelDbContext())
                {
                    allServices = db.Services
                        .AsNoTracking()
                        .Where(s => s.IsActive)
                        .OrderBy(s => s.Name)
                        .ToList();
                }

                ApplyFilters();
                ClearDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки услуг:\n" + ex.Message);
            }
        }

        // Поиск и фильтрация
        private void ApplyFilters()
        {
            if (SearchBox == null)
                return;

            string search = SearchBox.Text.Trim().ToLower();

            var filtered = allServices.Where(s =>
                s.Name.ToLower().Contains(search) ||
                s.Description.ToLower().Contains(search));

            ServicesGrid.ItemsSource = filtered.ToList();
        }

        // Очистка информации справа
        private void ClearDetails()
        {
            selectedService = null;

            ServicesGrid.SelectedItem = null;

            ServiceIdText.Text = "Не выбрано";
            ServiceNameText.Text = "";
            ServiceDescriptionText.Text = "";
            ServicePriceText.Text = "";
        }

        // Выбор услуги
        private void ServicesGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (ServicesGrid.SelectedItem is Service service)
            {
                selectedService = service;

                ServiceIdText.Text = service.Id.ToString();
                ServiceNameText.Text = service.Name;
                ServiceDescriptionText.Text = service.Description;
                ServicePriceText.Text =
                    $"{service.Price:N2} ₽";
            }
        }

        // Поиск
        private void SearchBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            ApplyFilters();
            ClearDetails();
        }

        // Обновление
        private void RefreshButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadServices();
        }

        // Добавление услуги
        private void AddButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var window = new ServiceEditWindow
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() == true)
                LoadServices();
        }

        // Редактирование услуги
        private void EditButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedService == null)
            {
                MessageBox.Show("Сначала выберите услугу.");
                return;
            }

            var window = new ServiceEditWindow(selectedService)
            {
                Owner = Window.GetWindow(this)
            };

            if (window.ShowDialog() == true)
                LoadServices();
        }

        // Удаление услуги
        private void DeleteButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedService == null)
            {
                MessageBox.Show("Сначала выберите услугу.");
                return;
            }

            var result = MessageBox.Show(
                $"Удалить услугу «{selectedService.Name}» из каталога?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new HotelDbContext())
                {
                    var service = db.Services
                        .FirstOrDefault(s =>
                            s.Id == selectedService.Id);

                    if (service == null)
                    {
                        MessageBox.Show("Услуга не найдена.");
                        LoadServices();
                        return;
                    }

                    // Мягкое удаление.
                    // История бронирований сохраняется.
                    service.IsActive = false;

                    db.SaveChanges();
                }

                MessageBox.Show("Услуга удалена из каталога.");

                LoadServices();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления услуги:\n" + ex.Message);
            }
        }
    }
}
