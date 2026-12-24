namespace WpfApp5.Models
{
    public class Room
    {
        public int Id { get; set; }

        public int RoomNumber { get; set; }

        public string RoomType { get; set; } = "";

        public string Description { get; set; } = "";

        public int Capacity { get; set; }

        public decimal PricePerNight { get; set; }

        public bool IsActive { get; set; } = true;

        public List<Booking> Bookings { get; set; } = new();
    }
}