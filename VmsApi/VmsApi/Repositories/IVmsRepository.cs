using Dapper;
using Oracle.ManagedDataAccess.Client;
using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IVmsRepository
    {
        // Retrieves a single visit request by ID, including all its related entities.
        Task<VisitRequest> GetVisitRequestByIdAsync(int requestId);

        // Creates a new visit request along with its visitors and escort assignment.
        Task CreateVisitRequestAsync(VisitRequest visitRequest);

        // Updates the status of an existing visit request.
        Task UpdateVisitRequestStatusAsync(int requestId, string newStatus);
    }


    public class VmsRepository : IVmsRepository
    {
        private readonly string _connectionString;

        public VmsRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        /// <summary>
        /// Retrieves a visit request by its ID, joining related tables
        /// to fully populate the C# model using Dapper's multi-mapping.
        /// </summary>
        /// <param name="requestId">The ID of the visit request to retrieve.</param>
        /// <returns>A VisitRequest object with its navigation properties populated.</returns>
        public async Task<VisitRequest> GetVisitRequestByIdAsync(int requestId)
        {
            // Use aliases (AS) to map Oracle's uppercase column names to C#'s PascalCase properties.
            // This query fetches the visit request, the requesting employee, the escort, the facility,
            // and all visitors in a single round-trip to the database.
            var sql = @"
                SELECT
                    vr.VISITREQUESTID AS VisitRequestId,
                    vr.REQUESTINGEMPLOYEEID AS RequestingEmployeeId,
                    vr.VISITPURPOSE AS VisitPurpose,
                    vr.VISITDATE AS VisitDate,
                    vr.VISITSTARTTIME AS VisitStartTime,
                    vr.VISITENDTIME AS VisitEndTime,
                    vr.TARGETFACILITYID AS TargetFacilityId,
                    vr.CURRENTSTATUS AS CurrentStatus,
                    vr.LASTUPDATEDBYEMPLOYEEID AS LastUpdatedByEmployeeId,
                    vr.LASTUPDATEDTIMESTAMP AS LastUpdatedTimestamp,
                    vr.REMARKS AS Remarks,
                    
                    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    re.EMPLOYEEID AS EmployeeId,
                    re.NAME AS Name,
                    re.DESIGNATION AS Designation,
                    re.CONTACTINFORMATION AS ContactInformation,
                    re.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    re.FACILITYID AS FacilityId,
                    re.PASSWORDHASH AS PasswordHash,
                    re.ISACTIVE AS IsActive,

                    ea.ASSIGNMENTID AS AssignmentId,
                    ea.VISITREQUESTID AS VisitRequestId,
                    ea.ESCORTEMPLOYEEID AS EscortEmployeeId,

                    ee.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    ee.EMPLOYEEID AS EmployeeId,
                    ee.NAME AS Name,
                    ee.DESIGNATION AS Designation,
                    ee.CONTACTINFORMATION AS ContactInformation,
                    ee.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    ee.FACILITYID AS FacilityId,
                    ee.PASSWORDHASH AS PasswordHash,
                    ee.ISACTIVE AS IsActive,
                    
                    tf.FACILITYID AS FacilityId,
                    tf.FACILITYNAME AS FacilityName,
                    tf.FACILITYADDRESS AS FacilityAddress,
                    
                    v.VISITORID AS VisitorId,
                    v.VISITREQUESTID AS VisitRequestId,
                    v.NAME AS Name,
                    v.GENDER AS Gender,
                    v.ADDRESS AS Address,
                    v.NATIONALITY AS Nationality,
                    v.CONTACTNUMBER AS ContactNumber,
                    v.EMAILADDRESS AS EmailAddress,
                    v.PHOTO AS Photo,
                    v.ISIDPROOFRPOVIDED AS IsIdProofProvided,
                    v.SYSTEMGENERATEDIDPROOFID AS SystemGeneratedIdProofId,
                    v.IDCARDTYPE AS IdCardType,
                    v.IDNUMBER AS IdNumber,
                    v.IDPHOTOPDF AS IdPhotoPdf,
                    v.ISPRIMARYPASSPHOTO AS IsPrimaryPassPhoto
                FROM VISITREQUEST vr
                LEFT JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
                LEFT JOIN FACILITY tf ON vr.TARGETFACILITYID = tf.FACILITYID
                LEFT JOIN ESCORTASSIGNMENT ea ON vr.VISITREQUESTID = ea.VISITREQUESTID
                LEFT JOIN EMPLOYEE ee ON ea.ESCORTEMPLOYEEID = ee.SYSTEMGENERATEDEMPLOYEEID
                LEFT JOIN VISITOR v ON vr.VISITREQUESTID = v.VISITREQUESTID
                WHERE vr.VISITREQUESTID = :VisitRequestId";

            using (var connection = CreateConnection())
            {
                var visitRequestDictionary = new Dictionary<int, VisitRequest>();

                // Dapper's multi-mapping function to map multiple rows to a single VisitRequest object.
                await connection.QueryAsync<VisitRequest, Employee, EscortAssignment, Employee, Facility, Visitor, VisitRequest>(
                    sql,
                    (visitRequest, requestingEmployee, escortAssignment, escortEmployee, targetFacility, visitor) =>
                    {
                        // Check if we've already seen this visit request.
                        if (!visitRequestDictionary.TryGetValue(visitRequest.RequestId, out var existingRequest))
                        {
                            existingRequest = visitRequest;
                            existingRequest.RequestingEmployee = requestingEmployee;
                            existingRequest.TargetFacility = targetFacility;
                            existingRequest.Visitors = new List<Visitor>();

                            // If an escort assignment exists, populate it and its employee.
                            if (escortAssignment != null)
                            {
                                escortAssignment.EscortEmployee = escortEmployee;
                                existingRequest.EscortAssignment = escortAssignment;
                            }

                            visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
                        }

                        // Add the visitor to the list for the current visit request.
                        if (visitor != null)
                        {
                            existingRequest.Visitors.Add(visitor);
                        }

                        return existingRequest;
                    },
                    new { VisitRequestId = requestId },
                    // The splitOn parameter tells Dapper which column names mark the start of a new object type in the result set.
                    splitOn: "SystemGeneratedEmployeeId,AssignmentId,SystemGeneratedEmployeeId,FacilityId,VisitorId"
                );

                return visitRequestDictionary.Values.FirstOrDefault();
            }
        }

        /// <summary>
        /// Creates a new visit request and its related data in a single transaction.
        /// </summary>
        /// <param name="visitRequest">The VisitRequest object to be saved.</param>
        public async Task CreateVisitRequestAsync(VisitRequest visitRequest)
        {
            using (var connection = CreateConnection())
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Get the next ID from the sequence for the new visit request.
                        var requestId = await connection.QuerySingleAsync<int>(
                            "SELECT seq_visitrequest_id.NEXTVAL FROM DUAL", transaction: transaction);
                        visitRequest.RequestId = requestId;

                        // Insert the main VisitRequest record.
                        var insertRequestSql = @"
                            INSERT INTO VISITREQUEST (
                                VISITREQUESTID, REQUESTINGEMPLOYEEID, VISITPURPOSE, VISITDATE,
                                VISITSTARTTIME, VISITENDTIME, TARGETFACILITYID, CURRENTSTATUS, REMARKS
                            ) VALUES (
                                :VisitRequestId, :RequestingEmployeeId, :VisitPurpose, :VisitDate,
                                :VisitStartTime, :VisitEndTime, :TargetFacilityId, :CurrentStatus, :Remarks
                            )";
                        await connection.ExecuteAsync(insertRequestSql, visitRequest, transaction: transaction);

                        // Insert the Visitors.
                        var insertVisitorSql = @"
                            INSERT INTO VISITOR (
                                VISITREQUESTID, NAME, GENDER, ADDRESS, NATIONALITY,
                                CONTACTNUMBER, EMAILADDRESS, PHOTO, ISIDPROOFRPOVIDED,
                                SYSTEMGENERATEDIDPROOFID, IDCARDTYPE, IDNUMBER,
                                IDPHOTOPDF, ISPRIMARYPASSPHOTO
                            ) VALUES (
                                :VisitRequestId, :Name, :Gender, :Address, :Nationality,
                                :ContactNumber, :EmailAddress, :Photo, :IsIdProofProvided,
                                :SystemGeneratedIdProofId, :IdCardType, :IdNumber,
                                :IdPhotoPdf, :IsPrimaryPassPhoto
                            )";
                        foreach (var visitor in visitRequest.Visitors)
                        {
                            visitor.VisitRequestId = requestId; // Ensure the FK is set
                            await connection.ExecuteAsync(insertVisitorSql, visitor, transaction: transaction);
                        }

                        // Insert the Escort Assignment.
                        if (visitRequest.EscortAssignment != null)
                        {
                            visitRequest.EscortAssignment.VisitRequestId = requestId; // Ensure the FK is set
                            var insertEscortSql = @"
                                INSERT INTO ESCORTASSIGNMENT (VISITREQUESTID, ESCORTEMPLOYEEID)
                                VALUES (:VisitRequestId, :EscortEmployeeId)";
                            await connection.ExecuteAsync(insertEscortSql, visitRequest.EscortAssignment, transaction: transaction);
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
        /// Updates the CurrentStatus field of a visit request.
        /// </summary>
        /// <param name="requestId">The ID of the visit request to update.</param>
        /// <param name="newStatus">The new status to set.</param>
        public async Task UpdateVisitRequestStatusAsync(int requestId, string newStatus)
        {
            var sql = @"
                UPDATE VISITREQUEST
                SET
                    CURRENTSTATUS = :NewStatus,
                    LASTUPDATEDTIMESTAMP = SYSTIMESTAMP
                WHERE
                    VISITREQUESTID = :VisitRequestId";

            using (var connection = CreateConnection())
            {
                await connection.ExecuteAsync(sql, new { NewStatus = newStatus, VisitRequestId = requestId });
            }
        }
    }
}
