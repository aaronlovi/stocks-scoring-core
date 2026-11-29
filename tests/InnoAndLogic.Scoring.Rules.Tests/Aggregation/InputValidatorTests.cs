using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Tests.Support;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class InputValidatorTests {
    private static void AssertInvalid(CompanyInput input, string expectedMessagePart) {
        Result result = InputValidator.Validate(input);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
        Assert.Contains(expectedMessagePart, result.ErrorMessage);
        Assert.Contains(input.CompanyKey, result.ErrorMessage);
    }

    private static CompanyInput WithYear0(CompanyInput input, Func<AnnualYear, AnnualYear> change) =>
        input with { Years = new List<AnnualYear> { change(input.Years[0]), input.Years[1] } };

    private static CompanyInput WithFinancialYear0(CompanyInput input, Func<FinancialYear, FinancialYear> change) =>
        input with { FinancialYears = new List<FinancialYear> { change(input.FinancialYears[0]), input.FinancialYears[1] } };

    // --- valid inputs ---

    [Fact]
    public void Validate_WithAValidOrdinaryCompany_Succeeds() {
        Assert.True(InputValidator.Validate(Company("2025-12-31", "2024-12-31", "2023-12-31")).IsSuccess);
    }

    [Fact]
    public void Validate_WithAValidBank_Succeeds() {
        Assert.True(InputValidator.Validate(Bank("2025-12-31", "2024-12-31")).IsSuccess);
    }

    [Fact]
    public void Validate_WithNoYearsAndNoSheets_Succeeds() {
        Assert.True(InputValidator.Validate(Company()).IsSuccess);
    }

    [Fact]
    public void Validate_WithEveryOptionalFigureMissing_Succeeds() {
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with {
            Years = new List<AnnualYear> {
                input.Years[0] with { NetIncome = null, ReportedOperatingCashFlow = null, CapexPurchases = null, ChangeInCash = null },
                input.Years[1],
            },
            LatestBalanceSheet = input.LatestBalanceSheet with { Equity = null, RetainedEarnings = null },
            NewestReportDate = null,
        };

        Assert.True(InputValidator.Validate(input).IsSuccess);
    }

    [Fact]
    public void Validate_WithAnOlderSheetThanTheOldestYear_Succeeds() {
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with { AnnualBalanceSheets = new List<BalanceSheet> { input.AnnualBalanceSheets[0], input.AnnualBalanceSheets[1], Sheet("2023-12-31") } };

        Assert.True(InputValidator.Validate(input).IsSuccess);
    }

    [Fact]
    public void Validate_WithANegativeNetOfSalesCapex_Succeeds() {
        CompanyInput input = WithYear0(Company("2025-12-31", "2024-12-31"), year => year with { CapexIsNetOfSales = true, CapexPurchases = -5m });

        Assert.True(InputValidator.Validate(input).IsSuccess);
    }

    [Fact]
    public void Validate_WithAnOverrideFlagAndANullOverride_Succeeds() {
        CompanyInput input = WithFinancialYear0(Bank("2025-12-31", "2024-12-31"),
            year => year with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = null });

        Assert.True(InputValidator.Validate(input).IsSuccess);
    }

    [Fact]
    public void Validate_WithFewerFinancialYearsThanYears_Succeeds() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = input with { FinancialYears = new List<FinancialYear> { input.FinancialYears[1] } };

        Assert.True(InputValidator.Validate(input).IsSuccess);
    }

    [Fact]
    public void Validate_WithNull_Throws() {
        Assert.Throws<ArgumentNullException>(() => InputValidator.Validate(null!));
    }

    // --- ordering ---

    [Fact]
    public void Validate_WithYearsAscending_Fails() {
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with { Years = new List<AnnualYear> { input.Years[1], input.Years[0] } };

        AssertInvalid(input, "Years");
    }

    [Fact]
    public void Validate_WithADuplicateYearEnd_Fails() {
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with { Years = new List<AnnualYear> { input.Years[0], input.Years[0] } };

        AssertInvalid(input, "2025-12-31");
    }

    [Fact]
    public void Validate_WithSheetsAscending_Fails() {
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with { AnnualBalanceSheets = new List<BalanceSheet> { input.AnnualBalanceSheets[1], input.AnnualBalanceSheets[0] } };

        AssertInvalid(input, "AnnualBalanceSheets");
    }

    [Fact]
    public void Validate_WithADuplicateSheetDate_Fails() {
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with { AnnualBalanceSheets = new List<BalanceSheet> { input.AnnualBalanceSheets[0], input.AnnualBalanceSheets[0] } };

        AssertInvalid(input, "AnnualBalanceSheets");
    }

    [Fact]
    public void Validate_WithFinancialYearsAscending_Fails() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = input with { FinancialYears = new List<FinancialYear> { input.FinancialYears[1], input.FinancialYears[0] } };

        AssertInvalid(input, "FinancialYears");
    }

    [Fact]
    public void Validate_WithAFinancialYearWithoutAMatchingYear_Fails() {
        CompanyInput input = WithFinancialYear0(Bank("2025-12-31", "2024-12-31"), year => year with { YearEnd = Date("2025-06-30") });

        AssertInvalid(input, "2025-06-30");
    }

    // --- currency and group ---

    [Theory]
    [InlineData("usd")]
    [InlineData("US")]
    public void Validate_WithAMalformedReportingCurrency_Fails(string currency) {
        AssertInvalid(Company("2025-12-31") with { ReportingCurrency = currency }, "ReportingCurrency");
    }

    [Fact]
    public void Validate_WithFinancialYearsForAnOrdinaryCompany_Fails() {
        AssertInvalid(Bank("2025-12-31") with { Group = FinancialGroup.None }, "FinancialYears");
    }

    // --- signs ---

    [Fact]
    public void Validate_WithNegativePpeSales_Fails() {
        AssertInvalid(WithYear0(Company("2025-12-31", "2024-12-31"), year => year with { PpeSales = -1m }), "PpeSales");
    }

    [Fact]
    public void Validate_WithNegativeDividendsPaid_Fails() {
        AssertInvalid(WithYear0(Company("2025-12-31", "2024-12-31"), year => year with { DividendsPaid = -0.01m }), "DividendsPaid");
    }

    [Fact]
    public void Validate_WithNegativeCapexPurchasesNotNetOfSales_Fails() {
        AssertInvalid(WithYear0(Company("2025-12-31", "2024-12-31"), year => year with { CapexPurchases = -5m }), "CapexPurchases");
    }

    [Fact]
    public void Validate_WithNegativeCommonDividends_Fails() {
        AssertInvalid(WithFinancialYear0(Bank("2025-12-31", "2024-12-31"), year => year with { CommonDividends = -1m }), "CommonDividends");
    }

    [Fact]
    public void Validate_WithNegativeSaleGains_Fails() {
        AssertInvalid(WithFinancialYear0(Bank("2025-12-31", "2024-12-31"), year => year with { SaleGains = -1m }), "SaleGains");
    }

    [Fact]
    public void Validate_WithAnOverrideValueButNoOverrideFlag_Fails() {
        AssertInvalid(WithFinancialYear0(Bank("2025-12-31", "2024-12-31"), year => year with { EconomicEarningsOverride = 50m }),
            "EconomicEarningsOverride");
    }

    [Fact]
    public void Validate_WithAnInvalidYear_NamesTheYearEnd() {
        AssertInvalid(WithYear0(Company("2025-12-31", "2024-12-31"), year => year with { PpeSales = -1m }), "2025-12-31");
    }
}
