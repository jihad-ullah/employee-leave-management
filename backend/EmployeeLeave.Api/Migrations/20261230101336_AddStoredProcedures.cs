using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeLeave.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddStoredProcedures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ProcessLeaveDecision
    @LeaveRequestId INT,
    @ApproverId INT,
    @Decision NVARCHAR(20),
    @Comment NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Decision NOT IN (N'Approved', N'Rejected')
    BEGIN
        SELECT CAST(0 AS BIT) AS Success, 400 AS StatusCode, N'Decision must be Approved or Rejected.' AS Message;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @EmployeeId INT,
                @LeaveTypeId INT,
                @TotalDays DECIMAL(5,2),
                @CurrentStatus NVARCHAR(20),
                @LeaveYear INT;

        SELECT
            @EmployeeId = EmployeeId,
            @LeaveTypeId = LeaveTypeId,
            @TotalDays = TotalDays,
            @CurrentStatus = Status,
            @LeaveYear = YEAR(StartDate)
        FROM dbo.LeaveRequests WITH (UPDLOCK, ROWLOCK)
        WHERE Id = @LeaveRequestId;

        IF @EmployeeId IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success, 404 AS StatusCode, N'Leave request not found.' AS Message;
            RETURN;
        END

        IF @CurrentStatus <> N'Pending'
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success, 409 AS StatusCode, N'Only Pending leave requests can be processed.' AS Message;
            RETURN;
        END

        IF @EmployeeId = @ApproverId
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT) AS Success, 403 AS StatusCode, N'You cannot approve or reject your own leave request.' AS Message;
            RETURN;
        END

        IF @Decision = N'Approved'
        BEGIN
            DECLARE @BalanceId INT,
                    @AllocatedDays DECIMAL(5,2),
                    @UsedDays DECIMAL(5,2);

            SELECT
                @BalanceId = Id,
                @AllocatedDays = AllocatedDays,
                @UsedDays = UsedDays
            FROM dbo.LeaveBalances WITH (UPDLOCK, ROWLOCK)
            WHERE UserId = @EmployeeId
              AND LeaveTypeId = @LeaveTypeId
              AND [Year] = @LeaveYear;

            IF @BalanceId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT CAST(0 AS BIT) AS Success, 409 AS StatusCode, N'Leave balance record not found for this year.' AS Message;
                RETURN;
            END

            IF (@AllocatedDays - @UsedDays) < @TotalDays
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT CAST(0 AS BIT) AS Success, 409 AS StatusCode, N'Insufficient leave balance.' AS Message;
                RETURN;
            END

            UPDATE dbo.LeaveBalances
            SET UsedDays = UsedDays + @TotalDays
            WHERE Id = @BalanceId;
        END

        UPDATE dbo.LeaveRequests
        SET
            Status = @Decision,
            ApproverId = @ApproverId,
            DecisionComment = @Comment,
            DecidedAt = SYSUTCDATETIME()
        WHERE Id = @LeaveRequestId;

        INSERT INTO dbo.ActivityLogs (UserId, Action, EntityName, EntityId, Details, CreatedAt)
        VALUES (
            @ApproverId,
            CASE WHEN @Decision = N'Approved' THEN N'LeaveApproved' ELSE N'LeaveRejected' END,
            N'LeaveRequest',
            @LeaveRequestId,
            CONCAT(N'Leave request #', @LeaveRequestId, N' marked as ', @Decision, ISNULL(CONCAT(N' - ', @Comment), N'')),
            SYSUTCDATETIME()
        );

        COMMIT TRANSACTION;

        SELECT CAST(1 AS BIT) AS Success, 200 AS StatusCode, CONCAT(N'Leave request ', LOWER(@Decision), N' successfully.') AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SELECT CAST(0 AS BIT) AS Success, 500 AS StatusCode, ERROR_MESSAGE() AS Message;
    END CATCH
END
");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_GetLeaveDashboardSummary
    @Year INT,
    @EmployeeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        COUNT(*) AS TotalRequests,
        ISNULL(SUM(CASE WHEN Status = N'Pending' THEN 1 ELSE 0 END), 0) AS PendingRequests,
        ISNULL(SUM(CASE WHEN Status = N'Approved' THEN 1 ELSE 0 END), 0) AS ApprovedRequests,
        ISNULL(SUM(CASE WHEN Status = N'Rejected' THEN 1 ELSE 0 END), 0) AS RejectedRequests,
        ISNULL(SUM(CASE WHEN Status = N'Cancelled' THEN 1 ELSE 0 END), 0) AS CancelledRequests,
        ISNULL(SUM(CASE WHEN Status = N'Approved' THEN TotalDays ELSE CAST(0 AS DECIMAL(5,2)) END), CAST(0 AS DECIMAL(5,2))) AS TotalApprovedDays,
        (SELECT COUNT(*) FROM dbo.Users WHERE IsActive = 1) AS ActiveEmployees
    FROM dbo.LeaveRequests
    WHERE YEAR(StartDate) = @Year
      AND (@EmployeeId IS NULL OR EmployeeId = @EmployeeId);
END
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ProcessLeaveDecision;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_GetLeaveDashboardSummary;");
        }
    }
}
