using Oracle.ManagedDataAccess.Client;
using System.Data;
using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Vms.Models;
using System.Transactions;


namespace VmsApi.Repositories
{
    public interface IEmployeeRepository
    {
        // Retrieves a single employee by ID, including their facility and department assignments.
        Task<Employee> GetEmployeeByIdAsync(int systemGeneratedEmployeeId);

        Task<Employee> GetEmployeeHashDetailsByEmpIdAsync(string EmployeeId);
        Task<Employee> GetEmployeeByEmpIdAsync(string empId);
        // NEW: Retrieves a list of all active employees.
        Task<IEnumerable<Employee>> GetAllEmployeesAsync();
        public Task<IEnumerable<string>> GetEmployeeRolesAsync(int employeeId);
        public Task<Token> GetValidTokenAsync(string tokenId);
        public Task<IEnumerable<string>> GetEmployeePermissionsAsync(int employeeId);
        public Task<Token> CreateTokenAsync(int employeeId);

        // Creates a new employee and their associated department assignments in a single transaction.
        Task CreateEmployeeAsync(Employee employee);

        // Updates a core employee record and their department assignments.
        Task UpdateEmployeeAsync(Employee employee, IDbTransaction transaction = null);
        Task UpdateEmployeePasswordAsync(Employee employee, IDbTransaction transaction = null);

        // Deletes an employee and all their associated records.
        Task DeleteEmployeeAsync(int systemGeneratedEmployeeId);

        Task<Employee> GetHodByDepartmentIdAsync(int departmentId); // NEW
        Task<IEnumerable<Employee>> GetFacilityAdminByFacilityIdAsync(int facilityId); // NEW
        Task<IEnumerable<Employee>> GetSecurityDesk1EmployeeAsync(int facilityId); // NEW (assuming one per facility or a general one)
        Task<IEnumerable<Employee>> GetSecurityDesk2EmployeeAsync(int facilityId);
        Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm);

        Task<IEnumerable<Employee>> GetCreatedEmployeesAsync(int creatorEmployeeId);

        Task AddUserRoleAsync(UserRole userRole, IDbTransaction transaction = null);
        Task DeleteUserRoleAsync(int employeeId, int roleId, IDbTransaction transaction = null);
        Task SetEmployeeRolesAsync(int employeeId, IEnumerable<UserRole> roleAssignments, IDbTransaction transaction = null);
        Task AddEmployeeDepartmentAsync(EmployeeDepartment employeeDepartment, IDbTransaction transaction = null);
        Task UpdateEmployeeDepartmentAsync(EmployeeDepartment employeeDepartment, IDbTransaction transaction = null);
        Task DeleteEmployeeDepartmentAsync(int employeeId, int departmentId, IDbTransaction transaction = null);
        Task SetEmployeeDepartmentsAsync(int employeeId, IEnumerable<EmployeeDepartment> departmentAssignments, IDbTransaction transaction = null);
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
                        -- PASSWORDHASH AS PasswordHash,
                        ISACTIVE AS IsActive
                    FROM EMPLOYEE
                    WHERE ISACTIVE = 1"; // Assuming only active employees are needed for dropdowns
                return await connection.QueryAsync<Employee>(sql);
            }
        }
        
        public async Task<Employee> GetEmployeeHashDetailsByEmpIdAsync(string EmployeeId)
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
        //public async Task<Employee> GetEmployeeByIdAsync(int systemGeneratedEmployeeId)
        //{
        //    var sql = @"
        //        SELECT
        //            e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
        //            e.EMPLOYEEID AS EmployeeId,
        //            e.NAME AS Name,
        //            e.DESIGNATION AS Designation,
        //            e.CONTACTINFORMATION AS ContactInformation,
        //            e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
        //            e.FACILITYID AS FacilityId,
        //            e.PASSWORDHASH AS PasswordHash,
        //            e.ISACTIVE AS IsActive,

        //            f.FACILITYID AS FacilityId,
        //            f.FACILITYNAME AS FacilityName,
        //            f.FACILITYADDRESS AS FacilityAddress,

        //            ed.EMPLOYEEID AS EmployeeId,
        //            ed.DEPARTMENTID AS DepartmentId,
        //            ed.ISHOD AS IsHod
        //        FROM EMPLOYEE e
        //        LEFT JOIN FACILITY f ON e.FACILITYID = f.FACILITYID
        //        LEFT JOIN EMPLOYEEDEPARTMENT ed ON e.SYSTEMGENERATEDEMPLOYEEID = ed.EMPLOYEEID
        //        WHERE e.SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";

        //    using (var connection = CreateConnection())
        //    {
        //        var employeeDictionary = new Dictionary<int, Employee>();

        //        await connection.QueryAsync<Employee, Facility, EmployeeDepartment, Employee>(
        //            sql,
        //            (employee, facility, employeeDepartment) =>
        //            {
        //                if (!employeeDictionary.TryGetValue(employee.SystemGeneratedEmployeeId, out var existingEmployee))
        //                {
        //                    existingEmployee = employee;
        //                    existingEmployee.Facility = facility;
        //                    employeeDictionary.Add(existingEmployee.SystemGeneratedEmployeeId, existingEmployee);
        //                }

        //                if (employeeDepartment != null && !existingEmployee.EmployeeDepartments.Any(d => d.DepartmentId == employeeDepartment.DepartmentId))
        //                {
        //                    existingEmployee.EmployeeDepartments.Add(employeeDepartment);
        //                }
        //                return existingEmployee;
        //            },
        //            new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId },
        //            splitOn: "FacilityId,EmployeeId"
        //        );

        //        return employeeDictionary.Values.FirstOrDefault();
        //    }
        //}

        //public async Task<Employee> GetEmployeeByIdAsync(int systemGeneratedEmployeeId)
        //{
        //    var sql = @"
        //        SELECT
        //            e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
        //            e.EMPLOYEEID AS EmployeeId,
        //            e.NAME AS Name,
        //            e.DESIGNATION AS Designation,
        //            e.CONTACTINFORMATION AS ContactInformation,
        //            e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
        //            e.FACILITYID AS FacilityId,
        //            e.PASSWORDHASH AS PasswordHash,
        //            e.ISACTIVE AS IsActive,

        //            f.FACILITYID AS FacilityId,
        //            f.FACILITYNAME AS FacilityName,
        //            f.FACILITYADDRESS AS FacilityAddress,

        //            ed.EMPLOYEEID AS EmployeeId,
        //            ed.DEPARTMENTID AS DepartmentId,
        //            ed.ISHOD AS IsHod,

        //            ur.ROLEID AS RoleId,
        //            r.ROLENAME AS RoleName,

        //            rp.PERMISSIONID AS PermissionId,
        //            p.PERMISSIONNAME AS PermissionName
        //        FROM EMPLOYEE e
        //        LEFT JOIN FACILITY f ON e.FACILITYID = f.FACILITYID
        //        LEFT JOIN EMPLOYEEDEPARTMENT ed ON e.SYSTEMGENERATEDEMPLOYEEID = ed.EMPLOYEEID
        //        LEFT JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
        //        LEFT JOIN ROLE r ON ur.ROLEID = r.ROLEID
        //        LEFT JOIN ROLEPERMISSION rp ON r.ROLEID = rp.ROLEID
        //        LEFT JOIN PERMISSION p ON rp.PERMISSIONID = p.PERMISSIONID
        //        WHERE e.SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";

        //    using (var connection = CreateConnection())
        //    {
        //        var employeeDictionary = new Dictionary<int, Employee>();
        //        try
        //        {

               
        //        await connection.QueryAsync<Employee, Facility, EmployeeDepartment, UserRole, Role, RolePermission, Permission, Employee>(
        //            sql,
        //            (employee, facility, employeeDepartment, userRole, role, rolePermission, permission) =>
        //            {
        //                if (!employeeDictionary.TryGetValue(employee.SystemGeneratedEmployeeId, out var existingEmployee))
        //                {
        //                    existingEmployee = employee;
        //                    existingEmployee.Facility = facility;
        //                    existingEmployee.EmployeeDepartments = new List<EmployeeDepartment>();
        //                    existingEmployee.Roles = new List<string>(); // Initialize Roles list
        //                    existingEmployee.Permissions = new List<string>(); // Initialize Permissions list
        //                    employeeDictionary.Add(existingEmployee.SystemGeneratedEmployeeId, existingEmployee);
        //                }

        //                if (employeeDepartment != null && !existingEmployee.EmployeeDepartments.Any(d => d.DepartmentId == employeeDepartment.DepartmentId))
        //                {
        //                    existingEmployee.EmployeeDepartments.Add(employeeDepartment);
        //                }

        //                // Populate roles (from UserRole and Role)
        //                if (role != null && !existingEmployee.Roles.Contains(role.RoleName))
        //                {
        //                    existingEmployee.Roles.Add(role.RoleName);
        //                }

        //                // Populate permissions (from RolePermission and Permission)
        //                if (permission != null && !existingEmployee.Permissions.Contains(permission.PermissionName))
        //                {
        //                    existingEmployee.Permissions.Add(permission.PermissionName);
        //                }

        //                return existingEmployee;
        //            },
        //            new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId },
        //            splitOn: "FacilityId,EmployeeId,RoleId,RoleId,PermissionId"
        //        );

        //        return employeeDictionary.Values.FirstOrDefault();
        //        }
        //        catch (Exception ex)
        //        {

        //            throw;
        //        }
        //    }
        //}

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
                -- e.PASSWORDHASH AS PasswordHash,
                e.ISACTIVE AS IsActive,

                f.FACILITYID AS FacilityId,           -- Split for Facility
                f.FACILITYNAME AS FacilityName,
                f.FACILITYADDRESS AS FacilityAddress,

                ed.EMPLOYEEID AS EmployeeId,          -- Split for EmployeeDepartment
                ed.DEPARTMENTID AS DepartmentId,
                ed.ISHOD AS IsHod,

                ur.ROLEID AS RoleId,                  -- Split for UserRole
                -- No need to select ur.EmployeeId as it's already in the main Employee object
                
                r.ROLEID AS RoleId_Role,              -- Explicit alias for Role's RoleId to avoid ambiguity with UserRole's RoleId
                r.ROLENAME AS RoleName,               -- Split for Role
                
                rp.PERMISSIONID AS PermissionId,      -- Split for RolePermission
                -- No need to select rp.RoleId as it's already in the Role object
                
                p.PERMISSIONID AS PermissionId_Permission, -- Explicit alias for Permission's PermissionId
                p.PERMISSIONNAME AS PermissionName    -- Split for Permission
            FROM EMPLOYEE e
            LEFT JOIN FACILITY f ON e.FACILITYID = f.FACILITYID
            LEFT JOIN EMPLOYEEDEPARTMENT ed ON e.SYSTEMGENERATEDEMPLOYEEID = ed.EMPLOYEEID
            LEFT JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
            LEFT JOIN ROLE r ON ur.ROLEID = r.ROLEID
            LEFT JOIN ROLEPERMISSION rp ON r.ROLEID = rp.ROLEID
            LEFT JOIN PERMISSION p ON rp.PERMISSIONID = p.PERMISSIONID
            WHERE e.SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";

            using (var connection = CreateConnection())
            {
                var employeeDictionary = new Dictionary<int, Employee>();
                try
                {
                    await connection.QueryAsync<Employee, Facility, EmployeeDepartment, UserRole, Role, RolePermission, Permission, Employee>(
                        sql,
                        (employee, facility, employeeDepartment, userRole, role, rolePermission, permission) =>
                        {
                            if (!employeeDictionary.TryGetValue(employee.SystemGeneratedEmployeeId, out var existingEmployee))
                            {
                                existingEmployee = employee;
                                // Initialize collections if they haven't been already
                                existingEmployee.EmployeeDepartments = new List<EmployeeDepartment>();
                                existingEmployee.Roles = new List<string>();
                                existingEmployee.Permissions = new List<string>();
                                employeeDictionary.Add(existingEmployee.SystemGeneratedEmployeeId, existingEmployee);
                            }

                            // Assign facility
                            if (facility != null)
                            {
                                existingEmployee.Facility = facility; // Assuming Facility is a single object, not a list
                            }

                            // Add unique employee departments
                            if (employeeDepartment != null && !existingEmployee.EmployeeDepartments.Any(d => d.DepartmentId == employeeDepartment.DepartmentId))
                            {
                                existingEmployee.EmployeeDepartments.Add(employeeDepartment);
                            }

                            // Populate roles (from UserRole and Role) - adding RoleName string
                            // Note: If you want the full Role object, you'd add 'role' to a List<Role>
                            if (role != null && !existingEmployee.Roles.Contains(role.RoleName))
                            {
                                existingEmployee.Roles.Add(role.RoleName);
                            }

                            // Populate permissions (from RolePermission and Permission) - adding PermissionName string
                            // Note: If you want the full Permission object, you'd add 'permission' to a List<Permission>
                            if (permission != null && !existingEmployee.Permissions.Contains(permission.PermissionName))
                            {
                                existingEmployee.Permissions.Add(permission.PermissionName);
                            }

                            return existingEmployee;
                        },
                        new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId },
                        // Corrected splitOn string based on the SQL aliases and Dapper's type order
                        splitOn: "FacilityId,EmployeeId,RoleId,RoleId_Role,PermissionId,PermissionId_Permission"
                    );

                    return employeeDictionary.Values.FirstOrDefault();
                }
                catch (System.Exception ex)
                {
                    // Log the exception for debugging
                    System.Console.WriteLine($"Error in GetEmployeeByIdAsync: {ex.Message}");
                    throw;
                }
            }
        }

        public async Task<Employee> GetEmployeeByEmpIdAsync(string empId)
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
                -- e.PASSWORDHASH AS PasswordHash,
                e.ISACTIVE AS IsActive,

                f.FACILITYID AS FacilityId,           -- Split for Facility
                f.FACILITYNAME AS FacilityName,
                f.FACILITYADDRESS AS FacilityAddress,

                ed.EMPLOYEEID AS EmployeeId,          -- Split for EmployeeDepartment
                ed.DEPARTMENTID AS DepartmentId,
                ed.ISHOD AS IsHod,

                ur.ROLEID AS RoleId,                  -- Split for UserRole
                -- No need to select ur.EmployeeId as it's already in the main Employee object
                
                r.ROLEID AS RoleId_Role,              -- Explicit alias for Role's RoleId to avoid ambiguity with UserRole's RoleId
                r.ROLENAME AS RoleName,               -- Split for Role
                
                rp.PERMISSIONID AS PermissionId,      -- Split for RolePermission
                -- No need to select rp.RoleId as it's already in the Role object
                
                p.PERMISSIONID AS PermissionId_Permission, -- Explicit alias for Permission's PermissionId
                p.PERMISSIONNAME AS PermissionName    -- Split for Permission
            FROM EMPLOYEE e
            LEFT JOIN FACILITY f ON e.FACILITYID = f.FACILITYID
            LEFT JOIN EMPLOYEEDEPARTMENT ed ON e.SYSTEMGENERATEDEMPLOYEEID = ed.EMPLOYEEID
            LEFT JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
            LEFT JOIN ROLE r ON ur.ROLEID = r.ROLEID
            LEFT JOIN ROLEPERMISSION rp ON r.ROLEID = rp.ROLEID
            LEFT JOIN PERMISSION p ON rp.PERMISSIONID = p.PERMISSIONID
            WHERE e.EMPLOYEEID = :EMPID";

            using (var connection = CreateConnection())
            {
                var employeeDictionary = new Dictionary<int, Employee>();
                try
                {
                    await connection.QueryAsync<Employee, Facility, EmployeeDepartment, UserRole, Role, RolePermission, Permission, Employee>(
                        sql,
                        (employee, facility, employeeDepartment, userRole, role, rolePermission, permission) =>
                        {
                            if (!employeeDictionary.TryGetValue(employee.SystemGeneratedEmployeeId, out var existingEmployee))
                            {
                                existingEmployee = employee;
                                // Initialize collections if they haven't been already
                                existingEmployee.EmployeeDepartments = new List<EmployeeDepartment>();
                                existingEmployee.Roles = new List<string>();
                                existingEmployee.Permissions = new List<string>();
                                employeeDictionary.Add(existingEmployee.SystemGeneratedEmployeeId, existingEmployee);
                            }

                            // Assign facility
                            if (facility != null)
                            {
                                existingEmployee.Facility = facility; // Assuming Facility is a single object, not a list
                            }

                            // Add unique employee departments
                            if (employeeDepartment != null && !existingEmployee.EmployeeDepartments.Any(d => d.DepartmentId == employeeDepartment.DepartmentId))
                            {
                                existingEmployee.EmployeeDepartments.Add(employeeDepartment);
                            }

                            // Populate roles (from UserRole and Role) - adding RoleName string
                            // Note: If you want the full Role object, you'd add 'role' to a List<Role>
                            if (role != null && !existingEmployee.Roles.Contains(role.RoleName))
                            {
                                existingEmployee.Roles.Add(role.RoleName);
                            }

                            // Populate permissions (from RolePermission and Permission) - adding PermissionName string
                            // Note: If you want the full Permission object, you'd add 'permission' to a List<Permission>
                            if (permission != null && !existingEmployee.Permissions.Contains(permission.PermissionName))
                            {
                                existingEmployee.Permissions.Add(permission.PermissionName);
                            }

                            return existingEmployee;
                        },
                        new { EMPID = empId },
                        // Corrected splitOn string based on the SQL aliases and Dapper's type order
                        splitOn: "FacilityId,EmployeeId,RoleId,RoleId_Role,PermissionId,PermissionId_Permission"
                    );

                    return employeeDictionary.Values.FirstOrDefault();
                }
                catch (System.Exception ex)
                {
                    // Log the exception for debugging
                    System.Console.WriteLine($"Error in GetEmployeeByEmpIdAsync: {ex.Message}");
                    throw;
                }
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

                        var sql = @"
                         INSERT INTO EMPLOYEE (
                                                SYSTEMGENERATEDEMPLOYEEID, EMPLOYEEID, NAME, DESIGNATION,
                                                CONTACTINFORMATION, ALTERNATECONTACTINFORMATION, FACILITYID,
                                                PASSWORDHASH, ISACTIVE
                                            ) VALUES (
                                                seq_employee_id.NEXTVAL, :EmployeeId, :Name, :Designation,
                                                :ContactInformation, :AlternateContactInformation, :FacilityId,
                                                :PasswordHash, :IsActive
                                            )
                         RETURNING SYSTEMGENERATEDEMPLOYEEID INTO :newId";

                        // Create a DynamicParameters object to handle the output parameter
                        var parameters = new DynamicParameters(employee);
                        parameters.Add(":newId", dbType: DbType.Int32, direction: ParameterDirection.Output);
                        parameters.Add(":IsActive", employee.IsActive ? 1 : 0, dbType: DbType.Int32);

                        // Use ExecuteAsync with the output parameter
                        await connection.ExecuteAsync(sql, parameters, transaction: transaction);

                        // The new ID is retrieved from the output parameter
                        var employeeId = parameters.Get<int>(":newId");
                        employee.SystemGeneratedEmployeeId = employeeId;                    

                        // Insert EmployeeDepartment records
                        if (employee.EmployeeDepartments != null)
                        {
                            foreach (var dept in employee.EmployeeDepartments)
                            {
                                dept.EmployeeId = employeeId;
                                await AddEmployeeDepartmentAsync(dept, transaction);
                            }
                        }

                        // Insert UserRole records
                        if (employee.Roles != null) // Assuming Roles property directly holds role names for initial assignment
                        {
                            // You would need to fetch RoleIds based on RoleNames here if that's how it's provided in the Employee model.
                            // For simplicity, let's assume the Employee.UserRoles property is populated with actual UserRole objects if used for initial creation.
                            // Or, the service layer maps role names/ids from the DTO to UserRole objects.
                            // Given the Employee model has List<string> Roles, we need a mapping here or in the service.
                            // Let's assume the service provides UserRole objects.
                            // For now, let's assume the Employee.UserRoles list exists and is populated.
                            if (employee.Roles != null)
                            {
                                foreach (var userRole in employee.UserRoles)
                                {
                                    userRole.EmployeeId = employeeId;
                                    await AddUserRoleAsync(userRole, transaction);
                                }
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
        public async Task UpdateEmployeePasswordAsync(Employee employee, IDbTransaction transaction = null)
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
                var updateEmployeeSql = @"
                    UPDATE EMPLOYEE
                    SET                        
                        PASSWORDHASH = :PasswordHash                      
                    WHERE
                        SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";
                         
                await connection.ExecuteAsync(updateEmployeeSql, employee, transaction: transaction);                

            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }
        /// <summary>
        /// Updates the core fields of an existing employee and their department assignments.
        /// It uses a "delete and insert" approach for the relationships contained in the navigation property.
        /// </summary>
        public async Task UpdateEmployeeAsync(Employee employee, IDbTransaction transaction = null)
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


                var parameters = new DynamicParameters(employee);               
                parameters.Add(":IsActive", employee.IsActive ? 1 : 0, dbType: DbType.Int32);

                await connection.ExecuteAsync(updateEmployeeSql, parameters, transaction: transaction);

                // Update EmployeeDepartment records (delete all then re-insert)
                var deleteDeptsSql = "DELETE FROM EMPLOYEEDEPARTMENT WHERE EMPLOYEEID = :SystemGeneratedEmployeeId";
                await connection.ExecuteAsync(deleteDeptsSql, new { SystemGeneratedEmployeeId = employee.SystemGeneratedEmployeeId }, transaction: transaction);
                if (employee.EmployeeDepartments != null)
                {
                    foreach (var dept in employee.EmployeeDepartments)
                    {
                        dept.EmployeeId = employee.SystemGeneratedEmployeeId;
                        await AddEmployeeDepartmentAsync(dept, transaction);
                    }
                }

                // Update UserRole records (delete all then re-insert)
                var deleteRolesSql = "DELETE FROM USERROLE WHERE EMPLOYEEID = :SystemGeneratedEmployeeId";
                await connection.ExecuteAsync(deleteRolesSql, new { SystemGeneratedEmployeeId = employee.SystemGeneratedEmployeeId }, transaction: transaction);
                if (employee.UserRoles != null)
                {
                    foreach (var userRole in employee.UserRoles)
                    {
                        userRole.EmployeeId = employee.SystemGeneratedEmployeeId;
                        await AddUserRoleAsync(userRole, transaction);
                    }
                }

            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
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
                        //var deleteDeptsSql = "DELETE FROM EMPLOYEEDEPARTMENT WHERE EMPLOYEEID = :SystemGeneratedEmployeeId";
                        //await connection.ExecuteAsync(deleteDeptsSql, new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId }, transaction: transaction);

                        //var deleteEmployeeSql = "DELETE FROM EMPLOYEE WHERE SYSTEMGENERATEDEMPLOYEEID = :SystemGeneratedEmployeeId";
                        //await connection.ExecuteAsync(deleteEmployeeSql, new { SystemGeneratedEmployeeId = systemGeneratedEmployeeId }, transaction: transaction);

                        //transaction.Commit();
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
            //var sql = @"
            //    SELECT
            //        SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
            //        EMPLOYEEID AS EmployeeId,
            //        NAME AS Name,
            //        DESIGNATION AS Designation,
            //        CONTACTINFORMATION AS ContactInformation,
            //        ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
            //        FACILITYID AS FacilityId,
            //        PASSWORDHASH AS PasswordHash,
            //        ISACTIVE AS IsActive,
            //        DEPARTMENTID AS DepartmentId,
            //        IS_HOD AS IsHod,
            //        ROLE AS Role
            //    FROM EMPLOYEE
            //    WHERE DEPARTMENTID = :DepartmentId AND IS_HOD = 1"; // Assuming IS_HOD column
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    -- e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive
                FROM EMPLOYEE e
                INNER JOIN EMPLOYEEDEPARTMENT ed ON e.SYSTEMGENERATEDEMPLOYEEID = ed.EMPLOYEEID
                WHERE ed.DEPARTMENTID = :DepartmentId AND ed.ISHOD = 1 AND e.ISACTIVE = 1";
            using (var connection = CreateConnection())
            {
                return await connection.QuerySingleOrDefaultAsync<Employee>(sql, new { DepartmentId = departmentId });
            }
        }

        public async Task<IEnumerable<Employee>> GetFacilityAdminByFacilityIdAsync(int facilityId)
        {
            // This assumes there's an employee with a "Facility Admin" role linked to a facility.
            // You might need to adjust the query based on how Facility Admins are identified (e.g., a specific role, or a direct link in a Facility table).
            //var sql = @"
            //    SELECT
            //        e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
            //        e.EMPLOYEEID AS EmployeeId,
            //        e.NAME AS Name,
            //        e.DESIGNATION AS Designation,
            //        e.CONTACTINFORMATION AS ContactInformation,
            //        e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
            //        e.FACILITYID AS FacilityId,
            //        e.PASSWORDHASH AS PasswordHash,
            //        e.ISACTIVE AS IsActive
            //    FROM EMPLOYEE e
            //    INNER JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
            //    INNER JOIN ROLE r ON ur.ROLEID = r.ROLEID
            //    WHERE e.FACILITYID = :FacilityId AND r.ROLENAME = 'Facility Admin' AND e.ISACTIVE = 1"; // Assuming 'Facility Admin' role
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    -- e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive
                FROM EMPLOYEE e
                INNER JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
                INNER JOIN ROLE r ON ur.ROLEID = r.ROLEID
                WHERE e.FACILITYID = :FacilityId AND r.ROLENAME = 'Facility Admin' AND e.ISACTIVE = 1";
            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<Employee>(sql, new { FacilityId = facilityId });
            }
        }

        public async Task<IEnumerable<Employee>> GetSecurityDesk1EmployeeAsync(int facilityId)
        {
            // This assumes a specific role for Security Desk 1 and potentially linked to a facility.
            // You might have multiple Security Desk 1 employees; this will return the first one found.
            //var sql = @"
            //    SELECT
            //        e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
            //        e.EMPLOYEEID AS EmployeeId,
            //        e.NAME AS Name,
            //        e.DESIGNATION AS Designation,
            //        e.CONTACTINFORMATION AS ContactInformation,
            //        e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
            //        e.FACILITYID AS FacilityId,
            //        e.PASSWORDHASH AS PasswordHash,
            //        e.ISACTIVE AS IsActive
            //    FROM EMPLOYEE e
            //    INNER JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
            //    INNER JOIN ROLE r ON ur.ROLEID = r.ROLEID
            //    WHERE e.FACILITYID = :FacilityId AND r.ROLENAME = 'Security Desk 1' AND e.ISACTIVE = 1";
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    -- e.PASSWORDHASH AS PasswordHash,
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
            //var sql = @"
            //    SELECT
            //        e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
            //        e.EMPLOYEEID AS EmployeeId,
            //        e.NAME AS Name,
            //        e.DESIGNATION AS Designation,
            //        e.CONTACTINFORMATION AS ContactInformation,
            //        e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
            //        e.FACILITYID AS FacilityId,
            //        e.PASSWORDHASH AS PasswordHash,
            //        e.ISACTIVE AS IsActive
            //    FROM EMPLOYEE e
            //    INNER JOIN USERROLE ur ON e.SYSTEMGENERATEDEMPLOYEEID = ur.EMPLOYEEID
            //    INNER JOIN ROLE r ON ur.ROLEID = r.ROLEID
            //    WHERE e.FACILITYID = :FacilityId AND r.ROLENAME = 'Security Desk 2' AND e.ISACTIVE = 1";
            var sql = @"
                SELECT
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    -- e.PASSWORDHASH AS PasswordHash,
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
        /// <summary>
        /// Adds a single EmployeeDepartment record.
        /// </summary>
        public async Task AddEmployeeDepartmentAsync(EmployeeDepartment employeeDepartment, IDbTransaction transaction = null)
        {
            var sql = @"
                INSERT INTO EMPLOYEEDEPARTMENT (EMPLOYEEID, DEPARTMENTID, ISHOD)
                VALUES (:EmployeeId, :DepartmentId, :IsHod)";

            var parameters = new DynamicParameters(employeeDepartment);         
            parameters.Add(":IsHod", employeeDepartment.IsHod ? 1 : 0, dbType: DbType.Int32);

            await transaction.Connection.ExecuteAsync(sql, parameters, transaction: transaction);            
        }

        /// <summary>
        /// Updates a single EmployeeDepartment record.
        /// </summary>
        public async Task UpdateEmployeeDepartmentAsync(EmployeeDepartment employeeDepartment, IDbTransaction transaction = null)
        {
            var sql = @"
                UPDATE EMPLOYEEDEPARTMENT
                SET ISHOD = :IsHod
                WHERE EMPLOYEEID = :EmployeeId AND DEPARTMENTID = :DepartmentId";
        
                await transaction.Connection.ExecuteAsync(sql, employeeDepartment, transaction: transaction);
        }

        /// <summary>
        /// Deletes a single EmployeeDepartment record.
        /// </summary>
        public async Task DeleteEmployeeDepartmentAsync(int employeeId, int departmentId, IDbTransaction transaction = null)
        {
            var sql = "DELETE FROM EMPLOYEEDEPARTMENT WHERE EMPLOYEEID = :EmployeeId AND DEPARTMENTID = :DepartmentId";
           
            await transaction.Connection.ExecuteAsync(sql, new { EmployeeId = employeeId, DepartmentId = departmentId }, transaction: transaction);
                     
        }

        /// <summary>
        /// Sets all department assignments for a given employee. This method will delete all existing assignments
        /// for the employee and then insert the new ones.
        /// </summary>
        public async Task SetEmployeeDepartmentsAsync(int employeeId, IEnumerable<EmployeeDepartment> departmentAssignments, IDbTransaction transaction = null)
        {
            var deleteSql = "DELETE FROM EMPLOYEEDEPARTMENT WHERE EMPLOYEEID = :EmployeeId";
            await transaction.Connection.ExecuteAsync(deleteSql, new { EmployeeId = employeeId }, transaction: transaction);

            // Insert new assignments
            if (departmentAssignments != null)
            {
                foreach (var assignment in departmentAssignments)
                {
                    assignment.EmployeeId = employeeId; // Ensure correct EmployeeId is set
                    await AddEmployeeDepartmentAsync(assignment, transaction);
                }
            }
        }       

        // --- New methods for managing UserRole relationships ---

        /// <summary>
        /// Adds a single UserRole record.
        /// </summary>
        public async Task AddUserRoleAsync(UserRole userRole, IDbTransaction transaction = null)
        {
            var sql = @"
                INSERT INTO USERROLE (EMPLOYEEID, ROLEID)
                VALUES (:EmployeeId, :RoleId)";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, userRole, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }

        /// <summary>
        /// Deletes a single UserRole record.
        /// </summary>
        public async Task DeleteUserRoleAsync(int employeeId, int roleId, IDbTransaction transaction = null)
        {
            var sql = "DELETE FROM USERROLE WHERE EMPLOYEEID = :EmployeeId AND ROLEID = :RoleId";

            IDbConnection connection = transaction?.Connection ?? CreateConnection();
            bool wasConnectionOpenedHere = false;
            if (transaction == null && connection.State != ConnectionState.Open)
            {
                connection.Open();
                wasConnectionOpenedHere = true;
            }

            try
            {
                await connection.ExecuteAsync(sql, new { EmployeeId = employeeId, RoleId = roleId }, transaction: transaction);
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }        

        /// <summary>
        /// Sets all role assignments for a given employee. This method will delete all existing assignments
        /// for the employee and then insert the new ones.
        /// </summary>
        public async Task SetEmployeeRolesAsync(int employeeId, IEnumerable<UserRole> roleAssignments, IDbTransaction transaction = null)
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
                var deleteSql = "DELETE FROM USERROLE WHERE EMPLOYEEID = :EmployeeId";
                await connection.ExecuteAsync(deleteSql, new { EmployeeId = employeeId }, transaction: transaction);


                // Insert new assignments
                if (roleAssignments != null)
                {
                    foreach (var assignment in roleAssignments)
                    {
                        assignment.EmployeeId = employeeId; // Ensure correct EmployeeId is set
                        await AddUserRoleAsync(assignment, transaction);                                             
                    }
                }
            }
            finally
            {
                if (wasConnectionOpenedHere) connection.Close();
            }
        }
        public async Task<IEnumerable<Employee>> GetCreatedEmployeesAsync(int currentEmployeeId)
        {
            var sql = @"
        SELECT EMPLOYEE.*
        FROM EMPLOYEE JOIN
        USERROLE ON USERROLE.EMPLOYEEID=EMPLOYEE.SYSTEMGENERATEDEMPLOYEEID
        WHERE EMPLOYEE.FACILITYID = (
            SELECT FACILITYID 
            FROM EMPLOYEE 
            WHERE SYSTEMGENERATEDEMPLOYEEID = :CurrentEmployeeId
        )
        AND USERROLE.ROLEID <> 6
        AND EMPLOYEE.SYSTEMGENERATEDEMPLOYEEID != :CurrentEmployeeId
        ORDER BY SYSTEMGENERATEDEMPLOYEEID ";

        //    SELECT *
        //FROM EMPLOYEE
        //WHERE FACILITYID = (
        //    SELECT FACILITYID
        //    FROM EMPLOYEE
        //    WHERE SYSTEMGENERATEDEMPLOYEEID = :CurrentEmployeeId
        //)
        //AND SYSTEMGENERATEDEMPLOYEEID != :CurrentEmployeeId
        //ORDER BY SYSTEMGENERATEDEMPLOYEEID

            using (var connection = CreateConnection())
            {
                var employees = await connection.QueryAsync<Employee>(sql, new { CurrentEmployeeId = currentEmployeeId });
                return employees.ToList();
            }
        }





    }
}
