using System.Collections.Generic;
using System.Threading.Tasks;
using Vms.Models;
using Vms.Models.DTO;

namespace VmsApi.Services
{
    // --- Facility Service ---
    public interface IFacilityService
    {
        Task<FacilityDetailsDto> GetFacilityByIdAsync(int facilityId);
        Task<IEnumerable<FacilityDetailsDto>> GetAllFacilitiesAsync();
        Task<FacilityDetailsDto> CreateFacilityAsync(FacilityCreateDto facilityDto);
        Task UpdateFacilityAsync(int facilityId, FacilityUpdateDto facilityDto);
        Task DeleteFacilityAsync(int facilityId);
    }

    // --- Department Service ---
    public interface IDepartmentService
    {
        Task<DepartmentDetailsDto> GetDepartmentByIdAsync(int departmentId);
        Task<IEnumerable<DepartmentDetailsDto>> GetAllDepartmentsAsync();
        Task<DepartmentDetailsDto> CreateDepartmentAsync(DepartmentCreateDto departmentDto);
        Task UpdateDepartmentAsync(int departmentId, DepartmentUpdateDto departmentDto);
        Task DeleteDepartmentAsync(int departmentId);
        Task SetDepartmentHodAsync(int departmentId, int employeeId);
        Task RemoveDepartmentHodAsync(int departmentId);
    }

    // --- Employee Management Service ---
    // This service handles the full lifecycle and relationships for Employees.
    public interface IEmployeeManagementService
    {
        Task<Employee> GetEmployeeDetailsByIdAsync(int systemGeneratedEmployeeId);
        Task<EmployeeDetailsDto> GetEmployeeByIdAsync(int systemGeneratedEmployeeId);
        Task<EmployeeDetailsDto> GetEmployeeByEmpIdAsync(string employeeId);
        Task<IEnumerable<EmployeeDetailsDto>> GetAllEmployeesAsync();
        Task<IEnumerable<EmployeeDetailsDto>> SearchEmployeesAsync(string searchTerm);
        Task<EmployeeDetailsDto> CreateEmployeeAsync(EmployeeCreateDto employeeDto);
        Task UpdateEmployeeAsync(int systemGeneratedEmployeeId, EmployeeUpdateDto employeeDto);
        Task DeleteEmployeeAsync(int systemGeneratedEmployeeId);
        Task SetEmployeeDepartmentAssignmentsAsync(int employeeId, EmployeeDepartmentAssignmentDto assignmentDto);
        Task SetEmployeeRoleAssignmentsAsync(int employeeId, UserRoleAssignmentDto assignmentDto);

        Task UpdateEmployeePasswordAsync(int systemGeneratedEmployeeId, EmployeeUpdatePasswordDto employeeUpdatePasswordDto);

        Task ResetEmployeePasswordAsync(int systemGeneratedEmployeeId, EmployeeResetPasswordDto employeeResetPasswordDto);
        Task<IEnumerable<EmployeeDetailsDto>> GetCreatedEmployeesAsync(int creatorEmployeeId);

    }

    // --- Role Service ---
    public interface IRoleService
    {
        Task<RoleDetailsDto> GetRoleByIdAsync(int roleId);
        Task<IEnumerable<RoleDetailsDto>> GetAllRolesAsync();
        Task<RoleDetailsDto> CreateRoleAsync(RoleCreateDto roleDto);
        Task UpdateRoleAsync(int roleId, RoleUpdateDto roleDto);
        Task DeleteRoleAsync(int roleId);
        Task SetRolePermissionsAsync(int roleId, RolePermissionAssignmentDto assignmentDto);
    }

    // --- Permission Service ---
    public interface IPermissionService
    {
        Task<PermissionDetailsDto> GetPermissionByIdAsync(string permissionId);
        Task<IEnumerable<PermissionDetailsDto>> GetAllPermissionsAsync();
        Task CreatePermissionAsync(PermissionCreateDto permissionDto);
        Task UpdatePermissionAsync(string permissionId, PermissionUpdateDto permissionDto);
        Task DeletePermissionAsync(string permissionId);
    }
}
