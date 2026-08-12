using Microsoft.TeamFoundation.Client;
using Microsoft.TeamFoundation.VersionControl.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using TfsTool.TfsService.Models;

namespace TfsTool.TfsService.Services
{
    public class ChangesetHistoryService
    {
        /// <summary>
        /// 获取变更集历史记录
        /// </summary>
        public List<ChangesetInfo> GetChangesetHistory(
            string tfsUrl,
            string sourcePath,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var result = new List<ChangesetInfo>();

            var tpc = TfsConnectionFactory.Create(tfsUrl);
            var vcs = tpc.GetService<VersionControlServer>();

            var changesets = GetRecentChangesets(vcs, sourcePath, startDate, endDate);

            foreach (var cs in changesets)
            {
                result.Add(MapChangeset(cs));
            }

            // 按日期降序排列
            return result.OrderByDescending(x => x.Date).ToList();
        }

        /// <summary>
        /// 将 TFS Changeset 映射为 ChangesetInfo
        /// </summary>
        internal ChangesetInfo MapChangeset(Changeset cs)
        {
            return new ChangesetInfo
            {
                Id = cs.ChangesetId.ToString(),
                Submitter = cs.OwnerDisplayName,
                Date = cs.CreationDate.ToString("yyyy-MM-dd HH:mm"),
                Description = cs.Comment ?? "",
                Reviewer = cs.CheckinNote?.Values?.Length > 0 ? cs.CheckinNote.Values[0]?.Value ?? "" : "",
                StoryOrBugId = cs.CheckinNote?.Values?.Length > 1 ? cs.CheckinNote.Values[1]?.Value ?? "" : ""
            };
        }

        private List<Changeset> GetRecentChangesets(VersionControlServer vcs, string path, DateTime? start, DateTime? end)
        {
            var fromDate = start ?? DateTime.Now.AddMonths(-6);
            var toDate = end ?? DateTime.Now;

            var history = vcs.QueryHistory(
                path,
                VersionSpec.Latest,
                0,
                RecursionType.Full,
                null,
                new DateVersionSpec(fromDate),
                new DateVersionSpec(toDate),
                int.MaxValue,
                true,
                false
            );

            var result = history?.Cast<Changeset>().ToList() ?? new List<Changeset>();
            return result;
        }
    }
}
