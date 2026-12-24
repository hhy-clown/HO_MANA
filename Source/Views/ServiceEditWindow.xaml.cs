
using System;
using System.Globalization;
using System.Windows;
using WpfApp5.Data;
using WpfApp5.Models;

namespace WpfApp5.Views
{
    public partial class ServiceEditWindow : Window
    {
        private int? serviceId;

        // Режим добавления
        public ServiceEditWindow()
        {
            InitializeComponent();

            WindowTitle.Text = "Добавление услуги";
        }

        // Режим редактирования
        public ServiceEditWindow(Service service)
        {
            InitializeComponent();

            serviceId = service.Id;

            WindowTitle.Text = "Редактирование услуги";

            NameBox.Text = service.Name;
            DescriptionBox.Text = service.Description;
            PriceBox.Text = service.Price.ToString(
                CultureInfo.InvariantCulture);
        }

        // Сохранение
        private void SaveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            string description = DescriptionBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название услуги.");
                return;
            }

            if (!decimal.TryParse(
                PriceBox.Text.Trim().Replace(',', '.'),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal price) || price < 0)
            {
                MessageBox.Show("Введите корректную стоимость.");
                return;
            }

            try
            {
                using (var db = new HotelDbContext())
                {
                    Service service;

                    if (serviceId.HasValue)
                    {
                        // Находим существующую услугу
                        service = db.Services.Find(serviceId.Value);

                        if (service == null || !service.IsActive)
                        {
                            MessageBox.Show(
                                "Услуга не найдена или уже удалена.");
                            return;
                        }
                    }
                    else
                    {
                        // Создаём новую услугу
                        service = new Service
                        {
                            IsActive = true
                        };

                        db.Services.Add(service);
                    }

                    service.Name = name;
                    service.Description = description;
                    service.Price = price;

                    db.SaveChanges();
                }

                MessageBox.Show("Услуга успешно сохранена!");

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка сохранения услуги:\n" + ex.Message);
            }
        }

        // Отмена
        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
