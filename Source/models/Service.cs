
namespace WpfApp5.Models
{
    public class Service
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public decimal Price { get; set; }

        // Удаление из каталога без потери истории
        public bool IsActive { get; set; } = true;

        public List<BookingService> BookingServices { get; set; } = new();
    }
}
