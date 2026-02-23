using Enum;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using System.Transactions;
using Vms.Models;
using Vms.Models.DTO;
using VmsApi.Repositories;
using Vms.Enum;

namespace VmsApi.Services
{
    public interface IVisitRequestService
    {
        Task<int> CreateVisitRequestAsync(VisitRequestCreateDto request, int requestingEmployeeSystemGeneratedId);
        Task<VisitRequestDetailsDto> GetVisitRequestDetailsAsync(int requestId);

        //Task UpdateVisitRequestStatusAsync(int requestId, string newStatus, int? newAssigneeId, string comments, int approverId, string approverRole, string action);
        //Task<IEnumerable<VisitRequest>> GetRequestsForUserAsync(int employeeId);

        // Approval Flow Methods
        Task<bool> ApproveVisitRequestByHodAsync(ApprovalActionDto actionDto, int hodEmployeeSystemGeneratedId);
        Task<bool> RejectVisitRequestByHodAsync(ApprovalActionDto actionDto, int hodEmployeeSystemGeneratedId);
        Task<bool> ReturnVisitRequestForClarificationAsync(ApprovalActionDto actionDto, int approverEmployeeSystemGeneratedId);
        //Task<bool> ResubmitVisitRequestAsync(int requestId, VisitRequestCreateDto updatedRequestDto, int requestingEmployeeSystemGeneratedId);
        Task<bool> CancelVisitRequestAsync(ApprovalActionDto actionDto, int requestingEmployeeSystemGeneratedId);
        Task<bool> ForwardVisitRequestToFacilityAdminAsync(ApprovalActionDto actionDto, int hodEmployeeSystemGeneratedId);
        Task<bool> ApproveVisitRequestByFacilityAdminAsync(ApprovalActionDto actionDto, int facilityAdminEmployeeSystemGeneratedId);
        Task<bool> RejectVisitRequestByFacilityAdminAsync(ApprovalActionDto actionDto, int hodEmployeeSystemGeneratedId);
        Task<bool> CaptureVisitorPhotoAndForwardToSecurityDesk2Async(ApprovalActionDto actionDto, int securityDesk1EmployeeSystemGeneratedId);
        Task<bool> RejectVisitRequestBySecurityDesk1Async(ApprovalActionDto actionDto, int securityDesk1EmployeeSystemGeneratedId);
        Task<bool> ApproveVisitRequestBySecurityDesk2Async(ApprovalActionDto actionDto, int securityDesk2EmployeeSystemGeneratedId);
        Task<bool> RejectVisitRequestBySecurityDesk2Async(ApprovalActionDto actionDto, int securityDesk2EmployeeSystemGeneratedId);

        // Dashboard Methods
        Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForHodDashboardAsync(int hodEmployeeSystemGeneratedId);
        Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForFacilityAdminDashboardAsync(int facilityAdminEmployeeSystemGeneratedId);
        Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForSecurityDesk1DashboardAsync(int securityDesk1EmployeeSystemGeneratedId);
        Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForSecurityDesk2DashboardAsync(int securityDesk2EmployeeSystemGeneratedId);
        Task<IEnumerable<VisitRequestSummaryDto>> GetOwnVisitRequestsAsync(int requestingEmployeeSystemGeneratedId);
        Task<IEnumerable<ApprovalHistoryDto>> GetApprovalHistoryForRequestAsync(int requestId);

    }

    public class VisitRequestService : IVisitRequestService
    {
        private readonly string _connectionString;
        private readonly IVisitRequestRepository _visitRequestRepository;
        private readonly IVisitorRepository _visitorRepository;
        private readonly IEscortAssignmentRepository _escortAssignmentRepository;
        private readonly IVehicleDetailsRepository _vehicleDetailsRepository;
        private readonly IApprovalHistoryRepository _approvalHistoryRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public VisitRequestService(string connectionString,
                                   IVisitRequestRepository visitRequestRepository,
                                   IVisitorRepository visitorRepository,
                                   IEscortAssignmentRepository escortAssignmentRepository,
                                   IVehicleDetailsRepository vehicleDetailsRepository,
                                   IApprovalHistoryRepository approvalHistoryRepository, // NEW
                                   IEmployeeRepository employeeRepository
                                  )
        {
            _connectionString = connectionString;
            _visitRequestRepository = visitRequestRepository;
            _visitorRepository = visitorRepository;
            _escortAssignmentRepository = escortAssignmentRepository;
            _vehicleDetailsRepository = vehicleDetailsRepository;
            _approvalHistoryRepository = approvalHistoryRepository;
            _employeeRepository = employeeRepository;
        }

        /// <summary>
        /// Creates a new visit request from a DTO, along with its associated visitors and escort assignment
        /// in a single, atomic database transaction.
        /// </summary>
        public async Task<int> CreateVisitRequestAsync(VisitRequestCreateDto visitRequestDto, int requestingEmployeeSystemGeneratedId)
        {
            var requestingEmployee = await _employeeRepository.GetEmployeeByIdAsync(requestingEmployeeSystemGeneratedId);
            if (requestingEmployee == null)
            {
                throw new ApplicationException("Requesting employee not found.");
            }
            // First, map the incoming DTO to the internal domain model.
            var visitRequest = new VisitRequest
            {
                RequestingEmployeeId = requestingEmployee.SystemGeneratedEmployeeId,
                RequestingEmployeeSnapshot = "",
                PurposeOfVisit = visitRequestDto.PurposeOfVisit,
                DateOfVisit = visitRequestDto.DateOfVisit,
                TimeOfVisitStart = visitRequestDto.TimeOfVisitStart,
                TimeOfVisitEnd = visitRequestDto.TimeOfVisitEnd,
                FacilityId = visitRequestDto.FacilityId,
                EmergencyContactInfo = visitRequestDto.EmergencyContactInfo,
                Remarks = visitRequestDto.Remarks,
                CurrentStatus = EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription(), // Set initial status here.
                DepartmentId = visitRequestDto.DepartmentId,
                LastUpdatedBy = requestingEmployee.SystemGeneratedEmployeeId,
                LastUpdatedTimestamp = DateTime.Now,
                PlaceOfVisit = visitRequestDto.PlaceOfVisit,
                ApplicationDate=DateTime.Now
            };

            // Map visitors from DTOs to models.
            foreach (var visitorDto in visitRequestDto.Visitors)
            {
                visitRequest.Visitors.Add(new Visitor
                {
                    Name = visitorDto.Name,
                    Gender = visitorDto.Gender,
                    Address = visitorDto.Address,
                    Nationality = visitorDto.Nationality,
                    ContactNumber = visitorDto.ContactNumber,
                    EmailAddress = visitorDto.EmailAddress,
                    //Photo = visitorDto.Photo,
                    IsIdProofProvided = visitorDto.IsIDProofProvided,
                    IdCardType = visitorDto.IDCardType,
                    IdNumber = visitorDto.IDNumber,
                    IdPhotoPdf = visitorDto.IDPhotoPDF,
                    //IsPrimaryPassPhoto = visitorDto.IsPrimaryPassPhoto
                });
            }

            if (visitRequestDto.VehicleDetails != null)
            {
                var vehicleDetails = new VehicleDetails
                {
                    VehicleType = visitRequestDto.VehicleDetails.VehicleType,
                    VehicleNumber = visitRequestDto.VehicleDetails.VehicleNumber,
                    DriverName = visitRequestDto.VehicleDetails.DriverName,
                    DriverContactNumber = visitRequestDto.VehicleDetails.DriverContactNumber,
                    DrivingLicense = visitRequestDto.VehicleDetails.DrivingLicense,
                    VehicleRc = visitRequestDto.VehicleDetails.VehicleRC,
                    OtherDocs = visitRequestDto.VehicleDetails.OtherDocs,
                    CompanyDriverName = visitRequestDto.VehicleDetails.CompanyDriverName,
                    TaxiCompanyName = visitRequestDto.VehicleDetails.TaxiCompanyName,
                    TaxiDriverIdProof = visitRequestDto.VehicleDetails.TaxiDriverIDProof,
                    TaxiDriverPhoto = visitRequestDto.VehicleDetails.TaxiDriverPhoto,
                    CompanyVehicleOtherDetails = visitRequestDto.VehicleDetails.CompanyVehicleOtherDetails
                };
                visitRequest.VehicleDetails = vehicleDetails;
            }

            // Map escort assignment from DTO to model if it exists.
            if (visitRequestDto.EscortAssignment != null)
            {
                visitRequest.EscortAssignment = new EscortAssignment
                {
                    EscortEmployeeId = visitRequestDto.EscortAssignment.EscortSysEmployeeID // Corrected line
                };
            }

            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Create the main VisitRequest and get its new ID.
                        var newRequestId = await _visitRequestRepository.CreateVisitRequestAsync(visitRequest, transaction);

                        // 2. Link the new RequestId to all Visitor objects and save them.
                        foreach (var visitor in visitRequest.Visitors)
                        {
                            visitor.VisitRequestId = newRequestId;
                            await _visitorRepository.CreateVisitorAsync(visitor, transaction);
                        }

                        // 3. If an escort is assigned, link the new RequestId and save the record.
                        if (visitRequest.EscortAssignment != null)
                        {
                            visitRequest.EscortAssignment.VisitRequestId = newRequestId;
                            await _escortAssignmentRepository.CreateEscortAssignmentAsync(visitRequest.EscortAssignment, transaction);
                        }

                        // 4. If vehicle details are provided, save them.
                        if (visitRequestDto.VehicleDetails != null)
                        {
                            visitRequest.VehicleDetails.VisitRequestId = newRequestId;
                            await _vehicleDetailsRepository.CreateVehicleDetailsAsync(visitRequest.VehicleDetails, transaction);
                        }

                        // 5. Log the initial submission in approval history.
                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = newRequestId,
                            ApproverEmployeeId = requestingEmployee.SystemGeneratedEmployeeId,
                            Action = EnumVisitRequestAction.Submitted.GetDescription(),
                            Comments = "Visit request submitted by employee.",
                            Timestamp = DateTime.Now,
                            PreviousStatus = EnumVisitRequestStatus.Draft.GetDescription(), // Or null, depending on your initial state
                            NewStatus = EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription()
                        }, transaction);

                        //  Commit the transaction if all operations were successful.
                        transaction.Commit();
                        return newRequestId;
                    }
                    catch
                    {
                        // Roll back the entire transaction if any operation fails.
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Retrieves a complete VisitRequest object by its ID and maps it to a DTO.
        /// </summary>
        public async Task<VisitRequestDetailsDto> GetVisitRequestDetailsAsync(int requestId)
        {
            // Fetch the full domain model from the repository
            var visitRequestModel = await _visitRequestRepository.GetVisitRequestByIdAsync(requestId);

            if (visitRequestModel == null)
            {
                return null; // Or throw a specific NotFoundException
            }

            // --- Manual Mapping from Model to DTO ---
            var dto = new VisitRequestDetailsDto
            {
                RequestId = visitRequestModel.RequestId,
                PurposeOfVisit = visitRequestModel.PurposeOfVisit,
                DateOfVisit = visitRequestModel.DateOfVisit,
                TimeOfVisitStart = visitRequestModel.TimeOfVisitStart,
                TimeOfVisitEnd = visitRequestModel.TimeOfVisitEnd,
                ActualExitDate = visitRequestModel.ActualExitDate,
                ActualExitTime = visitRequestModel.ActualExitTime,
                CurrentStatus = visitRequestModel.CurrentStatus,
                EmergencyContactInfo = visitRequestModel.EmergencyContactInfo,
                Remarks = visitRequestModel.Remarks,
                FacilityId = visitRequestModel.FacilityId,
                DepartmentId = visitRequestModel.DepartmentId,
                PlaceOfVisit = visitRequestModel.PlaceOfVisit

            };

            // Map RequestingEmployee
            if (visitRequestModel.RequestingEmployee != null)
            {
                dto.RequestingEmployee = new EmployeeDetailsDto
                {
                    SystemGeneratedEmployeeId = visitRequestModel.RequestingEmployee.SystemGeneratedEmployeeId, // Assuming EmployeeId is the system generated one
                    EmployeeId = visitRequestModel.RequestingEmployee.EmployeeId, // Assuming you have a UserDefinedEmployeeId
                    Name = visitRequestModel.RequestingEmployee.Name,
                    Designation = visitRequestModel.RequestingEmployee.Designation,
                    ContactInformation = visitRequestModel.RequestingEmployee.ContactInformation,
                };
            }

            if (visitRequestModel.LastUpdatedByEmployee != null)
            {
                dto.LastUpdatedByEmployee = new EmployeeDetailsDto
                {
                    SystemGeneratedEmployeeId = visitRequestModel.LastUpdatedByEmployee.SystemGeneratedEmployeeId,
                    EmployeeId = visitRequestModel.LastUpdatedByEmployee.EmployeeId,
                    Name = visitRequestModel.LastUpdatedByEmployee.Name,
                    Designation = visitRequestModel.LastUpdatedByEmployee.Designation,
                    ContactInformation = visitRequestModel.LastUpdatedByEmployee.ContactInformation,
                    AlternateContactInformation = visitRequestModel.LastUpdatedByEmployee.AlternateContactInformation,
                    FacilityId = visitRequestModel.LastUpdatedByEmployee.FacilityId,
                    //DepartmentId = visitRequestModel.LastUpdatedByEmployee.DepartmentId,
                    //Role = visitRequestModel.LastUpdatedByEmployee.Role
                };
            }
            // Map LastUpdatedByEmployee (if applicable in your model and query)
            // Note: Your current GetVisitRequestByIdAsync in VmsRepository does not join LastUpdatedByEmployee.
            // If you need this, you'll need to update that Dapper query.
            // For now, assuming it's not populated by the current GetVisitRequestByIdAsync.
            // if (visitRequestModel.LastUpdatedByEmployee != null) { ... }

            // Map TargetFacility
            if (visitRequestModel.TargetFacility != null)
            {
                dto.TargetFacility = new FacilityDetailsDto
                {
                    FacilityId = visitRequestModel.TargetFacility.FacilityId,
                    FacilityName = visitRequestModel.TargetFacility.FacilityName,
                    FacilityAddress = visitRequestModel.TargetFacility.FacilityAddress // Assuming FacilityAddress exists
                };
            }

            // Map Visitors
            if (visitRequestModel.Visitors != null && visitRequestModel.Visitors.Any())
            {
                dto.Visitors = visitRequestModel.Visitors.Select(v => new VisitorDetailsDto
                {
                    VisitorId = v.VisitorId,
                    Name = v.Name,
                    // Assuming these fields exist in your Visitor model
                    Gender = v.Gender,
                    Address = v.Address,
                    Nationality = v.Nationality,
                    ContactNumber = v.ContactNumber,
                    EmailAddress = v.EmailAddress,
                    VisitorPhotoUrl = v.Photo,
                    //Photo = v.Photo,
                    IsIDProofProvided = v.IsIdProofProvided,
                    IDCardType = v.IdCardType,
                    IDNumber = v.IdNumber,
                    IDPhotoPDF = v.IdPhotoPdf,
                    //IsPrimaryPassPhoto = v.IsPrimaryPassPhoto
                }).ToList();
            }

            if (visitRequestModel.EscortAssignment != null)
            {
                dto.EscortAssignment = new EscortAssignmentDetailsDto
                {
                    AssignmentID = visitRequestModel.EscortAssignment.AssignmentId,
                    //EscortEmployeeId = visitRequestModel.EscortAssignment.EscortEmployeeId,
                    EscortEmployee = visitRequestModel.EscortAssignment.EscortEmployee != null ? new EmployeeDetailsDto
                    {
                        SystemGeneratedEmployeeId = visitRequestModel.EscortAssignment.EscortEmployee.SystemGeneratedEmployeeId,
                        EmployeeId = visitRequestModel.EscortAssignment.EscortEmployee.EmployeeId,
                        Name = visitRequestModel.EscortAssignment.EscortEmployee.Name,
                        Designation = visitRequestModel.EscortAssignment.EscortEmployee.Designation,
                        ContactInformation = visitRequestModel.EscortAssignment.EscortEmployee.ContactInformation,
                        AlternateContactInformation = visitRequestModel.EscortAssignment.EscortEmployee.AlternateContactInformation,
                        FacilityId = visitRequestModel.EscortAssignment.EscortEmployee.FacilityId,
                        //DepartmentId = visitRequestModel.EscortAssignment.EscortEmployee.DepartmentId,
                        //Role = visitRequestModel.EscortAssignment.EscortEmployee.Role
                    } : null
                };
            }

            if (visitRequestModel.VehicleDetails != null)
            {
                dto.VehicleDetails = new VehicleDetailsDto
                {
                    VehicleType = visitRequestModel.VehicleDetails.VehicleType,
                    VehicleNumber = visitRequestModel.VehicleDetails.VehicleNumber,
                    DriverName = visitRequestModel.VehicleDetails.DriverName,
                    DriverContactNumber = visitRequestModel.VehicleDetails.DriverContactNumber,
                    DrivingLicense = visitRequestModel.VehicleDetails.DrivingLicense,
                    VehicleRC = visitRequestModel.VehicleDetails.VehicleRc,
                    OtherDocs = visitRequestModel.VehicleDetails.OtherDocs,
                    CompanyDriverName = visitRequestModel.VehicleDetails.CompanyDriverName,
                    TaxiCompanyName = visitRequestModel.VehicleDetails.TaxiCompanyName,
                    TaxiDriverIDProof = visitRequestModel.VehicleDetails.TaxiDriverIdProof,
                    TaxiDriverPhoto = visitRequestModel.VehicleDetails.TaxiDriverPhoto,
                    CompanyVehicleOtherDetails = visitRequestModel.VehicleDetails.CompanyVehicleOtherDetails
                };
            }

            if (visitRequestModel.ApprovalHistory != null && visitRequestModel.ApprovalHistory.Any())
            {
                dto.ApprovalHistory = visitRequestModel.ApprovalHistory.Select(ah => new ApprovalHistoryDto
                {
                    HistoryId = ah.HistoryId,
                    VisitRequestId = ah.VisitRequestId,
                    ApproverEmployee = ah.ApproverEmployee != null ? new EmployeeDetailsDto
                    {
                        SystemGeneratedEmployeeId = ah.ApproverEmployee.SystemGeneratedEmployeeId,
                        EmployeeId = ah.ApproverEmployee.EmployeeId,
                        Name = ah.ApproverEmployee.Name,
                        Designation = ah.ApproverEmployee.Designation,
                        ContactInformation = ah.ApproverEmployee.ContactInformation,
                        AlternateContactInformation = ah.ApproverEmployee.AlternateContactInformation,
                        FacilityId = ah.ApproverEmployee.FacilityId,
                        //DepartmentId = ah.ApproverEmployee.DepartmentId,
                        //Role = ah.ApproverEmployee.Role
                    } : null,
                    Action = ah.Action,
                    Comments = ah.Comments,
                    Timestamp = ah.Timestamp,
                    PreviousStatus = ah.PreviousStatus,
                    NewStatus = ah.NewStatus
                }).ToList();
            }

            return dto;
        }

        //public async Task UpdateVisitRequestStatusAsync(int requestId, string newStatus, int? newAssigneeId, string comments, int approverId, string approverRole, string action)
        //{
        //    using (var connection = _repository.CreateConnection())
        //    {
        //        connection.Open();
        //        using (var transaction = connection.BeginTransaction())
        //        {
        //            try
        //            {
        //                await _repository.UpdateVisitRequestStatusAsync(connection, transaction, requestId, newStatus, newAssigneeId, comments);

        //                var approvalHistory = new ApprovalHistory
        //                {
        //                    VisitRequestId = requestId,
        //                    ApproverRole = approverRole,
        //                    ApproverEmployeeId = approverId,
        //                    Action = action,
        //                    Comments = comments,
        //                    Timestamp = DateTime.UtcNow
        //                };
        //                await _repository.InsertApprovalHistoryAsync(connection, transaction, approvalHistory);

        //                transaction.Commit();
        //            }
        //            catch
        //            {
        //                transaction.Rollback();
        //                throw;
        //            }
        //        }
        //    }
        //}

        //public async Task<IEnumerable<VisitRequest>> GetRequestsForUserAsync(int employeeId)
        //{
        //    return await _repository.GetRequestsForUserAsync(employeeId);
        //}

        // --- Approval Flow Implementations ---

        public async Task<bool> ApproveVisitRequestByHodAsync(ApprovalActionDto actionDto, int hodEmployeeSystemGeneratedId)
        {

            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription())
            {
                throw new ApplicationException("Visit request not found or not in 'Pending HOD Approval' status.");
            }

            // Verify the HOD is authorized for this department
            //var hod = await _employeeRepository.GetEmployeeByIdAsync(hodEmployeeSystemGeneratedId);
            //if (hod == null)
            //{
            //    throw new ApplicationException("HOD Not Found");
            //}
            
            //if (hod != null && hod.EmployeeDepartments != null)
            //{
            //    if (hod.FacilityId != visitRequest.RequestingEmployee.FacilityId)
            //    {
            //        throw new UnauthorizedAccessException("Employee is not authorized to approve requests for this facility.");
            //    }

            //    if (!hod.EmployeeDepartments.Exists(x => x.DepartmentId == visitRequest.DepartmentId && x.IsHod == true))
            //    {
            //        throw new UnauthorizedAccessException("Employee is not authorized to approve requests for this department.");
            //    }                
            //}

            string previousStatus = visitRequest.CurrentStatus;
            string newStatus = EnumVisitRequestStatus.Pending_Facility_Admin_Approval.GetDescription();

            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, hodEmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = hodEmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Approved_by_HOD.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to approve visit request by HOD.", ex);
                    }
                }
            }
        }

        public async Task<bool> RejectVisitRequestByHodAsync(ApprovalActionDto actionDto, int hodEmployeeSystemGeneratedId)
        {

            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription())
            {
                throw new ApplicationException("Visit request not found or not in 'Pending HOD Approval' status.");
            }

            //var hod = await _employeeRepository.GetEmployeeByIdAsync(hodEmployeeSystemGeneratedId);
            //if (hod == null)
            //{
            //    throw new ApplicationException("HOD Not Found");
            //}

            //if (hod != null && hod.EmployeeDepartments != null)
            //{
            //    if (hod.FacilityId != visitRequest.RequestingEmployee.FacilityId)
            //    {
            //        throw new UnauthorizedAccessException("Employee is not authorized to reject requests for this facility.");
            //    }
            //    if (!hod.EmployeeDepartments.Exists(x => x.DepartmentId == visitRequest.DepartmentId && x.IsHod == true))
            //    {
            //        throw new UnauthorizedAccessException("Employee is not authorized to reject requests for this department.");
            //    }
            //}

            string previousStatus = visitRequest.CurrentStatus;
            string newStatus = EnumVisitRequestStatus.Rejected_by_HOD.GetDescription();
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, hodEmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = hodEmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Rejected_by_HOD.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to reject visit request by HOD.", ex);
                    }
                }
            }
        }

        public async Task<bool> ForwardVisitRequestToFacilityAdminAsync(ApprovalActionDto actionDto, int hodEmployeeSystemGeneratedId)
        {
            // This method is conceptually merged into ApproveVisitRequestByHodAsync,
            // as HOD approval naturally leads to forwarding to Facility Admin.
            // Keeping it separate for clarity if explicit forwarding action is desired in UI.
            return await ApproveVisitRequestByHodAsync(actionDto, hodEmployeeSystemGeneratedId);
        }

        public async Task<bool> ApproveVisitRequestByFacilityAdminAsync(ApprovalActionDto actionDto, int facilityAdminEmployeeSystemGeneratedId)
        {
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
                        if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_Facility_Admin_Approval.GetDescription())
                        {
                            throw new ApplicationException("Visit request not found or not in 'Pending Facility Admin Approval' status.");
                        }                       

                        string previousStatus = visitRequest.CurrentStatus;
                        string newStatus = EnumVisitRequestStatus.Pending_SecurityDesk1_Approval.GetDescription();

                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, facilityAdminEmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = facilityAdminEmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Forwarded_to_SecurityDesk1.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to approve visit request by Facility Admin.", ex);
                    }
                }
            }
        }

        public async Task<bool> RejectVisitRequestByFacilityAdminAsync(ApprovalActionDto actionDto, int facilityadminEmployeeSystemGeneratedId)
        {

            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_Facility_Admin_Approval.GetDescription())
            {
                throw new ApplicationException("Visit request not found or not in 'Pending Facility Admin Approval' status.");
            }

            string previousStatus = visitRequest.CurrentStatus;
            string newStatus = EnumVisitRequestStatus.Rejected_by_Facility_Admin.GetDescription();
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, facilityadminEmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = facilityadminEmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Rejected_by_Facility_Admin.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to reject visit request by Facility Admin.", ex);
                    }
                }
            }
        }

        public async Task<bool> CaptureVisitorPhotoAndForwardToSecurityDesk2Async(ApprovalActionDto actionDto, int securityDesk1EmployeeSystemGeneratedId)
        {
            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_SecurityDesk1_Approval.GetDescription())
            {
                throw new ApplicationException("Visit request not found or not in 'Pending Security Desk 1 Action' status.");
            }

            var allowedMimeTypes = new[] { ".jpeg", ".jpg", ".png" };            

            if (!actionDto.VisitorId.HasValue || string.IsNullOrEmpty(actionDto.VisitorPhotoUrl))
            {
                throw new ApplicationException("Visitor Photo is required.");
            }
            if (!allowedMimeTypes.Contains(Path.GetExtension(actionDto.VisitorPhotoUrl)))
            {
                throw new ApplicationException("Invalid file type for visitor. Only JPG, JPEG, and PNG files are allowed.");
            }
            var visitor = await _visitorRepository.GetVisitorByIdAsync(actionDto.VisitorId.Value);
            if (visitor == null || visitor.VisitRequestId != actionDto.RequestId)
            {
                throw new ApplicationException("Visitor not found for the given request.");
            }
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {                       
                        // Update visitor photo                       
                        await _visitorRepository.UpdateVisitorPhotoAsync(actionDto.VisitorId.Value, actionDto.VisitorPhotoUrl, transaction);

                        string previousStatus = visitRequest.CurrentStatus;
                        string newStatus = EnumVisitRequestStatus.Pending_SecurityDesk2_Approval.GetDescription();

                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, securityDesk1EmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = securityDesk1EmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Forwarded_to_SecurityDesk2.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to capture visitor photo and forward to Security Desk 2.", ex);
                    }
                }
            }
        }

        public async Task<bool> RejectVisitRequestBySecurityDesk1Async(ApprovalActionDto actionDto, int securityDesk1EmployeeSystemGeneratedId)
        {

            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_SecurityDesk1_Approval.GetDescription())
            {
                throw new ApplicationException("Visit request not found or not in 'Pending Security Desk 1 Action' status.");
            }

            string previousStatus = visitRequest.CurrentStatus;
            string newStatus = EnumVisitRequestStatus.Rejected_by_SecurityDesk1.GetDescription();
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, securityDesk1EmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = securityDesk1EmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Rejected_by_SecurityDesk1.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to reject visit request by Security Desk 1.", ex);
                    }
                }
            }
        }

        public async Task<bool> ApproveVisitRequestBySecurityDesk2Async(ApprovalActionDto actionDto, int securityDesk2EmployeeSystemGeneratedId)
        {
            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_SecurityDesk2_Approval.GetDescription())
            {
                throw new ApplicationException("Visit request not found or not in 'Pending Security Desk 2 Approval' status.");
            }            

            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {                        
                        string previousStatus = visitRequest.CurrentStatus;
                        string newStatus = EnumVisitRequestStatus.Approved.GetDescription();

                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, securityDesk2EmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = securityDesk2EmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Approved_by_SecurityDesk2.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to approve visit request by Security Desk 2.", ex);
                    }
                }
            }
        }

        public async Task<bool> RejectVisitRequestBySecurityDesk2Async(ApprovalActionDto actionDto, int securityDesk2EmployeeSystemGeneratedId)
        {

            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null || visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_SecurityDesk2_Approval.GetDescription())
            {
                throw new ApplicationException("Visit request not found or not in 'Pending Security Desk 2 Action' status.");
            }

            string previousStatus = visitRequest.CurrentStatus;
            string newStatus = EnumVisitRequestStatus.Rejected_by_SecurityDesk2.GetDescription();
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, securityDesk2EmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = securityDesk2EmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Rejected_by_SecurityDesk2.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to reject visit request by Security Desk 2.", ex);
                    }
                }
            }
        }

        public async Task<bool> ReturnVisitRequestForClarificationAsync(ApprovalActionDto actionDto, int approverEmployeeSystemGeneratedId)
        {
            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            if (visitRequest == null ||
     (visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription() &&
      visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_Facility_Admin_Approval.GetDescription() &&
      visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_SecurityDesk1_Approval.GetDescription() &&
      visitRequest.CurrentStatus != EnumVisitRequestStatus.Pending_SecurityDesk2_Approval.GetDescription()))
            {
                throw new ApplicationException("Visit request not found or cannot be returned in its current status.");
            }


            // Basic check: ensure the approver is a valid employee
            var approver = await _employeeRepository.GetEmployeeByIdAsync(approverEmployeeSystemGeneratedId);
            if (approver == null)
            {
                throw new UnauthorizedAccessException("Approver employee not found.");
            }
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {                        
                        string previousStatus = visitRequest.CurrentStatus;
                        string newStatus = EnumVisitRequestStatus.Returned_for_Clarification.GetDescription();

                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, approverEmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = approverEmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Returned_for_Clarification.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to return visit request for clarification.", ex);
                    }
                }
            }
        }

        public async Task<bool> CancelVisitRequestAsync(ApprovalActionDto actionDto, int requestingEmployeeSystemGeneratedId)
        {
            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);
            // Only the requesting employee can cancel, and only if not already approved/rejected/cancelled
            if (visitRequest == null || visitRequest.RequestingEmployeeId != requestingEmployeeSystemGeneratedId 
                || visitRequest.CurrentStatus == EnumVisitRequestStatus.Cancelled.GetDescription()
                || visitRequest.CurrentStatus == EnumVisitRequestStatus.Approved.GetDescription()
                || visitRequest.CurrentStatus == EnumVisitRequestStatus.Rejected_by_HOD.GetDescription()
                || visitRequest.CurrentStatus == EnumVisitRequestStatus.Rejected_by_Facility_Admin.GetDescription()
                || visitRequest.CurrentStatus == EnumVisitRequestStatus.Rejected_by_SecurityDesk1.GetDescription()
                || visitRequest.CurrentStatus == EnumVisitRequestStatus.Rejected_by_SecurityDesk2.GetDescription())
            {
                throw new UnauthorizedAccessException("You are not authorized to cancel this request or it cannot be cancelled in its current status.");
            }
            using (IDbConnection connection = new OracleConnection(_connectionString))
            {
                connection.Open();
                using (IDbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {                        
                        string previousStatus = visitRequest.CurrentStatus;
                        string newStatus = EnumVisitRequestStatus.Cancelled.GetDescription();

                        await _visitRequestRepository.UpdateVisitRequestStatusAndLastUpdatedAsync(actionDto.RequestId, newStatus, requestingEmployeeSystemGeneratedId, transaction);

                        await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
                        {
                            VisitRequestId = actionDto.RequestId,
                            ApproverEmployeeId = requestingEmployeeSystemGeneratedId,
                            Action = EnumVisitRequestAction.Cancelled.GetDescription(),
                            Comments = actionDto.Comments,
                            Timestamp = DateTime.Now,
                            PreviousStatus = previousStatus,
                            NewStatus = newStatus
                        }, transaction);

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new ApplicationException("Failed to cancel visit request.", ex);
                    }
                }
            }
        }

        //public async Task<bool> ResubmitVisitRequestAsync(int requestId, VisitRequestCreateDto updatedRequestDto, int requestingEmployeeSystemGeneratedId)
        //{
        //    var existingRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(requestId);
        //    if (existingRequest == null || existingRequest.RequestingEmployeeId != requestingEmployeeSystemGeneratedId || existingRequest.CurrentStatus != "Returned for Clarification")
        //    {
        //        throw new ApplicationException("Request not found, not owned by you, or not in 'Returned for Clarification' status.");
        //    }

        //    var requestingEmployee = await _employeeRepository.GetEmployeeByIdAsync(requestingEmployeeSystemGeneratedId);
        //    if (requestingEmployee == null)
        //    {
        //        throw new ApplicationException("Requesting employee not found.");
        //    }

        //    if (requestingEmployee.EmployeeDepartments.Exists(x => x.DepartmentId != updatedRequestDto.DepartmentId))
        //    {
        //        throw new ApplicationException("Requested employee department does not match with visit request department.");
        //    }

        //    using (IDbConnection connection = new OracleConnection(_connectionString))
        //    {
        //        connection.Open();
        //        using (IDbTransaction transaction = connection.BeginTransaction())
        //        {
        //            try
        //            {                       
        //                // Update main visit request details
        //                existingRequest.PurposeOfVisit = updatedRequestDto.PurposeOfVisit;
        //                existingRequest.DateOfVisit = updatedRequestDto.DateOfVisit;
        //                existingRequest.TimeOfVisitStart = updatedRequestDto.TimeOfVisitStart;
        //                existingRequest.TimeOfVisitEnd = updatedRequestDto.TimeOfVisitEnd;
        //                existingRequest.FacilityId = updatedRequestDto.FacilityId;
        //                existingRequest.EmergencyContactInfo = updatedRequestDto.EmergencyContactInfo;
        //                existingRequest.Remarks = updatedRequestDto.Remarks;
        //                existingRequest.CurrentStatus = EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription(); // Resubmit to HOD
        //                existingRequest.LastUpdatedBy = requestingEmployeeSystemGeneratedId;
        //                existingRequest.LastUpdatedTimestamp = DateTime.Now;
        //                existingRequest.RequestingEmployeeSnapshot = System.Text.Json.JsonSerializer.Serialize(requestingEmployee);
        //                existingRequest.DepartmentId = updatedRequestDto.DepartmentId;

        //                await _visitRequestRepository.UpdateVisitRequestAsync(existingRequest, transaction);

        //                // --- 2. Handle Visitor Updates/Additions/Deletions ---
        //                var existingVisitors = (await _visitorRepository.GetVisitorsByRequestIdAsync(requestId)).ToList();

        //                var updatedVisitors = updatedRequestDto.Visitors ?? new List<VisitorInputDto>();

        //                // Visitors to Add (in updated but not in existing by TemporaryVisitorId or a unique identifier)
        //                var visitorsToAdd = updatedVisitors
        //                    .Where(uv => !existingVisitors.Any(ev => ev.VisitorId == uv.visi))
        //                    .ToList();

        //                foreach (var visitorDto in visitorsToAdd)
        //                {
        //                    var newVisitor = new Visitor
        //                    {
        //                        VisitRequestId = requestId,
        //                        Name = visitorDto.Name,
        //                        ContactNumber = visitorDto.ContactNumber,
        //                        Email = visitorDto.Email,
        //                        IdentificationType = visitorDto.IdentificationType,
        //                        IdentificationNumber = visitorDto.IdentificationNumber,
        //                        Temperature = visitorDto.Temperature,
        //                        HealthDeclaration = visitorDto.HealthDeclaration,
        //                        PurposeOfVisit = visitorDto.PurposeOfVisit, // Redundant if already on main request, but might be visitor-specific
        //                        // Assuming other fields like Photo, AccessCardId, CheckInTime, CheckOutTime are managed elsewhere or null initially
        //                    };
        //                    await _visitorRepository.CreateVisitorAsync(newVisitor, transaction);
        //                }

        //                // Visitors to Update (present in both, match by a unique identifier like TemporaryVisitorId)
        //                // This assumes TemporaryVisitorId is a reliable key for updates
        //                var visitorsToUpdate = updatedVisitors
        //                    .Join(existingVisitors,
        //                        uv => uv.TemporaryVisitorId,
        //                        ev => ev.TemporaryVisitorId,
        //                        (uv, ev) => new { UpdatedDto = uv, ExistingModel = ev })
        //                    .ToList();

        //                foreach (var item in visitorsToUpdate)
        //                {
        //                    item.ExistingModel.Name = item.UpdatedDto.Name;
        //                    item.ExistingModel.ContactNumber = item.UpdatedDto.ContactNumber;
        //                    item.ExistingModel.Email = item.UpdatedDto.Email;
        //                    item.ExistingModel.IdentificationType = item.UpdatedDto.IdentificationType;
        //                    item.ExistingModel.IdentificationNumber = item.UpdatedDto.IdentificationNumber;
        //                    item.ExistingModel.Temperature = item.UpdatedDto.Temperature;
        //                    item.ExistingModel.HealthDeclaration = item.UpdatedDto.HealthDeclaration;
        //                    item.ExistingModel.PurposeOfVisit = item.UpdatedDto.PurposeOfVisit;
        //                    await _visitorRepository.UpdateVisitorAsync(item.ExistingModel, transaction);
        //                }

        //                // Visitors to Delete (in existing but not in updated)
        //                var visitorsToDelete = existingVisitors
        //                    .Where(ev => !updatedVisitors.Any(uv => uv.TemporaryVisitorId == ev.TemporaryVisitorId))
        //                    .ToList();

        //                foreach (var visitor in visitorsToDelete)
        //                {
        //                    await _visitorRepository.DeleteVisitorAsync(visitor.VisitorId, transaction);
        //                }

        //                // Update vehicle details if provided and existing, or create new if not existing
        //                if (updatedRequestDto.VehicleDetails != null)
        //                {
        //                    var existingVehicleDetails = await _vehicleDetailsRepository.GetVehicleDetailsByRequestIdAsync(requestId);
        //                    if (existingVehicleDetails != null)
        //                    {
        //                        existingVehicleDetails.VehicleType = updatedRequestDto.VehicleDetails.VehicleType;
        //                        existingVehicleDetails.VehicleNumber = updatedRequestDto.VehicleDetails.VehicleNumber;
        //                        existingVehicleDetails.DriverName = updatedRequestDto.VehicleDetails.DriverName;
        //                        existingVehicleDetails.DriverContactNumber = updatedRequestDto.VehicleDetails.DriverContactNumber;
        //                        existingVehicleDetails.DrivingLicense = updatedRequestDto.VehicleDetails.DrivingLicense;
        //                        existingVehicleDetails.VehicleRc = updatedRequestDto.VehicleDetails.VehicleRC;
        //                        existingVehicleDetails.OtherDocs = updatedRequestDto.VehicleDetails.OtherDocs;
        //                        existingVehicleDetails.CompanyDriverName = updatedRequestDto.VehicleDetails.CompanyDriverName;
        //                        existingVehicleDetails.TaxiCompanyName = updatedRequestDto.VehicleDetails.TaxiCompanyName;
        //                        existingVehicleDetails.TaxiDriverIdProof = updatedRequestDto.VehicleDetails.TaxiDriverIDProof;
        //                        existingVehicleDetails.TaxiDriverPhoto = updatedRequestDto.VehicleDetails.TaxiDriverPhoto;
        //                        existingVehicleDetails.CompanyVehicleOtherDetails = updatedRequestDto.VehicleDetails.CompanyVehicleOtherDetails;
        //                        await _vehicleDetailsRepository.UpdateVehicleDetailsAsync(existingVehicleDetails, transaction);
        //                    }
        //                    else
        //                    {
        //                        var newVehicleDetails = new VehicleDetails
        //                        {
        //                            VisitRequestId = requestId,
        //                            VehicleType = updatedRequestDto.VehicleDetails.VehicleType,
        //                            VehicleNumber = updatedRequestDto.VehicleDetails.VehicleNumber,
        //                            DriverName = updatedRequestDto.VehicleDetails.DriverName,
        //                            DriverContactNumber = updatedRequestDto.VehicleDetails.DriverContactNumber,
        //                            DrivingLicense = updatedRequestDto.VehicleDetails.DrivingLicense,
        //                            VehicleRc = updatedRequestDto.VehicleDetails.VehicleRC,
        //                            OtherDocs = updatedRequestDto.VehicleDetails.OtherDocs,
        //                            CompanyDriverName = updatedRequestDto.VehicleDetails.CompanyDriverName,
        //                            TaxiCompanyName = updatedRequestDto.VehicleDetails.TaxiCompanyName,
        //                            TaxiDriverIdProof = updatedRequestDto.VehicleDetails.TaxiDriverIDProof,
        //                            TaxiDriverPhoto = updatedRequestDto.VehicleDetails.TaxiDriverPhoto,
        //                            CompanyVehicleOtherDetails = updatedRequestDto.VehicleDetails.CompanyVehicleOtherDetails
        //                        };
        //                        await _vehicleDetailsRepository.CreateVehicleDetailsAsync(newVehicleDetails, transaction);
        //                    }
        //                }
        //                else if (existingRequest.VehicleDetails != null)
        //                {
        //                    // If vehicle details were previously present but now removed from DTO, you might want to delete them.
        //                    // This logic depends on your business rules. For now, we'll leave them unless explicitly updated.
        //                    await _vehicleDetailsRepository.DeleteVehicleDetailsAsync(existingRequest.VehicleDetails.VehicleId, transaction);
        //                }

        //                // --- 4. Handle Escort Assignment Update/Create/Delete ---
        //                if (updatedRequestDto.EscortAssignment != null)
        //                {
        //                    var existingEscortAssignment = await _escortAssignmentRepository.GetEscortAssignmentByRequestIdAsync(requestId);
        //                    if (existingEscortAssignment != null)
        //                    {
        //                        existingEscortAssignment.EscortEmployeeId = updatedRequestDto.EscortAssignment.EscortEmployeeId;
        //                        existingEscortAssignment.Remarks = updatedRequestDto.EscortAssignment.Remarks;
        //                        await _escortAssignmentRepository.UpdateEscortAssignmentAsync(existingEscortAssignment, transaction);
        //                    }
        //                    else
        //                    {
        //                        var newEscortAssignment = new EscortAssignment
        //                        {
        //                            VisitRequestId = requestId,
        //                            EscortEmployeeId = updatedRequestDto.EscortAssignment.EscortEmployeeId,
        //                            Remarks = updatedRequestDto.EscortAssignment.Remarks
        //                        };
        //                        await _escortAssignmentRepository.CreateEscortAssignmentAsync(newEscortAssignment, transaction);
        //                    }
        //                }
        //                else
        //                {
        //                    // If escort assignment was previously present but now removed from DTO, delete it.
        //                    var existingEscortAssignment = await _escortAssignmentRepository.GetEscortAssignmentByRequestIdAsync(requestId);
        //                    if (existingEscortAssignment != null)
        //                    {
        //                        await _escortAssignmentRepository.DeleteEscortAssignmentAsync(existingEscortAssignment.EscortAssignmentId, transaction);
        //                    }
        //                }

        //                await _approvalHistoryRepository.AddApprovalHistoryAsync(new ApprovalHistory
        //                {
        //                    VisitRequestId = requestId,
        //                    ApproverEmployeeId = requestingEmployeeSystemGeneratedId,
        //                    Action = EnumVisitRequestAction.Resubmitted.GetDescription(),
        //                    Comments = updatedRequestDto.Remarks,
        //                    Timestamp = DateTime.Now,
        //                    PreviousStatus = EnumVisitRequestStatus.Returned_for_Clarification.GetDescription(),
        //                    NewStatus = EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription()
        //                }, transaction);

        //                transaction.Commit();
        //                return true;
        //            }
        //            catch (Exception ex)
        //            {
        //                transaction.Rollback();
        //                throw new ApplicationException("Failed to resubmit visit request.", ex);
        //            }
        //        }
        //    }
        //}


        // --- Dashboard Methods Implementations ---

        public async Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForHodDashboardAsync(int hodEmployeeSystemGeneratedId)
        {
            var hod = await _employeeRepository.GetEmployeeByIdAsync(hodEmployeeSystemGeneratedId);

            if (hod == null || hod.EmployeeDepartments == null || hod.FacilityId == 0)
            {
                throw new ApplicationException("Employee is not found.");
            }

            if (hod != null && hod.EmployeeDepartments != null)
            {
                if (!hod.EmployeeDepartments.Exists(x => x.IsHod == true))
                {
                    throw new UnauthorizedAccessException("Employee is not a valid HOD or department not found.");
                }
            }
            //var deparmentid = hod.EmployeeDepartments.FirstOrDefault(x => x.IsHod == true).DepartmentId;
            //if (deparmentid == null)
            //{
            //    throw new ApplicationException("Employee is not found.");
            //}

            // 2. Extract all Department IDs where this employee is specifically an HOD
            var hodDepartmentIds = hod.EmployeeDepartments?
                .Where(x => x.IsHod == true)
                .Select(x => x.DepartmentId)
                .ToList();
            if (hodDepartmentIds == null)
            {
                throw new ApplicationException("Employee is not found.");
            }

            var allRequests = new List<VisitRequest>();

            // 3. Loop through each Department ID and aggregate the requests
            // This keeps your existing repository method call intact
            foreach (var deptId in hodDepartmentIds)
            {
                var deptRequests = await _visitRequestRepository.GetVisitRequestsByStatusAndDepartmentAsync(EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription(), deptId);

                if (deptRequests != null && deptRequests.Any())
                {
                    allRequests.AddRange(deptRequests);
                }
            }

            // 4. Map the aggregated list to DTOs
            // GroupBy is used as a safety measure to ensure no duplicate requests 
            // appear if a request is somehow linked to multiple departments
            var distinctRequests = allRequests
                .GroupBy(x => x.RequestId)
                .Select(g => g.First())
                .ToList();

            //var requests = await _visitRequestRepository.GetVisitRequestsByStatusAndDepartmentAsync(EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription(), deparmentid, hod.FacilityId);
            //var requests = await _visitRequestRepository.GetVisitRequestsByStatusAndDepartmentAsync(EnumVisitRequestStatus.Pending_HOD_Approval.GetDescription(), deparmentid);
            return MapToVisitRequestSummaryDto(distinctRequests);
        }

        public async Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForFacilityAdminDashboardAsync(int facilityAdminEmployeeSystemGeneratedId)
        {
            var facilityAdmin = await _employeeRepository.GetEmployeeByIdAsync(facilityAdminEmployeeSystemGeneratedId);
            if (facilityAdmin == null || facilityAdmin.FacilityId == 0)
            {
                throw new UnauthorizedAccessException("Employee is not a valid Facility Admin or facility not found.");
            }

            var requests = await _visitRequestRepository.GetVisitRequestsByStatusAndFacilityAsync(EnumVisitRequestStatus.Pending_Facility_Admin_Approval.GetDescription(), facilityAdmin.FacilityId);
            return MapToVisitRequestSummaryDto(requests);
        }

        public async Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForSecurityDesk1DashboardAsync(int securityDesk1EmployeeSystemGeneratedId)
        {
            var securityDesk1 = await _employeeRepository.GetEmployeeByIdAsync(securityDesk1EmployeeSystemGeneratedId);
            if (securityDesk1 == null || securityDesk1.Roles.Exists(x => x != "Security Desk 1"))
            {
                throw new UnauthorizedAccessException("Employee is not a valid Security Desk 1.");
            }
            // Security Desk 1 needs requests for their facility, or all if no facility constraint
            var requests = await _visitRequestRepository.GetVisitRequestsByStatusAsync("Pending Security Desk 1 Approval"); // Assuming Security Desk 1 handles all requests regardless of facility for now, or add facility filter if needed
            return MapToVisitRequestSummaryDto(requests);
        }

        public async Task<IEnumerable<VisitRequestSummaryDto>> GetPendingRequestsForSecurityDesk2DashboardAsync(int securityDesk2EmployeeSystemGeneratedId)
        {
            var securityDesk2 = await _employeeRepository.GetEmployeeByIdAsync(securityDesk2EmployeeSystemGeneratedId);
            if (securityDesk2 == null || securityDesk2.Roles.Exists(x => x != "Security Desk 2"))
            {
                throw new UnauthorizedAccessException("Employee is not a valid Security Desk 2.");
            }
            var requests = await _visitRequestRepository.GetVisitRequestsByStatusAsync("Pending Security Desk 2 Approval"); // Same as above, adjust for facility if needed
            return MapToVisitRequestSummaryDto(requests);
        }

        public async Task<IEnumerable<VisitRequestSummaryDto>> GetOwnVisitRequestsAsync(int requestingEmployeeSystemGeneratedId)
        {
            var requests = await _visitRequestRepository.GetOwnVisitRequestsAsync(requestingEmployeeSystemGeneratedId);
            return MapToVisitRequestSummaryDto(requests);
        }

        


        public async Task<IEnumerable<ApprovalHistoryDto>> GetApprovalHistoryForRequestAsync(int requestId)
        {
            var historyModels = await _approvalHistoryRepository.GetApprovalHistoryForRequestAsync(requestId);
            return historyModels.Select(ah => new ApprovalHistoryDto
            {
                HistoryId = ah.HistoryId,
                VisitRequestId = ah.VisitRequestId,
                ApproverEmployee = ah.ApproverEmployee != null ? new EmployeeDetailsDto
                {
                    SystemGeneratedEmployeeId = ah.ApproverEmployee.SystemGeneratedEmployeeId,
                    EmployeeId = ah.ApproverEmployee.EmployeeId,
                    Name = ah.ApproverEmployee.Name,
                    Designation = ah.ApproverEmployee.Designation,
                    ContactInformation = ah.ApproverEmployee.ContactInformation,
                    AlternateContactInformation = ah.ApproverEmployee.AlternateContactInformation,
                    FacilityId = ah.ApproverEmployee.FacilityId,
                    //DepartmentId = ah.ApproverEmployee.DepartmentId,
                    //Role = ah.ApproverEmployee.Role
                } : null,
                Action = ah.Action,
                Comments = ah.Comments,
                Timestamp = ah.Timestamp,
                PreviousStatus = ah.PreviousStatus,
                NewStatus = ah.NewStatus
            }).ToList();
        }

        // --- Helper Method for Mapping to Summary DTO ---
        private IEnumerable<VisitRequestSummaryDto> MapToVisitRequestSummaryDto(IEnumerable<VisitRequest> requests)
        {
            return requests.Select(vr => new VisitRequestSummaryDto
            {
                RequestId = vr.RequestId,
                PurposeOfVisit = vr.PurposeOfVisit,
                DateOfVisit = vr.DateOfVisit,
                TimeOfVisitStart = vr.TimeOfVisitStart,
                TimeOfVisitEnd = vr.TimeOfVisitEnd,
                CurrentStatus = vr.CurrentStatus,
                ApplicationDate = vr.ApplicationDate,
                RequestingEmployee = vr.RequestingEmployee != null ? new EmployeeDetailsDto
                {
                    SystemGeneratedEmployeeId = vr.RequestingEmployee.SystemGeneratedEmployeeId,
                    EmployeeId = vr.RequestingEmployee.EmployeeId,
                    Name = vr.RequestingEmployee.Name,
                    Designation = vr.RequestingEmployee.Designation,
                    ContactInformation = vr.RequestingEmployee.ContactInformation,
                    AlternateContactInformation = vr.RequestingEmployee.AlternateContactInformation,
                    FacilityId = vr.RequestingEmployee.FacilityId,
                    //DepartmentId = vr.RequestingEmployee.DepartmentId,
                    //Role = vr.RequestingEmployee.Role
                } : null,
                TargetFacility = vr.TargetFacility != null ? new FacilityDetailsDto
                {
                    FacilityId = vr.TargetFacility.FacilityId,
                    FacilityName = vr.TargetFacility.FacilityName,
                    FacilityAddress = vr.TargetFacility.FacilityAddress
                } : null,
                Visitors = vr.Visitors?.Select(v => new VisitorDetailsDto
                {
                    VisitorId = v.VisitorId,
                    Name = v.Name,
                    ContactNumber = v.ContactNumber,
                    //Photo = v.Photo // Include photo URL if available
                }).ToList(),
                VehicleDetails = vr.VehicleDetails != null ? new VehicleDetailsDto
                {
                    VehicleType = vr.VehicleDetails.VehicleType,
                    VehicleNumber = vr.VehicleDetails.VehicleNumber,
                    DriverName = vr.VehicleDetails.DriverName,
                    DriverContactNumber = vr.VehicleDetails.DriverContactNumber
                } : null
            });
        }

        public async Task<IEnumerable<VisitRequestSummaryDto>> GetReportRequestsAsync(int employeeSystemGeneratedId, DateTime fromDate, DateTime toDate)
        {
            var requests = await _visitRequestRepository.GetReportRequestsAsync(employeeSystemGeneratedId, fromDate, toDate);
            return MapToVisitRequestSummaryDto(requests);
        }



    }

}
