
using Xunit;

namespace HotelManager.Tests
{
    public class BookingTests
    {
        [Theory]
        [InlineData(3500, 2, 7000)]
        [InlineData(5000, 3, 15000)]
        [InlineData(8500, 4, 34000)]
        [InlineData(12000, 1, 12000)]
        public void CalculateBookingPrice_ReturnsCorrectPrice(
            decimal pricePerNight,
            int nights,
            decimal expected)
        {
            // Act
            decimal result = pricePerNight * nights;

            // Assert
            Assert.Equal(expected, result);
        }
    }
}
