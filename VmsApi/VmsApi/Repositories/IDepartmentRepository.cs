using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IDepartmentRepository
    {
        Task<Department> GetDepartmentByIdAsync(int departmentId, IDbTransaction transaction = null);
        Task<IEnumerable<Department>> GetAllDepartmentsAsync(IDbTransaction transaction = null);
        Task<int> CreateDepartmentAsync(Department department, IDbTransaction transaction = null);
        Task UpdateDepartmentAsync(Department department, IDbTransaction transaction = null);
        Task DeleteDepartmentAsync(int departmentId, IDbTransaction transaction = null);
        Task SetHodForDepartmentAsync(int departmentId, int employeeId, IDbTransaction transaction = null);
        Task RemoveHodForDepartmentAsync(int departmentId, IDbTransaction transaction = null);
    }

    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly string _connectionString;

        public DepartmentRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// Retrieves a single department by its ID, including its HOD employee if assigned.
        /// </summary>
        public async Task<Department> GetDepartmentByIdAsync(int departmentId, IDbTransaction transaction = null)
        {
            var sql = @"
                SELECT
                    d.DEPARTMENTID AS DepartmentId,
                    d.DEPARTMENTNAME AS DepartmentName                    
                FROM DEPARTMENT d                
                WHERE d.DEPARTMENTID = :DepartmentId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                var departments = await connection.QueryAsync<Department>(
                     sql,new { DepartmentId = departmentId }, // Pass the departmentId parameter
                     transaction: transaction
                 );

                return departments.FirstOrDefault();
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Retrieves all departments, including their HOD employee if assigned.
        /// </summary>
        public async Task<IEnumerable<Department>> GetAllDepartmentsAsync(IDbTransaction transaction = null)
        {
            var sql = @"
                SELECT
                    d.DEPARTMENTID AS DepartmentId,
                    d.DEPARTMENTNAME AS DepartmentName                    
                FROM DEPARTMENT d                
                WHERE d.DEPARTMENTID = :DepartmentId ORDER BY d.DEPARTMENTNAME";            

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                var departments = await connection.QueryAsync<Department>(
                    sql, // Pass the departmentId parameter
                    transaction: transaction
                );                
                return departments;
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Creates a new department.
        /// </summary>
        public async Task<int> CreateDepartmentAsync(Department department, IDbTransaction transaction = null)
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
                var departmentId = await connection.QuerySingleAsync<int>(
                    "SELECT seq_department_id.NEXTVAL FROM DUAL", transaction: transaction);
                department.DepartmentId = departmentId;

                var sql = @"
                    INSERT INTO DEPARTMENT (DEPARTMENTID, DEPARTMENTNAME, HODEMPLOYEEID)
                    VALUES (:DepartmentId, :DepartmentName, :HodEmployeeId)";

                await connection.ExecuteAsync(sql, department, transaction: transaction);
                return departmentId;
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Updates an existing department.
        /// </summary>
        public async Task UpdateDepartmentAsync(Department department, IDbTransaction transaction = null)
        {
            var sql = @"
                UPDATE DEPARTMENT
                SET
                    DEPARTMENTNAME = :DepartmentName,
                    HODEMPLOYEEID = :HodEmployeeId
                WHERE
                    DEPARTMENTID = :DepartmentId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, department, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Deletes a department by its ID.
        /// </summary>
        public async Task DeleteDepartmentAsync(int departmentId, IDbTransaction transaction = null)
        {
            var sql = "DELETE FROM DEPARTMENT WHERE DEPARTMENTID = :DepartmentId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, new { DepartmentId = departmentId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Assigns an employee as the HOD for a specific department.
        /// </summary>
        public async Task SetHodForDepartmentAsync(int departmentId, int employeeId, IDbTransaction transaction = null)
        {
            var sql = @"
                UPDATE DEPARTMENT
                SET
                    HODEMPLOYEEID = :EmployeeId
                WHERE
                    DEPARTMENTID = :DepartmentId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, new { DepartmentId = departmentId, EmployeeId = employeeId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Removes the HOD assignment for a specific department.
        /// </summary>
        public async Task RemoveHodForDepartmentAsync(int departmentId, IDbTransaction transaction = null)
        {
            var sql = @"
                UPDATE DEPARTMENT
                SET
                    HODEMPLOYEEID = NULL
                WHERE
                    DEPARTMENTID = :DepartmentId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, new { DepartmentId = departmentId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }
    }
}
