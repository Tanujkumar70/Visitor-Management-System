using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using System.Xml.Linq;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IVisitRequestRepository
    {
        // Fetches a visit request by its ID, including related visitors and escort assignment.
        Task<VisitRequest> GetVisitRequestByIdAsync(int requestId);
        // Creates a new visit request within a specified transaction.
        Task<int> CreateVisitRequestAsync(VisitRequest request, IDbTransaction transaction); 
        Task UpdateVisitRequestAsync(VisitRequest request, IDbTransaction transaction); // For general updates
        Task UpdateVisitRequestStatusAndLastUpdatedAsync(int requestId, string newStatus, int lastUpdatedByEmployeeId, IDbTransaction transaction);

        // Dashboard specific methods
        Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAndDepartmentAsync(string status, int departmentId);
        Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAndFacilityAsync(string status, int facilityId);
        Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAsync(string status); // For Security Desk
        Task<IEnumerable<VisitRequest>> GetOwnVisitRequestsAsync(int requestingEmployeeId);
    }

    public class VisitRequestRepository : IVisitRequestRepository
    {
        private readonly string _connectionString;

        public VisitRequestRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        public async Task<VisitRequest> GetVisitRequestByIdAsync(int requestId)
        {
            // Use AS aliases to map Oracle's UPPERCASE column names to C#'s PascalCase properties.
            // This query fetches the visit request, the requesting employee, the escort, the facility,
            // all visitors, and vehicle details in a single round-trip to the database.
            var sql = @"
                SELECT
                    vr.REQUESTID AS RequestId, -- Matches DB column name
                    vr.REQUESTINGEMPLOYEEID AS RequestingEmployeeId,
                    vr.REQUESTINGEMPLOYEESNAPSHOT AS RequestingEmployeeSnapshot,
                    vr.PURPOSEOFVISIT AS PurposeOfVisit,
                    vr.DATEOFVISIT AS DateOfVisit,
                    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
                    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
                    vr.ACTUALEXITDATE AS ActualExitDate,
                    vr.ACTUALEXITTIME AS ActualExitTime,
                    vr.FACILITYID AS FacilityId, -- Matches DB column name
                    vr.CURRENTSTATUS AS CurrentStatus,
                    vr.LASTUPDATEDBY AS LastUpdatedBy,
                    vr.LASTUPDATEDTIMESTAMP AS LastUpdatedTimestamp,
                    vr.EMERGENCYCONTACTINFO AS EmergencyContactInfo,
                    vr.REMARKS AS Remarks,
                    
                    -- Requesting Employee (re)
                    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeID,
                    re.EMPLOYEEID AS EmployeeID,
                    re.NAME AS Name,
                    re.DESIGNATION AS Designation,
                    re.CONTACTINFORMATION AS ContactInformation,
                    re.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
                    re.FACILITYID AS FacilityID,
                    re.PASSWORDHASH AS PasswordHash,
                    re.ISACTIVE AS IsActive,

                    -- Last Updated By Employee (lue)
                    lue.SYSTEMGENERATEDEMPLOYEEID AS LastUpdatedByEmployee_SystemGeneratedEmployeeID,
                    lue.EMPLOYEEID AS LastUpdatedByEmployee_EmployeeID,
                    lue.NAME AS LastUpdatedByEmployee_Name,
                    lue.DESIGNATION AS LastUpdatedByEmployee_Designation,
                    lue.CONTACTINFORMATION AS LastUpdatedByEmployee_ContactInformation,
                    lue.ALTERNATECONTACTINFORMATION AS LastUpdatedByEmployee_AlternateContactInformation,
                    lue.FACILITYID AS LastUpdatedByEmployee_FacilityID,
                    lue.PASSWORDHASH AS LastUpdatedByEmployee_PasswordHash,
                    lue.ISACTIVE AS LastUpdatedByEmployee_IsActive,

                    -- Target Facility (tf)
                    tf.FACILITYID AS FacilityID,
                    tf.FACILITYNAME AS FacilityName,
                    tf.FACILITYADDRESS AS FacilityAddress,

                    -- Escort Assignment (ea)
                    ea.ASSIGNMENTID AS AssignmentID,
                    ea.VISITREQUESTID AS VisitRequestID, -- This will map to VisitRequestID in EscortAssignment
                    ea.ESCORTEMPLOYEEID AS EscortEmployeeID,

                    -- Escort Employee (ee)
                    ee.SYSTEMGENERATEDEMPLOYEEID AS EscortEmployee_SystemGeneratedEmployeeID,
                    ee.EMPLOYEEID AS EscortEmployee_EmployeeID,
                    ee.NAME AS EscortEmployee_Name,
                    ee.DESIGNATION AS EscortEmployee_Designation,
                    ee.CONTACTINFORMATION AS EscortEmployee_ContactInformation,
                    ee.ALTERNATECONTACTINFORMATION AS EscortEmployee_AlternateContactInformation,
                    ee.FACILITYID AS EscortEmployee_FacilityID,
                    ee.PASSWORDHASH AS EscortEmployee_PasswordHash,
                    ee.ISACTIVE AS IsActive,
                    
                    -- Visitor (v)
                    v.VISITORID AS VisitorID,
                    v.VISITREQUESTID AS Visitor_VisitRequestID, -- Alias to avoid conflict with vr.RequestID
                    v.NAME AS Name,
                    v.GENDER AS Gender,
                    v.ADDRESS AS Address,
                    v.NATIONALITY AS Nationality,
                    v.CONTACTNUMBER AS ContactNumber,
                    v.EMAILADDRESS AS EmailAddress,
                    v.PHOTO AS Photo,
                    v.ISIDPROOFPROVIDED AS IsIDProofProvided, -- Matches DB column name
                    v.SYSTEMGENERATEDIDPROOFID AS SystemGeneratedIDProofID, -- Matches DB column name
                    v.IDCARDTYPE AS IDCardType, -- Matches DB column name
                    v.IDNUMBER AS IDNumber, -- Matches DB column name
                    v.IDPHOTOPDF AS IDPhotoPDF, -- Matches DB column name
                    v.ISPRIMARYPASSPHOTO AS IsPrimaryPassPhoto, -- Matches DB column name

                    -- Vehicle Details (vd) - NEWLY ADDED
                    vd.VEHICLEID AS VehicleID,
                    vd.VISITREQUESTID AS VehicleDetails_VisitRequestID, -- Alias to avoid conflict
                    vd.VEHICLETYPE AS VehicleType,
                    vd.VEHICLENUMBER AS VehicleNumber,
                    vd.DRIVERNAME AS DriverName,
                    vd.DRIVERCONTACTNUMBER AS DriverContactNumber,
                    vd.DRIVINGLICENSE AS DrivingLicense,
                    vd.VEHICLERC AS VehicleRC,
                    vd.OTHERDOCS AS OtherDocs,
                    vd.COMPANYDRIVERNAME AS CompanyDriverName,
                    vd.TAXICOMPANYNAME AS TaxiCompanyName,
                    vd.TAXIDRIVERIDPROOF AS TaxiDriverIDProof,
                    vd.TAXIDRIVERPHOTO AS TaxiDriverPhoto,
                    vd.COMPANYVEHICLEOTHERDETAILS AS CompanyVehicleOtherDetails

                FROM VISITREQUEST vr
                LEFT JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
                LEFT JOIN EMPLOYEE lue ON vr.LASTUPDATEDBY = lue.SYSTEMGENERATEDEMPLOYEEID -- Join for LastUpdatedByEmployee
                LEFT JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
                LEFT JOIN ESCORTASSIGNMENT ea ON vr.REQUESTID = ea.VISITREQUESTID
                LEFT JOIN EMPLOYEE ee ON ea.ESCORTEMPLOYEEID = ee.SYSTEMGENERATEDEMPLOYEEID
                LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
                LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID -- NEW JOIN
                WHERE vr.REQUESTID = :RequestId"; 

            using (var connection = CreateConnection())
            {
                var visitRequestDictionary = new Dictionary<int, VisitRequest>();

                // Define the types for multi-mapping using a Type array.
                // The order here must match the order of tables in the SELECT statement.
                var types = new[]
                {
                    typeof(VisitRequest),
                    typeof(Employee), // Requesting Employee
                    typeof(Employee), // Last Updated By Employee
                    typeof(Facility),
                    typeof(EscortAssignment),
                    typeof(Employee), // Escort Employee
                    typeof(Visitor),
                    typeof(VehicleDetails)
                };

                // The map function now takes an object[] array, and you cast each element.
                await connection.QueryAsync<VisitRequest>(
                    sql,
                    types, // Pass the array of types here (Corrected position)
                    (objects) => // The map function (Corrected position)
                    {
                        // Cast each object in the array to its correct type
                        var visitRequest = (VisitRequest)objects[0];
                        var requestingEmployee = (Employee)objects[1];
                        var lastUpdatedByEmployee = (Employee)objects[2];
                        var targetFacility = (Facility)objects[3];
                        var escortAssignment = (EscortAssignment)objects[4];
                        var escortEmployee = (Employee)objects[5];
                        var visitor = (Visitor)objects[6];
                        var vehicleDetails = (VehicleDetails)objects[7]; // Cast VehicleDetails here

                        // Get or create the main VisitRequest object
                        if (!visitRequestDictionary.TryGetValue(visitRequest.RequestId, out var existingRequest))
                        {
                            existingRequest = visitRequest;
                            existingRequest.RequestingEmployee = requestingEmployee;
                            existingRequest.LastUpdatedByEmployee = lastUpdatedByEmployee;
                            existingRequest.TargetFacility = targetFacility;
                            existingRequest.Visitors = new List<Visitor>(); // Initialize collection
                            existingRequest.VehicleDetails = vehicleDetails; // Assign VehicleDetails here
                            visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
                        }

                        // Add visitor if not null and not already added
                        if (visitor != null && !existingRequest.Visitors.Any(v => v.VisitorId == visitor.VisitorId))
                        {
                            existingRequest.Visitors.Add(visitor);
                        }

                        // Assign escort assignment if not null (one-to-one)
                        if (escortAssignment != null && existingRequest.EscortAssignment == null) // Check if already assigned
                        {
                            escortAssignment.EscortEmployee = escortEmployee; // Populate the escort employee
                            existingRequest.EscortAssignment = escortAssignment; // Assign the single object
                        }

                        return existingRequest;
                    },
                    new { RequestId = requestId }, // Parameter for the WHERE clause
                                                   // The splitOn values are the names of the columns that mark the start of a new object.
                                                   // These must match the aliases in the SQL query.
                    splitOn: "SystemGeneratedEmployeeID,LastUpdatedByEmployee_SystemGeneratedEmployeeID,FacilityID,AssignmentID,EscortEmployee_SystemGeneratedEmployeeID,VisitorID,VehicleID"
                );

                return visitRequestDictionary.Values.FirstOrDefault();
            }
        }

        /// <summary>
        /// Retrieves a single visit request, including its associated visitors and escort assignment,
        /// using Dapper's multi-mapping feature.
        /// </summary>
        //public async Task<VisitRequest> GetVisitRequestByIdAsync(int requestId)
        //{
        //    // Use AS aliases to map Oracle's UPPERCASE column names to C#'s PascalCase properties.
        //    // This query fetches the visit request, the requesting employee, the escort, the facility,
        //    // all visitors, and vehicle details in a single round-trip to the database.
        //    var sql = @"
        //SELECT
        //    vr.REQUESTID AS RequestId, -- Matches DB column name
        //    vr.REQUESTINGEMPLOYEEID AS RequestingEmployeeId,
        //    vr.REQUESTINGEMPLOYEESNAPSHOT AS RequestingEmployeeSnapshot,
        //    vr.PURPOSEOFVISIT AS PurposeOfVisit,
        //    vr.DATEOFVISIT AS DateOfVisit,
        //    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
        //    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
        //    vr.ACTUALEXITDATE AS ActualExitDate,
        //    vr.ACTUALEXITTIME AS ActualExitTime,
        //    vr.FACILITYID AS FacilityId, -- Matches DB column name
        //    vr.CURRENTSTATUS AS CurrentStatus,
        //    vr.LASTUPDATEDBY AS LastUpdatedBy,
        //    vr.LASTUPDATEDTIMESTAMP AS LastUpdatedTimestamp,
        //    vr.EMERGENCYCONTACTINFO AS EmergencyContactInfo,
        //    vr.REMARKS AS Remarks,
            
        //    -- Requesting Employee (re)
        //    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeID,
        //    re.EMPLOYEEID AS EmployeeID,
        //    re.NAME AS Name,
        //    re.DESIGNATION AS Designation,
        //    re.CONTACTINFORMATION AS ContactInformation,
        //    re.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
        //    re.FACILITYID AS FacilityID,
        //    re.PASSWORDHASH AS PasswordHash,
        //    re.ISACTIVE AS IsActive,

        //    -- Last Updated By Employee (lue)
        //    lue.SYSTEMGENERATEDEMPLOYEEID AS LastUpdatedByEmployee_SystemGeneratedEmployeeID,
        //    lue.EMPLOYEEID AS LastUpdatedByEmployee_EmployeeID,
        //    lue.NAME AS LastUpdatedByEmployee_Name,
        //    lue.DESIGNATION AS LastUpdatedByEmployee_Designation,
        //    lue.CONTACTINFORMATION AS LastUpdatedByEmployee_ContactInformation,
        //    lue.ALTERNATECONTACTINFORMATION AS LastUpdatedByEmployee_AlternateContactInformation,
        //    lue.FACILITYID AS LastUpdatedByEmployee_FacilityID,
        //    lue.PASSWORDHASH AS LastUpdatedByEmployee_PasswordHash,
        //    lue.ISACTIVE AS LastUpdatedByEmployee_IsActive,

        //    -- Target Facility (tf)
        //    tf.FACILITYID AS FacilityID,
        //    tf.FACILITYNAME AS FacilityName,
        //    tf.FACILITYADDRESS AS FacilityAddress,

        //    -- Escort Assignment (ea)
        //    ea.ASSIGNMENTID AS AssignmentID,
        //    ea.VISITREQUESTID AS VisitRequestID, -- This will map to VisitRequestID in EscortAssignment
        //    ea.ESCORTEMPLOYEEID AS EscortEmployeeID,

        //    -- Escort Employee (ee)
        //    ee.SYSTEMGENERATEDEMPLOYEEID AS EscortEmployee_SystemGeneratedEmployeeID,
        //    ee.EMPLOYEEID AS EscortEmployee_EmployeeID,
        //    ee.NAME AS EscortEmployee_Name,
        //    ee.DESIGNATION AS EscortEmployee_Designation,
        //    ee.CONTACTINFORMATION AS EscortEmployee_ContactInformation,
        //    ee.ALTERNATECONTACTINFORMATION AS EscortEmployee_AlternateContactInformation,
        //    ee.FACILITYID AS EscortEmployee_FacilityID,
        //    ee.PASSWORDHASH AS EscortEmployee_PasswordHash,
        //    ee.ISACTIVE AS EscortEmployee_IsActive,
            
        //    -- Visitor (v)
        //    v.VISITORID AS VisitorID,
        //    v.VISITREQUESTID AS Visitor_VisitRequestID, -- Alias to avoid conflict with vr.RequestID
        //    v.NAME AS Name,
        //    v.GENDER AS Gender,
        //    v.ADDRESS AS Address,
        //    v.NATIONALITY AS Nationality,
        //    v.CONTACTNUMBER AS ContactNumber,
        //    v.EMAILADDRESS AS EmailAddress,
        //    v.PHOTO AS Photo,
        //    v.ISIDPROOFPROVIDED AS IsIDProofProvided, -- Matches DB column name
        //    v.SYSTEMGENERATEDIDPROOFID AS SystemGeneratedIDProofID, -- Matches DB column name
        //    v.IDCARDTYPE AS IDCardType, -- Matches DB column name
        //    v.IDNUMBER AS IDNumber, -- Matches DB column name
        //    v.IDPHOTOPDF AS IDPhotoPDF, -- Matches DB column name
        //    v.ISPRIMARYPASSPHOTO AS IsPrimaryPassPhoto, -- Matches DB column name

        //    -- Vehicle Details (vd) - NEWLY ADDED
        //    vd.VEHICLEID AS VehicleID,
        //    vd.VISITREQUESTID AS VehicleDetails_VisitRequestID, -- Alias to avoid conflict
        //    vd.VEHICLETYPE AS VehicleType,
        //    vd.VEHICLENUMBER AS VehicleNumber,
        //    vd.DRIVERNAME AS DriverName,
        //    vd.DRIVERCONTACTNUMBER AS DriverContactNumber,
        //    vd.DRIVINGLICENSE AS DrivingLicense,
        //    vd.VEHICLERC AS VehicleRC,
        //    vd.OTHERDOCS AS OtherDocs,
        //    vd.COMPANYDRIVERNAME AS CompanyDriverName,
        //    vd.TAXICOMPANYNAME AS TaxiCompanyName,
        //    vd.TAXIDRIVERIDPROOF AS TaxiDriverIDProof,
        //    vd.TAXIDRIVERPHOTO AS TaxiDriverPhoto,
        //    vd.COMPANYVEHICLEOTHERDETAILS AS CompanyVehicleOtherDetails

        //FROM VISITREQUEST vr
        //LEFT JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
        //LEFT JOIN EMPLOYEE lue ON vr.LASTUPDATEDBY = lue.SYSTEMGENERATEDEMPLOYEEID -- Join for LastUpdatedByEmployee
        //LEFT JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
        //LEFT JOIN ESCORTASSIGNMENT ea ON vr.REQUESTID = ea.VISITREQUESTID
        //LEFT JOIN EMPLOYEE ee ON ea.ESCORTEMPLOYEEID = ee.SYSTEMGENERATEDEMPLOYEEID
        //LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
        //LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID -- NEW JOIN
        //WHERE vr.REQUESTID = :RequestId";

        //    using (var connection = CreateConnection())
        //    {
        //        var visitRequestDictionary = new Dictionary<int, VisitRequest>();

        //        // Dapper's multi-mapping function:
        //        // The order of types here must match the order of tables in the SELECT statement.
        //        // The splitOn parameter tells Dapper where each new object starts in the result set.
        //        await connection.QueryAsync<VisitRequest, Employee, Employee, Facility, EscortAssignment, Employee, Visitor, VehicleDetails, VisitRequest>(
        //            sql,
        //            (visitRequest, requestingEmployee, lastUpdatedByEmployee, targetFacility, escortAssignment, escortEmployee, visitor, vehicleDetails) =>
        //            {
        //                // Get or create the main VisitRequest object
        //                if (!visitRequestDictionary.TryGetValue(visitRequest.RequestId, out var existingRequest))
        //                {
        //                    existingRequest = visitRequest;
        //                    existingRequest.RequestingEmployee = requestingEmployee;
        //                    existingRequest.LastUpdatedByEmployee = lastUpdatedByEmployee;
        //                    existingRequest.TargetFacility = targetFacility;
        //                    existingRequest.Visitors = new List<Visitor>(); // Initialize collection
        //                                                                    // VehicleDetails is one-to-one, assign directly
        //                    existingRequest.VehicleDetails = vehicleDetails;
        //                    visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
        //                }

        //                // Add visitor if not null and not already added
        //                if (visitor != null && !existingRequest.Visitors.Any(v => v.VisitorId == visitor.VisitorId))
        //                {
        //                    existingRequest.Visitors.Add(visitor);
        //                }

        //                // Assign escort assignment if not null (one-to-one)
        //                if (escortAssignment != null && existingRequest.EscortAssignment == null)
        //                {
        //                    escortAssignment.EscortEmployee = escortEmployee; // Populate the escort employee
        //                    existingRequest.EscortAssignment = escortAssignment; // Assign the single object
        //                }

        //                return existingRequest;
        //            },
        //            new { RequestId = requestId }, // Parameter for the WHERE clause
        //                                           // The splitOn values are the names of the columns that mark the start of a new object.
        //                                           // These must match the aliases in the SQL query.
        //            splitOn: "SystemGeneratedEmployeeID,LastUpdatedByEmployee_SystemGeneratedEmployeeID,FacilityID,AssignmentID,EscortEmployee_SystemGeneratedEmployeeID,VisitorID,VehicleID"
        //        );

        //        return visitRequestDictionary.Values.FirstOrDefault();
        //    }
        //}

        /// <summary>
        /// Creates a new visit request record and returns the new ID.
        /// This method is designed to be called as part of a larger transaction.
        /// </summary>
        public async Task<int> CreateVisitRequestAsync(VisitRequest request, IDbTransaction transaction)
        {            

            var connection = transaction.Connection;

            // The RETURNING clause is used to get the new ID after the insert
            // This is a much more robust pattern than a separate SELECT NEXTVAL.
            var sql = @"
            INSERT INTO VISITREQUEST (
                REQUESTID, REQUESTINGEMPLOYEEID, REQUESTINGEMPLOYEESNAPSHOT,
                PURPOSEOFVISIT, DATEOFVISIT, TIMEOFVISITSTART, TIMEOFVISITEND,
                ACTUALEXITDATE, ACTUALEXITTIME, FACILITYID, CURRENTSTATUS,
                LASTUPDATEDBY, LASTUPDATEDTIMESTAMP, EMERGENCYCONTACTINFO, REMARKS, DEPARTMENTID
            ) VALUES (
                seq_visitrequest_id.NEXTVAL, :RequestingEmployeeId, :RequestingEmployeeSnapshot,
                :PurposeOfVisit, :DateOfVisit, :TimeOfVisitStart, :TimeOfVisitEnd,
                :ActualExitDate, :ActualExitTime, :FacilityId, :CurrentStatus,
                :LastUpdatedBy, :LastUpdatedTimestamp, :EmergencyContactInfo, :Remarks, :departmentid
            )
            RETURNING REQUESTID INTO :newId";

            // Create a DynamicParameters object to handle the output parameter
            var parameters = new DynamicParameters(request);
            parameters.Add(":newId", dbType: DbType.Int32, direction: ParameterDirection.Output);

            // Use ExecuteAsync with the output parameter
            await connection.ExecuteAsync(sql, parameters, transaction: transaction);

            // The new ID is retrieved from the output parameter
            var newRequestId = parameters.Get<int>(":newId");

            return newRequestId;
        }
        public async Task UpdateVisitRequestAsync(VisitRequest request, IDbTransaction transaction)
        {
            var sql = @"
                UPDATE VISITREQUEST SET
                    PURPOSEOFVISIT = :PurposeOfVisit,
                    DATEOFVISIT = :DateOfVisit,
                    TIMEOFVISITSTART = :TimeOfVisitStart,
                    TIMEOFVISITEND = :TimeOfVisitEnd,
                    FACILITYID = :FacilityId,
                    EMERGENCYCONTACTINFO = :EmergencyContactInfo,
                    REMARKS = :Remarks,
                    CURRENTSTATUS = :CurrentStatus,
                    LASTUPDATEDBY = :LastUpdatedBy,
                    LASTUPDATEDTIMESTAMP = :LastUpdatedTimestamp,
                    REQUESTINGEMPLOYEESNAPSHOT = :RequestingEmployeeSnapshot,
                    DEPARTMENTID = :DepartmentId
                WHERE REQUESTID = :RequestId";

            await transaction.Connection.ExecuteAsync(sql, request, transaction: transaction);
        }

        public async Task UpdateVisitRequestStatusAndLastUpdatedAsync(int requestId, string newStatus, int lastUpdatedByEmployeeId, IDbTransaction transaction)
        {
            var sql = @"
                UPDATE VISITREQUEST SET
                    CURRENTSTATUS = :NewStatus,
                    LASTUPDATEDBY = :LastUpdatedByEmployeeId,
                    LASTUPDATEDTIMESTAMP = SYSTIMESTAMP
                WHERE REQUESTID = :RequestId";

            await transaction.Connection.ExecuteAsync(sql, new { NewStatus = newStatus, LastUpdatedByEmployeeId = lastUpdatedByEmployeeId, RequestId = requestId }, transaction: transaction);
        }

        public async Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAndDepartmentAsync(string status, int departmentId)
        {
            var sql = @"
                SELECT
                    vr.REQUESTID AS RequestId,
                    vr.PURPOSEOFVISIT AS PurposeOfVisit,
                    vr.DATEOFVISIT AS DateOfVisit,
                    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
                    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
                    vr.CURRENTSTATUS AS CurrentStatus,
                    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    re.NAME AS Name,
                    tf.FACILITYID AS FacilityId,
                    tf.FACILITYNAME AS FacilityName,
                    v.VISITORID AS VisitorId,
                    v.NAME AS Name,
                    vd.VEHICLEID AS VehicleId,
                    vd.VEHICLENUMBER AS VehicleNumber
                FROM VISITREQUEST vr
                JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
                JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
                LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
                LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID
                WHERE vr.CURRENTSTATUS = :Status AND vr.DEPARTMENTID = :DepartmentId";

            using (var connection = CreateConnection())
            {
                var visitRequestDictionary = new Dictionary<int, VisitRequest>();
                await connection.QueryAsync<VisitRequest, Employee, Facility, Visitor, VehicleDetails, VisitRequest>(
                    sql,
                    (vr, re, tf, v, vd) =>
                    {
                        if (!visitRequestDictionary.TryGetValue(vr.RequestId, out var existingRequest))
                        {
                            existingRequest = vr;
                            existingRequest.RequestingEmployee = re;
                            existingRequest.TargetFacility = tf;
                            existingRequest.Visitors = new List<Visitor>();
                            existingRequest.VehicleDetails = vd;
                            visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
                        }
                        if (v != null && !existingRequest.Visitors.Any(visitor => visitor.VisitorId == v.VisitorId))
                        {
                            existingRequest.Visitors.Add(v);
                        }
                        return existingRequest;
                    },
                    new { Status = status, DepartmentId = departmentId },
                    splitOn: "SystemGeneratedEmployeeId,FacilityId,VisitorId,VehicleId"
                );
                return visitRequestDictionary.Values;
            }
        }

        public async Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAndFacilityAsync(string status, int facilityId)
        {
            var sql = @"
                SELECT
                    vr.REQUESTID AS RequestId,
                    vr.PURPOSEOFVISIT AS PurposeOfVisit,
                    vr.DATEOFVISIT AS DateOfVisit,
                    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
                    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
                    vr.CURRENTSTATUS AS CurrentStatus,
                    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    re.NAME AS Name,
                    tf.FACILITYID AS FacilityId,
                    tf.FACILITYNAME AS FacilityName,
                    v.VISITORID AS VisitorId,
                    v.NAME AS Name,
                    vd.VEHICLEID AS VehicleId,
                    vd.VEHICLENUMBER AS VehicleNumber
                FROM VISITREQUEST vr
                JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
                JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
                LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
                LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID
                WHERE vr.CURRENTSTATUS = :Status AND vr.FACILITYID = :FacilityId";

            using (var connection = CreateConnection())
            {
                var visitRequestDictionary = new Dictionary<int, VisitRequest>();
                await connection.QueryAsync<VisitRequest, Employee, Facility, Visitor, VehicleDetails, VisitRequest>(
                    sql,
                    (vr, re, tf, v, vd) =>
                    {
                        if (!visitRequestDictionary.TryGetValue(vr.RequestId, out var existingRequest))
                        {
                            existingRequest = vr;
                            existingRequest.RequestingEmployee = re;
                            existingRequest.TargetFacility = tf;
                            existingRequest.Visitors = new List<Visitor>();
                            existingRequest.VehicleDetails = vd;
                            visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
                        }
                        if (v != null && !existingRequest.Visitors.Any(visitor => visitor.VisitorId == v.VisitorId))
                        {
                            existingRequest.Visitors.Add(v);
                        }
                        return existingRequest;
                    },
                    new { Status = status, FacilityId = facilityId },
                    splitOn: "SystemGeneratedEmployeeId,FacilityId,VisitorId,VehicleId"
                );
                return visitRequestDictionary.Values;
            }
        }

        public async Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAsync(string status)
        {
            var sql = @"
                SELECT
                    vr.REQUESTID AS RequestId,
                    vr.PURPOSEOFVISIT AS PurposeOfVisit,
                    vr.DATEOFVISIT AS DateOfVisit,
                    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
                    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
                    vr.CURRENTSTATUS AS CurrentStatus,
                    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    re.NAME AS Name,
                    tf.FACILITYID AS FacilityId,
                    tf.FACILITYNAME AS FacilityName,
                    v.VISITORID AS VisitorId,
                    v.NAME AS Name,
                    vd.VEHICLEID AS VehicleId,
                    vd.VEHICLENUMBER AS VehicleNumber
                FROM VISITREQUEST vr
                JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
                JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
                LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
                LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID
                WHERE vr.CURRENTSTATUS = :Status";

            using (var connection = CreateConnection())
            {
                var visitRequestDictionary = new Dictionary<int, VisitRequest>();
                await connection.QueryAsync<VisitRequest, Employee, Facility, Visitor, VehicleDetails, VisitRequest>(
                    sql,
                    (vr, re, tf, v, vd) =>
                    {
                        if (!visitRequestDictionary.TryGetValue(vr.RequestId, out var existingRequest))
                        {
                            existingRequest = vr;
                            existingRequest.RequestingEmployee = re;
                            existingRequest.TargetFacility = tf;
                            existingRequest.Visitors = new List<Visitor>();
                            existingRequest.VehicleDetails = vd;
                            visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
                        }
                        if (v != null && !existingRequest.Visitors.Any(visitor => visitor.VisitorId == v.VisitorId))
                        {
                            existingRequest.Visitors.Add(v);
                        }
                        return existingRequest;
                    },
                    new { Status = status },
                    splitOn: "SystemGeneratedEmployeeId,FacilityId,VisitorId,VehicleId"
                );
                return visitRequestDictionary.Values;
            }
        }

        public async Task<IEnumerable<VisitRequest>> GetOwnVisitRequestsAsync(int requestingEmployeeId)
        {
            var sql = @"
                SELECT
                    vr.REQUESTID AS RequestId,
                    vr.PURPOSEOFVISIT AS PurposeOfVisit,
                    vr.DATEOFVISIT AS DateOfVisit,
                    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
                    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
                    vr.CURRENTSTATUS AS CurrentStatus,
                    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    re.NAME AS Name,
                    tf.FACILITYID AS FacilityId,
                    tf.FACILITYNAME AS FacilityName,
                    v.VISITORID AS VisitorId,
                    v.NAME AS Name,
                    vd.VEHICLEID AS VehicleId,
                    vd.VEHICLENUMBER AS VehicleNumber
                FROM VISITREQUEST vr
                JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
                JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
                LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
                LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID
                WHERE vr.REQUESTINGEMPLOYEEID = :RequestingEmployeeId";

            using (var connection = CreateConnection())
            {
                var visitRequestDictionary = new Dictionary<int, VisitRequest>();
                await connection.QueryAsync<VisitRequest, Employee, Facility, Visitor, VehicleDetails, VisitRequest>(
                    sql,
                    (vr, re, tf, v, vd) =>
                    {
                        if (!visitRequestDictionary.TryGetValue(vr.RequestId, out var existingRequest))
                        {
                            existingRequest = vr;
                            existingRequest.RequestingEmployee = re;
                            existingRequest.TargetFacility = tf;
                            existingRequest.Visitors = new List<Visitor>();
                            existingRequest.VehicleDetails = vd;
                            visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
                        }
                        if (v != null && !existingRequest.Visitors.Any(visitor => visitor.VisitorId == v.VisitorId))
                        {
                            existingRequest.Visitors.Add(v);
                        }
                        return existingRequest;
                    },
                    new { RequestingEmployeeId = requestingEmployeeId },
                    splitOn: "SystemGeneratedEmployeeId,FacilityId,VisitorId,VehicleId"
                );
                return visitRequestDictionary.Values;
            }
        }        
    }
}
