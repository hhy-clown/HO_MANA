
namespace WpfApp5.Models
{
    public class BookingService
    {
        public int BookingId { get; set; }

        public Booking Booking { get; set; } = null!;

        public int ServiceId { get; set; }

        public Service Service { get; set; } = null!;

        public int Quantity { get; set; } = 1;

        // Цена на момент назначения услуги
        public decimal UnitPrice { get; set; }

        public decimal TotalPrice => Quantity * UnitPrice;
    }
}
