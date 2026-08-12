using Microsoft.Data.Sqlite;
using TfsTool.ApiService.Models;
using TfsTool.Core.Models;

namespace TfsTool.ApiService.Services
{
    /// <summary>
    /// 变更集状态管理服务（.NET 8 版本，使用 Microsoft.Data.Sqlite）
    /// </summary>
    public class ChangesetStatusService
    {
        private readonly string _connectionString;
        private readonly string _dbPath;
        private readonly ILogger<ChangesetStatusService> _logger;

        /// <summary>
        /// 构造函数
        /// </summary>
        public ChangesetStatusService(IConfiguration configuration, ILogger<ChangesetStatusService> logger)
        {
            _logger = logger;

            // 从配置文件读取数据库路径
            var configPath = configuration["ChangesetStatusDbPath"];

            if (!string.IsNullOrWhiteSpace(configPath))
            {
                _dbPath = configPath;
                _logger.LogInformation("[配置] 使用配置文件指定的数据库路径: {DbPath}", _dbPath);
            }
            else
            {
                // 使用默认路径：程序运行目录\Data\ChangesetStatus.db
                _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "ChangesetStatus.db");
                _logger.LogInformation("[配置] 使用默认数据库路径: {DbPath}", _dbPath);
            }

            // 确保数据目录存在
            var dataDir = Path.GetDirectoryName(_dbPath);
            if (!string.IsNullOrEmpty(dataDir) && !Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
                _logger.LogInformation("[配置] 已创建数据目录: {DataDir}", dataDir);
            }

            _connectionString = $"Data Source={_dbPath}";

            // 初始化数据库
            InitializeDatabase();
        }

        /// <summary>
        /// 测试用构造函数，接受指定的数据库文件路径
        /// </summary>
        public ChangesetStatusService(string dbPath)
        {
            _dbPath = dbPath;
            _logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ChangesetStatusService>.Instance;

            // 确保数据目录存在
            var dataDir = Path.GetDirectoryName(_dbPath);
            if (!string.IsNullOrEmpty(dataDir) && !Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }

            _connectionString = $"Data Source={_dbPath}";

            InitializeDatabase();
        }

        /// <summary>
        /// 初始化数据库
        /// </summary>
        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string createTableSql = @"
                CREATE TABLE IF NOT EXISTS ChangesetStatus (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ChangesetId TEXT NOT NULL,
                    SourceProjectPath TEXT NOT NULL,
                    TargetProjectPath TEXT NOT NULL,
                    Status INTEGER NOT NULL DEFAULT 0,
                    Submitter TEXT,
                    Description TEXT,
                    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    Operator TEXT,
                    Remark TEXT,
                    UNIQUE(ChangesetId, SourceProjectPath, TargetProjectPath)
                );

                CREATE INDEX IF NOT EXISTS IX_ChangesetStatus_Status ON ChangesetStatus(Status);
                CREATE INDEX IF NOT EXISTS IX_ChangesetStatus_UpdatedAt ON ChangesetStatus(UpdatedAt);
            ";

            using var command = new SqliteCommand(createTableSql, connection);
            command.ExecuteNonQuery();

            _logger.LogInformation("数据库初始化完成: {DbPath}", _dbPath);
        }

        /// <summary>
        /// 获取变更集状态
        /// </summary>
        public ChangesetStatusEntity? GetStatus(
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            return GetStatusInternal(connection, changesetId, sourceProjectPath, targetProjectPath);
        }

        /// <summary>
        /// 获取或创建变更集状态
        /// </summary>
        public ChangesetStatusEntity GetOrCreateStatus(
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath,
            string? submitter = null,
            string? description = null)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var existing = GetStatusInternal(connection, changesetId, sourceProjectPath, targetProjectPath);
            if (existing != null)
            {
                return existing;
            }

            var newEntity = new ChangesetStatusEntity
            {
                ChangesetId = changesetId,
                SourceProjectPath = sourceProjectPath,
                TargetProjectPath = targetProjectPath,
                Status = ChangesetMergeStatus.Pending,
                Submitter = submitter,
                Description = description,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            InsertStatus(connection, newEntity);
            return newEntity;
        }

        /// <summary>
        /// 更新变更集状态
        /// </summary>
        public bool UpdateStatus(
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus newStatus,
            string? operatorName = null,
            string? remark = null)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var existing = GetStatusInternal(connection, changesetId, sourceProjectPath, targetProjectPath);

            if (existing == null)
            {
                var newEntity = new ChangesetStatusEntity
                {
                    ChangesetId = changesetId,
                    SourceProjectPath = sourceProjectPath,
                    TargetProjectPath = targetProjectPath,
                    Status = newStatus,
                    Operator = operatorName,
                    Remark = remark,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                InsertStatus(connection, newEntity);
                return true;
            }

            string updateSql = @"
                UPDATE ChangesetStatus
                SET Status = @Status,
                    UpdatedAt = @UpdatedAt,
                    Operator = @Operator,
                    Remark = @Remark
                WHERE Id = @Id;
            ";

            using var command = new SqliteCommand(updateSql, connection);
            command.Parameters.AddWithValue("@Status", (int)newStatus);
            command.Parameters.AddWithValue("@UpdatedAt", DateTime.Now);
            command.Parameters.AddWithValue("@Operator", (object?)operatorName ?? DBNull.Value);
            command.Parameters.AddWithValue("@Remark", (object?)remark ?? DBNull.Value);
            command.Parameters.AddWithValue("@Id", existing.Id);

            return command.ExecuteNonQuery() > 0;
        }

        /// <summary>
        /// 批量更新变更集状态
        /// </summary>
        public int BatchUpdateStatus(
            List<string> changesetIds,
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus newStatus,
            string? operatorName = null,
            string? remark = null)
        {
            int updatedCount = 0;

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var transaction = connection.BeginTransaction();
            try
            {
                foreach (var changesetId in changesetIds)
                {
                    var existing = GetStatusInternal(connection, changesetId, sourceProjectPath, targetProjectPath, transaction);

                    if (existing == null)
                    {
                        var newEntity = new ChangesetStatusEntity
                        {
                            ChangesetId = changesetId,
                            SourceProjectPath = sourceProjectPath,
                            TargetProjectPath = targetProjectPath,
                            Status = newStatus,
                            Operator = operatorName,
                            Remark = remark,
                            CreatedAt = DateTime.Now,
                            UpdatedAt = DateTime.Now
                        };
                        InsertStatus(connection, newEntity, transaction);
                    }
                    else
                    {
                        string updateSql = @"
                            UPDATE ChangesetStatus
                            SET Status = @Status,
                                UpdatedAt = @UpdatedAt,
                                Operator = @Operator,
                                Remark = @Remark
                            WHERE Id = @Id;
                        ";

                        using var command = new SqliteCommand(updateSql, connection, transaction);
                        command.Parameters.AddWithValue("@Status", (int)newStatus);
                        command.Parameters.AddWithValue("@UpdatedAt", DateTime.Now);
                        command.Parameters.AddWithValue("@Operator", (object?)operatorName ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Remark", (object?)remark ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Id", existing.Id);

                        command.ExecuteNonQuery();
                    }

                    updatedCount++;
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }

            return updatedCount;
        }

        /// <summary>
        /// 获取指定项目和状态的变更集列表
        /// </summary>
        public List<ChangesetStatusEntity> GetChangesetsByStatus(
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus status)
        {
            var results = new List<ChangesetStatusEntity>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string selectSql = @"
                SELECT Id, ChangesetId, SourceProjectPath, TargetProjectPath, Status,
                       Submitter, Description, CreatedAt, UpdatedAt, Operator, Remark
                FROM ChangesetStatus
                WHERE SourceProjectPath = @SourceProjectPath
                  AND TargetProjectPath = @TargetProjectPath
                  AND Status = @Status
                ORDER BY UpdatedAt DESC;
            ";

            using var command = new SqliteCommand(selectSql, connection);
            command.Parameters.AddWithValue("@SourceProjectPath", sourceProjectPath);
            command.Parameters.AddWithValue("@TargetProjectPath", targetProjectPath);
            command.Parameters.AddWithValue("@Status", (int)status);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapFromReader(reader));
            }

            return results;
        }

        /// <summary>
        /// 获取指定项目的所有变更集状态
        /// </summary>
        public List<ChangesetStatusEntity> GetAllChangesets(
            string sourceProjectPath,
            string targetProjectPath)
        {
            var results = new List<ChangesetStatusEntity>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string selectSql = @"
                SELECT Id, ChangesetId, SourceProjectPath, TargetProjectPath, Status,
                       Submitter, Description, CreatedAt, UpdatedAt, Operator, Remark
                FROM ChangesetStatus
                WHERE SourceProjectPath = @SourceProjectPath
                  AND TargetProjectPath = @TargetProjectPath
                ORDER BY UpdatedAt DESC;
            ";

            using var command = new SqliteCommand(selectSql, connection);
            command.Parameters.AddWithValue("@SourceProjectPath", sourceProjectPath);
            command.Parameters.AddWithValue("@TargetProjectPath", targetProjectPath);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapFromReader(reader));
            }

            return results;
        }

        /// <summary>
        /// 获取统计信息
        /// </summary>
        public Dictionary<ChangesetMergeStatus, int> GetStatistics(
            string sourceProjectPath,
            string targetProjectPath)
        {
            var stats = new Dictionary<ChangesetMergeStatus, int>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string selectSql = @"
                SELECT Status, COUNT(*) as Count
                FROM ChangesetStatus
                WHERE SourceProjectPath = @SourceProjectPath
                  AND TargetProjectPath = @TargetProjectPath
                GROUP BY Status;
            ";

            using var command = new SqliteCommand(selectSql, connection);
            command.Parameters.AddWithValue("@SourceProjectPath", sourceProjectPath);
            command.Parameters.AddWithValue("@TargetProjectPath", targetProjectPath);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var status = (ChangesetMergeStatus)reader.GetInt32(0);
                var count = reader.GetInt32(1);
                stats[status] = count;
            }

            return stats;
        }

        /// <summary>
        /// 删除变更集状态记录
        /// </summary>
        public bool DeleteStatus(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string deleteSql = "DELETE FROM ChangesetStatus WHERE Id = @Id;";

            using var command = new SqliteCommand(deleteSql, connection);
            command.Parameters.AddWithValue("@Id", id);
            return command.ExecuteNonQuery() > 0;
        }

        #region 私有方法

        private ChangesetStatusEntity? GetStatusInternal(
            SqliteConnection connection,
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath,
            SqliteTransaction? transaction = null)
        {
            string selectSql = @"
                SELECT Id, ChangesetId, SourceProjectPath, TargetProjectPath, Status,
                       Submitter, Description, CreatedAt, UpdatedAt, Operator, Remark
                FROM ChangesetStatus
                WHERE ChangesetId = @ChangesetId
                  AND SourceProjectPath = @SourceProjectPath
                  AND TargetProjectPath = @TargetProjectPath
                LIMIT 1;
            ";

            using var command = new SqliteCommand(selectSql, connection);
            if (transaction != null) command.Transaction = transaction;
            command.Parameters.AddWithValue("@ChangesetId", changesetId);
            command.Parameters.AddWithValue("@SourceProjectPath", sourceProjectPath);
            command.Parameters.AddWithValue("@TargetProjectPath", targetProjectPath);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapFromReader(reader);
            }

            return null;
        }

        private void InsertStatus(SqliteConnection connection, ChangesetStatusEntity entity, SqliteTransaction? transaction = null)
        {
            string insertSql = @"
                INSERT INTO ChangesetStatus
                (ChangesetId, SourceProjectPath, TargetProjectPath, Status, Submitter, Description, CreatedAt, UpdatedAt, Operator, Remark)
                VALUES
                (@ChangesetId, @SourceProjectPath, @TargetProjectPath, @Status, @Submitter, @Description, @CreatedAt, @UpdatedAt, @Operator, @Remark);
            ";

            using var command = new SqliteCommand(insertSql, connection);
            if (transaction != null) command.Transaction = transaction;
            command.Parameters.AddWithValue("@ChangesetId", entity.ChangesetId);
            command.Parameters.AddWithValue("@SourceProjectPath", entity.SourceProjectPath);
            command.Parameters.AddWithValue("@TargetProjectPath", entity.TargetProjectPath);
            command.Parameters.AddWithValue("@Status", (int)entity.Status);
            command.Parameters.AddWithValue("@Submitter", (object?)entity.Submitter ?? DBNull.Value);
            command.Parameters.AddWithValue("@Description", (object?)entity.Description ?? DBNull.Value);
            command.Parameters.AddWithValue("@CreatedAt", entity.CreatedAt);
            command.Parameters.AddWithValue("@UpdatedAt", entity.UpdatedAt);
            command.Parameters.AddWithValue("@Operator", (object?)entity.Operator ?? DBNull.Value);
            command.Parameters.AddWithValue("@Remark", (object?)entity.Remark ?? DBNull.Value);

            command.ExecuteNonQuery();

            // 获取新插入记录的ID
            using var idCommand = new SqliteCommand("SELECT last_insert_rowid();", connection);
            if (transaction != null) idCommand.Transaction = transaction;
            entity.Id = Convert.ToInt32(idCommand.ExecuteScalar());
        }

        private ChangesetStatusEntity MapFromReader(SqliteDataReader reader)
        {
            return new ChangesetStatusEntity
            {
                Id = reader.GetInt32(0),
                ChangesetId = reader.GetString(1),
                SourceProjectPath = reader.GetString(2),
                TargetProjectPath = reader.GetString(3),
                Status = (ChangesetMergeStatus)reader.GetInt32(4),
                Submitter = reader.IsDBNull(5) ? null : reader.GetString(5),
                Description = reader.IsDBNull(6) ? null : reader.GetString(6),
                CreatedAt = reader.GetDateTime(7),
                UpdatedAt = reader.GetDateTime(8),
                Operator = reader.IsDBNull(9) ? null : reader.GetString(9),
                Remark = reader.IsDBNull(10) ? null : reader.GetString(10)
            };
        }

        #endregion
    }
}
