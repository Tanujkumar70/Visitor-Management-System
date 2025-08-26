using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Vms.Models; // Your Permission model

namespace VmsApi.Repositories
{
    public interface IPermissionRepository
    {
        Task<Permission> GetPermissionByIdAsync(string permissionId, IDbTransaction transaction = null);
        Task<IEnumerable<Permission>> GetAllPermissionsAsync(IDbTransaction transaction = null);

        Task CreatePermissionAsync(Permission permission, IDbTransaction transaction = null);
        Task UpdatePermissionAsync(Permission permission, IDbTransaction transaction = null);
        Task DeletePermissionAsync(string permissionId, IDbTransaction transaction = null);
    }

    public class PermissionRepository : IPermissionRepository
    {
        private readonly string _connectionString;

        public PermissionRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// Retrieves a single permission by its ID.
        /// </summary>
        public async Task<Permission> GetPermissionByIdAsync(string permissionId, IDbTransaction transaction = null)
        {
            var sql = @"
                SELECT
                    PERMISSIONID AS PermissionId,
                    PERMISSIONNAME AS PermissionName
                FROM PERMISSION
                WHERE PERMISSIONID = :PermissionId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                return await connection.QuerySingleOrDefaultAsync<Permission>(sql, new { PermissionId = permissionId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Retrieves all permissions.
        /// </summary>
        public async Task<IEnumerable<Permission>> GetAllPermissionsAsync(IDbTransaction transaction = null)
        {
            var sql = @"
                SELECT
                    PERMISSIONID AS PermissionId,
                    PERMISSIONNAME AS PermissionName
                FROM PERMISSION
                ORDER BY PERMISSIONNAME";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                return await connection.QueryAsync<Permission>(sql, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Creates a new permission.
        /// </summary>
        public async Task CreatePermissionAsync(Permission permission, IDbTransaction transaction = null)
        {
            var sql = @"
                INSERT INTO PERMISSION (PERMISSIONID, PERMISSIONNAME)
                VALUES (:PermissionId, :PermissionName)";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, permission, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Updates an existing permission.
        /// </summary>
        public async Task UpdatePermissionAsync(Permission permission, IDbTransaction transaction = null)
        {
            var sql = @"
                UPDATE PERMISSION
                SET
                    PERMISSIONNAME = :PermissionName
                WHERE
                    PERMISSIONID = :PermissionId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, permission, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Deletes a permission by its ID.
        /// Note: This will fail if there are existing ROLEPERMISSION entries referencing this PermissionId.
        /// You might need to handle cascading deletes or enforce business rules in the service layer.
        /// </summary>
        public async Task DeletePermissionAsync(string permissionId, IDbTransaction transaction = null)
        {
            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                // First, delete any associations in ROLEPERMISSION to avoid foreign key constraints
                var deleteRolePermissionsSql = "DELETE FROM ROLEPERMISSION WHERE PERMISSIONID = :PermissionId";
                await connection.ExecuteAsync(deleteRolePermissionsSql, new { PermissionId = permissionId }, transaction: transaction);

                // Then delete the permission
                var sql = "DELETE FROM PERMISSION WHERE PERMISSIONID = :PermissionId";
                await connection.ExecuteAsync(sql, new { PermissionId = permissionId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }
    }
}
