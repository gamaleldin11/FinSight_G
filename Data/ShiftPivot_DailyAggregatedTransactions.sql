-- =======================================================================================
-- Script: ShiftPivot_DailyAggregatedTransactions.sql
-- Description: Shifts the timestamps of existing records in DailyAggregatedTransactions 
--              so that the 45% percentile date aligns exactly with Today.
-- =======================================================================================

USE [FinSight]; -- Change to your actual database name if different
GO

-- 1. Get Min and Max dates from the ALREADY aggregated table
DECLARE @MinDate DATETIME2 = (SELECT MIN(Date) FROM DailyAggregatedTransactions);
DECLARE @MaxDate DATETIME2 = (SELECT MAX(Date) FROM DailyAggregatedTransactions);

IF @MinDate IS NULL OR @MaxDate IS NULL
BEGIN
    PRINT 'DailyAggregatedTransactions table is empty!';
    RETURN;
END

-- 2. Calculate the 45% Pivot Date (Change 0.45 to shift the historical vs simulation split)
DECLARE @TotalDays INT = DATEDIFF(DAY, @MinDate, @MaxDate);
DECLARE @PivotDays INT = CAST(@TotalDays * 0.45 AS INT);
DECLARE @PivotDate DATETIME2 = DATEADD(DAY, @PivotDays, @MinDate);

-- 3. Calculate offset from Real Today
-- We want the PivotDate to become Today, so Offset = Today - PivotDate
DECLARE @TimeOffsetDays INT = DATEDIFF(DAY, CAST(@PivotDate AS DATE), CAST(GETDATE() AS DATE));

PRINT 'Total Days in Aggregated Table: ' + CAST(@TotalDays AS VARCHAR);
PRINT 'Original Pivot Date (45% mark): ' + CAST(@PivotDate AS VARCHAR);
PRINT 'Days to Shift all records: ' + CAST(@TimeOffsetDays AS VARCHAR);

IF @TimeOffsetDays = 0
BEGIN
    PRINT 'The pivot is already aligned with today. No shift necessary.';
    RETURN;
END

-- 4. Shift all existing records by the offset
UPDATE DailyAggregatedTransactions
SET Date = DATEADD(DAY, @TimeOffsetDays, Date);

PRINT 'Successfully shifted all timestamps in DailyAggregatedTransactions!';
GO
