using System.Buffers.Binary;
using System.Security.Cryptography;
using CampusPulse.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace CampusPulse.Api.Data;

public static class CourseTransaction
{
    public static async Task<IDbContextTransaction> BeginAsync(
        CampusPulseDbContext dbContext,
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            if (dbContext.Database.IsNpgsql())
            {
                var lockKey = BinaryPrimitives.ReadInt64LittleEndian(
                    SHA256.HashData(courseId.ToByteArray()));
                var connection = (NpgsqlConnection)dbContext.Database.GetDbConnection();
                await using var command = new NpgsqlCommand(
                    "SELECT pg_advisory_xact_lock(@courseLockKey)",
                    connection,
                    (NpgsqlTransaction)transaction.GetDbTransaction());
                command.Parameters.AddWithValue("courseLockKey", lockKey);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
