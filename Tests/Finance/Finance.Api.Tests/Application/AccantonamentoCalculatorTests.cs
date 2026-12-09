using Finance.Api.Application;
using Finance.DataModel.Models;

using FluentAssertions;

namespace Finance.Api.Tests.Application
{
    public sealed class AccantonamentoCalculatorTests
    {
        [Theory]
        [InlineData(2026, 28, null)]
        [InlineData(2028, 29, null)]
        [InlineData(2026, 28, 29)]
        [InlineData(2026, 28, 30)]
        [InlineData(2028, 29, 31)]
        public void Calculate_WhenFebruaryEnds_AccruesOnceOnLastAvailableDay(int year, int day, int? configuredDay)
        {
            // Arrange
            var snapshot = new DateOnly(year, 1, 31);
            var configuration = new AccantonamentoConfiguration(snapshot, 400m, 900m, configuredDay, [new(snapshot, 300m)]);
            var date = new DateOnly(year, 2, day);
            AccantonamentoIndicators before = AccantonamentoCalculator.Calculate(configuration, date.AddDays(-1), []);

            // Act
            AccantonamentoIndicators result = AccantonamentoCalculator.Calculate(configuration, date, []);

            // Assert
            before.ExpectedBalance.Should().Be(900m);
            result.ExpectedBalance.Should().Be(1200m);
            result.ActualBalance.Should().Be(400m);
            result.Difference.Should().Be(-800m);
        }

        [Theory]
        [InlineData(15, 700)]
        [InlineData(30, 700)]
        [InlineData(31, 800)]
        public void Calculate_WhenQuotaChanges_UsesValueAtDueDateWithoutProrating(int offset, int expected)
        {
            // Arrange
            var snapshot = new DateOnly(2026, 4, 30);
            var june = new DateOnly(2026, 6, 1);
            var configuration = new AccantonamentoConfiguration(snapshot, 0m, 200m, null,
                [new(snapshot, 300m), new(june.AddDays(offset - 1), 200m)]);

            // Act
            AccantonamentoIndicators result = AccantonamentoCalculator.Calculate(configuration, new DateOnly(2026, 6, 30), []);

            // Assert
            result.ExpectedBalance.Should().Be(expected);
        }

        [Fact]
        public void Calculate_WhenMovementsHaveMixedDatesAndStates_CountsOnlyConfirmedAfterSnapshotThroughDate()
        {
            // Arrange
            var snapshot = new DateOnly(2026, 12, 31);
            var date = new DateOnly(2027, 1, 31);
            var configuration = new AccantonamentoConfiguration(snapshot, 400m, 900m, null, [new(snapshot, 300m)]);
            (Movimento Movement, decimal Amount)[] movements =
            [
                (new() { Date = snapshot.AddDays(-1), IsConfirmed = true }, 2000m),
                (new() { Date = snapshot, IsConfirmed = true }, 1000m),
                (new() { Date = date, IsConfirmed = true }, 200m),
                (new() { Date = date, IsConfirmed = true }, -50m),
                (new() { Date = date, IsConfirmed = true }, 0m),
                (new() { Date = date, IsConfirmed = false }, 300m),
                (new() { Date = date.AddDays(1), IsConfirmed = true }, 700m),
            ];

            // Act
            AccantonamentoIndicators result = AccantonamentoCalculator.Calculate(configuration, date, movements);

            // Assert
            result.ActualBalance.Should().Be(550m);
            result.ExpectedBalance.Should().Be(1200m);
            result.Difference.Should().Be(-650m);
        }

        [Fact]
        public void Calculate_WhenDateEqualsSnapshot_PreservesInitialTotalsWithoutAccrual()
        {
            // Arrange
            var snapshot = new DateOnly(2026, 12, 31);
            var configuration = new AccantonamentoConfiguration(snapshot, 400m, 900m, null, []);

            // Act
            AccantonamentoIndicators result = AccantonamentoCalculator.Calculate(configuration, snapshot, []);

            // Assert
            result.Should().Be(new AccantonamentoIndicators(400m, 900m));
            result.Difference.Should().Be(-500m);
        }

        [Fact]
        public void Calculate_WhenQuotaIsMissing_ThrowsInsteadOfSilentlySkippingAccrual()
        {
            // Arrange
            var snapshot = new DateOnly(2026, 12, 31);
            var configuration = new AccantonamentoConfiguration(snapshot, 0m, 0m, null, []);

            // Act
            var action = () => AccantonamentoCalculator.Calculate(configuration, snapshot.AddMonths(1), []);

            // Assert
            action.Should().Throw<ArgumentException>();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(32)]
        public void Calculate_WhenDayIsInvalid_ThrowsArgumentOutOfRangeException(int day)
        {
            // Arrange
            var snapshot = new DateOnly(2026, 12, 31);
            var configuration = new AccantonamentoConfiguration(snapshot, 0m, 0m, day, [new(snapshot, 300m)]);

            // Act
            var action = () => AccantonamentoCalculator.Calculate(configuration, snapshot, []);

            // Assert
            action.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Fact]
        public void Calculate_WhenDatePrecedesSnapshot_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            var snapshot = new DateOnly(2026, 12, 31);
            var configuration = new AccantonamentoConfiguration(snapshot, 0m, 0m, null, [new(snapshot, 300m)]);

            // Act
            var action = () => AccantonamentoCalculator.Calculate(configuration, snapshot.AddDays(-1), []);

            // Assert
            action.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("date");
        }

        [Fact]
        public void Calculate_WhenTwoQuotasShareEffectiveDate_ThrowsArgumentException()
        {
            // Arrange
            var snapshot = new DateOnly(2026, 12, 31);
            var configuration = new AccantonamentoConfiguration(snapshot, 0m, 0m, null, [new(snapshot, 300m), new(snapshot, 200m)]);

            // Act
            var action = () => AccantonamentoCalculator.Calculate(configuration, snapshot.AddMonths(1), []);

            // Assert
            action.Should().Throw<ArgumentException>();
        }
    }
}
