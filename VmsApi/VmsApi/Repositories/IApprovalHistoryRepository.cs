using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IApprovalHistoryRepository
    {
        Task AddApprovalHistoryAsync(ApprovalHistory history, IDbTransaction transaction);
        Task<IEnumerable<ApprovalHistory>> GetApprovalHistoryForRequestAsync(int requestId);
    }
    public class ApprovalHistoryRepository : IApprovalHistoryRepository
    {
        private readonly string _connectionString;

        public ApprovalHistoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        public async Task AddApprovalHistoryAsync(ApprovalHistory history, IDbTransaction transaction)
        {
            var sql = @"
                INSERT INTO APPROVALHISTORY (
                    APPROVALHISTORYID, VISITREQUESTID, APPROVEREMPLOYEEID, ACTION,
                    REMARKS, ACTIONTIMESTAMP, PREVIOUSSTATUS, NEWSTATUS
                ) VALUES (
                    SEQ_APPROVAL_HISTORY_ID.NEXTVAL, :VisitRequestId, :ApproverEmployeeId, :Action,
                    :Remarks, :ActionTimestamp, :PreviousStatus, :NewStatus
                )";
            await transaction.Connection.ExecuteAsync(sql, history, transaction: transaction);
        }

        public async Task<IEnumerable<ApprovalHistory>> GetApprovalHistoryForRequestAsync(int requestId)
        {
            var sql = @"
                SELECT
                    ah.APPROVALHISTORYID AS ApprovalHistoryId,
                    ah.VISITREQUESTID AS VisitRequestId,
                    ah.APPROVEREMPLOYEEID AS ApproverEmployeeId,
                    ah.ACTION AS Action,
                    ah.REMARKS AS Remarks,
                    ah.ACTIONTIMESTAMP AS ActionTimestamp,
                    ah.PREVIOUSSTATUS AS PreviousStatus,
                    ah.NEWSTATUS AS NewStatus,
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive,
                    e.DEPARTMENTID AS DepartmentId,
                    e.IS_HOD AS IsHod,
                    e.ROLE AS Role
                FROM APPROVALHISTORY ah
                JOIN EMPLOYEE e ON ah.APPROVEREMPLOYEEID = e.SYSTEMGENERATEDEMPLOYEEID
                WHERE ah.VISITREQUESTID = :RequestId
                ORDER BY ah.ACTIONTIMESTAMP ASC";

            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<ApprovalHistory, Employee, ApprovalHistory>(
                    sql,
                    (ah, e) =>
                    {
                        ah.ApproverEmployee = e;
                        return ah;
                    },
                    new { RequestId = requestId },
                    splitOn: "SystemGeneratedEmployeeId"
                );
            }
        }
    }
}
