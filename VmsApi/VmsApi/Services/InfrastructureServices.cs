using Dapper;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Vms.Models;
using Vms.Models.DTO;
using VmsApi.Repositories; 
//using BCrypt.Net; // For password hashing (install BCrypt.Net-Next package)

namespace VmsApi.Services
{
    // --- Base Service Class for common DB connection logic ---
    public abstract class BaseService
    {
        protected readonly string _connectionString;

        public BaseService(string connectionString)
        {
            _connectionString = connectionString;
        }

        protected IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        protected async Task WithTransactionAsync(Func<IDbConnection, IDbTransaction, Task> operation)
        {
            using (IDbConnection connection = CreateConnection())
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await operation(connection, transaction);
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

        protected async Task<T> WithTransactionAsync<T>(Func<IDbConnection, IDbTransaction, Task<T>> operation)
        {
            using (IDbConnection connection = CreateConnection())
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        T result = await operation(connection, transaction);
                        transaction.Commit();
                        return result;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }


    // --- Facility Service Implementation ---
    public class FacilityService : BaseService, IFacilityService
    {
        private readonly IFacilityRepository _facilityRepository;

        public FacilityService(string connectionString, IFacilityRepository facilityRepository)
            : base(connectionString)
        {
            _facilityRepository = facilityRepository;
        }

        public async Task<FacilityDetailsDto> GetFacilityByIdAsync(int facilityId)
        {
            var facility = await _facilityRepository.GetFacilityByIdAsync(facilityId);
            if (facility == null) return null;

            return new FacilityDetailsDto
            {
                FacilityId = facility.FacilityId,
                FacilityName = facility.FacilityName,
                FacilityAddress = facility.FacilityAddress
            };
        }

        public async Task<IEnumerable<FacilityDetailsDto>> GetAllFacilitiesAsync()
        {
            var facilities = await _facilityRepository.GetAllFacilitiesAsync();
            return facilities.Select(f => new FacilityDetailsDto
            {
                FacilityId = f.FacilityId,
                FacilityName = f.FacilityName,
                FacilityAddress = f.FacilityAddress
            }).ToList();
        }

        public async Task<FacilityDetailsDto> CreateFacilityAsync(FacilityCreateDto facilityDto)
        {
            var newFacility = new Facility
            {
                FacilityName = facilityDto.FacilityName,
                FacilityAddress = facilityDto.FacilityAddress
            };

            await _facilityRepository.CreateFacilityAsync(newFacility);           

            // Retrieve the newly created facility to return comprehensive details
            var createdFacility = await _facilityRepository.GetFacilityByIdAsync(101111); // 101111 need to replace
            return new FacilityDetailsDto
            {
                FacilityId = createdFacility.FacilityId,
                FacilityName = createdFacility.FacilityName,
                FacilityAddress = createdFacility.FacilityAddress
            };
        }

        public async Task UpdateFacilityAsync(int facilityId, FacilityUpdateDto facilityDto)
        {
            var existingFacility = await _facilityRepository.GetFacilityByIdAsync(facilityId);
            if (existingFacility == null)
            {
                throw new ApplicationException($"Facility with ID {facilityId} not found.");
            }

            existingFacility.FacilityName = facilityDto.FacilityName;
            existingFacility.FacilityAddress = facilityDto.FacilityAddress;

            await _facilityRepository.UpdateFacilityAsync(existingFacility);
        }

        public async Task DeleteFacilityAsync(int facilityId)
        {
            var existingFacility = await _facilityRepository.GetFacilityByIdAsync(facilityId);
            if (existingFacility == null)
            {
                throw new ApplicationException($"Facility with ID {facilityId} not found.");
            }

            // Add business logic: Check if any employees are associated with this facility.
            // If so, either prevent deletion or reassign employees.
            // For now, assuming cascade delete or no associated employees needed to proceed.
            // A repository method like `_employeeRepository.GetEmployeesByFacilityIdAsync(facilityId)` would be useful here.

            await WithTransactionAsync(async (conn, trans) =>
            {
                // In a real scenario, you'd likely want to ensure no employees are linked,
                // or handle the deletion/reassignment of linked employees.
                // For simplicity, directly deleting here.
                await _facilityRepository.DeleteFacilityAsync(facilityId);
            });
        }
    }

    // --- Department Service Implementation ---
    public class DepartmentService : BaseService, IDepartmentService
    {
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IEmployeeRepository _employeeRepository; // Needed for HOD checks

        public DepartmentService(string connectionString, IDepartmentRepository departmentRepository, IEmployeeRepository employeeRepository)
            : base(connectionString)
        {
            _departmentRepository = departmentRepository;
            _employeeRepository = employeeRepository;
        }

        public async Task<DepartmentDetailsDto> GetDepartmentByIdAsync(int departmentId)
        {
            var department = await _departmentRepository.GetDepartmentByIdAsync(departmentId);
            if (department == null) return null;

            return new DepartmentDetailsDto
            {
                DepartmentId = department.DepartmentId,
                DepartmentName = department.DepartmentName,
                HodEmployeeId = department.HodEmployeeId,
                HodEmployeeName = department.HodEmployee?.Name // Null-conditional for safety
            };
        }

        public async Task<IEnumerable<DepartmentDetailsDto>> GetAllDepartmentsAsync()
        {
            var departments = await _departmentRepository.GetAllDepartmentsAsync();
            return departments.Select(d => new DepartmentDetailsDto
            {
                DepartmentId = d.DepartmentId,
                DepartmentName = d.DepartmentName,
                HodEmployeeId = d.HodEmployeeId,
                HodEmployeeName = d.HodEmployee?.Name
            }).ToList();
        }

        public async Task<DepartmentDetailsDto> CreateDepartmentAsync(DepartmentCreateDto departmentDto)
        {
            // Validate HOD if provided
            if (departmentDto.HodEmployeeId.HasValue)
            {
                var hodEmployee = await _employeeRepository.GetEmployeeByIdAsync(departmentDto.HodEmployeeId.Value);
                if (hodEmployee == null)
                {
                    throw new ApplicationException($"HOD Employee with ID {departmentDto.HodEmployeeId.Value} not found.");
                }
                // Optional: Check if the employee is already HOD of another department, or has permissions to be HOD etc.
            }

            var newDepartment = new Department
            {
                DepartmentName = departmentDto.DepartmentName,
                HodEmployeeId = departmentDto.HodEmployeeId
            };

            var newDepartmentId = await WithTransactionAsync(async (conn, trans) =>
            {
                return await _departmentRepository.CreateDepartmentAsync(newDepartment, trans);
            });

            var createdDepartment = await _departmentRepository.GetDepartmentByIdAsync(newDepartmentId);
            return new DepartmentDetailsDto
            {
                DepartmentId = createdDepartment.DepartmentId,
                DepartmentName = createdDepartment.DepartmentName,
                HodEmployeeId = createdDepartment.HodEmployeeId,
                HodEmployeeName = createdDepartment.HodEmployee?.Name
            };
        }

        public async Task UpdateDepartmentAsync(int departmentId, DepartmentUpdateDto departmentDto)
        {
            var existingDepartment = await _departmentRepository.GetDepartmentByIdAsync(departmentId);
            if (existingDepartment == null)
            {
                throw new ApplicationException($"Department with ID {departmentId} not found.");
            }

            // Validate HOD if provided
            if (departmentDto.HodEmployeeId.HasValue)
            {
                var hodEmployee = await _employeeRepository.GetEmployeeByIdAsync(departmentDto.HodEmployeeId.Value);
                if (hodEmployee == null)
                {
                    throw new ApplicationException($"HOD Employee with ID {departmentDto.HodEmployeeId.Value} not found.");
                }
            }
            else if (departmentDto.HodEmployeeId == null && existingDepartment.HodEmployeeId.HasValue)
            {
                // If DTO sets HOD to null, and existing had HOD, it means removing HOD.
                // This logic might be better handled by a specific RemoveDepartmentHodAsync call.
            }

            existingDepartment.DepartmentName = departmentDto.DepartmentName;
            existingDepartment.HodEmployeeId = departmentDto.HodEmployeeId; // Direct assignment

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _departmentRepository.UpdateDepartmentAsync(existingDepartment, trans);
            });
        }

        public async Task DeleteDepartmentAsync(int departmentId)
        {
            var existingDepartment = await _departmentRepository.GetDepartmentByIdAsync(departmentId);
            if (existingDepartment == null)
            {
                throw new ApplicationException($"Department with ID {departmentId} not found.");
            }

            // Business logic: Check for employees assigned to this department.
            // Requires a method in EmployeeRepository like GetEmployeesByDepartmentIdAsync.
            // If employees exist, prevent deletion or reassign them.

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _departmentRepository.DeleteDepartmentAsync(departmentId, trans);
            });
        }

        public async Task SetDepartmentHodAsync(int departmentId, int employeeId)
        {
            var department = await _departmentRepository.GetDepartmentByIdAsync(departmentId);
            if (department == null)
            {
                throw new ApplicationException($"Department with ID {departmentId} not found.");
            }

            var employee = await _employeeRepository.GetEmployeeByIdAsync(employeeId);
            if (employee == null)
            {
                throw new ApplicationException($"Employee with ID {employeeId} not found.");
            }

            // Optional: Ensure the employee is part of this department (via EmployeeDepartment table)
            // or has the necessary role/permissions to be an HOD.

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _departmentRepository.SetHodForDepartmentAsync(departmentId, employeeId, trans);

                // IMPORTANT: Also update the EmployeeDepartment entry for this employee to set IsHod = true
                // And ensure any previous HOD for this department has their IsHod = false.
                // This makes the EmployeeDepartment record authoritative for an employee's HOD status.
                var currentHod = await _employeeRepository.GetHodByDepartmentIdAsync(departmentId);
                if (currentHod != null && currentHod.SystemGeneratedEmployeeId != employeeId)
                {
                    var oldHodDeptAssignment = currentHod.EmployeeDepartments.FirstOrDefault(ed => ed.DepartmentId == departmentId && ed.IsHod);
                    if (oldHodDeptAssignment != null)
                    {
                        oldHodDeptAssignment.IsHod = false;
                        await _employeeRepository.UpdateEmployeeDepartmentAsync(oldHodDeptAssignment, trans);
                    }
                }

                var newHodDeptAssignment = employee.EmployeeDepartments.FirstOrDefault(ed => ed.DepartmentId == departmentId);
                if (newHodDeptAssignment == null)
                {
                    // If employee is not yet assigned to the department, add them and make them HOD
                    await _employeeRepository.AddEmployeeDepartmentAsync(new EmployeeDepartment
                    {
                        EmployeeId = employeeId,
                        DepartmentId = departmentId,
                        IsHod = true
                    }, trans);
                }
                else if (!newHodDeptAssignment.IsHod)
                {
                    // If employee is assigned but not HOD, update them
                    newHodDeptAssignment.IsHod = true;
                    await _employeeRepository.UpdateEmployeeDepartmentAsync(newHodDeptAssignment, trans);
                }
            });
        }

        public async Task RemoveDepartmentHodAsync(int departmentId)
        {
            var department = await _departmentRepository.GetDepartmentByIdAsync(departmentId);
            if (department == null)
            {
                throw new ApplicationException($"Department with ID {departmentId} not found.");
            }

            if (!department.HodEmployeeId.HasValue)
            {
                // No HOD to remove
                return;
            }

            await WithTransactionAsync(async (conn, trans) =>
            {
                // Remove HOD from Department table
                await _departmentRepository.RemoveHodForDepartmentAsync(departmentId, trans);

                // Update the EmployeeDepartment entry for the former HOD to set IsHod = false
                var formerHod = await _employeeRepository.GetEmployeeByIdAsync(department.HodEmployeeId.Value);
                var formerHodDeptAssignment = formerHod?.EmployeeDepartments.FirstOrDefault(ed => ed.DepartmentId == departmentId && ed.IsHod);
                if (formerHodDeptAssignment != null)
                {
                    formerHodDeptAssignment.IsHod = false;
                    await _employeeRepository.UpdateEmployeeDepartmentAsync(formerHodDeptAssignment, trans);
                }
            });
        }
    }

    // --- Employee Management Service Implementation ---
    public class EmployeeManagementService : BaseService, IEmployeeManagementService
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IFacilityRepository _facilityRepository; // To validate facility ID

        public EmployeeManagementService(string connectionString,
                                         IEmployeeRepository employeeRepository,
                                         IRoleRepository roleRepository,
                                         IDepartmentRepository departmentRepository,
                                         IFacilityRepository facilityRepository)
            : base(connectionString)
        {
            _employeeRepository = employeeRepository;
            _roleRepository = roleRepository;
            _departmentRepository = departmentRepository;
            _facilityRepository = facilityRepository;
        }

        public async Task<EmployeeDetailsDto> GetEmployeeByIdAsync(int systemGeneratedEmployeeId)
        {
            var employee = await _employeeRepository.GetEmployeeByIdAsync(systemGeneratedEmployeeId);
            if (employee == null) return null;

            return MapEmployeeToDto(employee);
        }

        public async Task<Employee> GetEmployeeDetailsByIdAsync(int systemGeneratedEmployeeId)
        {
            var employee = await _employeeRepository.GetEmployeeByIdAsync(systemGeneratedEmployeeId);
            if (employee == null) return null;

            return employee;
        }

        public async Task<EmployeeDetailsDto> GetEmployeeByEmpIdAsync(string employeeId)
        {
            var employee = await _employeeRepository.GetEmployeeByEmpIdAsync(employeeId);
            if (employee == null) return null;

            return MapEmployeeToDto(employee);
        }

        public async Task<IEnumerable<EmployeeDetailsDto>> GetAllEmployeesAsync()
        {
            var employees = await _employeeRepository.GetAllEmployeesAsync();
            return employees.Select(MapEmployeeToDto).ToList();
        }

        public async Task<IEnumerable<EmployeeDetailsDto>> SearchEmployeesAsync(string searchTerm)
        {
            var employees = await _employeeRepository.SearchEmployeesAsync(searchTerm);
            return employees.Select(MapEmployeeToDto).ToList();
        }

        public async Task<EmployeeDetailsDto> CreateEmployeeAsync(EmployeeCreateDto employeeDto)
        {
            // Validate Facility exists
            var facility = await _facilityRepository.GetFacilityByIdAsync(employeeDto.FacilityId);
            if (facility == null)
            {
                throw new ApplicationException($"Facility with ID {employeeDto.FacilityId} not found.");
            }

            var employee = await _employeeRepository.GetEmployeeByEmpIdAsync(employeeDto.EmployeeId);
            if (employee != null)
            {
                throw new ApplicationException($"Employee exist with ID {employeeDto.EmployeeId}.");
            }

            // Hash the password
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(employeeDto.Password);
            //string passwordHash = employeeDto.Password;

            var newEmployee = new Employee
            {
                EmployeeId = employeeDto.EmployeeId,
                Name = employeeDto.Name,
                Designation = employeeDto.Designation,
                ContactInformation = employeeDto.ContactInformation,
                AlternateContactInformation = employeeDto.AlternateContactInformation,
                FacilityId = employeeDto.FacilityId,
                PasswordHash = passwordHash,
                IsActive = employeeDto.IsActive,
                // These lists will be populated in the repository's CreateEmployeeAsync as it handles nested inserts
                EmployeeDepartments = employeeDto.DepartmentAssignments?.Select(da => new EmployeeDepartment
                {
                    DepartmentId = da.DepartmentId,
                    IsHod = da.IsHod
                }).ToList() ?? new List<EmployeeDepartment>(),
                UserRoles = employeeDto.RoleIds?.Select(roleId => new UserRole { RoleId = roleId }).ToList() ?? new List<UserRole>()
            };

            await _employeeRepository.CreateEmployeeAsync(newEmployee);            
            var createdEmployee = await _employeeRepository.GetEmployeeByIdAsync(newEmployee.SystemGeneratedEmployeeId);
            return MapEmployeeToDto(createdEmployee);
        }
        public async Task UpdateEmployeePasswordAsync(int systemGeneratedEmployeeId, EmployeeUpdatePasswordDto employeeUpdatePasswordDto)
        {
            var existingEmployee = await _employeeRepository.GetEmployeeByIdAsync(systemGeneratedEmployeeId);
            if (existingEmployee == null)
            {
                throw new ApplicationException($"Employee with ID {systemGeneratedEmployeeId} not found.");
            }
            var employee = await _employeeRepository.GetEmployeeHashDetailsByEmpIdAsync(existingEmployee.EmployeeId);

            if (employee == null || !employee.IsActive) // Check if employee exists and is active
            {
                throw new ApplicationException("Incorrect Credential.");
            }
            if (!BCrypt.Net.BCrypt.Verify(employeeUpdatePasswordDto.ExistingPassword, employee.PasswordHash)) // Check if employee exists and is active
            {
                throw new ApplicationException("Incorrect Credential.");
            }
           
            // Update core employee fields          
            existingEmployee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(employeeUpdatePasswordDto.NewPassword);                   

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _employeeRepository.UpdateEmployeePasswordAsync(existingEmployee, trans);               
            });
        }

        public async Task ResetEmployeePasswordAsync(int systemGeneratedEmployeeId, EmployeeResetPasswordDto employeeResetPasswordDto)
        {
            var existingEmployee = await _employeeRepository.GetEmployeeByIdAsync(systemGeneratedEmployeeId);
            if (existingEmployee == null)
            {
                throw new ApplicationException($"Employee with ID {systemGeneratedEmployeeId} not found.");
            }
            var employee = await _employeeRepository.GetEmployeeHashDetailsByEmpIdAsync(existingEmployee.EmployeeId);

            if (employee == null || !employee.IsActive) // Check if employee exists and is active
            {
                throw new ApplicationException("Incorrect Credential.");
            }           

            // Update core employee fields          
            existingEmployee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(employeeResetPasswordDto.NewPassword);

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _employeeRepository.UpdateEmployeePasswordAsync(existingEmployee, trans);
            });
        }

        public async Task UpdateEmployeeAsync(int systemGeneratedEmployeeId, EmployeeUpdateDto employeeDto)
        {
            var existingEmployee = await _employeeRepository.GetEmployeeByIdAsync(systemGeneratedEmployeeId);
            if (existingEmployee == null)
            {
                throw new ApplicationException($"Employee with ID {systemGeneratedEmployeeId} not found.");
            }

            // Validate Facility exists
            var facility = await _facilityRepository.GetFacilityByIdAsync(employeeDto.FacilityId);
            if (facility == null)
            {
                throw new ApplicationException($"Facility with ID {employeeDto.FacilityId} not found.");
            }

            // Update core employee fields
            existingEmployee.EmployeeId = employeeDto.EmployeeId;
            existingEmployee.Name = employeeDto.Name;
            existingEmployee.Designation = employeeDto.Designation;
            existingEmployee.ContactInformation = employeeDto.ContactInformation;
            existingEmployee.AlternateContactInformation = employeeDto.AlternateContactInformation;
            existingEmployee.FacilityId = employeeDto.FacilityId;
            existingEmployee.IsActive = employeeDto.IsActive;

            // Update password only if provided
            if (!string.IsNullOrWhiteSpace(employeeDto.Password))
            {
                existingEmployee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(employeeDto.Password);

                //existingEmployee.PasswordHash = employeeDto.Password;
            }

            // Prepare department and role assignments for repository
            existingEmployee.EmployeeDepartments = employeeDto.DepartmentAssignments?.Select(da => new EmployeeDepartment
            {
                DepartmentId = da.DepartmentId,
                IsHod = da.IsHod
            }).ToList() ?? new List<EmployeeDepartment>();

            existingEmployee.UserRoles = employeeDto.RoleIds?.Select(roleId => new UserRole { RoleId = roleId }).ToList() ?? new List<UserRole>();


            await WithTransactionAsync(async (conn, trans) =>
            {
                await _employeeRepository.UpdateEmployeeAsync(existingEmployee, trans);

                // Ensure HOD status in Department table is also updated if an employee's HOD status for a department changes.
                // This logic is complex and needs careful consideration for edge cases (e.g., removing a department assignment for an HOD).
                // A simpler approach might be to have a dedicated endpoint for HOD assignments.
                // For now, let's assume the DepartmentService handles setting the HOD in the Department table based on the primary source.
            });
        }

        public async Task DeleteEmployeeAsync(int systemGeneratedEmployeeId)
        {
            var existingEmployee = await _employeeRepository.GetEmployeeByIdAsync(systemGeneratedEmployeeId);
            if (existingEmployee == null)
            {
                throw new ApplicationException($"Employee with ID {systemGeneratedEmployeeId} not found.");
            }

            // Business logic: Ensure no critical dependencies (e.g., if they are an active HOD or facility admin)
            // if (existingEmployee.IsHod ...) // requires a flag on Employee or checking EmployeeDepartment
            // if (existingEmployee.Roles.Contains("Facility Admin")) // check if they are the ONLY facility admin for a facility

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _employeeRepository.DeleteEmployeeAsync(systemGeneratedEmployeeId);
            });
        }

        public async Task SetEmployeeDepartmentAssignmentsAsync(int employeeId, EmployeeDepartmentAssignmentDto assignmentDto)
        {
            var existingEmployee = await _employeeRepository.GetEmployeeByIdAsync(employeeId);
            if (existingEmployee == null)
            {
                throw new ApplicationException($"Employee with ID {employeeId} not found.");
            }

            // Validate all department IDs
            foreach (var deptAssignmentDto in assignmentDto.DepartmentAssignments)
            {
                var department = await _departmentRepository.GetDepartmentByIdAsync(deptAssignmentDto.DepartmentId);
                if (department == null)
                {
                    throw new ApplicationException($"Department with ID {deptAssignmentDto.DepartmentId} not found for assignment.");
                }
            }

            var departmentAssignments = assignmentDto.DepartmentAssignments.Select(da => new EmployeeDepartment
            {
                EmployeeId = employeeId,
                DepartmentId = da.DepartmentId,
                IsHod = da.IsHod
            });

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _employeeRepository.SetEmployeeDepartmentsAsync(employeeId, departmentAssignments, trans);

                // Additional logic: If any assignment marks an employee as HOD, ensure Department.HODEMPLOYEEID is updated
                // And if an employee is *removed* from HOD status, ensure Department.HODEMPLOYEEID is set to NULL if applicable.
                //foreach (var currentAssignment in departmentAssignments)
                //{
                //    if (currentAssignment.IsHod)
                //    {
                //        // Set this employee as HOD for this department
                //        await _departmentRepository.SetHodForDepartmentAsync(currentAssignment.DepartmentId, employeeId, trans);
                //    }
                //    else
                //    {
                //        // Check if this employee was previously HOD for this department and is now not.
                //        var department = await _departmentRepository.GetDepartmentByIdAsync(currentAssignment.DepartmentId, trans);
                //        if (department != null && department.HodEmployeeId == employeeId)
                //        {
                //            await _departmentRepository.RemoveHodForDepartmentAsync(currentAssignment.DepartmentId, trans);
                //        }
                //    }
                //}
            });
        }

        public async Task SetEmployeeRoleAssignmentsAsync(int employeeId, UserRoleAssignmentDto assignmentDto)
        {
            var existingEmployee = await _employeeRepository.GetEmployeeByIdAsync(employeeId);
            if (existingEmployee == null)
            {
                throw new ApplicationException($"Employee with ID {employeeId} not found.");
            }

            // Validate all role IDs
            foreach (var roleId in assignmentDto.RoleIds)
            {
                var role = await _roleRepository.GetRoleByIdAsync(roleId);
                if (role == null)
                {
                    throw new ApplicationException($"Role with ID {roleId} not found for assignment.");
                }
            }

            var userRoles = assignmentDto.RoleIds.Select(roleId => new UserRole
            {
                EmployeeId = employeeId,
                RoleId = roleId
            });

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _employeeRepository.SetEmployeeRolesAsync(employeeId, userRoles, trans);
            });
        }

        // Helper method to map Employee model to EmployeeDetailsDto
        private EmployeeDetailsDto MapEmployeeToDto(Employee employee)
        {
            return new EmployeeDetailsDto
            {
                SystemGeneratedEmployeeId = employee.SystemGeneratedEmployeeId,
                EmployeeId = employee.EmployeeId,
                Name = employee.Name,
                Designation = employee.Designation,
                ContactInformation = employee.ContactInformation,
                AlternateContactInformation = employee.AlternateContactInformation,
                FacilityId = employee.FacilityId,
                IsActive = employee.IsActive
                // Note: PasswordHash is NOT included in DTO for security reasons.
            };
        }

        public async Task<IEnumerable<EmployeeDetailsDto>> GetCreatedEmployeesAsync(int creatorEmployeeId)
        {
            // Call the repository to get employees
            var employees = await _employeeRepository.GetCreatedEmployeesAsync(creatorEmployeeId);

            // Map to DTOs
            return employees.Select(e => new EmployeeDetailsDto
            {
                SystemGeneratedEmployeeId = e.SystemGeneratedEmployeeId,
                EmployeeId = e.EmployeeId,
                Name = e.Name,
                Designation = e.Designation,
                ContactInformation = e.ContactInformation,
                AlternateContactInformation = e.AlternateContactInformation,
                FacilityId = e.FacilityId,
                IsActive = e.IsActive
            });
        }

    }

    // --- Role Service Implementation ---
    public class RoleService : BaseService, IRoleService
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IPermissionRepository _permissionRepository; // To validate permission IDs

        public RoleService(string connectionString, IRoleRepository roleRepository, IPermissionRepository permissionRepository)
            : base(connectionString)
        {
            _roleRepository = roleRepository;
            _permissionRepository = permissionRepository;
        }

        public async Task<RoleDetailsDto> GetRoleByIdAsync(int roleId)
        {
            var role = await _roleRepository.GetRoleByIdAsync(roleId);
            if (role == null) return null;

            return new RoleDetailsDto
            {
                RoleId = role.RoleId,
                RoleName = role.RoleName,
                Permissions = role.Permissions?.Select(p => new PermissionDetailsDto
                {
                    PermissionId = p.PermissionId,
                    PermissionName = p.PermissionName
                }).ToList() ?? new List<PermissionDetailsDto>()
            };
        }

        public async Task<IEnumerable<RoleDetailsDto>> GetAllRolesAsync()
        {
            var roles = await _roleRepository.GetAllRolesAsync();
            return roles.Select(r => new RoleDetailsDto
            {
                RoleId = r.RoleId,
                RoleName = r.RoleName,
                Permissions = r.Permissions?.Select(p => new PermissionDetailsDto
                {
                    PermissionId = p.PermissionId,
                    PermissionName = p.PermissionName
                }).ToList() ?? new List<PermissionDetailsDto>()
            }).ToList();
        }

        public async Task<RoleDetailsDto> CreateRoleAsync(RoleCreateDto roleDto)
        {
            // Validate Permissions if provided
            if (roleDto.PermissionIds != null && roleDto.PermissionIds.Any())
            {
                foreach (var permId in roleDto.PermissionIds)
                {
                    var permission = await _permissionRepository.GetPermissionByIdAsync(permId);
                    if (permission == null)
                    {
                        throw new ApplicationException($"Permission with ID '{permId}' not found.");
                    }
                }
            }

            var newRole = new Role
            {
                RoleName = roleDto.RoleName,
                Permissions = roleDto.PermissionIds?.Select(pId => new Permission { PermissionId = pId }).ToList()
            };

            var newRoleId = await WithTransactionAsync(async (conn, trans) =>
            {
                var id = await _roleRepository.CreateRoleAsync(newRole, trans);
                if (newRole.Permissions != null && newRole.Permissions.Any())
                {
                    foreach (var perm in newRole.Permissions)
                    {
                        await _roleRepository.AddRolePermissionAsync(new RolePermission { RoleId = id, PermissionId = perm.PermissionId }, trans);
                    }
                }
                return id;
            });

            var createdRole = await _roleRepository.GetRoleByIdAsync(newRoleId);
            return new RoleDetailsDto
            {
                RoleId = createdRole.RoleId,
                RoleName = createdRole.RoleName,
                Permissions = createdRole.Permissions?.Select(p => new PermissionDetailsDto { PermissionId = p.PermissionId, PermissionName = p.PermissionName }).ToList() ?? new List<PermissionDetailsDto>()
            };
        }

        public async Task UpdateRoleAsync(int roleId, RoleUpdateDto roleDto)
        {
            var existingRole = await _roleRepository.GetRoleByIdAsync(roleId);
            if (existingRole == null)
            {
                throw new ApplicationException($"Role with ID {roleId} not found.");
            }

            // Validate Permissions if provided
            if (roleDto.PermissionIds != null && roleDto.PermissionIds.Any())
            {
                foreach (var permId in roleDto.PermissionIds)
                {
                    var permission = await _permissionRepository.GetPermissionByIdAsync(permId);
                    if (permission == null)
                    {
                        throw new ApplicationException($"Permission with ID '{permId}' not found.");
                    }
                }
            }

            existingRole.RoleName = roleDto.RoleName;

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _roleRepository.UpdateRoleAsync(existingRole, trans);

                // Update associated permissions: delete all existing and re-insert new ones
                var rolePermissions = roleDto.PermissionIds?.Select(pId => new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = pId
                }).ToList() ?? new List<RolePermission>();

                await _roleRepository.SetRolePermissionsAsync(roleId, rolePermissions, trans);
            });
        }

        public async Task DeleteRoleAsync(int roleId)
        {
            var existingRole = await _roleRepository.GetRoleByIdAsync(roleId);
            if (existingRole == null)
            {
                throw new ApplicationException($"Role with ID {roleId} not found.");
            }

            // Business logic: Check if any employees are assigned to this role (via UserRole table).
            // Requires a method in EmployeeRepository like GetEmployeesByRoleIdAsync.
            // If employees exist, prevent deletion or unassign employees.

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _roleRepository.DeleteRoleAsync(roleId, trans);
            });
        }

        public async Task SetRolePermissionsAsync(int roleId, RolePermissionAssignmentDto assignmentDto)
        {
            var existingRole = await _roleRepository.GetRoleByIdAsync(roleId);
            if (existingRole == null)
            {
                throw new ApplicationException($"Role with ID {roleId} not found.");
            }

            // Validate all permission IDs
            foreach (var permId in assignmentDto.PermissionIds)
            {
                var permission = await _permissionRepository.GetPermissionByIdAsync(permId);
                if (permission == null)
                {
                    throw new ApplicationException($"Permission with ID '{permId}' not found for assignment.");
                }
            }

            var rolePermissions = assignmentDto.PermissionIds.Select(pId => new RolePermission
            {
                RoleId = roleId,
                PermissionId = pId
            });

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _roleRepository.SetRolePermissionsAsync(roleId, rolePermissions, trans);
            });
        }
    }

    // --- Permission Service Implementation ---
    public class PermissionService : BaseService, IPermissionService
    {
        private readonly IPermissionRepository _permissionRepository;
        private readonly IRoleRepository _roleRepository; // To check dependencies

        public PermissionService(string connectionString, IPermissionRepository permissionRepository, IRoleRepository roleRepository)
            : base(connectionString)
        {
            _permissionRepository = permissionRepository;
            _roleRepository = roleRepository;
        }

        public async Task<PermissionDetailsDto> GetPermissionByIdAsync(string permissionId)
        {
            var permission = await _permissionRepository.GetPermissionByIdAsync(permissionId);
            if (permission == null) return null;

            return new PermissionDetailsDto
            {
                PermissionId = permission.PermissionId,
                PermissionName = permission.PermissionName
            };
        }

        public async Task<IEnumerable<PermissionDetailsDto>> GetAllPermissionsAsync()
        {
            var permissions = await _permissionRepository.GetAllPermissionsAsync();
            return permissions.Select(p => new PermissionDetailsDto
            {
                PermissionId = p.PermissionId,
                PermissionName = p.PermissionName
            }).ToList();
        }

        public async Task CreatePermissionAsync(PermissionCreateDto permissionDto)
        {
            var existingPermission = await _permissionRepository.GetPermissionByIdAsync(permissionDto.PermissionId);
            if (existingPermission != null)
            {
                throw new ApplicationException($"Permission with ID '{permissionDto.PermissionId}' already exists.");
            }

            var newPermission = new Permission
            {
                PermissionId = permissionDto.PermissionId,
                PermissionName = permissionDto.PermissionName
            };

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _permissionRepository.CreatePermissionAsync(newPermission, trans);
            });
        }

        public async Task UpdatePermissionAsync(string permissionId, PermissionUpdateDto permissionDto)
        {
            var existingPermission = await _permissionRepository.GetPermissionByIdAsync(permissionId);
            if (existingPermission == null)
            {
                throw new ApplicationException($"Permission with ID '{permissionId}' not found.");
            }

            existingPermission.PermissionName = permissionDto.PermissionName;

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _permissionRepository.UpdatePermissionAsync(existingPermission, trans);
            });
        }

        public async Task DeletePermissionAsync(string permissionId)
        {
            var existingPermission = await _permissionRepository.GetPermissionByIdAsync(permissionId);
            if (existingPermission == null)
            {
                throw new ApplicationException($"Permission with ID '{permissionId}' not found.");
            }

            // Business logic: Check if any roles are assigned this permission.
            // You could fetch all roles and see if any have this permission.
            // For now, the repository handles deleting `ROLEPERMISSION` entries, so we just check if it existed.

            await WithTransactionAsync(async (conn, trans) =>
            {
                await _permissionRepository.DeletePermissionAsync(permissionId, trans);
            });
        }

       

    }
}
