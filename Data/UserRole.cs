using NpgsqlTypes;

namespace ekz.Data;

public enum UserRole
{
    [PgName("client")]
    Client,

    [PgName("moderator")]
    Moderator,

    [PgName("admin")]
    Admin,

    [PgName("master")]
    Master
}
