
namespace WpfApp5.Models
{
    public class Booking
    {
        public int Id { get; set; }

        public int RoomId { get; set; }

        public Room Room { get; set; } = null!;

        // Связь с гостем
        public int? GuestId { get; set; }

        public Guest? Guest { get; set; }

        // Старые поля временно сохраняем
        // для совместимости с существующим кодом
        public string GuestName { get; set; } = "";

        public string GuestPhone { get; set; } = "";

        public List<BookingService> BookingServices { get; set; } = new();

        public DateTime CheckIn { get; set; }

        public DateTime CheckOut { get; set; }

        public decimal TotalPrice { get; set; }

        public string Status { get; set; } = "Confirmed";
    }
}
