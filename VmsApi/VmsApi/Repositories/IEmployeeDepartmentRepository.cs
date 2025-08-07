using Oracle.ManagedDataAccess.Client;
using System.Data;
using Dapper;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IEmployeeDepartmentRepository
    {
        // Retrieves all department assignments for a specific employee.
        Task<IEnumerable<EmployeeDepartment>> GetDepartmentsForEmployeeAsync(int employeeId);

        // Assigns an employee to a department.
        Task AddEmployeeToDepartmentAsync(int employeeId, int departmentId, bool isHod);

        // Removes an employee's assignment from a specific department.
        Task RemoveEmployeeFromDepartmentAsync(int employeeId, int departmentId);

        // Updates the HOD status for a specific employee-department assignment.
        Task UpdateIsHodStatusAsync(int employeeId, int departmentId, bool isHod);
    }
    public class EmployeeDepartmentRepository : IEmployeeDepartmentRepository
    {
        private readonly string _connectionString;

        public EmployeeDepartmentRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// Retrieves all department assignments for a specific employee.
        /// </summary>
        public async Task<IEnumerable<EmployeeDepartment>> GetDepartmentsForEmployeeAsync(int employeeId)
        {
            var sql = @"
                SELECT
                    EMPLOYEEID AS EmployeeId,
                    DEPARTMENTID AS DepartmentId,
                    ISHOD AS IsHod
                FROM EMPLOYEEDEPARTMENT
                WHERE EMPLOYEEID = :EmployeeId";

            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<EmployeeDepartment>(sql, new { EmployeeId = employeeId });
            }
        }

        /// <summary>
        /// Assigns an employee to a department, including HOD status.
        /// </summary>
        public async Task AddEmployeeToDepartmentAsync(int employeeId, int departmentId, bool isHod)
        {
            var sql = @"
                INSERT INTO EMPLOYEEDEPARTMENT (EMPLOYEEID, DEPARTMENTID, ISHOD)
                VALUES (:EmployeeId, :DepartmentId, :IsHod)";

            using (var connection = CreateConnection())
            {
                await connection.ExecuteAsync(sql, new { EmployeeId = employeeId, DepartmentId = departmentId, IsHod = isHod });
            }
        }

        /// <summary>
        /// Removes an employee's assignment from a specific department.
        /// </summary>
        public async Task RemoveEmployeeFromDepartmentAsync(int employeeId, int departmentId)
        {
            var sql = @"
                DELETE FROM EMPLOYEEDEPARTMENT
                WHERE
                    EMPLOYEEID = :EmployeeId AND DEPARTMENTID = :DepartmentId";

            using (var connection = CreateConnection())
            {
                await connection.ExecuteAsync(sql, new { EmployeeId = employeeId, DepartmentId = departmentId });
            }
        }

        /// <summary>
        /// Updates the HOD status for a specific employee-department assignment.
        /// </summary>
        public async Task UpdateIsHodStatusAsync(int employeeId, int departmentId, bool isHod)
        {
            var sql = @"
                UPDATE EMPLOYEEDEPARTMENT
                SET
                    ISHOD = :IsHod
                WHERE
                    EMPLOYEEID = :EmployeeId AND DEPARTMENTID = :DepartmentId";

            using (var connection = CreateConnection())
            {
                await connection.ExecuteAsync(sql, new { EmployeeId = employeeId, DepartmentId = departmentId, IsHod = isHod });
            }
        }
    }
}
