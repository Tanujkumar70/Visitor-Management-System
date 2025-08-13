using Oracle.ManagedDataAccess.Client;
using System.Data;
using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Vms.Models;


namespace VmsApi.Repositories
{
    public interface IEmployeeRepository
    {
        // Retrieves a single employee by ID, including their facility and department assignments.
        Task<Employee> GetEmployeeByIdAsync(int systemGeneratedEmployeeId);

        Task<Employee> GetEmployeeByEmpIdAsync(string EmployeeId);

        // NEW: Retrieves a list of all active employees.
        Task<IEnumerable<Employee>> GetAllEmployeesAsync();
        public Task<IEnumerable<string>> GetEmployeeRolesAsync(int employeeId);
        public Task<Token> GetValidTokenAsync(string tokenId);
        public Task<IEnumerable<string>> GetEmployeePermissionsAsync(int employeeId);
        public Task<Token> CreateTokenAsync(int employeeId);

        // Creates a new employee and their associated department assignments in a single transaction.
        Task CreateEmployeeAsync(Employee employee);

        // Updates a core employee record and their department assignments.
        Task UpdateEmployeeAsync(Employee employee);

        // Deletes an employee and all their associated records.
        Task DeleteEmployeeAsync(int systemGeneratedEmployeeId);

        Task<Employee> GetHodByDepartmentIdAsync(int departmentId); // NEW
        Task<IEnumerable<Employee>> GetFacilityAdminByFacilityIdAsync(int facilityId); // NEW
        Task<IEnumerable<Employee>> GetSecurityDesk1EmployeeAsync(int facilityId); // NEW (assuming one per facility or a general one)
        Task<IEnumerable<Employee>> GetSecurityDesk2EmployeeAsync(int facilityId);
        Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm);
    }

    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// NEW: Retrieves a list of all active employees.
        /// </summary>
        public async Task<IEnumerable<Employee>> GetAllEmployeesAsync()
        {
            using (var connection = CreateConnection())
            {
                var sql = @"
                    SELECT
                        SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                        EMPLOYEEID AS EmployeeId,
                        NAME AS Name,
                        DESIGNATION AS Designation,
                        CONTACTINFORMATION AS ContactInformation,
                        ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                        FACILITYID AS FacilityId,
                        PASSWORDHASH AS PasswordHash,
                        ISACTIVE AS IsActive
                    FROM EMPLOYEE
                    WHERE ISACTIVE = 1"; // Assuming only active employees are needed for dropdowns
                return await connection.QueryAsync<Employee>(sql);
            }
        }
        public async Task<Employee> GetEmployeeByEmpIdAsync(string EmployeeId)
        {
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive,

                    f.FACILITYID AS FacilityId,
                    f.FACILITYNAME AS FacilityName,
                    f.FACILITYADDRESS AS FacilityAddress,

                    ed.EMPLOYEEID AS EmployeeId,
                    ed.DEPARTMENTID AS DepartmentId,
                    ed.ISHOD AS IsHod
                FROM EMPLOYEE e
                LEFT JOIN FACILITY f ON e.FACILITYID = f.FACILITYID
                LEFT JOIN EMPLOYEEDEPARTMENT ed ON e.SYSTEMGENERATEDEMPLOYEEID = ed.EMPLOYEEID
                WHERE e.EMPLOYEEID = :EmployeeId";

            using (var connection = CreateConnection())
            {
                var employeeDictionary = new Dictionary<int, Employee>();

                await connection.QueryAsync<Employee, Facility, EmployeeDepartment, Employee>(
                    sql,
                    (employee, facility, employeeDepartment) =>
                    {
                        if (!employeeDictionary.TryGetValue(employee.SystemGeneratedEmployeeId, out var existingEmployee))
                        {
                            existingEmployee = employee;
                            existingEmployee.Facility = facility;
                            employeeDictionary.Add(existingEmployee.SystemGeneratedEmployeeId, existingEmployee);
                        }

                        if (employeeDepartment != null && !existingEmployee.EmployeeDepartments.Any(d => d.DepartmentId == employeeDepartment.DepartmentId))
                        {
                            existingEmployee.EmployeeDepartments.Add(employeeDepartment);
                        }
                        return existingEmployee;
                    },
                    new { EmployeeId = EmployeeId },
                    splitOn: "FacilityId,EmployeeId"
                );

                return employeeDictionary.Values.FirstOrDefault();
            }
        }

        public async Task<IEnumerable<string>> GetEmployeeRolesAsync(int employeeId)
        {
            using (var connection = CreateConnection())
            {
                var sql = @"
                    SELECT R.ROLENAME 
                    FROM USERROLE UR
                    INNER JOIN ROLE R ON UR.ROLEID = R.ROLEID
                    WHERE UR.EMPLOYEEID = :EmployeeId";
                return await connection.QueryAsync<string>(sql, new { EmployeeId = employeeId });
            }
        }
        public async Task<IEnumerable<string>> GetEmployeePermissionsAsync(int employeeId)
        {
            using (var connection = CreateConnection())
            {
                var sql = @"
                    SELECT P.PERMISSIONNAME 
                    FROM ROLEPERMISSION RP
                    INNER JOIN PERMISSION P ON RP.PERMISSIONID = P.PERMISSIONID
                    INNER JOIN USERROLE UR ON RP.ROLEID = UR.ROLEID
                    WHERE UR.EMPLOYEEID = :EmployeeId";
                return await connection.QueryAsync<string>(sql, new { EmployeeId = employeeId });
            }
        }
        public async Task<Token> CreateTokenAsync(int employeeId)
        {
            using (var connection = CreateConnection())
            {
                // Generate a random, unique token string.
                var tokenString = Guid.NewGuid().ToString();
                var expiryDate = DateTime.UtcNow.AddHours(12); // Token valid for 24 hours

                var sql = @"
                    INSERT INTO TOKEN (TOKEN_ID, EMPLOYEE_ID, EXPIRY_DATE)
                    VALUES (:TokenId, :EmployeeId, :ExpiryDate)";

                var parameters = new { TokenId = tokenString, EmployeeId = employeeId, ExpiryDate = expiryDate };
                await connection.ExecuteAsync(sql, parameters);

                return new Token
                {
                    TokenId = tokenString,
                    EmployeeId = employeeId,
                    ExpiryDate = expiryDate
                };
            }
        }
        
        public async Task<Token> GetValidTokenAsync(string tokenId)
        {
            using (var connection = CreateConnection())
            {
                var sql = @"
                    SELECT TOKEN_ID as TokenId, EMPLOYEE_ID as EmployeeId, EXPIRY_DATE as ExpiryDate 
                    FROM TOKEN
                    WHERE TOKEN_ID = :TokenId AND EXPIRY_DATE > SYSTIMESTAMP"; // Use SYSTIMESTAMP for Oracle DATETIME comparison

                return await connection.QueryFirstOrDefaultAsync<Token>(sql, new { TokenId = tokenId });
            }
        }

        /// <summary>
        /// Retrieves an employee by their system-generated ID, including their
        /// assigned Facility and all associated EmployeeDepartment records.
        /// Dapper's multi-mapping is used to efficiently populate the object graph.
        /// </summary>
        public async Task<Employee> GetEmployeeByIdAsync(int systemGeneratedEmployeeId)
        {
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive,

                    f.FACILITYID AS FacilityId,
                    f.FACILITYNAME AS FacilityName,
                    f.FACILITYADDRESS AS FacilityAddress,

                    ed.EMPLOYEEID AS EmployeeId,
                    ed.DEPARTMENTID AS DepartmentId,
                    ed.ISHOD AS IsHod
                FROM EMPLOYEE e
                LEFT JOIN FACILITY f ON e.FACILITYID = f.FACILITYID
                LEFT JOIN EMPLOYEEDEPARTMENT ed ON e.SYSTEMGENERATEDEMPLOYEEID = ed.EMPLOYEEID
                WHERE e.SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";

            using (var connection = CreateConnection())
            {
                var employeeDictionary = new Dictionary<int, Employee>();

                await connection.QueryAsync<Employee, Facility, EmployeeDepartment, Employee>(
                    sql,
                    (employee, facility, employeeDepartment) =>
                    {
                        if (!employeeDictionary.TryGetValue(employee.SystemGeneratedEmployeeId, out var existingEmployee))
                        {
                            existingEmployee = employee;
                            existingEmployee.Facility = facility;
                            employeeDictionary.Add(existingEmployee.SystemGeneratedEmployeeId, existingEmployee);
                        }

                        if (employeeDepartment != null && !existingEmployee.EmployeeDepartments.Any(d => d.DepartmentId == employeeDepartment.DepartmentId))
                        {
                            existingEmployee.EmployeeDepartments.Add(employeeDepartment);
                        }
                        return existingEmployee;
                    },
                    new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId },
                    splitOn: "FacilityId,EmployeeId"
                );

                return employeeDictionary.Values.FirstOrDefault();
            }
        }

        /// <summary>
        /// Creates a new employee record and all associated department assignments within a database transaction.
        /// It iterates through the EmployeeDepartments navigation property.
        /// </summary>
        public async Task CreateEmployeeAsync(Employee employee)
        {
            using (var connection = CreateConnection())
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var employeeId = await connection.QuerySingleAsync<int>(
                            "SELECT seq_employee_id.NEXTVAL FROM DUAL", transaction: transaction);
                        employee.SystemGeneratedEmployeeId = employeeId;

                        var insertEmployeeSql = @"
                            INSERT INTO EMPLOYEE (
                                SYSTEMGENERATEDEMPLOYEEID, EMPLOYEEID, NAME, DESIGNATION,
                                CONTACTINFORMATION, ALTERNATECONTACTINFORMATION, FACILITYID,
                                PASSWORDHASH, ISACTIVE
                            ) VALUES (
                                :SystemGeneratedEmployeeId, :EmployeeId, :Name, :Designation,
                                :ContactInformation, :AlternateContactInformation, :FacilityId,
                                :PasswordHash, :IsActive
                            )";
                        await connection.ExecuteAsync(insertEmployeeSql, employee, transaction: transaction);

                        var insertDeptSql = @"
                            INSERT INTO EMPLOYEEDEPARTMENT (EMPLOYEEID, DEPARTMENTID, ISHOD)
                            VALUES (:EmployeeId, :DepartmentId, :IsHod)";
                        if (employee.EmployeeDepartments != null)
                        {
                            foreach (var dept in employee.EmployeeDepartments)
                            {
                                dept.EmployeeId = employeeId;
                                await connection.ExecuteAsync(insertDeptSql, dept, transaction: transaction);
                            }
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the core fields of an existing employee and their department assignments.
        /// It uses a "delete and insert" approach for the relationships contained in the navigation property.
        /// </summary>
        public async Task UpdateEmployeeAsync(Employee employee)
        {
            using (var connection = CreateConnection())
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var updateEmployeeSql = @"
                            UPDATE EMPLOYEE
                            SET
                                EMPLOYEEID = :EmployeeId,
                                NAME = :Name,
                                DESIGNATION = :Designation,
                                CONTACTINFORMATION = :ContactInformation,
                                ALTERNATECONTACTINFORMATION = :AlternateContactInformation,
                                FACILITYID = :FacilityId,
                                PASSWORDHASH = :PasswordHash,
                                ISACTIVE = :IsActive
                            WHERE
                                SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";
                        await connection.ExecuteAsync(updateEmployeeSql, employee, transaction: transaction);

                        var deleteDeptsSql = "DELETE FROM EMPLOYEEDEPARTMENT WHERE EMPLOYEEID = :SystemGeneratedEmployeeId";
                        await connection.ExecuteAsync(deleteDeptsSql, new { SystemGeneratedEmployeeId = employee.SystemGeneratedEmployeeId }, transaction: transaction);

                        var insertDeptSql = @"
                            INSERT INTO EMPLOYEEDEPARTMENT (EMPLOYEEID, DEPARTMENTID, ISHOD)
                            VALUES (:EmployeeId, :DepartmentId, :IsHod)";
                        if (employee.EmployeeDepartments != null)
                        {
                            foreach (var dept in employee.EmployeeDepartments)
                            {
                                dept.EmployeeId = employee.SystemGeneratedEmployeeId;
                                await connection.ExecuteAsync(insertDeptSql, dept, transaction: transaction);
                            }
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Deletes an employee and their associated department records.
        /// </summary>
        public async Task DeleteEmployeeAsync(int systemGeneratedEmployeeId)
        {
            using (var connection = CreateConnection())
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var deleteDeptsSql = "DELETE FROM EMPLOYEEDEPARTMENT WHERE EMPLOYEEID = :SystemGeneratedEmployeeId";
                        await connection.ExecuteAsync(deleteDeptsSql, new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId }, transaction: transaction);

                        var deleteEmployeeSql = "DELETE FROM EMPLOYEE WHERE SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";
                        await connection.ExecuteAsync(deleteEmployeeSql, new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId }, transaction: transaction);

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<Employee> GetHodByDepartmentIdAsync(int departmentId)
        {
            var sql = @"
                SELECT
                    SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    EMPLOYEEID AS EmployeeId,
                    NAME AS Name,
                    DESIGNATION AS Designation,
                    CONTACTINFORMATION AS ContactInformation,
                    ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    FACILITYID AS FacilityId,
                    PASSWORDHASH AS PasswordHash,
                    ISACTIVE AS IsActive,
                    DEPARTMENTID AS DepartmentId,
                    IS_HOD AS IsHod,
                    ROLE AS Role
                FROM EMPLOYEE
                WHERE DEPARTMENTID = :DepartmentId AND IS_HOD = 1"; // Assuming IS_HOD column
            using (var connection = CreateConnection())
            {
                return await connection.QuerySingleOrDefaultAsync<Employee>(sql, new { DepartmentId = departmentId });
            }
        }

        public async Task<IEnumerable<Employee>> GetFacilityAdminByFacilityIdAsync(int facilityId)
        {
            // This assumes there's an employee with a "Facility Admin" role linked to a facility.
            // You might need to adjust the query based on how Facility Admins are identified (e.g., a specific role, or a direct link in a Facility table).
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive
                FROM EMPLOYEE e
                INNER JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
                INNER JOIN ROLE r ON ur.ROLEID = r.ROLEID
                WHERE e.FACILITYID = :FacilityId AND r.ROLENAME = 'Facility Admin' AND e.ISACTIVE = 1"; // Assuming 'Facility Admin' role
            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<Employee>(sql, new { FacilityId = facilityId });
            }
        }

        public async Task<IEnumerable<Employee>> GetSecurityDesk1EmployeeAsync(int facilityId)
        {
            // This assumes a specific role for Security Desk 1 and potentially linked to a facility.
            // You might have multiple Security Desk 1 employees; this will return the first one found.
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive
                FROM EMPLOYEE e
                INNER JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
                INNER JOIN ROLE r ON ur.ROLEID = r.ROLEID
                WHERE e.FACILITYID = :FacilityId AND r.ROLENAME = 'Security Desk 1' AND e.ISACTIVE = 1";

            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<Employee>(sql, new { FacilityId = facilityId });
            }
        }

        public async Task<IEnumerable<Employee>> GetSecurityDesk2EmployeeAsync(int facilityId)
        {
            // Similar to Security Desk 1, assuming a specific role.
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive
                FROM EMPLOYEE e
                INNER JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
                INNER JOIN ROLE r ON ur.ROLEID = r.ROLEID
                WHERE e.FACILITYID = :FacilityId AND r.ROLENAME = 'Security Desk 2' AND e.ISACTIVE = 1";

            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<Employee>(sql, new { FacilityId = facilityId });
            }           
        }
        public async Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 4)
            {
                // Return an empty list or throw an exception if the search term is too short
                return Enumerable.Empty<Employee>();
            }

            // Convert to uppercase for case-insensitive search (if desired, based on your database collation)
            var paddedSearchTerm = $"%{searchTerm.ToUpper()}%";

            var sql = @"
                SELECT
                    SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    EMPLOYEEID AS EmployeeId,
                    NAME AS Name,
                    DESIGNATION AS Designation,
                    CONTACTINFORMATION AS ContactInformation                    
                FROM EMPLOYEE
                WHERE ISACTIVE = 1
                AND (UPPER(NAME) LIKE :SearchTerm OR UPPER(EMPLOYEEID) LIKE :SearchTerm)
                ORDER BY NAME ASC"; // Order by name for better suggestion display

            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<Employee>(sql, new { SearchTerm = paddedSearchTerm });
            }
        }
    }
}
