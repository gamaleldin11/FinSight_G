# Data Distillation Implementation Plan (Time-Shifted Compression)

## Goal
To maximize the predictive power of TimeGPT while making the application feel "live", we will compress the 13.3 million rows into a permanent daily aggregate table. 

As requested, we will mathematically **time-shift** the entire dataset. We will map the 30% mark of the dataset exactly to **real-time Today**. This places 30% of the dataset in the historical past, and projects the remaining 70% into the future, allowing the application to simulate real-time transactions rolling in moving forward.

## Proposed Changes

### 1. New Database Table (`DailyAggregatedTransaction`)
We will create a lightweight entity to hold the distilled time-series:
*   `Id` (Primary Key)
*   `Date` (The time-shifted calendar day)
*   `NetCashFlow` (Sum of revenues + expenses)
*   `TotalRevenue` (Sum of positive transactions)
*   `TotalExpense` (Sum of negative transactions)

### 2. The Time-Shifted Compression Pipeline
We will create a C# migration/startup task (or admin endpoint) that performs the following logic on the database:

1.  **Find the Pivot Date:** Calculate the total number of unique days in the 1.2 GB dataset. Find the exact date that represents the 30% percentile (e.g., if there are 3,650 days, find the 1,095th day).
2.  **Calculate the Offset:** `TimeOffset = RealLifeToday - PivotDate`
3.  **Aggregate & Shift:** We will group the 13.3 million rows by their original day, aggregate their sums, and add the `TimeOffset` to their date. 
4.  **Insert:** Save these ~3,650 records into `DailyAggregatedTransaction`.

*Result: 30% of the records will have dates spanning from 3 years ago up to exactly today. The remaining 70% will have dates in the future (tomorrow, next week, next year, etc).*

### 3. Update `ForecastingJob.cs`
1.  **Fetch the History**: The background job will query `DailyAggregatedTransactions` where `Date <= DateTime.Today`. 
2.  **Calculate Running Balance**: Starting with a base cash balance, we will add the `NetCashFlow` sequentially up to today to generate the clean historical "Cash Balance" array.
3.  **Feed TimeGPT**: Send this 30% historical block to TimeGPT.
4.  **Live Simulation**: Tomorrow, when the job runs again, one of the "future" records will now cross into `<= DateTime.Today`, adding a brand new real data point to the TimeGPT history!

## User Review Required

> [!IMPORTANT]
> This is a brilliant approach. By time-shifting the dataset, TimeGPT will use the first 30% of the data to generate its 90-day forecast. You can then actually compare TimeGPT's predicted dashed line against the "future" 70% of the data that we shifted into the future!
> 
> Are you ready for me to approve this plan and start coding the EF Core Entities and the Time-Shift Pipeline?
