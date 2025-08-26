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
                    d.DEPARTMENTNAME AS DepartmentName,
                    d.HODEMPLOYEEID AS HodEmployeeId,
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.ISACTIVE AS IsActive
                FROM DEPARTMENT d
                LEFT JOIN EMPLOYEE e ON d.HODEMPLOYEEID = e.SYSTEMGENERATEDEMPLOYEEID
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
                var departments = await connection.QueryAsync<Department, Employee, Department>(
                     sql,
                     (department, hodEmployee) =>
                     {
                         // If a HOD employee is found, assign it to the department
                         if (hodEmployee != null)
                         {
                             department.HodEmployee = hodEmployee;
                         }
                         return department;
                     },
                     new { DepartmentId = departmentId }, // Pass the departmentId parameter
                     transaction: transaction,
                     splitOn: "SystemGeneratedEmployeeId" // Dapper will split the row into Department and Employee objects based on this column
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
                    d.DEPARTMENTNAME AS DepartmentName,
                    d.HODEMPLOYEEID AS HodEmployeeId,
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.ISACTIVE AS IsActive
                FROM DEPARTMENT d
                LEFT JOIN EMPLOYEE e ON d.HODEMPLOYEEID = e.SYSTEMGENERATEDEMPLOYEEID
                ORDER BY d.DEPARTMENTNAME";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                var departments = new Dictionary<int, Department>();

                await connection.QueryAsync<Department, Employee, Department>(
                    sql,
                    (department, hodEmployee) =>
                    {
                        if (!departments.TryGetValue(department.DepartmentId, out var existingDepartment))
                        {
                            existingDepartment = department;
                            departments.Add(existingDepartment.DepartmentId, existingDepartment);
                        }
                        if (hodEmployee != null)
                        {
                            existingDepartment.HodEmployee = hodEmployee;
                        }
                        return existingDepartment;
                    },
                    transaction: transaction,
                    splitOn: "SystemGeneratedEmployeeId"
                );
                return departments.Values;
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
