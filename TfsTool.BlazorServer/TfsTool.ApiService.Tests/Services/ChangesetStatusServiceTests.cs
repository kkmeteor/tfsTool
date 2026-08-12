using System;
using System.IO;
using TfsTool.ApiService.Models;
using TfsTool.ApiService.Services;
using TfsTool.Core.Models;
using Xunit;

namespace TfsTool.ApiService.Tests.Services
{
    /// <summary>
    /// ChangesetStatusService 单元测试
    /// </summary>
    public class ChangesetStatusServiceTests : IDisposable
    {
        private readonly string _tempDbPath;
        private readonly ChangesetStatusService _service;

        private const string SourcePath = "$/Project/Source";
        private const string TargetPath = "$/Project/Target";

        public ChangesetStatusServiceTests()
        {
            // 每个测试使用独立的临时数据库文件
            _tempDbPath = Path.Combine(Path.GetTempPath(), $"test_changeset_{Guid.NewGuid()}.db");
            _service = new ChangesetStatusService(_tempDbPath);
        }

        public void Dispose()
        {
            // 清理临时数据库文件
            if (File.Exists(_tempDbPath))
            {
                try { File.Delete(_tempDbPath); } catch { }
            }
        }

        #region GetOrCreateStatus 测试

        [Fact]
        public void GetOrCreateStatus_ShouldCreateNew_WhenNotExists()
        {
            // Arrange
            var changesetId = "1001";

            // Act
            var result = _service.GetOrCreateStatus(changesetId, SourcePath, TargetPath, "张三", "修复Bug");

            // Assert
            Assert.NotNull(result);
            Assert.Equal(changesetId, result.ChangesetId);
            Assert.Equal(SourcePath, result.SourceProjectPath);
            Assert.Equal(TargetPath, result.TargetProjectPath);
            Assert.Equal(ChangesetMergeStatus.Pending, result.Status);
            Assert.Equal("张三", result.Submitter);
            Assert.Equal("修复Bug", result.Description);
        }

        [Fact]
        public void GetOrCreateStatus_ShouldReturnExisting_WhenExists()
        {
            // Arrange
            var changesetId = "1002";
            _service.GetOrCreateStatus(changesetId, SourcePath, TargetPath, "李四", "新功能");

            // Act：再次获取同一条记录
            var result = _service.GetOrCreateStatus(changesetId, SourcePath, TargetPath, "王五", "其他描述");

            // Assert：应返回最初创建的记录，而不是创建新记录
            Assert.NotNull(result);
            Assert.Equal(changesetId, result.ChangesetId);
            Assert.Equal("李四", result.Submitter);
            Assert.Equal("新功能", result.Description);
        }

        #endregion

        #region UpdateStatus 测试

        [Fact]
        public void UpdateStatus_ShouldUpdateStatus_WhenRecordExists()
        {
            // Arrange
            var changesetId = "2001";
            _service.GetOrCreateStatus(changesetId, SourcePath, TargetPath);

            // Act
            var updated = _service.UpdateStatus(changesetId, SourcePath, TargetPath,
                ChangesetMergeStatus.NeedMerge, "操作人A", "需要合并");

            // Assert
            Assert.True(updated);
            var result = _service.GetStatus(changesetId, SourcePath, TargetPath);
            Assert.NotNull(result);
            Assert.Equal(ChangesetMergeStatus.NeedMerge, result.Status);
            Assert.Equal("操作人A", result.Operator);
            Assert.Equal("需要合并", result.Remark);
        }

        [Fact]
        public void UpdateStatus_ShouldCreateAndUpdate_WhenRecordNotExists()
        {
            // Arrange：不预先创建记录
            var changesetId = "2002";

            // Act：直接更新不存在的记录
            var updated = _service.UpdateStatus(changesetId, SourcePath, TargetPath,
                ChangesetMergeStatus.NoNeedMerge, "操作人B", "不需要合并");

            // Assert：应自动创建并设置状态
            Assert.True(updated);
            var result = _service.GetStatus(changesetId, SourcePath, TargetPath);
            Assert.NotNull(result);
            Assert.Equal(ChangesetMergeStatus.NoNeedMerge, result.Status);
        }

        [Fact]
        public void UpdateStatus_AllStatusValues_ShouldWork()
        {
            // 测试所有状态枚举值均可正确存储和读取
            var statuses = new[]
            {
                ChangesetMergeStatus.Pending,
                ChangesetMergeStatus.NeedMerge,
                ChangesetMergeStatus.NoNeedMerge,
                ChangesetMergeStatus.LaterMerge,
                ChangesetMergeStatus.ManuallyMerged
            };

            foreach (var status in statuses)
            {
                var changesetId = $"status_{(int)status}";
                _service.UpdateStatus(changesetId, SourcePath, TargetPath, status);
                var result = _service.GetStatus(changesetId, SourcePath, TargetPath);
                Assert.Equal(status, result.Status);
            }
        }

        #endregion

        #region BatchUpdateStatus 测试

        [Fact]
        public void BatchUpdateStatus_ShouldUpdateAll_WhenMultipleIds()
        {
            // Arrange
            var ids = new List<string> { "3001", "3002", "3003" };
            foreach (var id in ids)
                _service.GetOrCreateStatus(id, SourcePath, TargetPath);

            // Act
            var count = _service.BatchUpdateStatus(ids, SourcePath, TargetPath,
                ChangesetMergeStatus.ManuallyMerged, "批量操作人", "批量已手动合并");

            // Assert
            Assert.Equal(ids.Count, count);
            foreach (var id in ids)
            {
                var result = _service.GetStatus(id, SourcePath, TargetPath);
                Assert.Equal(ChangesetMergeStatus.ManuallyMerged, result.Status);
            }
        }

        [Fact]
        public void BatchUpdateStatus_ShouldCreateIfNotExists()
        {
            // Arrange：不预先创建记录
            var ids = new List<string> { "3004", "3005" };

            // Act
            var count = _service.BatchUpdateStatus(ids, SourcePath, TargetPath,
                ChangesetMergeStatus.LaterMerge, "操作人", "延迟合并");

            // Assert
            Assert.Equal(ids.Count, count);
            foreach (var id in ids)
            {
                var result = _service.GetStatus(id, SourcePath, TargetPath);
                Assert.NotNull(result);
                Assert.Equal(ChangesetMergeStatus.LaterMerge, result.Status);
            }
        }

        #endregion

        #region GetStatistics 测试

        [Fact]
        public void GetStatistics_ShouldReturnCorrectCounts()
        {
            // Arrange：插入不同状态的记录
            _service.UpdateStatus("4001", SourcePath, TargetPath, ChangesetMergeStatus.NeedMerge);
            _service.UpdateStatus("4002", SourcePath, TargetPath, ChangesetMergeStatus.NeedMerge);
            _service.UpdateStatus("4003", SourcePath, TargetPath, ChangesetMergeStatus.NoNeedMerge);
            _service.UpdateStatus("4004", SourcePath, TargetPath, ChangesetMergeStatus.ManuallyMerged);

            // Act
            var stats = _service.GetStatistics(SourcePath, TargetPath);

            // Assert
            Assert.True(stats.ContainsKey(ChangesetMergeStatus.NeedMerge));
            Assert.Equal(2, stats[ChangesetMergeStatus.NeedMerge]);

            Assert.True(stats.ContainsKey(ChangesetMergeStatus.NoNeedMerge));
            Assert.Equal(1, stats[ChangesetMergeStatus.NoNeedMerge]);

            Assert.True(stats.ContainsKey(ChangesetMergeStatus.ManuallyMerged));
            Assert.Equal(1, stats[ChangesetMergeStatus.ManuallyMerged]);
        }

        [Fact]
        public void GetStatistics_ShouldReturnEmpty_WhenNoRecords()
        {
            // Act
            var stats = _service.GetStatistics("$/NonExistent/Source", "$/NonExistent/Target");

            // Assert
            Assert.NotNull(stats);
            Assert.Empty(stats);
        }

        #endregion

        #region GetStatus 测试

        [Fact]
        public void GetStatus_ShouldReturnNull_WhenNotExists()
        {
            // Act
            var result = _service.GetStatus("9999", SourcePath, TargetPath);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void GetStatus_ShouldIsolateByProjectPaths()
        {
            // Arrange：同一 changesetId，不同项目路径
            var changesetId = "5001";
            _service.UpdateStatus(changesetId, "$/A/Source", "$/A/Target", ChangesetMergeStatus.NeedMerge);
            _service.UpdateStatus(changesetId, "$/B/Source", "$/B/Target", ChangesetMergeStatus.NoNeedMerge);

            // Act
            var resultA = _service.GetStatus(changesetId, "$/A/Source", "$/A/Target");
            var resultB = _service.GetStatus(changesetId, "$/B/Source", "$/B/Target");

            // Assert：两个项目路径下的状态互相独立
            Assert.Equal(ChangesetMergeStatus.NeedMerge, resultA.Status);
            Assert.Equal(ChangesetMergeStatus.NoNeedMerge, resultB.Status);
        }

        #endregion
    }
}
