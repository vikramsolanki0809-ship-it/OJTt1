using Microsoft.Data.SqlClient;

namespace ProductManagementAPI.Data;

public interface IDbConnectionFactory
{
    SqlConnection CreateConnection();
}
