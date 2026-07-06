using Xunit;
using BackEnd.Models;
using BackEnd.Services;

namespace BackEnd.Tests
{
    public class TransactionCategorizerTests
    {
        private readonly TransactionCategorizer _categorizer;

        public TransactionCategorizerTests()
        {
            _categorizer = new TransactionCategorizer();
        }

        [Fact]
        public void Categorize_ShouldReturnRevenueCategory_WhenTypeIsRevenue()
        {
            // Arrange
            var type = TransactionType.Revenue;
            var description = "Stripe Payout Client Invoice";
            var vendorCustomer = "Stripe";
            var amount = 1500.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Sales/Revenue", category);
            Assert.Null(costBehavior);
        }

        [Theory]
        [InlineData("Monthly Office Rent payment", "RealEstate LLC")]
        [InlineData("Lease payment for desk spaces", "WeWork")]
        [InlineData("Office rent", "")]
        public void Categorize_ShouldReturnRentAndFixed_WhenKeywordsMatchRent(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 2500.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Rent", category);
            Assert.Equal(CostBehavior.Fixed, costBehavior);
        }

        [Theory]
        [InlineData("Direct Deposit Payroll Run", "ADP")]
        [InlineData("Staff Salary May 2026", "")]
        [InlineData("Monthly Compensation", "Nancy Ayman")]
        public void Categorize_ShouldReturnPayrollAndFixed_WhenKeywordsMatchPayroll(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 4500.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Payroll", category);
            Assert.Equal(CostBehavior.Fixed, costBehavior);
        }

        [Theory]
        [InlineData("AWS Billing Statement", "Amazon Web Services")]
        [InlineData("Monthly subscription fee", "Slack Technologies")]
        [InlineData("GitHub Copilot renewal", "GitHub")]
        [InlineData("Zoom Pro Subscription", "Zoom Video Communications")]
        public void Categorize_ShouldReturnSoftwareSaaSAndFixed_WhenKeywordsMatchSoftware(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 120.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Software/SaaS", category);
            Assert.Equal(CostBehavior.Fixed, costBehavior);
        }

        [Theory]
        [InlineData("Electricity Bill", "ConEd")]
        [InlineData("Water and gas utilities", "City Utilities")]
        [InlineData("Office Internet connection", "Comcast Business")]
        public void Categorize_ShouldReturnUtilitiesAndFixed_WhenKeywordsMatchUtilities(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 350.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Utilities", category);
            Assert.Equal(CostBehavior.Fixed, costBehavior);
        }

        [Theory]
        [InlineData("Ad campaign budget run", "Google Ads")]
        [InlineData("Retargeting ad spend", "Meta Ads")]
        [InlineData("Monthly marketing retainer", "AdAgency Co")]
        public void Categorize_ShouldReturnMarketingAndVariable_WhenKeywordsMatchMarketing(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 850.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Marketing", category);
            Assert.Equal(CostBehavior.Variable, costBehavior);
        }

        [Theory]
        [InlineData("Uber ride to client office", "Uber")]
        [InlineData("Hotel booking for conference", "Airbnb")]
        [InlineData("Flight to Cairo conference", "EgyptAir")]
        public void Categorize_ShouldReturnTravelAndVariable_WhenKeywordsMatchTravel(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 45.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Travel", category);
            Assert.Equal(CostBehavior.Variable, costBehavior);
        }

        [Theory]
        [InlineData("Office supplies and printing paper", "Office Depot")]
        [InlineData("Printer toner and notebook supplies", "Amazon")]
        [InlineData("Express shipping", "UPS")]
        [InlineData("Inventory stock replenishment", "FactorySupplier")]
        public void Categorize_ShouldReturnSuppliesAndVariable_WhenKeywordsMatchSupplies(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 200.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Supplies/Operations", category);
            Assert.Equal(CostBehavior.Variable, costBehavior);
        }

        [Theory]
        [InlineData("Legal advice retainer", "LawFirm LLP")]
        [InlineData("Annual audit fees", "Auditor Corp")]
        [InlineData("Tax consulting session", "Accountant Group")]
        public void Categorize_ShouldReturnProfessionalServicesAndVariable_WhenKeywordsMatchProfessionalServices(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 1200.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Professional Services", category);
            Assert.Equal(CostBehavior.Variable, costBehavior);
        }

        [Theory]
        [InlineData("Unknown purchase item", "Generic Store Inc")]
        [InlineData("Lunch meeting expense", "Local Restaurant")]
        public void Categorize_ShouldReturnMiscellaneousAndVariable_WhenNoKeywordsMatch(string description, string vendorCustomer)
        {
            // Arrange
            var type = TransactionType.Expense;
            var amount = 75.00m;

            // Act
            var (category, costBehavior) = _categorizer.Categorize(type, description, vendorCustomer, amount);

            // Assert
            Assert.Equal("Miscellaneous Expense", category);
            Assert.Equal(CostBehavior.Variable, costBehavior);
        }
    }
}
