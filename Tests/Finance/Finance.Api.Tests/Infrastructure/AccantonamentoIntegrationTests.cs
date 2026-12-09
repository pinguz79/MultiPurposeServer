using Finance.Api.Application;
using Finance.Api.Infrastructure.Persistence;
using Finance.Contracts.Responses;
using Finance.DataModel;
using Finance.DataModel.Models;

using FluentAssertions;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using Moq;

using MultiPurposeServer.Shared.Persistence.EntityFramework;

namespace Finance.Api.Tests.Infrastructure
{
    public sealed class AccantonamentoIntegrationTests : IAsyncLifetime
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        private readonly Mock<IFormulaEvaluator> _evaluator = new(MockBehavior.Strict);
        private readonly Guid _contoId = Guid.NewGuid();
        private FinanceContext _db = null!;
        private AccantonamentoService _service = null!;
        private static readonly DateOnly Snapshot = new(2026, 12, 31);

        public async Task InitializeAsync()
        {
            await _connection.OpenAsync();
            _db = new FinanceContext(new DbContextOptionsBuilder<FinanceContext>().UseLazyLoadingProxies().UseSqlite(_connection).Options);
            await _db.Database.MigrateAsync();
            _db.Conti.Add(new Conto { Id = _contoId, Name = "Fondo", DisplayName = "Fondo", InitialBalance = 77m });
            await _db.SaveChangesAsync();
            var persistence = new EntityFrameworkPersistenceCoordinator<FinanceContext>(_db);
            _service = new AccantonamentoService(new AccantonamentoRepository(_db, persistence), new ContoRepository(_db, persistence),
                new MovimentoRepository(_db, persistence), _evaluator.Object);
        }

        [Fact]
        public async Task Save_WhenReplacingConfiguration_PersistsQuotasAndPreservesAccount()
        {
            // Arrange
            var configuration = new AccantonamentoConfiguration(Snapshot, 400.25m, 900m, null, [new(Snapshot, 300m), new(Snapshot.AddMonths(1), 200m)]);
            await _service.Save(_contoId, configuration);
            _db.ChangeTracker.Clear();

            // Act
            await _service.Save(_contoId, configuration with { DayOfMonth = 20, Quotas = [new(Snapshot, 250m), new(Snapshot.AddMonths(2), 100m)] });
            _db.ChangeTracker.Clear();
            FondoAccantonamento result = await _service.Get(_contoId);

            // Assert
            result.InitialBalance.Should().Be(400.25m);
            result.DayOfMonth.Should().Be(20);
            result.Quote.OrderBy(item => item.ValidFrom).Select(item => item.Amount).Should().Equal(250m, 100m);
            (await _db.Conti.SingleAsync()).InitialBalance.Should().Be(77m);
            (await _db.Movimenti.CountAsync()).Should().Be(0);
            (await _db.Database.SqlQueryRaw<long>("SELECT InitialBalance AS Value FROM FondiAccantonamento").SingleAsync()).Should().Be(40025);
        }

        [Fact]
        public async Task GetIndicators_WhenHistoryAndPendingFormulasExist_EvaluatesOnlyConfirmedEligibleMovements()
        {
            // Arrange
            await _service.Save(_contoId, new(Snapshot, 400m, 900m, null, [new(Snapshot, 300m)]));
            var date = Snapshot.AddMonths(1);
            var other = new Conto { Id = Guid.NewGuid(), Name = "Altro", DisplayName = "Altro" };
            _db.Conti.Add(other);
            _db.Movimenti.AddRange(
                new Movimento { Id = Guid.NewGuid(), ContoId = other.Id, Date = date, IsConfirmed = true, Formula = "invalid-other-account" },
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = Snapshot, IsConfirmed = true, Formula = "invalid-history" },
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = date, IsConfirmed = false, Formula = "invalid-pending" },
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = date.AddDays(1), IsConfirmed = true, Formula = "invalid-future" },
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = date, IsConfirmed = true, Formula = "200" });
            await _db.SaveChangesAsync();
            _evaluator.Setup(item => item.Evaluate("200", date)).ReturnsAsync(new FormulaEvaluationResult(200m, false, null));

            // Act
            AccantonamentoIndicators result = await _service.GetIndicators(_contoId, date);

            // Assert
            result.Should().Be(new AccantonamentoIndicators(600m, 1200m));
            _evaluator.Verify(item => item.Evaluate(It.IsAny<string>(), It.IsAny<DateOnly>()), Times.Once);
            (await _db.Movimenti.CountAsync()).Should().Be(5);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(0.001)]
        public async Task Save_WhenQuotaInvalid_PreservesExistingConfiguration(double amount)
        {
            // Arrange
            var configuration = new AccantonamentoConfiguration(Snapshot, 400m, 900m, null, [new(Snapshot, 300m)]);
            await _service.Save(_contoId, configuration);

            // Act
            var action = () => _service.Save(_contoId, configuration with { InitialBalance = 999m, Quotas = [new(Snapshot, (decimal)amount)] });

            // Assert
            await action.Should().ThrowAsync<ArgumentException>();
            _db.ChangeTracker.Clear();
            (await _service.Get(_contoId)).InitialBalance.Should().Be(400m);
        }

        [Fact]
        public async Task Save_WhenAccountMissing_ThrowsWithoutCreatingFund()
        {
            // Arrange
            var configuration = new AccantonamentoConfiguration(Snapshot, 0m, 0m, null, [new(Snapshot, 300m)]);

            // Act
            var action = () => _service.Save(Guid.NewGuid(), configuration);

            // Assert
            await action.Should().ThrowAsync<KeyNotFoundException>();
            (await _db.FondiAccantonamento.CountAsync()).Should().Be(0);
        }

        [Fact]
        public async Task GetStatus_WhenFundConfigured_UsesSnapshotAndConfirmedMovementsOnly()
        {
            // Arrange
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            DateOnly snapshot = new DateOnly(today.Year, today.Month, 1).AddDays(-1);
            await _service.Save(_contoId, new(snapshot, 400m, 900m, 1, [new(snapshot, 300m)]));
            _db.Movimenti.AddRange(
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = snapshot, IsConfirmed = true, Formula = "invalid-history" },
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = today, IsConfirmed = false, Formula = "invalid-pending" },
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = today, IsConfirmed = true, Formula = "200" });
            await _db.SaveChangesAsync();
            _db.ChangeTracker.Clear();
            var persistence = new EntityFrameworkPersistenceCoordinator<FinanceContext>(_db);
            var repository = new ContoRepository(_db, persistence);
            Conto conto = (await repository.GetById(_contoId))!;
            var service = new ContoService(repository, new MovimentoRepository(_db, persistence), _evaluator.Object,
                Mock.Of<ICycleIndicatorsService>(), Mock.Of<IRevolvingIndicatorsService>());
            _evaluator.Setup(item => item.Evaluate("200", today)).ReturnsAsync(new FormulaEvaluationResult(200m, false, null));

            // Act
            ContoStatus result = await service.GetStatus(conto);

            // Assert
            result.Balance.Should().Be(600m);
            result.PreviousPeriodBalance.Should().Be(400m);
            result.Accantonamento.Should().Be(new AccantonamentoIndicators(600m, 1200m));
            new ContoDto(conto, result.Balance).IsAccantonamento.Should().BeTrue();
            _evaluator.Verify(item => item.Evaluate(It.IsAny<string>(), It.IsAny<DateOnly>()), Times.Once);
        }

        [Fact]
        public async Task GetTimeline_WhenFundConfigured_IncludesPendingButNotSnapshotHistory()
        {
            // Arrange
            await _service.Save(_contoId, new(Snapshot, 400m, 900m, null, [new(Snapshot, 300m)]));
            var date = new DateOnly(2027, 1, 15);
            _db.Movimenti.AddRange(
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = Snapshot, IsConfirmed = true, Formula = "invalid-history" },
                new Movimento { Id = Guid.NewGuid(), ContoId = _contoId, Date = date, IsConfirmed = false, Formula = "200" });
            await _db.SaveChangesAsync();
            _db.ChangeTracker.Clear();
            var persistence = new EntityFrameworkPersistenceCoordinator<FinanceContext>(_db);
            var service = new MovimentoService(new ContoRepository(_db, persistence), new MovimentoRepository(_db, persistence), _evaluator.Object, persistence);
            _evaluator.Setup(item => item.Evaluate("200", date)).ReturnsAsync(new FormulaEvaluationResult(200m, false, null));

            // Act
            ContoMovimentiDto result = await service.GetTimeline("Fondo", 1, 2027);

            // Assert
            result.OpeningBalance.Should().Be(400m);
            result.ClosingBalance.Should().Be(600m);
            result.From.Should().Be(Snapshot.AddDays(1));
            result.Items.Should().ContainSingle().Which.IsConfirmed.Should().BeFalse();
            result.Conto.IsAccantonamento.Should().BeTrue();
            result.Conto.SnapshotDate.Should().Be(Snapshot);
            _evaluator.Verify(item => item.Evaluate(It.IsAny<string>(), It.IsAny<DateOnly>()), Times.Once);
        }

        [Fact]
        public async Task GetTimeline_WhenBeforeSnapshot_RejectsUnavailableHistory()
        {
            // Arrange
            await _service.Save(_contoId, new(Snapshot, 400m, 900m, null, [new(Snapshot, 300m)]));
            var persistence = new EntityFrameworkPersistenceCoordinator<FinanceContext>(_db);
            var service = new MovimentoService(new ContoRepository(_db, persistence), new MovimentoRepository(_db, persistence), _evaluator.Object, persistence);

            // Act
            var action = () => service.GetTimeline("Fondo", 12, 2026);

            // Assert
            await action.Should().ThrowAsync<ArgumentException>();
            _evaluator.VerifyNoOtherCalls();
        }

        public async Task DisposeAsync()
        {
            await _db.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
