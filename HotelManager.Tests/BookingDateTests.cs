
using System;
using Xunit;

namespace HotelManager.Tests
{
    public class BookingDateTests
    {
        [Theory]
        [InlineData(10, 12, true)]
        [InlineData(10, 10, false)]
        [InlineData(12, 10, false)]
        public void CheckBookingDates_ReturnsExpectedResult(
            int checkInDay,
            int checkOutDay,
            bool expected)
        {
            // Arrange
            DateTime checkIn = new DateTime(2026, 12, checkInDay);
            DateTime checkOut = new DateTime(2026, 12, checkOutDay);

            // Act
            bool result = checkOut > checkIn;

            // Assert
            Assert.Equal(expected, result);
        }
    }
}
