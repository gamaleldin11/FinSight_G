-- =======================================================================================
-- Script: GenerateAggregatesDynamically.sql
-- Description: Aggregates the 13M raw DatasetTransactions table into DailyAggregatedTransactions
--              and strictly shifts the timestamps so the 45% percentile date aligns with Today.
-- =======================================================================================

USE [FinSight]; -- Change to your actual database name if different
GO

-- 1. Get Min and Max dates from the raw dataset
DECLARE @MinDate DATETIME2 = (SELECT MIN(Date) FROM DatasetTransactions);
DECLARE @MaxDate DATETIME2 = (SELECT MAX(Date) FROM DatasetTransactions);

IF @MinDate IS NULL OR @MaxDate IS NULL
BEGIN
    PRINT 'DatasetTransactions table is empty!';
    RETURN;
END

-- 2. Calculate the 45% Pivot Date (Change 0.45 to shift the historical vs simulation split)
DECLARE @TotalDays INT = DATEDIFF(DAY, @MinDate, @MaxDate);
DECLARE @PivotDays INT = CAST(@TotalDays * 0.45 AS INT);
DECLARE @PivotDate DATETIME2 = DATEADD(DAY, @PivotDays, @MinDate);

-- 3. Calculate offset from Real Today
DECLARE @TimeOffsetDays INT = DATEDIFF(DAY, CAST(@PivotDate AS DATE), CAST(GETDATE() AS DATE));

PRINT 'Total Days in Dataset: ' + CAST(@TotalDays AS VARCHAR);
PRINT 'Pivot Date Calculated: ' + CAST(@PivotDate AS VARCHAR);
PRINT 'Days Shifted to align with Today: ' + CAST(@TimeOffsetDays AS VARCHAR);

-- 4. Execute the mega-aggregation query in SQL Server
TRUNCATE TABLE DailyAggregatedTransactions;

INSERT INTO DailyAggregatedTransactions (Date, NetCashFlow, TotalRevenue, TotalExpense)
SELECT 
    DATEADD(DAY, @TimeOffsetDays, CAST(Date AS DATE)) AS Date, 
    SUM(Amount) AS NetCashFlow, 
    SUM(CASE WHEN Amount > 0 THEN Amount ELSE 0 END) AS TotalRevenue, 
    SUM(CASE WHEN Amount < 0 THEN Amount ELSE 0 END) AS TotalExpense
FROM DatasetTransactions
GROUP BY CAST(Date AS DATE)
ORDER BY CAST(Date AS DATE);

PRINT 'Aggregation and Time-Shifting completed successfully!';
GO
