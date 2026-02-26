using Dapper;
using Enum;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using System.Xml.Linq;
using Vms.Models;
using Vms.Models.DTO;
using Vms.Enum;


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
        Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAndDepartmentAndFacilityAsync(string status, int departmentId, int facilityId);
        Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAndFacilityAsync(string status, int facilityId);
        Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAsync(string status); // For Security Desk
        Task<IEnumerable<VisitRequest>> GetOwnVisitRequestsAsync(int requestingEmployeeId);

        Task<IEnumerable<VisitRequest>> GetReportRequestsAsync(int currentEmployeeId, DateTime fromDate, DateTime toDate);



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
            var sql = @"
        SELECT
            vr.REQUESTID AS RequestId,
            vr.REQUESTINGEMPLOYEEID AS RequestingEmployeeId,
            vr.REQUESTINGEMPLOYEESNAPSHOT AS RequestingEmployeeSnapshot,
            vr.PURPOSEOFVISIT AS PurposeOfVisit,
            vr.DATEOFVISIT AS DateOfVisit,
            vr.TIMEOFVISITSTART AS TimeOfVisitStart,
            vr.TIMEOFVISITEND AS TimeOfVisitEnd,
            vr.ACTUALEXITDATE AS ActualExitDate,
            vr.ACTUALEXITTIME AS ActualExitTime,
            vr.FACILITYID AS FacilityId,
            vr.CURRENTSTATUS AS CurrentStatus,
            vr.LASTUPDATEDBY AS LastUpdatedBy,
            vr.LASTUPDATEDTIMESTAMP AS LastUpdatedTimestamp,
            vr.EMERGENCYCONTACTINFO AS EmergencyContactInfo,
            vr.REMARKS AS Remarks,
            vr.DEPARTMENTID AS DepartmentId,
            vr.PLACEOFVISIT AS PlaceOfVisit,
            vr.APPLICATIONDATE AS ApplicationDate,


            -- Requesting Employee (re) - Aliases prefixed with RE_
            re.SYSTEMGENERATEDEMPLOYEEID AS RE_SysGenEmpID,
            re.EMPLOYEEID AS RE_EmployeeID,
            re.NAME AS RE_Name,
            re.DESIGNATION AS RE_Designation,
            re.CONTACTINFORMATION AS RE_ContactInformation,
            re.ALTERNATECONTACTINFORMATION AS RE_AltContactInfo,
            re.FACILITYID AS RE_FacilityID,             

            -- Last Updated By Employee (lue) - Aliases prefixed with LUE_
            lue.SYSTEMGENERATEDEMPLOYEEID AS LUE_SysGenEmpID,
            lue.EMPLOYEEID AS LUE_EmployeeID,
            lue.NAME AS LUE_Name,
            lue.DESIGNATION AS LUE_Designation,
            lue.CONTACTINFORMATION AS LUE_ContactInfo,
            lue.ALTERNATECONTACTINFORMATION AS LUE_AltContactInfo,
            lue.FACILITYID AS LUE_FacilityID,             

            -- Target Facility (tf)
            tf.FACILITYID AS FacilityID,
            tf.FACILITYNAME AS FacilityName,
            tf.FACILITYADDRESS AS FacilityAddress,

            -- Escort Assignment (ea)
            ea.ASSIGNMENTID AS AssignmentID,
            ea.VISITREQUESTID AS VisitRequestID,
            ea.ESCORTEMPLOYEEID AS EscortEmployeeID,

            -- Escort Employee (ee) - Aliases prefixed with EE_
            ee.SYSTEMGENERATEDEMPLOYEEID AS EE_SysGenEmpID,
            ee.EMPLOYEEID AS EE_EmployeeID,
            ee.NAME AS EE_Name,
            ee.DESIGNATION AS EE_Designation,
            ee.CONTACTINFORMATION AS EE_ContactInfo,
            ee.ALTERNATECONTACTINFORMATION AS EE_AltContactInfo,
            ee.FACILITYID AS EE_FacilityID,             
            
            -- Visitor (v)
            v.VISITORID AS VisitorID,
            v.VISITREQUESTID AS Visitor_VisitRequestID,
            v.NAME AS Name, -- Aliased to avoid conflict with employee name
            v.GENDER AS Gender,
            v.ADDRESS AS Address,
            v.NATIONALITY AS Nationality,
            v.CONTACTNUMBER AS ContactNumber,
            v.EMAILADDRESS AS EmailAddress,
            v.PHOTO AS Photo,
            v.ISIDPROOFPROVIDED AS IsIDProofProvided,
            v.SYSTEMGENERATEDIDPROOFID AS SystemGeneratedIDProofID,
            v.IDCARDTYPE AS IdCardType,
            v.IDNUMBER AS IdNumber,
            v.IDPHOTOPDF AS IdPhotoPdf,
            v.ISPRIMARYPASSPHOTO AS IsPrimaryPassPhoto,

            -- Vehicle Details (vd)
            vd.VEHICLEID AS VehicleID,
            vd.VISITREQUESTID AS VehicleDetails_VisitRequestID,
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
            vd.COMPANYVEHICLEOTHERDETAILS AS CompanyVehicleOtherDetails,

            -- Approval History (ah)
            ah.HISTORYID AS HistoryId,
            ah.VISITREQUESTID AS ApprovalHistory_VisitRequestId,
            ah.APPROVEREMPLOYEEID AS ApproverEmployeeId,
            ah.ACTION AS Action,
            ah.COMMENTS AS Comments,
            ah.TIMESTAMP AS Timestamp,
            ah.PREVIOUSSTATUS AS PreviousStatus,
            ah.NEWSTATUS AS NewStatus,

            -- Approver Employee for Approval History (ahe) - Aliases prefixed with AHE_
            ahe.SYSTEMGENERATEDEMPLOYEEID AS AHE_SysGenEmpID,
            ahe.EMPLOYEEID AS AHE_EmployeeID,
            ahe.NAME AS AHE_Name,
            ahe.DESIGNATION AS AHE_Designation,
            ahe.CONTACTINFORMATION AS AHE_ContactInfo,
            ahe.ALTERNATECONTACTINFORMATION AS AHE_AltContactInfo,
            ahe.FACILITYID AS AHE_FacilityID

        FROM VISITREQUEST vr
        LEFT JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
        LEFT JOIN EMPLOYEE lue ON vr.LASTUPDATEDBY = lue.SYSTEMGENERATEDEMPLOYEEID
        LEFT JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
        LEFT JOIN ESCORTASSIGNMENT ea ON vr.REQUESTID = ea.VISITREQUESTID
        LEFT JOIN EMPLOYEE ee ON ea.ESCORTEMPLOYEEID = ee.SYSTEMGENERATEDEMPLOYEEID
        LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
        LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID
        LEFT JOIN APPROVALHISTORY ah ON vr.REQUESTID = ah.VISITREQUESTID
        LEFT JOIN EMPLOYEE ahe ON ah.APPROVEREMPLOYEEID = ahe.SYSTEMGENERATEDEMPLOYEEID
        WHERE vr.REQUESTID = :RequestId
        ORDER BY ah.TIMESTAMP ASC"; // Order history by timestamp

            using (var connection = CreateConnection())
            {
                var visitRequestDictionary = new Dictionary<int, VisitRequest>();

                // Define the types for multi-mapping
                var types = new[]
                {
            typeof(VisitRequest),
            typeof(object), // Requesting Employee - Now typeof(object)!
            typeof(object), // Last Updated By Employee - Now typeof(object)!
            typeof(Facility),
            typeof(EscortAssignment),
            typeof(object), // Escort Employee - Now typeof(object)!
            typeof(Visitor),
            typeof(VehicleDetails),
            typeof(ApprovalHistory),
            typeof(object) // Approver Employee for Approval History - Now typeof(object)!
        };

                // Dapper's multi-mapping function using the types array
                await connection.QueryAsync<VisitRequest>(
                    sql, types,
                    (objects) =>
                    {
                        // Cast the objects array elements to their respective types
                        var vr = (VisitRequest)objects[0];
                        var reDynamic = (dynamic)objects[1]; // Correct, as the underlying object is now dynamic (an ExpandoObject or similar)
                        var lueDynamic = (dynamic)objects[2]; // Correct
                        var tf = (Facility)objects[3];
                        var ea = (EscortAssignment)objects[4];
                        var eeDynamic = (dynamic)objects[5]; // Correct
                        var v = (Visitor)objects[6];
                        var vd = (VehicleDetails)objects[7];
                        var ah = (ApprovalHistory)objects[8];
                        var aheDynamic = (dynamic)objects[9]; // Correct

                        // Get or create the main VisitRequest object
                        if (!visitRequestDictionary.TryGetValue(vr.RequestId, out var existingRequest))
                        {
                            existingRequest = vr;
                            existingRequest.Visitors = new List<Visitor>(); // Initialize collection
                            existingRequest.ApprovalHistory = new List<ApprovalHistory>(); // Initialize history collection
                            existingRequest.VehicleDetails = vd; // VehicleDetails is one-to-one, assign directly
                            visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
                        }

                        // Manually map RequestingEmployee from dynamic
                        if (reDynamic != null)
                        {
                            existingRequest.RequestingEmployee = new Employee
                            {
                                SystemGeneratedEmployeeId = (int)reDynamic.RE_SYSGENEMPID,
                                EmployeeId = reDynamic.RE_EMPLOYEEID,
                                Name = reDynamic.RE_NAME,
                                Designation = reDynamic.RE_DESIGNATION,
                                ContactInformation = reDynamic.RE_CONTACTINFORMATION,
                                AlternateContactInformation = reDynamic.RE_ALTCONTACTINFO,
                                FacilityId = (int)reDynamic.RE_FACILITYID,
                            };
                        }

                        // Manually map LastUpdatedByEmployee from dynamic
                        if (lueDynamic != null && lueDynamic.LUE_SYSGENEMPID != null)
                        {
                            existingRequest.LastUpdatedByEmployee = new Employee
                            {
                                SystemGeneratedEmployeeId = (int)lueDynamic.LUE_SYSGENEMPID,
                                EmployeeId = lueDynamic.LUE_EMPLOYEEID,
                                Name = lueDynamic.LUE_NAME,
                                Designation = lueDynamic.LUE_DESIGNATION,
                                ContactInformation = lueDynamic.LUE_ContactInfo,
                                AlternateContactInformation = lueDynamic.LUE_ALTCONTACTINFO,
                                FacilityId = (int)lueDynamic.LUE_FACILITYID,
                            };
                        }

                        // Assign target facility
                        existingRequest.TargetFacility = tf;

                        // Assign escort assignment if not null (one-to-one)
                        if (ea != null)
                        {
                            if (eeDynamic != null && eeDynamic.EE_SYSGENEMPID != null)
                            {
                                ea.EscortEmployee = new Employee
                                {
                                    SystemGeneratedEmployeeId = (int)eeDynamic.EE_SYSGENEMPID,
                                    EmployeeId = eeDynamic.EE_EMPLOYEEID,
                                    Name = eeDynamic.EE_NAME,
                                    Designation = eeDynamic.EE_DESIGNATION,
                                    ContactInformation = eeDynamic.EE_CONTACTINFO,
                                    AlternateContactInformation = eeDynamic.EE_ALTCONTACTINFO,
                                    FacilityId = (int)eeDynamic.EE_FACILITYID,
                                };
                            }
                            existingRequest.EscortAssignment = ea;
                        }

                        // Add visitor if not null and not already added
                        if (v != null && !existingRequest.Visitors.Any(visitor => visitor.VisitorId == v.VisitorId))
                        {
                            existingRequest.Visitors.Add(v);
                        }

                        // Add approval history if not null and not already added
                        if (ah != null && !existingRequest.ApprovalHistory.Any(history => history.HistoryId == ah.HistoryId))
                        {
                            if (aheDynamic != null && aheDynamic.AHE_SYSGENEMPID != null)
                            {
                                ah.ApproverEmployee = new Employee
                                {
                                    SystemGeneratedEmployeeId = (int)aheDynamic.AHE_SYSGENEMPID,
                                    EmployeeId = aheDynamic.AHE_EMPLOYEEID,
                                    Name = aheDynamic.AHE_NAME,
                                    Designation = aheDynamic.AHE_DESIGNATION,
                                    ContactInformation = aheDynamic.AHE_CONTACTINFO,
                                    AlternateContactInformation = aheDynamic.AHE_ALTCONTACTINFO,
                                    FacilityId = (int)aheDynamic.AHE_FACILITYID,
                                };
                            }

                            existingRequest.ApprovalHistory.Add(ah);
                        }

                        return existingRequest;
                    },
                    new { RequestId = requestId }, // Parameter for the WHERE clause
                                                   // The splitOn values are the names of the columns that mark the start of a new object.
                                                   // These must match the aliases in the SQL query.
                    splitOn: "RE_SysGenEmpID,LUE_SysGenEmpID,FacilityID,AssignmentID,EE_SysGenEmpID,VisitorID,VehicleID,HistoryId,AHE_SysGenEmpID"
                );

                return visitRequestDictionary.Values.FirstOrDefault();
            }
        }


        // non manual mapping example
        //public async Task<VisitRequest> GetVisitRequestByIdAsync(int requestId)
        //{
        //    // Use AS aliases to map Oracle's UPPERCASE column names to C#'s PascalCase properties.
        //    // This query fetches the visit request, the requesting employee, the escort, the facility,
        //    // all visitors, and vehicle details in a single round-trip to the database.
        //    var sql = @"
        //        SELECT
        //            vr.REQUESTID AS RequestId, -- Matches DB column name
        //            vr.REQUESTINGEMPLOYEEID AS RequestingEmployeeId,
        //            vr.REQUESTINGEMPLOYEESNAPSHOT AS RequestingEmployeeSnapshot,
        //            vr.PURPOSEOFVISIT AS PurposeOfVisit,
        //            vr.DATEOFVISIT AS DateOfVisit,
        //            vr.TIMEOFVISITSTART AS TimeOfVisitStart,
        //            vr.TIMEOFVISITEND AS TimeOfVisitEnd,
        //            vr.ACTUALEXITDATE AS ActualExitDate,
        //            vr.ACTUALEXITTIME AS ActualExitTime,
        //            vr.FACILITYID AS FacilityId, -- Matches DB column name
        //            vr.CURRENTSTATUS AS CurrentStatus,
        //            vr.LASTUPDATEDBY AS LastUpdatedBy,
        //            vr.LASTUPDATEDTIMESTAMP AS LastUpdatedTimestamp,
        //            vr.EMERGENCYCONTACTINFO AS EmergencyContactInfo,
        //            vr.REMARKS AS Remarks,
        //            vr.DEPARTMENTID AS DEPARTMENTID,

        //            -- Requesting Employee (re)
        //            re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeID,
        //            re.EMPLOYEEID AS EmployeeID,
        //            re.NAME AS Name,
        //            re.DESIGNATION AS Designation,
        //            re.CONTACTINFORMATION AS ContactInformation,
        //            re.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
        //            re.FACILITYID AS FacilityID,
        //            re.PASSWORDHASH AS PasswordHash,
        //            re.ISACTIVE AS IsActive,

        //            -- Last Updated By Employee (lue)
        //            lue.SYSTEMGENERATEDEMPLOYEEID AS LastUpdatedByEmployee_SystemGeneratedEmployeeID,
        //            lue.EMPLOYEEID AS EmployeeID,
        //            lue.NAME AS Name,
        //            lue.DESIGNATION AS Designation,
        //            lue.CONTACTINFORMATION AS ContactInformation,
        //            lue.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
        //            lue.FACILITYID AS FacilityID,                   

        //            -- Target Facility (tf)
        //            tf.FACILITYID AS FacilityID,
        //            tf.FACILITYNAME AS FacilityName,
        //            tf.FACILITYADDRESS AS FacilityAddress,

        //            -- Escort Assignment (ea)
        //            ea.ASSIGNMENTID AS AssignmentID,
        //            ea.VISITREQUESTID AS VisitRequestID, -- This will map to VisitRequestID in EscortAssignment
        //            ea.ESCORTEMPLOYEEID AS EscortEmployeeID,

        //            -- Escort Employee (ee)
        //            ee.SYSTEMGENERATEDEMPLOYEEID AS EscortEmployee_SystemGeneratedEmployeeID,
        //            ee.EMPLOYEEID AS EmployeeID,
        //            ee.NAME AS Name,
        //            ee.DESIGNATION AS Designation,
        //            ee.CONTACTINFORMATION AS ContactInformation,
        //            ee.ALTERNATECONTACTINFORMATION AS AlternateContactInformation,
        //            ee.FACILITYID AS FacilityID,                    

        //            -- Visitor (v)
        //            v.VISITORID AS VisitorID,
        //            v.VISITREQUESTID AS Visitor_VisitRequestID, -- Alias to avoid conflict with vr.RequestID
        //            v.NAME AS Name,
        //            v.GENDER AS Gender,
        //            v.ADDRESS AS Address,
        //            v.NATIONALITY AS Nationality,
        //            v.CONTACTNUMBER AS ContactNumber,
        //            v.EMAILADDRESS AS EmailAddress,
        //            v.PHOTO AS Photo,
        //            v.ISIDPROOFPROVIDED AS IsIDProofProvided, -- Matches DB column name
        //            v.SYSTEMGENERATEDIDPROOFID AS SystemGeneratedIDProofID, -- Matches DB column name
        //            v.IDCARDTYPE AS IDCardType, -- Matches DB column name
        //            v.IDNUMBER AS IDNumber, -- Matches DB column name
        //            v.IDPHOTOPDF AS IDPhotoPDF, -- Matches DB column name
        //            v.ISPRIMARYPASSPHOTO AS IsPrimaryPassPhoto, -- Matches DB column name

        //            -- Vehicle Details (vd) - NEWLY ADDED
        //            vd.VEHICLEID AS VehicleID,
        //            vd.VISITREQUESTID AS VehicleDetails_VisitRequestID, -- Alias to avoid conflict
        //            vd.VEHICLETYPE AS VehicleType,
        //            vd.VEHICLENUMBER AS VehicleNumber,
        //            vd.DRIVERNAME AS DriverName,
        //            vd.DRIVERCONTACTNUMBER AS DriverContactNumber,
        //            vd.DRIVINGLICENSE AS DrivingLicense,
        //            vd.VEHICLERC AS VehicleRC,
        //            vd.OTHERDOCS AS OtherDocs,
        //            vd.COMPANYDRIVERNAME AS CompanyDriverName,
        //            vd.TAXICOMPANYNAME AS TaxiCompanyName,
        //            vd.TAXIDRIVERIDPROOF AS TaxiDriverIDProof,
        //            vd.TAXIDRIVERPHOTO AS TaxiDriverPhoto,
        //            vd.COMPANYVEHICLEOTHERDETAILS AS CompanyVehicleOtherDetails

        //        FROM VISITREQUEST vr
        //        LEFT JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
        //        LEFT JOIN EMPLOYEE lue ON vr.LASTUPDATEDBY = lue.SYSTEMGENERATEDEMPLOYEEID -- Join for LastUpdatedByEmployee
        //        LEFT JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
        //        LEFT JOIN ESCORTASSIGNMENT ea ON vr.REQUESTID = ea.VISITREQUESTID
        //        LEFT JOIN EMPLOYEE ee ON ea.ESCORTEMPLOYEEID = ee.SYSTEMGENERATEDEMPLOYEEID
        //        LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
        //        LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID -- NEW JOIN
        //        WHERE vr.REQUESTID = :RequestId";

        //    using (var connection = CreateConnection())
        //    {
        //        var visitRequestDictionary = new Dictionary<int, VisitRequest>();

        //        // Define the types for multi-mapping using a Type array.
        //        // The order here must match the order of tables in the SELECT statement.
        //        var types = new[]
        //        {
        //            typeof(VisitRequest),
        //            typeof(Employee), // Requesting Employee
        //            typeof(Employee), // Last Updated By Employee
        //            typeof(Facility),
        //            typeof(EscortAssignment),
        //            typeof(Employee), // Escort Employee
        //            typeof(Visitor),
        //            typeof(VehicleDetails)
        //        };

        //        // The map function now takes an object[] array, and you cast each element.
        //        await connection.QueryAsync<VisitRequest>(
        //            sql,
        //            types, // Pass the array of types here (Corrected position)
        //            (objects) => // The map function (Corrected position)
        //            {
        //                // Cast each object in the array to its correct type
        //                var visitRequest = (VisitRequest)objects[0];
        //                var requestingEmployee = (Employee)objects[1];
        //                var lastUpdatedByEmployee = (Employee)objects[2];
        //                var targetFacility = (Facility)objects[3];
        //                var escortAssignment = (EscortAssignment)objects[4];
        //                var escortEmployee = (Employee)objects[5];
        //                var visitor = (Visitor)objects[6];
        //                var vehicleDetails = (VehicleDetails)objects[7]; // Cast VehicleDetails here

        //                // Get or create the main VisitRequest object
        //                if (!visitRequestDictionary.TryGetValue(visitRequest.RequestId, out var existingRequest))
        //                {
        //                    existingRequest = visitRequest;
        //                    existingRequest.RequestingEmployee = requestingEmployee;
        //                    existingRequest.LastUpdatedByEmployee = lastUpdatedByEmployee;
        //                    existingRequest.TargetFacility = targetFacility;
        //                    existingRequest.Visitors = new List<Visitor>(); // Initialize collection
        //                    existingRequest.VehicleDetails = vehicleDetails; // Assign VehicleDetails here
        //                    visitRequestDictionary.Add(existingRequest.RequestId, existingRequest);
        //                }

        //                // Add visitor if not null and not already added
        //                if (visitor != null && !existingRequest.Visitors.Any(v => v.VisitorId == visitor.VisitorId))
        //                {
        //                    existingRequest.Visitors.Add(visitor);
        //                }

        //                // Assign escort assignment if not null (one-to-one)
        //                if (escortAssignment != null && existingRequest.EscortAssignment == null) // Check if already assigned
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
                LASTUPDATEDBY, LASTUPDATEDTIMESTAMP, EMERGENCYCONTACTINFO, REMARKS, DEPARTMENTID, PlaceOfVisit,APPLICATIONDATE
            ) VALUES (
                seq_visitrequest_id.NEXTVAL, :RequestingEmployeeId, :RequestingEmployeeSnapshot,
                :PurposeOfVisit, :DateOfVisit, :TimeOfVisitStart, :TimeOfVisitEnd,
                :ActualExitDate, :ActualExitTime, :FacilityId, :CurrentStatus,
                :LastUpdatedBy, :LastUpdatedTimestamp, :EmergencyContactInfo, :Remarks, :departmentid, :PlaceOfVisit, :ApplicationDate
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
                    PLACEOFVISIT = :PlaceOfVisit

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
                    vr.PLACEOFVISIT AS PlaceOfVisit,
                    vr.APPLICATIONDATE AS ApplicationDate,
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
                WHERE vr.CURRENTSTATUS = :Status AND vr.DEPARTMENTID = :DepartmentId order by RequestId desc";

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

        public async Task<IEnumerable<VisitRequest>> GetVisitRequestsByStatusAndDepartmentAndFacilityAsync(string status, int departmentId, int facilityId)
        {
            var sql = @"
                SELECT
                    vr.REQUESTID AS RequestId,
                    vr.PURPOSEOFVISIT AS PurposeOfVisit,
                    vr.DATEOFVISIT AS DateOfVisit,
                    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
                    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
                    vr.CURRENTSTATUS AS CurrentStatus,
                    vr.PLACEOFVISIT AS PlaceOfVisit,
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
                WHERE vr.CURRENTSTATUS = :Status AND vr.DEPARTMENTID = :DepartmentId AND vr.FACILITYID= :FacilityId";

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
                    new { Status = status, DepartmentId = departmentId, FacilityId = facilityId },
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
                    vr.PLACEOFVISIT AS PlaceOfVisit,
                    vr.APPLICATIONDATE AS ApplicationDate,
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
                WHERE vr.CURRENTSTATUS = :Status AND vr.FACILITYID = :FacilityId order by RequestId desc";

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
                    vr.PLACEOFVISIT AS PlaceOfVisit,
                    vr.APPLICATIONDATE AS ApplicationDate,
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
                WHERE vr.CURRENTSTATUS = :Status order by RequestId desc";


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
                    vr.PLACEOFVISIT AS PlaceOfVisit,
                    vr.APPLICATIONDATE AS ApplicationDate,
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
                WHERE vr.REQUESTINGEMPLOYEEID = :RequestingEmployeeId order by RequestId desc";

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

        public async Task<IEnumerable<VisitRequest>> GetReportRequestsAsync(int currentEmployeeId, DateTime fromDate, DateTime toDate)
        {
            using var connection = CreateConnection();

            toDate = toDate.Date.AddDays(1).AddSeconds(-1);
            // Step 1: Get all roles for logged-in employee
            var rolesData = (await connection.QueryAsync<(string RoleName, int RoleId)>(
                @"SELECT r.ROLENAME, r.ROLEID
          FROM USERROLE ur
          JOIN ROLE r ON ur.ROLEID = r.ROLEID
          WHERE ur.EMPLOYEEID = :EmployeeId",
                new { EmployeeId = currentEmployeeId }
            )).ToList();

             var roles = rolesData.Select(r => r.RoleName).ToList();
            int roleId = rolesData.Any() ? rolesData[0].RoleId : 0; // safe retrieval

            // Step 2: Fetch facility ID for Facility Admin
            var facilityId = await connection.ExecuteScalarAsync<int?>(
                "SELECT FACILITYID FROM EMPLOYEE WHERE SYSTEMGENERATEDEMPLOYEEID = :EmployeeId",
                new { EmployeeId = currentEmployeeId }
            );

            // Step 3: Base query
            var sql = @"
                SELECT
                    vr.REQUESTID AS RequestId,
                    vr.PURPOSEOFVISIT AS PurposeOfVisit,
                    vr.DATEOFVISIT AS DateOfVisit,
                    vr.TIMEOFVISITSTART AS TimeOfVisitStart,
                    vr.TIMEOFVISITEND AS TimeOfVisitEnd,
                    vr.CURRENTSTATUS AS CurrentStatus,
                    vr.PLACEOFVISIT AS PlaceOfVisit,
                    vr.APPLICATIONDATE AS ApplicationDate,
                    re.SYSTEMGENERATEDEMPLOYEEID AS SystemGeneratedEmployeeId,
                    re.NAME AS EmployeeName,
                    tf.FACILITYID AS FacilityId,
                    tf.FACILITYNAME AS FacilityName,
                    v.VISITORID AS VisitorId,
                    v.NAME AS VisitorName,
                    vd.VEHICLEID AS VehicleId,
                    vd.VEHICLENUMBER AS VehicleNumber
                FROM VISITREQUEST vr
                JOIN EMPLOYEE re ON vr.REQUESTINGEMPLOYEEID = re.SYSTEMGENERATEDEMPLOYEEID
                JOIN FACILITY tf ON vr.FACILITYID = tf.FACILITYID
                LEFT JOIN VISITOR v ON vr.REQUESTID = v.VISITREQUESTID
                LEFT JOIN VEHICLEDETAILS vd ON vr.REQUESTID = vd.VISITREQUESTID
                LEFT JOIN APPROVALHISTORY ah ON ah.VISITREQUESTID = vr.REQUESTID
                WHERE vr.APPLICATIONDATE BETWEEN :FromDate AND :ToDate";

            // Step 4: Role-based filters using EnumRole

            if ((roles.Contains(EnumRole.Facility_Admin.GetDescription()) || roles.Contains(EnumRole.Facility_based_Application_Administrator.GetDescription())) && facilityId.HasValue)
            {
                sql += " AND tf.FACILITYID = :FacilityId";
            }
            else if(roles.Contains(EnumRole.HOD.GetDescription()))
            {
                sql += " AND ah.approveremployeeid = :CurrentEmployeeId";
            }
            else if (roles.Contains(EnumRole.Security_Desk1.GetDescription()))
            {
                sql += " AND ah.approveremployeeid = :CurrentEmployeeId";
            }
            else if (roles.Contains(EnumRole.Security_Desk2.GetDescription()))
            {
                sql += " AND ah.approveremployeeid = :CurrentEmployeeId";
            }            
            else
            {
                sql += " AND vr.REQUESTINGEMPLOYEEID = :CurrentEmployeeId"; // default → only own requests
            }

            sql += " ORDER BY vr.REQUESTID DESC";

            // Step 5: Execute query with multi-mapping
            var visitRequestDictionary = new Dictionary<int, VisitRequest>();

            var requests = await connection.QueryAsync<VisitRequest, Employee, Facility, Visitor, VehicleDetails, VisitRequest>(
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
                        existingRequest.Visitors.Add(v);

                    return existingRequest;
                },
                new
                {
                    CurrentEmployeeId = currentEmployeeId, // now correctly used for HOD/Security Desk 1/2
                    FacilityId = facilityId,
                    FromDate = fromDate,
                    ToDate = toDate
                },
                splitOn: "SYSTEMGENERATEDEMPLOYEEID,FACILITYID,VISITORID,VEHICLEID"
            );

            return visitRequestDictionary.Values;
        }


    }
}
