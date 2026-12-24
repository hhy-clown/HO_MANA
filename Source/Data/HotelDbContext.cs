using WpfApp5.Models;
using Microsoft.EntityFrameworkCore;

namespace WpfApp5.Data
{
    public class HotelDbContext : DbContext
    {
        public DbSet<Service> Services { get; set; }

        public DbSet<BookingService> BookingServices { get; set; }
        public DbSet<Guest> Guests { get; set; }
        public DbSet<Room> Rooms { get; set; }

        public DbSet<Booking> Bookings { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string password = Environment.GetEnvironmentVariable("HOTEL_DB_PASSWORD")
                    ?? throw new InvalidOperationException(
                        "Не задан пароль PostgreSQL. Установите переменную HOTEL_DB_PASSWORD.");

                var connectionString = new Npgsql.NpgsqlConnectionStringBuilder
                {
                    Host = "localhost",
                    Port = 5432,
                    Database = "HotelManagerDB",
                    Username = "postgres",
                    Password = password
                };

                optionsBuilder.UseNpgsql(connectionString.ConnectionString);
            }
        }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {


            // Настройка услуг
            modelBuilder.Entity<Service>()
                .Property(s => s.Price)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Service>()
                .Property(s => s.Name)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<Service>()
                .Property(s => s.Description)
                .HasMaxLength(500);

            // Связь услуги с бронированием
            modelBuilder.Entity<BookingService>()
                .HasKey(bs => new { bs.BookingId, bs.ServiceId });

            modelBuilder.Entity<BookingService>()
                .Property(bs => bs.UnitPrice)
                .HasPrecision(10, 2);

            modelBuilder.Entity<BookingService>()
                .HasOne(bs => bs.Booking)
                .WithMany(b => b.BookingServices)
                .HasForeignKey(bs => bs.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BookingService>()
                .HasOne(bs => bs.Service)
                .WithMany(s => s.BookingServices)
                .HasForeignKey(bs => bs.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<Guest>()
    .ToTable("Guests");

            modelBuilder.Entity<Guest>()
                .Property(g => g.FullName)
                .HasMaxLength(150)
                .IsRequired();

            modelBuilder.Entity<Guest>()
                .Property(g => g.Phone)
                .HasMaxLength(30)
                .IsRequired();

            modelBuilder.Entity<Guest>()
                .Property(g => g.Email)
                .HasMaxLength(150);

            modelBuilder.Entity<Guest>()
                .Property(g => g.PassportNumber)
                .HasMaxLength(50);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Guest)
                .WithMany(g => g.Bookings)
                .HasForeignKey(b => b.GuestId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Booking>()
    .Property(b => b.CheckIn)
    .HasColumnType("date");

            modelBuilder.Entity<Booking>()
                .Property(b => b.CheckOut)
                .HasColumnType("date");
            modelBuilder.Entity<Room>().HasData(
               new Room
               {
                    Id = 1,
                    RoomNumber = 101,
                    RoomType = "Стандарт",
                    Description = "Уютный номер с одной двуспальной кроватью.",
                    Capacity = 2,
                    PricePerNight = 3500,
                    IsActive = true
                },
               new Room
               {
                    Id = 2,
                    RoomNumber = 102,
                    RoomType = "Стандарт",
                    Description = "Стандартный номер с двумя отдельными кроватями.",
                    Capacity = 2,
                    PricePerNight = 4000,
                    IsActive = true
               },
               new Room
               {
                    Id = 3,
                    RoomNumber = 201,
                    RoomType = "Комфорт",
                    Description = "Просторный номер с красивым интерьером.",
                    Capacity = 2,
                    PricePerNight = 5000,
                    IsActive = true
               },
               new Room
                {
                    Id = 4,
                    RoomNumber = 202,
                    RoomType = "Комфорт",
                    Description = "Номер с дополнительным спальным местом.",
                    Capacity = 3,
                    PricePerNight = 5500,
                    IsActive = true
                },
                new Room
                {
                    Id = 5,
                    RoomNumber = 301,
                    RoomType = "Люкс",
                    Description = "Большой номер с отдельной гостиной.",
                    Capacity = 3,
                    PricePerNight = 8500,
                    IsActive = true
                },
                new Room
                {
                    Id = 6,
                    RoomNumber = 302,
                    RoomType = "Люкс",
                    Description = "Премиальный номер с панорамными окнами.",
                    Capacity = 2,
                    PricePerNight = 9500,
                    IsActive = true
                },
                new Room
                {
                    Id = 7,
                    RoomNumber = 401,
                    RoomType = "Апартаменты",
                    Description = "Апартаменты с кухней и отдельной спальней.",
                    Capacity = 4,
                    PricePerNight = 12000,
                    IsActive = true
                },
                new Room
                {
                    Id = 8,
                    RoomNumber = 402,
                    RoomType = "Апартаменты",
                    Description = "Просторные апартаменты для семьи.",
                    Capacity = 4,
                    PricePerNight = 14000,
                    IsActive = true
                }
            );
            modelBuilder.Entity<Room>()
                .Property(r => r.PricePerNight)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.TotalPrice)
                .HasPrecision(12, 2);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}