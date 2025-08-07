using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IEscortAssignmentRepository
    {
        // Creates a new escort assignment record within a specified transaction.
        Task CreateEscortAssignmentAsync(EscortAssignment assignment, IDbTransaction transaction);
    }
    public class EscortAssignmentRepository : IEscortAssignmentRepository
    {
        private readonly string _connectionString;

        public EscortAssignmentRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// Creates a new escort assignment record. The transaction is passed from the service layer.
        /// </summary>
        public async Task CreateEscortAssignmentAsync(EscortAssignment assignment, IDbTransaction transaction)
        {
            var sql = @"
                INSERT INTO ESCORTASSIGNMENT (
                    ASSIGNMENTID, VISITREQUESTID, ESCORTEMPLOYEEID
                ) VALUES (
                    seq_escortassignment_id.NEXTVAL, :VisitRequestId, :EscortEmployeeId
                )";
            await transaction.Connection.ExecuteAsync(sql, assignment, transaction: transaction);
        }
    }
}
