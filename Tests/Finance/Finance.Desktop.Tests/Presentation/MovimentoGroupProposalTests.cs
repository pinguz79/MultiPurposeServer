using Finance.Desktop.Models;
using Finance.Desktop.Presentation;

using FluentAssertions;

namespace Finance.Desktop.Tests.Presentation
{
    public sealed class MovimentoGroupProposalTests
    {
        [Theory]
        [InlineData(100, 100, "200.00")]
        [InlineData(-100, 100, "200.00")]
        [InlineData(-100, -100, "-200.00")]
        [InlineData(100, -100, "-200.00")]
        public void Create_WhenAmountChanges_PreservesCounterpartDirection(decimal sourceAmount, decimal targetAmount, string expected)
        {
            // Arrange
            var source = new MovimentoEdit(Guid.NewGuid(), new DateOnly(2026, 12, 4), "Originale", "old", "A", false, null, sourceAmount, null);
            var target = source with { Id = Guid.NewGuid(), ContoName = "B", Amount = targetAmount, Formula = "other", Description = "Diversa", Date = source.Date.AddDays(1) };
            var change = new SaveMovimento("A", source.Date, source.Description, sourceAmount > 0 ? "200.00" : "-200.00", false, null);
            var account = new Conto(Guid.NewGuid(), "A", "A", 0);

            // Act
            SaveMovimento proposal = MovimentoGroupProposal.Create(source, change, target, account, account);

            // Assert
            proposal.Formula.Should().Be(expected);
            proposal.Description.Should().Be(target.Description);
            proposal.Date.Should().Be(target.Date);
        }

        [Fact]
        public void Create_WhenOnlyDateChanges_PreservesFormulaAndCategory()
        {
            // Arrange
            var source = new MovimentoEdit(Guid.NewGuid(), new DateOnly(2026, 12, 4), "Originale", "[Stipendio]", "A", false, null, null, null);
            var category = new Categoria("Ballo", "Ballo", 0);
            var target = source with { Id = Guid.NewGuid(), Formula = "[Rata]", Category = category };
            var change = new SaveMovimento("A", source.Date.AddDays(3), source.Description, source.Formula, false, null);
            var account = new Conto(Guid.NewGuid(), "A", "A", 0);

            // Act
            SaveMovimento proposal = MovimentoGroupProposal.Create(source, change, target, account, account);

            // Assert
            proposal.Date.Should().Be(change.Date);
            proposal.Formula.Should().Be(target.Formula);
            proposal.CategoryName.Should().Be(category.Name);
        }
    }
}
