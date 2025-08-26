using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IRoleRepository
    {
        Task<Role> GetRoleByIdAsync(int roleId, IDbTransaction transaction = null);
        Task<IEnumerable<Role>> GetAllRolesAsync(IDbTransaction transaction = null);
        Task<int> CreateRoleAsync(Role role, IDbTransaction transaction = null);
        Task UpdateRoleAsync(Role role, IDbTransaction transaction = null);

        Task DeleteRoleAsync(int roleId, IDbTransaction transaction = null);
        Task AddRolePermissionAsync(RolePermission rolePermission, IDbTransaction transaction = null);
        Task DeleteRolePermissionAsync(int roleId, string permissionId, IDbTransaction transaction = null);
        Task SetRolePermissionsAsync(int roleId, IEnumerable<RolePermission> permissionAssignments, IDbTransaction transaction = null);
        Task<IEnumerable<Permission>> GetPermissionsByRoleIdAsync(int roleId, IDbTransaction transaction = null);
    }
    public class RoleRepository : IRoleRepository
    {
        private readonly string _connectionString;

        public RoleRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// Retrieves a single role by its ID, including all associated permissions.
        /// </summary>
        public async Task<Role> GetRoleByIdAsync(int roleId, IDbTransaction transaction = null)
        {
            var sql = @"
                SELECT
                    r.ROLEID AS RoleId,
                    r.ROLENAME AS RoleName,
                    p.PERMISSIONID AS PermissionId,
                    p.PERMISSIONNAME AS PermissionName
                FROM ROLE r
                LEFT JOIN ROLEPERMISSION rp ON r.ROLEID = rp.ROLEID
                LEFT JOIN PERMISSION p ON rp.PERMISSIONID = p.PERMISSIONID
                WHERE r.ROLEID = :RoleId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                var roleDictionary = new Dictionary<int, Role>();

                await connection.QueryAsync<Role, Permission, Role>(
                    sql,
                    (role, permission) =>
                    {
                        if (!roleDictionary.TryGetValue(role.RoleId, out var existingRole))
                        {
                            existingRole = role;
                            existingRole.Permissions = new List<Permission>();
                            roleDictionary.Add(existingRole.RoleId, existingRole);
                        }

                        if (permission != null && !existingRole.Permissions.Any(p => p.PermissionId == permission.PermissionId))
                        {
                            existingRole.Permissions.Add(permission);
                        }
                        return existingRole;
                    },
                    new { RoleId = roleId },
                    transaction: transaction,
                    splitOn: "PermissionId"
                );
                return roleDictionary.Values.FirstOrDefault();
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Retrieves all roles, including their associated permissions.
        /// </summary>
        public async Task<IEnumerable<Role>> GetAllRolesAsync(IDbTransaction transaction = null)
        {
            var sql = @"
                SELECT
                    r.ROLEID AS RoleId,
                    r.ROLENAME AS RoleName,
                    p.PERMISSIONID AS PermissionId,
                    p.PERMISSIONNAME AS PermissionName
                FROM ROLE r
                LEFT JOIN ROLEPERMISSION rp ON r.ROLEID = rp.ROLEID
                LEFT JOIN PERMISSION p ON rp.PERMISSIONID = p.PERMISSIONID
                ORDER BY r.ROLENAME";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                var roleDictionary = new Dictionary<int, Role>();

                await connection.QueryAsync<Role, Permission, Role>(
                    sql,
                    (role, permission) =>
                    {
                        if (!roleDictionary.TryGetValue(role.RoleId, out var existingRole))
                        {
                            existingRole = role;
                            existingRole.Permissions = new List<Permission>();
                            roleDictionary.Add(existingRole.RoleId, existingRole);
                        }

                        if (permission != null && !existingRole.Permissions.Any(p => p.PermissionId == permission.PermissionId))
                        {
                            existingRole.Permissions.Add(permission);
                        }
                        return existingRole;
                    },
                    transaction: transaction,
                    splitOn: "PermissionId"
                );
                return roleDictionary.Values;
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Creates a new role.
        /// </summary>
        public async Task<int> CreateRoleAsync(Role role, IDbTransaction transaction = null)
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
                var roleId = await connection.QuerySingleAsync<int>(
                    "SELECT seq_role_id.NEXTVAL FROM DUAL", transaction: transaction);
                role.RoleId = roleId;

                var sql = @"
                    INSERT INTO ROLE (ROLEID, ROLENAME)
                    VALUES (:RoleId, :RoleName)";

                await connection.ExecuteAsync(sql, role, transaction: transaction);
                return roleId;
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Updates an existing role.
        /// </summary>
        public async Task UpdateRoleAsync(Role role, IDbTransaction transaction = null)
        {
            var sql = @"
                UPDATE ROLE
                SET
                    ROLENAME = :RoleName
                WHERE
                    ROLEID = :RoleId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, role, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Deletes a role by its ID.
        /// Also deletes associated role permissions.
        /// </summary>
        public async Task DeleteRoleAsync(int roleId, IDbTransaction transaction = null)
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
                // Delete associated RolePermissions first
                var deletePermissionsSql = "DELETE FROM ROLEPERMISSION WHERE ROLEID = :RoleId";
                await connection.ExecuteAsync(deletePermissionsSql, new { RoleId = roleId }, transaction: transaction);

                // Delete the role itself
                var deleteRoleSql = "DELETE FROM ROLE WHERE ROLEID = :RoleId";
                await connection.ExecuteAsync(deleteRoleSql, new { RoleId = roleId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Adds a single RolePermission record.
        /// </summary>
        public async Task AddRolePermissionAsync(RolePermission rolePermission, IDbTransaction transaction = null)
        {
            var sql = @"
                INSERT INTO ROLEPERMISSION (ROLEID, PERMISSIONID)
                VALUES (:RoleId, :PermissionId)";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, rolePermission, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Deletes a single RolePermission record.
        /// </summary>
        public async Task DeleteRolePermissionAsync(int roleId, string permissionId, IDbTransaction transaction = null)
        {
            var sql = "DELETE FROM ROLEPERMISSION WHERE ROLEID = :RoleId AND PERMISSIONID = :PermissionId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, new { RoleId = roleId, PermissionId = permissionId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Sets all permission assignments for a given role. This method will delete all existing assignments
        /// for the role and then insert the new ones.
        /// </summary>
        public async Task SetRolePermissionsAsync(int roleId, IEnumerable<RolePermission> permissionAssignments, IDbTransaction transaction = null)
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
                // Delete existing assignments
                var deleteSql = "DELETE FROM ROLEPERMISSION WHERE ROLEID = :RoleId";
                await connection.ExecuteAsync(deleteSql, new { RoleId = roleId }, transaction: transaction);

                // Insert new assignments
                if (permissionAssignments != null)
                {
                    foreach (var assignment in permissionAssignments)
                    {
                        assignment.RoleId = roleId; // Ensure correct RoleId is set
                        await AddRolePermissionAsync(assignment, transaction);
                    }
                }
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Retrieves all permissions associated with a specific role.
        /// </summary>
        public async Task<IEnumerable<Permission>> GetPermissionsByRoleIdAsync(int roleId, IDbTransaction transaction = null)
        {
            var sql = @"
                SELECT
                    p.PERMISSIONID AS PermissionId,
                    p.PERMISSIONNAME AS PermissionName
                FROM PERMISSION p
                INNER JOIN ROLEPERMISSION rp ON p.PERMISSIONID = rp.PERMISSIONID
                WHERE rp.ROLEID = :RoleId
                ORDER BY p.PERMISSIONNAME";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                return await connection.QueryAsync<Permission>(sql, new { RoleId = roleId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }
    }
}
