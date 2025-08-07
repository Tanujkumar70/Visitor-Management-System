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
    public interface IFacilityRepository
    {
        // Retrieves a single facility by its ID.
        Task<Facility> GetFacilityByIdAsync(int facilityId);

        // NEW: Retrieves a list of all facilities.
        Task<IEnumerable<Facility>> GetAllFacilitiesAsync();

        // Retrieves a facility and all employees assigned to it.
        Task<Facility> GetFacilityWithEmployeesAsync(int facilityId);

        // Creates a new facility record.
        Task CreateFacilityAsync(Facility facility);

        // Updates an existing facility record.
        Task UpdateFacilityAsync(Facility facility);

        // Deletes a facility record.
        Task DeleteFacilityAsync(int facilityId);
    }

    public class FacilityRepository : IFacilityRepository
    {
        private readonly string _connectionString;

        public FacilityRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// NEW: Retrieves a list of all facilities.
        /// </summary>
        public async Task<IEnumerable<Facility>> GetAllFacilitiesAsync()
        {
            using (var connection = CreateConnection())
            {
                var sql = @"
                    SELECT
                        FACILITYID AS FacilityId,
                        FACILITYNAME AS FacilityName,
                        FACILITYADDRESS AS FacilityAddress
                    FROM FACILITY";
                return await connection.QueryAsync<Facility>(sql);
            }
        }

        /// <summary>
        /// Retrieves a facility by its ID.
        /// </summary>
        public async Task<Facility> GetFacilityByIdAsync(int facilityId)
        {
            var sql = @"
                SELECT
                    FACILITYID AS FacilityId,
                    FACILITYNAME AS FacilityName,
                    FACILITYADDRESS AS FacilityAddress
                FROM FACILITY
                WHERE FACILITYID = :FacilityId";

            using (var connection = CreateConnection())
            {
                return await connection.QuerySingleOrDefaultAsync<Facility>(sql, new { FacilityId = facilityId });
            }
        }

        /// <summary>
        /// Retrieves a facility and all employees assigned to it.
        /// Dapper's multi-mapping is used to efficiently populate the object graph.
        /// </summary>
        public async Task<Facility> GetFacilityWithEmployeesAsync(int facilityId)
        {
            var sql = @"
                SELECT
                    f.FACILITYID AS FacilityId,
                    f.FACILITYNAME AS FacilityName,
                    f.FACILITYADDRESS AS FacilityAddress,
                    e.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    e.EMPLOYEEID AS EmployeeId,
                    e.NAME AS Name,
                    e.DESIGNATION AS Designation,
                    e.CONTACTINFORMATION AS ContactInformation,
                    e.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    e.FACILITYID AS FacilityId,
                    e.PASSWORDHASH AS PasswordHash,
                    e.ISACTIVE AS IsActive
                FROM FACILITY f
                LEFT JOIN EMPLOYEE e ON f.FACILITYID = e.FACILITYID
                WHERE f.FACILITYID = :FacilityId";

            using (var connection = CreateConnection())
            {
                var facilityDictionary = new Dictionary<int, Facility>();

                await connection.QueryAsync<Facility, Employee, Facility>(
                    sql,
                    (facility, employee) =>
                    {
                        if (!facilityDictionary.TryGetValue(facility.FacilityId, out var existingFacility))
                        {
                            existingFacility = facility;
                            existingFacility.Employees = new List<Employee>();
                            facilityDictionary.Add(existingFacility.FacilityId, existingFacility);
                        }

                        if (employee != null)
                        {
                            existingFacility.Employees.Add(employee);
                        }
                        return existingFacility;
                    },
                    new { FacilityId = facilityId },
                    splitOn: "SystemGeneratedEmployeeId"
                );

                return facilityDictionary.Values.FirstOrDefault();
            }
        }

        /// <summary>
        /// Creates a new facility record.
        /// </summary>
        public async Task CreateFacilityAsync(Facility facility)
        {
            // Assuming the FacilityId is generated elsewhere or is part of the model.
            var sql = @"
                INSERT INTO FACILITY (FACILITYID, FACILITYNAME, FACILITYADDRESS)
                VALUES (:FacilityId, :FacilityName, :FacilityAddress)";

            using (var connection = CreateConnection())
            {
                await connection.ExecuteAsync(sql, facility);
            }
        }

        /// <summary>
        /// Updates an existing facility record.
        /// </summary>
        public async Task UpdateFacilityAsync(Facility facility)
        {
            var sql = @"
                UPDATE FACILITY
                SET
                    FACILITYNAME = :FacilityName,
                    FACILITYADDRESS = :FacilityAddress
                WHERE
                    FACILITYID = :FacilityId";

            using (var connection = CreateConnection())
            {
                await connection.ExecuteAsync(sql, facility);
            }
        }

        /// <summary>
        /// Deletes a facility record.
        /// </summary>
        public async Task DeleteFacilityAsync(int facilityId)
        {
            var sql = "DELETE FROM FACILITY WHERE FACILITYID = :FacilityId";

            using (var connection = CreateConnection())
            {
                await connection.ExecuteAsync(sql, new { FacilityId = facilityId });
            }
        }
    }
}
