using System;
using System.Collections.Generic;
using System.Globalization;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>
/// The input contract checks of LLD 4.6. Missing figures never fail: only order, currency codes, the group,
/// signs and the override flag do. The first failure found is returned.
/// </summary>
public static class InputValidator {
    public static Result Validate(CompanyInput input) {
        ArgumentNullException.ThrowIfNull(input);

        if (!CurrencyCode.IsValid(input.ReportingCurrency))
            return Invalid(input, $"ReportingCurrency '{input.ReportingCurrency}' is not three upper-case letters");

        Result yearsResult = ValidateYears(input);
        if (yearsResult.IsFailure)
            return yearsResult;

        Result sheetsResult = ValidateSheetOrder(input);
        if (sheetsResult.IsFailure)
            return sheetsResult;

        return ValidateFinancialYears(input);
    }

    private static Result ValidateYears(CompanyInput input) {
        for (int i = 0; i < input.Years.Count; i++) {
            AnnualYear year = input.Years[i];
            if (i > 0 && year.YearEnd >= input.Years[i - 1].YearEnd)
                return Invalid(input, $"Years are not strictly newest first at {Iso(year.YearEnd)}");
            if (year.PpeSales < 0m)
                return Invalid(input, $"PpeSales ({year.PpeSales}) is negative in the year ending {Iso(year.YearEnd)}");
            if (year.DividendsPaid < 0m)
                return Invalid(input, $"DividendsPaid ({year.DividendsPaid}) is negative in the year ending {Iso(year.YearEnd)}");
            if (!year.CapexIsNetOfSales && year.CapexPurchases < 0m)
                return Invalid(input, $"CapexPurchases ({year.CapexPurchases}) is negative and not net of sales in the year ending {Iso(year.YearEnd)}");
        }
        return Result.Success;
    }

    private static Result ValidateSheetOrder(CompanyInput input) {
        for (int i = 1; i < input.AnnualBalanceSheets.Count; i++) {
            DateOnly reportDate = input.AnnualBalanceSheets[i].ReportDate;
            if (reportDate >= input.AnnualBalanceSheets[i - 1].ReportDate)
                return Invalid(input, $"AnnualBalanceSheets are not strictly newest first at {Iso(reportDate)}");
        }
        return Result.Success;
    }

    private static Result ValidateFinancialYears(CompanyInput input) {
        if (input.FinancialYears.Count == 0)
            return Result.Success;
        if (input.Group == FinancialGroup.None)
            return Invalid(input, $"FinancialYears ({input.FinancialYears.Count}) given for an ordinary company");

        HashSet<DateOnly> yearEnds = new();
        foreach (AnnualYear year in input.Years)
            yearEnds.Add(year.YearEnd);

        for (int i = 0; i < input.FinancialYears.Count; i++) {
            FinancialYear year = input.FinancialYears[i];
            if (i > 0 && year.YearEnd >= input.FinancialYears[i - 1].YearEnd)
                return Invalid(input, $"FinancialYears are not strictly newest first at {Iso(year.YearEnd)}");
            if (!yearEnds.Contains(year.YearEnd))
                return Invalid(input, $"FinancialYears has {Iso(year.YearEnd)}, which matches no year");
            if (year.CommonDividends < 0m)
                return Invalid(input, $"CommonDividends ({year.CommonDividends}) is negative in the year ending {Iso(year.YearEnd)}");
            if (year.SaleGains < 0m)
                return Invalid(input, $"SaleGains ({year.SaleGains}) is negative in the year ending {Iso(year.YearEnd)}");
            if (!year.HasEconomicEarningsOverride && year.EconomicEarningsOverride is not null)
                return Invalid(input, $"EconomicEarningsOverride ({year.EconomicEarningsOverride}) is set without HasEconomicEarningsOverride in the year ending {Iso(year.YearEnd)}");
        }
        return Result.Success;
    }

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static Result Invalid(CompanyInput input, FormattableString message) =>
        Result.Failure(ErrorCodes.InvalidInput, $"{input.CompanyKey}: {FormattableString.Invariant(message)}");
}
