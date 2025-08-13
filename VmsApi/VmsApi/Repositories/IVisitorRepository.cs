using Dapper;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Vms.Models;

namespace VmsApi.Repositories
{
    public interface IVisitorRepository
    {
        // Creates a new visitor record within a specified transaction.
        Task CreateVisitorAsync(Visitor visitor, IDbTransaction transaction);
        Task UpdateVisitorPhotoAsync(int visitorId, string photoUrl, IDbTransaction transaction);
        Task<Visitor> GetVisitorByIdAsync(int visitorId); // New method to get a single visitor
        Task<IEnumerable<Visitor>> GetVisitorsByRequestIdAsync(int requestId);

        Task UpdateVisitorAsync(Visitor visitor, IDbTransaction transaction = null);
        Task DeleteVisitorAsync(int visitorId, IDbTransaction transaction = null);
    }
    public class VisitorRepository : IVisitorRepository
    {
        private readonly string _connectionString;

        public VisitorRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection() => new OracleConnection(_connectionString);

        public async Task<IEnumerable<Visitor>> GetVisitorsByRequestIdAsync(int requestId)
        {
            var sql = @"
                SELECT
                    VISITORID AS VisitorId,
                    VISITREQUESTID AS VisitRequestId,
                    NAME AS Name,
                    GENDER AS Gender,
                    ADDRESS AS Address,
                    NATIONALITY AS Nationality,
                    CONTACTNUMBER AS ContactNumber,
                    EMAILADDRESS AS EmailAddress,
                    PHOTO AS Photo,
                    IDENTIFICATIONTYPE AS IdentificationType,
                    IDENTIFICATIONNUMBER AS IdentificationNumber,
                    TEMPERATURE AS Temperature,
                    HEALTHDECLARATION AS HealthDeclaration,
                    PURPOSEOFVISIT AS PurposeOfVisit,
                    TEMPORARYVISITORID AS TemporaryVisitorId,
                    ACCESSCARDID AS AccessCardId,
                    CHECKINTIME AS CheckInTime,
                    CHECKOUTTIME AS CheckOutTime
                FROM VISITOR
                WHERE VISITREQUESTID = :VisitRequestId";

            using (var connection = CreateConnection())
            {
                return await connection.QueryAsync<Visitor>(sql, new { VisitRequestId = requestId });
            }
            
        }
        public async Task DeleteVisitorAsync(int visitorId, IDbTransaction transaction = null)
        {
            var sql = "DELETE FROM VISITOR WHERE VISITORID = :VisitorId";

            await transaction.Connection.ExecuteAsync(sql, new { VisitorId = visitorId }, transaction: transaction);
        }

        public async Task UpdateVisitorAsync(Visitor visitor, IDbTransaction transaction = null)
        {
            var sql = @"
                UPDATE VISITOR
                SET
                    NAME = :Name,
                    GENDER = :Gender,
                    ADDRESS = :Address,
                    NATIONALITY = :Nationality,
                    CONTACTNUMBER = :ContactNumber,
                    EMAILADDRESS = :EmailAddress,                    
                    ISIDPROOFPROVIDED = :IsIdProofProvided,
                    SYSTEMGENERATEDIDPROOFID = :SystemGeneratedIdProofId,
                    IDCARDTYPE = :IdCardType,
                    IDNUMBER = :IdNumber,
                    IDPHOTOPDF = :IdPhotoPdf,
                    ISPRIMARYPASSPHOTO = :IsPrimaryPassPhoto
                WHERE
                    VISITORID = :VisitorId";

            await transaction.Connection.ExecuteAsync(sql, visitor, transaction: transaction);
        }
        /// <summary>
        /// Creates a new visitor record. The transaction is passed from the service layer.
        /// </summary>
        public async Task CreateVisitorAsync(Visitor visitor, IDbTransaction transaction)
        {
            var sql = @"
                INSERT INTO VISITOR (
                    VISITORID, VISITREQUESTID, NAME, GENDER, ADDRESS, NATIONALITY,
                    CONTACTNUMBER, EMAILADDRESS, PHOTO, ISIDPROOFPROVIDED,
                    SYSTEMGENERATEDIDPROOFID, IDCARDTYPE, IDNUMBER, IDPHOTOPDF,
                    ISPRIMARYPASSPHOTO
                ) VALUES (
                    seq_visitor_id.NEXTVAL, :VisitRequestId, :Name, :Gender, :Address, :Nationality,
                    :ContactNumber, :EmailAddress, :Photo, :IsIdProofProvided,
                    :SystemGeneratedIdProofId, :IdCardType, :IdNumber, :IdPhotoPdf,
                    :IsPrimaryPassPhoto
                )";

            // --- FIX STARTS HERE ---
            // Create a DynamicParameters object to explicitly define the parameter values.
            var parameters = new DynamicParameters();
            parameters.Add(":VisitRequestId", visitor.VisitRequestId);
            parameters.Add(":Name", visitor.Name);
            parameters.Add(":Gender", visitor.Gender);
            parameters.Add(":Address", visitor.Address);
            parameters.Add(":Nationality", visitor.Nationality);
            parameters.Add(":ContactNumber", visitor.ContactNumber);
            parameters.Add(":EmailAddress", visitor.EmailAddress);
            parameters.Add(":Photo", visitor.Photo);

            // Convert the boolean to an integer (1 or 0) for the database.
            parameters.Add(":IsIdProofProvided", visitor.IsIdProofProvided ? 1 : 0);

            parameters.Add(":SystemGeneratedIdProofId", visitor.SystemGeneratedIdProofId);
            parameters.Add(":IdCardType", visitor.IdCardType);
            parameters.Add(":IdNumber", visitor.IdNumber);
            parameters.Add(":IdPhotoPdf", visitor.IdPhotoPdf);
            parameters.Add(":IsPrimaryPassPhoto", visitor.IsPrimaryPassPhoto ? 1 : 0);

            // Execute the command using the new parameters object.
            await transaction.Connection.ExecuteAsync(sql, parameters, transaction: transaction);
            // --- FIX ENDS HERE ---
        }

        public async Task UpdateVisitorPhotoAsync(int visitorId, string photoUrl, IDbTransaction transaction)
        {
            var sql = @"
                UPDATE VISITOR SET
                    PHOTO = :PhotoUrl
                WHERE VISITORID = :VisitorId";
            await transaction.Connection.ExecuteAsync(sql, new { PhotoUrl = photoUrl, VisitorId = visitorId }, transaction: transaction);
        }

        public async Task<Visitor> GetVisitorByIdAsync(int visitorId)
        {
            var sql = @"
                SELECT
                    VISITORID AS VisitorId, VISITREQUESTID AS VisitRequestId, NAME AS Name,
                    GENDER AS Gender, ADDRESS AS Address, NATIONALITY AS Nationality,
                    CONTACTNUMBER AS ContactNumber, EMAILADDRESS AS EmailAddress, PHOTO AS Photo,
                    ISIDPROOFPROVIDED AS IsIdProofProvided, SYSTEMGENERATEDIDPROOFID AS SystemGeneratedIdProofId,
                    IDCARDTYPE AS IdCardType, IDNUMBER AS IdNumber, IDPHOTOPDF AS IdPhotoPdf,
                    ISPRIMARYPASSPHOTO AS IsPrimaryPassPhoto
                FROM VISITOR
                WHERE VISITORID = :VisitorId";

            using (var connection = CreateConnection())
            {
                return await connection.QuerySingleOrDefaultAsync<Visitor>(sql, new { VisitorId = visitorId });
            }
        }
    }
}
