using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IVehicleDetailsRepository
    {
        Task CreateVehicleDetailsAsync(VehicleDetails vehicleDetails, IDbTransaction transaction);
        Task UpdateVehicleDetailsAsync(VehicleDetails vehicleDetails, IDbTransaction transaction);
        Task<VehicleDetails> GetVehicleDetailsByRequestIdAsync(int visitRequestId);
    }
    public class VehicleDetailsRepository : IVehicleDetailsRepository
    {
        private readonly string _connectionString;

        public VehicleDetailsRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        public async Task CreateVehicleDetailsAsync(VehicleDetails vehicleDetails, IDbTransaction transaction)
        {
            var sql = @"
                INSERT INTO VEHICLEDETAILS (
                    VEHICLEID, VISITREQUESTID, VEHICLETYPE, VEHICLENUMBER, DRIVERNAME,
                    DRIVERCONTACTNUMBER, DRIVINGLICENSE, VEHICLERC, OTHERDOCS,
                    COMPANYDRIVERNAME, TAXICOMPANYNAME, TAXIDRIVERIDPROOF, TAXIDRIVERPHOTO,
                    COMPANYVEHICLEOTHERDETAILS
                ) VALUES (
                    seq_vehicledetails_id.NEXTVAL, :VisitRequestId, :VehicleType, :VehicleNumber, :DriverName,
                    :DriverContactNumber, :DrivingLicense, :VehicleRC, :OtherDocs,
                    :CompanyDriverName, :TaxiCompanyName, :TaxiDriverIdProof, :TaxiDriverPhoto,
                    :CompanyVehicleOtherDetails
                )";
            await transaction.Connection.ExecuteAsync(sql, vehicleDetails, transaction: transaction);
        }

        public async Task UpdateVehicleDetailsAsync(VehicleDetails vehicleDetails, IDbTransaction transaction)
        {
            var sql = @"
                UPDATE VEHICLEDETAILS SET
                    VEHICLETYPE = :VehicleType,
                    VEHICLENUMBER = :VehicleNumber,
                    DRIVERNAME = :DriverName,
                    DRIVERCONTACTNUMBER = :DriverContactNumber,
                    DRIVINGLICENSE = :DrivingLicense,
                    VEHICLERC = :VehicleRC,
                    OTHERDOCS = :OtherDocs,
                    COMPANYDRIVERNAME = :CompanyDriverName,
                    TAXICOMPANYNAME = :TaxiCompanyName,
                    TAXIDRIVERIDPROOF = :TaxiDriverIdProof,
                    TAXIDRIVERPHOTO = :TaxiDriverPhoto,
                    COMPANYVEHICLEOTHERDETAILS = :CompanyVehicleOtherDetails
                WHERE VEHICLEID = :VehicleId";
            await transaction.Connection.ExecuteAsync(sql, vehicleDetails, transaction: transaction);
        }

        public async Task<VehicleDetails> GetVehicleDetailsByRequestIdAsync(int visitRequestId)
        {
            var sql = @"
                SELECT
                    VEHICLEID AS VehicleId, VISITREQUESTID AS VisitRequestId, VEHICLETYPE AS VehicleType,
                    VEHICLENUMBER AS VehicleNumber, DRIVERNAME AS DriverName, DRIVERCONTACTNUMBER AS DriverContactNumber,
                    DRIVINGLICENSE AS DrivingLicense, VEHICLERC AS VehicleRC, OTHERDOCS AS OtherDocs,
                    COMPANYDRIVERNAME AS CompanyDriverName, TAXICOMPANYNAME AS TaxiCompanyName,
                    TAXIDRIVERIDPROOF AS TaxiDriverIdProof, TAXIDRIVERPHOTO AS TaxiDriverPhoto,
                    COMPANYVEHICLEOTHERDETAILS AS CompanyVehicleOtherDetails
                FROM VEHICLEDETAILS
                WHERE VISITREQUESTID = :VisitRequestId";
            using (var connection = CreateConnection())
            {
                return await connection.QuerySingleOrDefaultAsync<VehicleDetails>(sql, new { VisitRequestId = visitRequestId });
            }
        }
    }
}
